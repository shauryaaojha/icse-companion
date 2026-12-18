import { and, asc, count, countDistinct, desc, eq, inArray, sql } from "drizzle-orm";
import { type DB, schema } from "@/db";
import { logEvent, type Actor } from "./events";
import { getRules } from "./settings";
import { StudyError } from "./study";

// ---------------------------------------------------------------- syllabus lookup

function words(s: string) {
  return s
    .toLowerCase()
    .normalize("NFKD")
    .replace(/[^\p{L}\p{N}\s]/gu, " ")
    .split(/\s+/)
    .filter((w) => w.length > 1);
}

export async function allChapters(db: DB) {
  const rows = await db
    .select({
      id: schema.chapters.id,
      subjectId: schema.chapters.subjectId,
      number: schema.chapters.number,
      section: schema.chapters.section,
      title: schema.chapters.title,
      caveat: schema.chapters.caveat,
      notePages: schema.chapters.notePages,
      status: schema.chapters.status,
      enabled: schema.chapters.enabled,
      lastStudiedAt: schema.chapters.lastStudiedAt,
      subjectSort: schema.subjects.sort,
    })
    .from(schema.chapters)
    .innerJoin(schema.subjects, eq(schema.subjects.id, schema.chapters.subjectId))
    .orderBy(asc(schema.subjects.sort), asc(schema.chapters.number));
  return rows;
}

/** Finds the chapters and topics that best match a question or phrase. */
export async function findSyllabus(db: DB, subjectId: string | undefined, query: string) {
  const chapters = (await allChapters(db)).filter((c) => c.enabled && (!subjectId || c.subjectId === subjectId));
  const topics = await db.select().from(schema.topics);
  const byChapter = new Map<number, (typeof topics)[number][]>();
  for (const t of topics) byChapter.set(t.chapterId, [...(byChapter.get(t.chapterId) ?? []), t]);
  const q = new Set(words(query));
  const scored = chapters.map((c) => {
    const ts = byChapter.get(c.id) ?? [];
    let score = 0;
    let bestTopic: (typeof ts)[number] | null = null;
    let bestTopicScore = 0;
    for (const w of words(`${c.title} ${c.section ?? ""}`)) if (q.has(w)) score += 3;
    for (const t of ts) {
      let ts2 = 0;
      for (const w of words(t.title)) if (q.has(w)) ts2 += 2;
      if (ts2 > bestTopicScore) {
        bestTopicScore = ts2;
        bestTopic = t;
      }
      score += ts2;
    }
    return { c, ts, score, bestTopic };
  });
  const hits = q.size ? scored.filter((x) => x.score > 0).sort((a, b) => b.score - a.score).slice(0, 8) : scored;
  return hits.map(({ c, ts, bestTopic }) => ({
    chapter_id: c.id,
    subject_id: c.subjectId,
    chapter: c.section ? `${c.section} › ${c.title}` : c.title,
    status: c.status,
    best_topic: bestTopic ? { topic_id: bestTopic.id, title: bestTopic.title } : null,
    topics: ts.map((t) => ({ topic_id: t.id, title: t.title })),
    ...(c.caveat ? { caveat: c.caveat } : {}),
  }));
}

// ---------------------------------------------------------------- notebook map

/**
 * Where each chapter lives in the spiral Notes notebook(s). Chapters are laid out in
 * syllabus order with their reserved pages. A chapter that does not fit in the rest of
 * a notebook starts the next one.
 */
export async function notebookMap(db: DB) {
  const rules = await getRules(db);
  const chapters = (await allChapters(db)).filter((c) => c.enabled);
  const perBook = Math.max(20, rules.notebookPages);
  let book = 1;
  let page = 1;
  const map = new Map<number, { book: number; from: number; to: number }>();
  for (const c of chapters) {
    if (page + c.notePages - 1 > perBook) {
      book += 1;
      page = 1;
    }
    map.set(c.id, { book, from: page, to: page + c.notePages - 1 });
    page += c.notePages;
  }
  return { map, books: book, perBook, totalPages: chapters.reduce((a, c) => a + c.notePages, 0) };
}

export function where(loc: { book: number; from: number; to: number } | undefined, books: number) {
  if (!loc) return "not in the notebook map";
  return `${books > 1 ? `Notes book ${loc.book}` : "Notes notebook"}, pages ${loc.from}–${loc.to}`;
}

// ---------------------------------------------------------------- papers

export async function registerPaper(
  db: DB,
  by: Actor,
  input: {
    subjectId: string;
    title: string;
    source?: string;
    year?: number;
    questions: { label: string; summary: string; chapterId?: number; topicId?: number; marks?: number }[];
  },
) {
  const [subject] = await db.select().from(schema.subjects).where(eq(schema.subjects.id, input.subjectId));
  if (!subject) throw new StudyError("UNKNOWN_SUBJECT", `Unknown subject "${input.subjectId}".`);
  await assertChapters(db, input.questions.map((q) => q.chapterId).filter((x): x is number => !!x));

  const title = input.title.trim().slice(0, 160);
  let [paper] = await db
    .select()
    .from(schema.papers)
    .where(and(eq(schema.papers.subjectId, input.subjectId), sql`lower(${schema.papers.title}) = lower(${title})`));
  const existed = !!paper;
  if (!paper) {
    [paper] = await db
      .insert(schema.papers)
      .values({ subjectId: input.subjectId, title, source: input.source?.slice(0, 160) ?? null, year: input.year ?? null })
      .returning();
  }
  for (const q of input.questions) {
    await db
      .insert(schema.questions)
      .values({
        paperId: paper.id,
        label: q.label.trim().slice(0, 40),
        summary: q.summary.trim().slice(0, 500),
        chapterId: q.chapterId ?? null,
        topicId: q.topicId ?? null,
        marks: q.marks ?? null,
      })
      .onConflictDoUpdate({
        target: [schema.questions.paperId, schema.questions.label],
        set: { summary: q.summary.trim().slice(0, 500), chapterId: q.chapterId ?? null, topicId: q.topicId ?? null, marks: q.marks ?? null },
      });
  }
  const qs = await db.select().from(schema.questions).where(eq(schema.questions.paperId, paper.id)).orderBy(schema.questions.id);

  // How often each chapter has come up across all papers: the repeat signal.
  const chapterIds = [...new Set(qs.map((q) => q.chapterId).filter((x): x is number => !!x))];
  const freq = chapterIds.length
    ? await db
        .select({ chapterId: schema.questions.chapterId, questions: count(), papers: countDistinct(schema.questions.paperId) })
        .from(schema.questions)
        .where(inArray(schema.questions.chapterId, chapterIds))
        .groupBy(schema.questions.chapterId)
    : [];
  const freqMap = new Map(freq.map((f) => [f.chapterId!, f]));
  await logEvent(db, by, "paper_registered", `${existed ? "Updated" : "Registered"} ${subject.name} paper "${title}" with ${qs.length} questions.`, { paperId: paper.id });
  return {
    paper_id: paper.id,
    already_registered: existed,
    questions: qs.map((q) => ({
      question_id: q.id,
      label: q.label,
      chapter_id: q.chapterId,
      chapter_seen_in_questions: q.chapterId ? freqMap.get(q.chapterId)?.questions ?? 1 : null,
      chapter_seen_in_papers: q.chapterId ? freqMap.get(q.chapterId)?.papers ?? 1 : null,
    })),
  };
}

// ---------------------------------------------------------------- notes (spiral notebook)

export function conceptKey(s: string) {
  return words(s).join(" ").slice(0, 120);
}

export async function saveNote(
  db: DB,
  by: Actor,
  input: { chapterId: number; topicId?: number; concept: string; body: string; questionIds?: number[]; noteId?: number },
) {
  await assertChapters(db, [input.chapterId]);
  const key = conceptKey(input.concept);
  if (!key) throw new StudyError("BAD_CONCEPT", "Give the concept a short name, e.g. 'Lens formula sign convention'.");
  let note: typeof schema.notes.$inferSelect | undefined;
  if (input.noteId) {
    [note] = await db.select().from(schema.notes).where(eq(schema.notes.id, input.noteId));
    if (!note) throw new StudyError("UNKNOWN_NOTE", `Note ${input.noteId} does not exist.`);
  } else {
    [note] = await db
      .select()
      .from(schema.notes)
      .where(and(eq(schema.notes.chapterId, input.chapterId), eq(schema.notes.conceptKey, key)));
  }
  const isNew = !note;
  if (!note) {
    [note] = await db
      .insert(schema.notes)
      .values({ chapterId: input.chapterId, topicId: input.topicId ?? null, concept: input.concept.trim().slice(0, 120), conceptKey: key, body: input.body.trim().slice(0, 1200) })
      .returning();
  } else {
    await db.update(schema.notes).set({ updatedAt: new Date() }).where(eq(schema.notes.id, note.id));
  }
  const qids = [...new Set(input.questionIds ?? [])];
  if (qids.length) {
    const found = await db.select({ id: schema.questions.id }).from(schema.questions).where(inArray(schema.questions.id, qids));
    if (found.length !== qids.length) throw new StudyError("UNKNOWN_QUESTION", "One of the question ids does not exist. Use the ids from register_paper.");
    await db
      .insert(schema.noteSources)
      .values(qids.map((q) => ({ noteId: note!.id, questionId: q })))
      .onConflictDoNothing();
    await db.update(schema.questions).set({ status: "taught" }).where(and(inArray(schema.questions.id, qids), eq(schema.questions.status, "open")));
  }
  const [{ n, papers }] = await db
    .select({ n: count(), papers: countDistinct(schema.questions.paperId) })
    .from(schema.noteSources)
    .innerJoin(schema.questions, eq(schema.questions.id, schema.noteSources.questionId))
    .where(eq(schema.noteSources.noteId, note.id));
  const stars = Math.max(1, n);
  const { map, books } = await notebookMap(db);
  const loc = where(map.get(input.chapterId), books);
  const [ch] = await db.select().from(schema.chapters).where(eq(schema.chapters.id, input.chapterId));
  const instruction = isNew
    ? `Write this note in the Notes notebook under "${ch.title}" (${loc}).`
    : stars > 1
      ? `Do not rewrite it. Find "${note.concept}" under "${ch.title}" (${loc}) and mark it ★×${stars}.`
      : `This note is already in the Notes notebook under "${ch.title}" (${loc}).`;
  await logEvent(db, by, isNew ? "note_saved" : "note_repeated", isNew ? `New note in ${ch.title}: "${note.concept}".` : `"${note.concept}" came up again, now ★×${stars}.`, { noteId: note.id });
  return {
    note_id: note.id,
    is_new: isNew,
    concept: note.concept,
    stored_text: note.body,
    stars,
    questions_linked: n,
    papers_linked: papers,
    notebook_location: loc,
    instruction,
  };
}

export async function chapterNotes(db: DB, chapterId: number) {
  const notes = await db
    .select({
      id: schema.notes.id,
      concept: schema.notes.concept,
      body: schema.notes.body,
      stars: sql<number>`(select count(*)::int from ${schema.noteSources} where ${schema.noteSources.noteId} = ${schema.notes.id})`,
    })
    .from(schema.notes)
    .where(eq(schema.notes.chapterId, chapterId))
    .orderBy(desc(schema.notes.updatedAt));
  return notes.map((n) => ({ note_id: n.id, concept: n.concept, text: n.body, stars: Math.max(1, n.stars) }));
}

// ---------------------------------------------------------------- exam answers (second notebook)

export async function recordExamAnswer(
  db: DB,
  by: Actor,
  input: { questionId: number; sessionId?: number; written: boolean; marksAwarded?: number; marksTotal?: number; feedback: string },
) {
  const [q] = await db.select().from(schema.questions).where(eq(schema.questions.id, input.questionId));
  if (!q) throw new StudyError("UNKNOWN_QUESTION", `Question ${input.questionId} does not exist.`);
  if (input.marksAwarded != null && input.marksTotal != null && input.marksAwarded > input.marksTotal) {
    throw new StudyError("BAD_MARKS", "Marks awarded cannot be more than the total.");
  }
  const [a] = await db
    .insert(schema.examAnswers)
    .values({
      questionId: q.id,
      sessionId: input.sessionId ?? null,
      written: input.written,
      marksAwarded: input.marksAwarded ?? null,
      marksTotal: input.marksTotal ?? q.marks ?? null,
      feedback: input.feedback.trim().slice(0, 1500),
    })
    .returning();
  if (input.written) await db.update(schema.questions).set({ status: "answered" }).where(eq(schema.questions.id, q.id));
  const marks = a.marksAwarded != null && a.marksTotal ? ` (${a.marksAwarded}/${a.marksTotal})` : "";
  await logEvent(db, by, "answer_recorded", `Exam answer for ${q.label}${marks}: ${a.feedback.slice(0, 120)}`, { answerId: a.id });
  return { answer_id: a.id, question: q.label, marks: a.marksAwarded, out_of: a.marksTotal };
}

async function assertChapters(db: DB, ids: number[]) {
  const uniq = [...new Set(ids)];
  if (!uniq.length) return;
  const found = await db.select({ id: schema.chapters.id }).from(schema.chapters).where(inArray(schema.chapters.id, uniq));
  if (found.length !== uniq.length) throw new StudyError("UNKNOWN_CHAPTER", "One of the chapter ids does not exist. Use find_syllabus to get chapter ids.");
}
