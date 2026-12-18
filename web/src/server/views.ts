import { and, asc, count, desc, eq, gte, inArray, sql } from "drizzle-orm";
import { type DB, schema } from "@/db";
import { getRules, dayKey, type Rules } from "./settings";
import { focusElapsedMs, laptopStatus, liveSession, settle, today } from "./study";
import { allChapters, notebookMap, where } from "./library";

export async function subjectsWithExams(db: DB) {
  const rows = await db.select().from(schema.subjects).where(eq(schema.subjects.enabled, true)).orderBy(asc(schema.subjects.sort));
  const now = Date.now();
  return rows.map((s) => ({
    id: s.id,
    name: s.name,
    paper: s.paper,
    exam_at: s.examAt?.toISOString() ?? null,
    days_left: s.examAt ? Math.ceil((s.examAt.getTime() - now) / 86_400_000) : null,
  }));
}

/** Everything the laptop screen needs, in one poll. */
export async function deskState(db: DB, origin?: string, snapUrl?: (sessionId: number) => string) {
  const now = new Date();
  await settle(db, now);
  const rules = await getRules(db);
  const [t, live, subjects, laptop] = await Promise.all([today(db, rules, now), liveSession(db), subjectsWithExams(db), laptopStatus(db, rules)]);
  const chapters = await allChapters(db);
  const { map, books } = await notebookMap(db);
  const chapterView = (id: number) => {
    const c = chapters.find((x) => x.id === id);
    return c ? { id, title: c.title, section: c.section, notebook: where(map.get(id), books) } : null;
  };
  const subjectName = (id: string | null) => subjects.find((s) => s.id === id)?.name ?? null;

  const session = live
    ? {
        id: live.id,
        slot: live.slot,
        addOn: live.addOn,
        state: live.state,
        subjectId: live.subjectId,
        subject: subjectName(live.subjectId),
        chapters: live.chapterIds.map(chapterView).filter(Boolean),
        focusNote: live.focusNote,
        plannedMinutes: live.plannedMinutes,
        focusElapsedMs: focusElapsedMs(live, now),
        focusRunning: !!live.focusResumedAt && live.state === "focus",
        createdBy: live.createdBy,
        snapUrl: live.state === "proof" && snapUrl ? snapUrl(live.id) : null,
      }
    : null;

  const upcoming = subjects.filter((s) => (s.days_left ?? -1) >= 0).sort((a, b) => (a.days_left ?? 0) - (b.days_left ?? 0));
  const focusSubject = upcoming[0]?.id;
  const suggestions = chapters
    .filter((c) => c.enabled && c.subjectId === focusSubject && c.status !== "done")
    .slice(0, 3)
    .map((c) => ({ id: c.id, title: c.title, status: c.status, notebook: where(map.get(c.id), books) }));

  return {
    now: now.toISOString(),
    origin: origin ?? null,
    studentName: rules.studentName,
    pledge: rules.pledge,
    laptop,
    session,
    today: {
      day: t.day,
      focusMs: t.focusMs,
      coreSessions: rules.coreSessions,
      coreDone: t.coreDone,
      sessions: t.sessions.map((s) => ({ slot: s.slot, addOn: s.addOn, state: s.state, subject: subjectName(s.subjectId), minutes: Math.round(focusElapsedMs(s, now) / 60000) })),
      breaksUsed: t.breaksUsed,
      breaksEarned: t.breaksEarned,
      breaksAvailable: t.breaksAvailable,
      breaksPerDay: rules.breaksPerDay,
      mealUsed: t.mealUsed,
      quickUsed: t.quickUsed,
      quickPerDay: rules.quickBreaksPerDay,
      nextEarnInMs: t.nextEarnInMs,
    },
    activeBreak: t.activeBreak
      ? { id: t.activeBreak.id, kind: t.activeBreak.kind, startedAt: t.activeBreak.startedAt?.toISOString() ?? null, plannedMinutes: t.activeBreak.plannedMinutes }
      : null,
    pendingBreak: t.pendingBreak ? { id: t.pendingBreak.id, kind: t.pendingBreak.kind, reason: t.pendingBreak.reason } : null,
    rules: pickRules(rules),
    subjects,
    nextExam: upcoming[0] ?? null,
    suggestions,
  };
}

function pickRules(r: Rules) {
  return {
    sessionMinutes: r.sessionMinutes,
    addOnMinutes: r.addOnMinutes,
    shortBreakMinutes: r.shortBreakMinutes,
    mealBreakMinutes: r.mealBreakMinutes,
    quickBreakMinutes: r.quickBreakMinutes,
    breakEveryMinutes: r.breakEveryMinutes,
    blockedApps: r.blockedApps,
  };
}

export type DeskState = Awaited<ReturnType<typeof deskState>>;

/** Read model for the guardian console. */
export async function adminData(db: DB) {
  const rules = await getRules(db);
  const chapters = await allChapters(db);
  const { map, books, perBook, totalPages } = await notebookMap(db);
  const subjects = await db.select().from(schema.subjects).orderBy(asc(schema.subjects.sort));

  const qCounts = await db
    .select({ chapterId: schema.questions.chapterId, n: count() })
    .from(schema.questions)
    .groupBy(schema.questions.chapterId);
  const qMap = new Map(qCounts.map((r) => [r.chapterId, r.n]));
  const noteRows = await db
    .select({
      id: schema.notes.id,
      chapterId: schema.notes.chapterId,
      concept: schema.notes.concept,
      body: schema.notes.body,
      stars: sql<number>`(select count(*)::int from ${schema.noteSources} where ${schema.noteSources.noteId} = ${schema.notes.id})`,
      updatedAt: schema.notes.updatedAt,
    })
    .from(schema.notes)
    .orderBy(desc(schema.notes.updatedAt));
  const notesByChapter = new Map<number, number>();
  for (const n of noteRows) notesByChapter.set(n.chapterId, (notesByChapter.get(n.chapterId) ?? 0) + 1);

  const papers = await db
    .select({
      id: schema.papers.id,
      subjectId: schema.papers.subjectId,
      title: schema.papers.title,
      source: schema.papers.source,
      year: schema.papers.year,
      createdAt: schema.papers.createdAt,
      questions: sql<number>`(select count(*)::int from ${schema.questions} where ${schema.questions.paperId} = ${schema.papers.id})`,
    })
    .from(schema.papers)
    .orderBy(desc(schema.papers.createdAt));

  const proofs = await db
    .select({ id: schema.proofs.id, kind: schema.proofs.kind, url: schema.proofs.url, summary: schema.proofs.summary, createdAt: schema.proofs.createdAt, slot: schema.sessions.slot, day: schema.sessions.day })
    .from(schema.proofs)
    .innerJoin(schema.sessions, eq(schema.sessions.id, schema.proofs.sessionId))
    .orderBy(desc(schema.proofs.createdAt))
    .limit(40);

  const answers = await db
    .select({ id: schema.examAnswers.id, label: schema.questions.label, paper: schema.papers.title, marksAwarded: schema.examAnswers.marksAwarded, marksTotal: schema.examAnswers.marksTotal, feedback: schema.examAnswers.feedback, written: schema.examAnswers.written, createdAt: schema.examAnswers.createdAt })
    .from(schema.examAnswers)
    .innerJoin(schema.questions, eq(schema.questions.id, schema.examAnswers.questionId))
    .innerJoin(schema.papers, eq(schema.papers.id, schema.questions.paperId))
    .orderBy(desc(schema.examAnswers.createdAt))
    .limit(40);

  // Focus minutes for the last 14 days.
  const since = dayKey(new Date(Date.now() - 13 * 86_400_000));
  const sess = await db.select().from(schema.sessions).where(gte(schema.sessions.day, since));
  const perDay = new Map<string, number>();
  for (const s of sess) if (s.state !== "abandoned") perDay.set(s.day, (perDay.get(s.day) ?? 0) + focusElapsedMs(s));
  const days = [...Array(14)].map((_, i) => {
    const d = dayKey(new Date(Date.now() - (13 - i) * 86_400_000));
    return { day: d, minutes: Math.round((perDay.get(d) ?? 0) / 60000) };
  });

  const devices = await db.select({ id: schema.devices.id, name: schema.devices.name, pairedAt: schema.devices.pairedAt, lastSeenAt: schema.devices.lastSeenAt, revoked: schema.devices.revoked }).from(schema.devices).orderBy(desc(schema.devices.id));

  return {
    rules,
    notebook: { books, perBook, totalPages },
    subjects: subjects.map((s) => {
      const cs = chapters.filter((c) => c.subjectId === s.id);
      return {
        id: s.id,
        name: s.name,
        paper: s.paper,
        enabled: s.enabled,
        examAt: s.examAt?.toISOString() ?? null,
        chapters: cs.map((c) => ({
          id: c.id,
          number: c.number,
          section: c.section,
          title: c.title,
          caveat: c.caveat,
          status: c.status,
          enabled: c.enabled,
          notePages: c.notePages,
          questions: qMap.get(c.id) ?? 0,
          notes: notesByChapter.get(c.id) ?? 0,
          notebook: c.enabled ? where(map.get(c.id), books) : "disabled",
          lastStudiedAt: c.lastStudiedAt?.toISOString() ?? null,
        })),
      };
    }),
    topNotes: noteRows
      .filter((n) => n.stars >= 2)
      .sort((a, b) => b.stars - a.stars)
      .slice(0, 25)
      .map((n) => ({ ...n, chapter: chapters.find((c) => c.id === n.chapterId)?.title ?? "", subjectId: chapters.find((c) => c.id === n.chapterId)?.subjectId ?? "" })),
    recentNotes: noteRows.slice(0, 25).map((n) => ({ ...n, chapter: chapters.find((c) => c.id === n.chapterId)?.title ?? "" })),
    papers,
    proofs,
    answers,
    days,
    devices,
  };
}

export async function recentEvents(db: DB, limit = 60) {
  return db.select().from(schema.events).orderBy(desc(schema.events.id)).limit(limit);
}

/** Compact study context for the tutor. */
export async function tutorContext(db: DB) {
  const desk = await deskState(db);
  const rows = await db
    .select({ subjectId: schema.chapters.subjectId, status: schema.chapters.status, n: count() })
    .from(schema.chapters)
    .where(eq(schema.chapters.enabled, true))
    .groupBy(schema.chapters.subjectId, schema.chapters.status);
  const coverage = desk.subjects.map((s) => {
    const r = rows.filter((x) => x.subjectId === s.id);
    const get = (st: string) => r.find((x) => x.status === st)?.n ?? 0;
    return { ...s, chapters_total: r.reduce((a, x) => a + x.n, 0), done: get("done"), studying: get("studying"), revise: get("revise") };
  });
  const recentNotes = await db
    .select({ note_id: schema.notes.id, chapter_id: schema.notes.chapterId, concept: schema.notes.concept })
    .from(schema.notes)
    .orderBy(desc(schema.notes.updatedAt))
    .limit(10);
  const s = desk.session;
  return {
    laptop: desk.laptop.online
      ? "online"
      : desk.laptop.paired
        ? `UNREACHABLE (last seen ${desk.laptop.lastSeenAt ?? "never"}). Ask the student to open Abhyas on the laptop.`
        : "NOT PAIRED. The guardian must pair the laptop first.",
    session: s
      ? {
          session_id: s.id,
          slot: s.addOn ? `add-on (${s.slot})` : `${s.slot} of ${desk.today.coreSessions}`,
          state: s.state,
          subject_id: s.subjectId,
          chapters: s.chapters,
          focus_minutes: Math.round(s.focusElapsedMs / 60000),
          planned_minutes: s.plannedMinutes,
          next_step:
            s.state === "pledge"
              ? "Waiting for the student to take the pledge on the laptop."
              : s.state === "proof"
                ? "Session time is over. Ask for a photo of both notebooks, check it, then call submit_session_proof."
                : s.state === "break"
                  ? "Student is on a break."
                  : "Teach. Save notes with save_note as you go.",
        }
      : null,
    today: {
      focus_minutes: Math.round(desk.today.focusMs / 60000),
      core_sessions_done: `${desk.today.coreDone} of ${desk.today.coreSessions}`,
      breaks: `${desk.today.breaksUsed} of ${desk.today.breaksPerDay} used, ${desk.today.breaksAvailable} available now`,
      meal_break_used: desk.today.mealUsed,
    },
    active_break: desk.activeBreak,
    pending_break: desk.pendingBreak,
    subjects: coverage,
    recent_notes: recentNotes,
  };
}

export async function chaptersByIds(db: DB, ids: number[]) {
  if (!ids.length) return [];
  return db.select().from(schema.chapters).where(and(inArray(schema.chapters.id, ids)));
}
