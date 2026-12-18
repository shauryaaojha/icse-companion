import { createMcpHandler } from "mcp-handler";
import { z } from "zod";
import { eq } from "drizzle-orm";
import { getDb, schema } from "@/db";
import { mcpKey, safeEqual, snapToken, publicOrigin } from "@/server/auth";
import { StudyError, abandonSession, finishSession, requestBreak, endBreak, startSession, setFocus, submitProof, laptopStatus, liveSession, markChapters } from "@/server/study";
import { findSyllabus, registerPaper, saveNote, chapterNotes, recordExamAnswer } from "@/server/library";
import { tutorContext } from "@/server/views";

export const maxDuration = 30;

type Result = { content: { type: "text"; text: string }[]; isError?: boolean };

function ok(data: unknown): Result {
  return { content: [{ type: "text", text: JSON.stringify(data) }] };
}

function fail(code: string, message: string): Result {
  return { content: [{ type: "text", text: JSON.stringify({ error: code, message }) }], isError: true };
}

/** Runs a tool body. Writes with a request_id return the stored result on retry. */
async function run(tool: string, requestId: string | undefined, body: () => Promise<unknown>): Promise<Result> {
  const db = await getDb();
  try {
    if (requestId) {
      const [hit] = await db.select().from(schema.receipts).where(eq(schema.receipts.requestId, requestId));
      if (hit) return ok({ ...(hit.result as object), replayed: true });
    }
    const data = await body();
    if (requestId) {
      await db.insert(schema.receipts).values({ requestId, tool, result: data as object }).onConflictDoNothing();
    }
    return ok(data);
  } catch (e) {
    if (e instanceof StudyError) return fail(e.code, e.message);
    console.error(`[mcp] ${tool}`, e);
    return fail("SERVER_ERROR", "Abhyas could not save this. Retry once with the same request_id; if it fails again, tell the student the app is having trouble.");
  }
}

async function requireLaptop() {
  const db = await getDb();
  const lap = await laptopStatus(db);
  if (!lap.online) {
    const seen = lap.lastSeenAt ? `${Math.max(1, Math.round((Date.now() - new Date(lap.lastSeenAt).getTime()) / 60000))} min ago` : "never";
    throw new StudyError(
      "LAPTOP_UNREACHABLE",
      lap.paired
        ? `Cannot reach the study laptop (last seen ${seen}). Tell the student: "I can't reach your laptop. Open Abhyas on the laptop, check the internet, then tell me to try again."`
        : "No laptop is paired yet. The guardian has to pair the laptop from the Admin page first.",
    );
  }
}

const requestId = z.string().min(1).max(80).optional().describe("Unique id for this write. Reuse the same id when retrying after an error or timeout.");
const subjectId = z.enum(["eng1", "eng2", "math", "hcg1", "hcg2", "hindi", "phy", "chem", "bio", "comp"]);

function buildHandler(origin: string) {
  return createMcpHandler(
    (server) => {
      server.registerTool(
        "get_study_context",
        {
          title: "Get study context",
          description:
            "Call this first in every chat. Returns whether the study laptop is reachable, the running session, today's breaks, subject ids with exam dates and syllabus coverage, and recent notes.",
          inputSchema: z.object({}),
          annotations: { readOnlyHint: true, openWorldHint: false },
        },
        async () => run("get_study_context", undefined, async () => tutorContext(await getDb())),
      );

      server.registerTool(
        "find_syllabus",
        {
          title: "Find syllabus chapter",
          description:
            "Map a question or phrase to ICSE 2027 syllabus chapter_id and topic_id. Leave query empty to list every chapter of a subject. Always use the returned ids, never guess them.",
          inputSchema: z.object({
            subject_id: subjectId.optional(),
            query: z.string().max(300).default("").describe("Words from the question, e.g. 'lens formula magnification'"),
          }),
          annotations: { readOnlyHint: true, openWorldHint: false },
        },
        async ({ subject_id, query }) => run("find_syllabus", undefined, async () => ({ matches: await findSyllabus(await getDb(), subject_id, query) })),
      );

      server.registerTool(
        "register_paper",
        {
          title: "Register sample paper",
          description:
            "Save a sample paper the student uploaded, with each question mapped to a chapter. Registering the same title again updates it instead of duplicating. Returns question_ids and how often each chapter has appeared across papers.",
          inputSchema: z.object({
            subject_id: subjectId,
            title: z.string().min(2).max(160).describe("e.g. 'Oswaal Sample Paper 4' or 'ICSE 2024 Board Paper'"),
            source: z.string().max(160).optional(),
            year: z.number().int().min(2000).max(2030).optional(),
            questions: z
              .array(
                z.object({
                  label: z.string().min(1).max(40).describe("As printed, e.g. 'Q1 (iv)' or 'Q5 (b)'"),
                  summary: z.string().min(3).max(500).describe("One line describing what the question asks"),
                  chapter_id: z.number().int().optional(),
                  topic_id: z.number().int().optional(),
                  marks: z.number().int().min(0).max(20).optional(),
                }),
              )
              .max(120),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("register_paper", a.request_id, async () =>
            registerPaper(await getDb(), "tutor", {
              subjectId: a.subject_id,
              title: a.title,
              source: a.source,
              year: a.year,
              questions: a.questions.map((q) => ({ label: q.label, summary: q.summary, chapterId: q.chapter_id, topicId: q.topic_id, marks: q.marks })),
            }),
          ),
      );

      server.registerTool(
        "start_study_session",
        {
          title: "Start study session on the laptop",
          description:
            "Opens a study session on the student's laptop. The laptop shows a shloka and a short pledge, and the timer starts when she takes it. Fails with LAPTOP_UNREACHABLE if the laptop is off or offline: then tell her you cannot reach the laptop. If a session for the same subject is already running, it updates that session's focus instead.",
          inputSchema: z.object({
            subject_id: subjectId,
            paper_id: z.number().int().optional(),
            chapter_ids: z.array(z.number().int()).max(10).optional(),
            focus: z.string().max(200).optional().describe("Short label shown on the laptop, e.g. 'Q3 to Q5: refraction numericals'"),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("start_study_session", a.request_id, async () => {
            await requireLaptop();
            const db = await getDb();
            const s = await startSession(db, "tutor", { subjectId: a.subject_id, paperId: a.paper_id, chapterIds: a.chapter_ids, focusNote: a.focus });
            return {
              session_id: s.id,
              slot: s.addOn ? "add-on" : s.slot,
              state: s.state,
              planned_minutes: s.plannedMinutes,
              message: s.state === "pledge" ? "The laptop is showing the shloka and pledge. Ask her to take the pledge on the laptop to start the timer." : "Session already running; focus updated.",
            };
          }),
      );

      server.registerTool(
        "update_session_focus",
        {
          title: "Update what is being studied",
          description: "Change the chapters or focus label of the running session, e.g. when moving to the next question.",
          inputSchema: z.object({
            chapter_ids: z.array(z.number().int()).max(10).optional(),
            paper_id: z.number().int().optional(),
            focus: z.string().max(200).optional(),
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("update_session_focus", undefined, async () => {
            const db = await getDb();
            const s = await liveSession(db);
            if (!s) throw new StudyError("NO_SESSION", "No session is running. Use start_study_session.");
            await setFocus(db, "tutor", s.id, { chapterIds: a.chapter_ids, paperId: a.paper_id, focusNote: a.focus });
            return { session_id: s.id, updated: true };
          }),
      );

      server.registerTool(
        "save_note",
        {
          title: "Save note (spiral Notes notebook)",
          description:
            "Save the short note you told the student to write in her spiral Notes notebook, under its chapter. If the same concept was saved before for this chapter it is NOT duplicated: it gains a star. Follow the returned instruction exactly (write the note on the given pages, or add ★×n to the existing one). Pass the question_ids this note explains.",
          inputSchema: z.object({
            chapter_id: z.number().int(),
            topic_id: z.number().int().optional(),
            concept: z.string().min(2).max(120).describe("Short stable name, e.g. 'Lens formula sign convention'. Reuse the same name for the same idea."),
            note: z.string().min(5).max(1200).describe("Exactly the text she should write: 2-5 short lines."),
            question_ids: z.array(z.number().int()).max(20).optional(),
            note_id: z.number().int().optional().describe("Pass an existing note_id to star that note even if the concept wording differs."),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("save_note", a.request_id, async () =>
            saveNote(await getDb(), "tutor", { chapterId: a.chapter_id, topicId: a.topic_id, concept: a.concept, body: a.note, questionIds: a.question_ids, noteId: a.note_id }),
          ),
      );

      server.registerTool(
        "get_chapter_notes",
        {
          title: "Get chapter notes",
          description: "List the notes already saved for a chapter with their star counts. Check this before writing a new note so repeats get a star instead of a duplicate.",
          inputSchema: z.object({ chapter_id: z.number().int() }),
          annotations: { readOnlyHint: true, openWorldHint: false },
        },
        async (a) => run("get_chapter_notes", undefined, async () => ({ notes: await chapterNotes(await getDb(), a.chapter_id) })),
      );

      server.registerTool(
        "record_exam_answer",
        {
          title: "Record exam answer (second notebook)",
          description:
            "After she writes a full exam-style answer in the Exam Answers notebook and shows it, record your feedback. Give marks only when the photo and the ICSE marking scheme clearly support them.",
          inputSchema: z.object({
            question_id: z.number().int(),
            written: z.boolean().describe("True only if she actually wrote it in the notebook"),
            marks_awarded: z.number().int().min(0).max(20).optional(),
            marks_total: z.number().int().min(1).max(20).optional(),
            feedback: z.string().min(3).max(1500).describe("What was right, what lost marks, presentation (tables, diagrams, flow, units)"),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("record_exam_answer", a.request_id, async () => {
            const db = await getDb();
            const s = await liveSession(db);
            return recordExamAnswer(db, "tutor", { questionId: a.question_id, sessionId: s?.id, written: a.written, marksAwarded: a.marks_awarded, marksTotal: a.marks_total, feedback: a.feedback });
          }),
      );

      server.registerTool(
        "session_control",
        {
          title: "Break or end the session",
          description:
            "request_break: short (15 min) or meal (30 min) break; one is earned per 2 hours of focus, max 4 a day, otherwise it goes to the guardian for approval. quick_break: 5 min water/washroom. end_break: she is back. finish: end the session now (then ask for the notebook photo). cancel: abandon a session opened by mistake.",
          inputSchema: z.object({
            action: z.enum(["request_break", "quick_break", "end_break", "finish", "cancel"]),
            kind: z.enum(["short", "meal"]).optional(),
            reason: z.string().max(200).optional(),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("session_control", a.request_id, async () => {
            const db = await getDb();
            switch (a.action) {
              case "request_break":
                return requestBreak(db, "tutor", a.kind ?? "short", a.reason);
              case "quick_break":
                return requestBreak(db, "tutor", "quick", a.reason);
              case "end_break":
                await endBreak(db, "tutor");
                return { ok: true, message: "Break ended. Timer resumed." };
              case "finish": {
                const s = await finishSession(db, "tutor");
                return { ok: true, session_id: s.id, message: "Session ended. Ask her for a photo of what she wrote in both notebooks, check it, then call submit_session_proof." };
              }
              case "cancel":
                await abandonSession(db, "tutor", a.reason);
                return { ok: true };
            }
          }),
      );

      server.registerTool(
        "submit_session_proof",
        {
          title: "Mark session done after notebook photo",
          description:
            "Call after every session, once she has sent a photo of what she studied and you have checked it. Describe what the photo shows. Chapters in chapters_done are marked done. Returns an upload link she can open on her phone to send the same photo to her guardian.",
          inputSchema: z.object({
            session_id: z.number().int().optional(),
            photo_summary: z.string().min(10).max(1000).describe("What you saw: which notes, which answers, neatness, anything missing"),
            notebook_ok: z.boolean().describe("False if the photo shows notes missing or unreadable"),
            chapters_done: z.array(z.number().int()).max(15).optional(),
            chapters_to_revise: z.array(z.number().int()).max(15).optional(),
            request_id: requestId,
          }),
          annotations: { readOnlyHint: false, idempotentHint: true, openWorldHint: false },
        },
        async (a) =>
          run("submit_session_proof", a.request_id, async () => {
            const db = await getDb();
            const s = await submitProof(db, "tutor", {
              sessionId: a.session_id,
              kind: "tutor",
              summary: `${a.notebook_ok ? "Notebook OK." : "Notebook incomplete."} ${a.photo_summary}`,
              chaptersDone: a.notebook_ok ? a.chapters_done : [],
            });
            if (a.chapters_to_revise?.length) await markChapters(db, a.chapters_to_revise, "revise");
            return {
              session_id: s.id,
              state: "done",
              guardian_upload_link: `${origin}/snap/${snapToken(s.id)}`,
              message: "Session marked done. Share the guardian_upload_link so she can upload the same photo for her guardian. Tell her which break is next.",
            };
          }),
      );
    },
    { serverInfo: { name: "abhyas", version: "2.0.0" } },
  );
}

async function handle(req: Request, ctx: { params: Promise<{ key: string }> }) {
  const { key } = await ctx.params;
  const expected = mcpKey();
  if (!expected || !safeEqual(key, expected)) return new Response("Not found", { status: 404 });
  return buildHandler(publicOrigin(req))(req);
}

export { handle as GET, handle as POST, handle as DELETE };
