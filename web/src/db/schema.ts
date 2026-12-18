import {
  pgTable,
  text,
  integer,
  serial,
  timestamp,
  boolean,
  jsonb,
  bigint,
  uniqueIndex,
  index,
  primaryKey,
} from "drizzle-orm/pg-core";

/** Key-value settings. One row per key, value is JSON. */
export const settings = pgTable("settings", {
  key: text("key").primaryKey(),
  value: jsonb("value").notNull(),
  updatedAt: timestamp("updated_at", { withTimezone: true }).notNull().defaultNow(),
});

export const subjects = pgTable("subjects", {
  id: text("id").primaryKey(), // e.g. "phy"
  name: text("name").notNull(),
  paper: text("paper").notNull(), // e.g. "SCIENCE Paper 1"
  examAt: timestamp("exam_at", { withTimezone: true }),
  examMinutes: integer("exam_minutes"),
  sort: integer("sort").notNull().default(0),
  enabled: boolean("enabled").notNull().default(true),
});

export const chapters = pgTable(
  "chapters",
  {
    id: serial("id").primaryKey(),
    subjectId: text("subject_id").notNull().references(() => subjects.id),
    slug: text("slug").notNull(), // stable seed key, e.g. "phy-05"
    number: integer("number").notNull(),
    section: text("section"), // e.g. "Civics", "Poetry", "Sahitya Sagar"
    title: text("title").notNull(),
    caveat: text("caveat"), // shown when the syllabus entry needs checking
    notePages: integer("note_pages").notNull().default(4),
    enabled: boolean("enabled").notNull().default(true),
    status: text("status").notNull().default("not_started"), // not_started | studying | done | revise
    lastStudiedAt: timestamp("last_studied_at", { withTimezone: true }),
  },
  (t) => [uniqueIndex("chapters_slug").on(t.slug), index("chapters_subject").on(t.subjectId)],
);

export const topics = pgTable(
  "topics",
  {
    id: serial("id").primaryKey(),
    chapterId: integer("chapter_id").notNull().references(() => chapters.id),
    title: text("title").notNull(),
    sort: integer("sort").notNull().default(0),
  },
  (t) => [index("topics_chapter").on(t.chapterId)],
);

export const papers = pgTable("papers", {
  id: serial("id").primaryKey(),
  subjectId: text("subject_id").notNull().references(() => subjects.id),
  title: text("title").notNull(),
  source: text("source"), // e.g. "Oswaal Sample Paper 3"
  year: integer("year"),
  createdAt: timestamp("created_at", { withTimezone: true }).notNull().defaultNow(),
});

export const questions = pgTable(
  "questions",
  {
    id: serial("id").primaryKey(),
    paperId: integer("paper_id").notNull().references(() => papers.id),
    label: text("label").notNull(), // "Q1 (iv)"
    summary: text("summary").notNull(),
    chapterId: integer("chapter_id").references(() => chapters.id),
    topicId: integer("topic_id").references(() => topics.id),
    marks: integer("marks"),
    status: text("status").notNull().default("open"), // open | taught | answered
  },
  (t) => [uniqueIndex("questions_paper_label").on(t.paperId, t.label), index("questions_chapter").on(t.chapterId)],
);

/** A short note in the spiral Notes notebook. Stars = distinct questions that needed it. */
export const notes = pgTable(
  "notes",
  {
    id: serial("id").primaryKey(),
    chapterId: integer("chapter_id").notNull().references(() => chapters.id),
    topicId: integer("topic_id").references(() => topics.id),
    concept: text("concept").notNull(),
    conceptKey: text("concept_key").notNull(),
    body: text("body").notNull(),
    createdAt: timestamp("created_at", { withTimezone: true }).notNull().defaultNow(),
    updatedAt: timestamp("updated_at", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [uniqueIndex("notes_chapter_concept").on(t.chapterId, t.conceptKey)],
);

export const noteSources = pgTable(
  "note_sources",
  {
    noteId: integer("note_id").notNull().references(() => notes.id),
    questionId: integer("question_id").notNull().references(() => questions.id),
    at: timestamp("at", { withTimezone: true }).notNull().defaultNow(),
  },
  (t) => [primaryKey({ columns: [t.noteId, t.questionId] })],
);

/** An exam-style answer written in the second notebook. */
export const examAnswers = pgTable("exam_answers", {
  id: serial("id").primaryKey(),
  questionId: integer("question_id").notNull().references(() => questions.id),
  sessionId: integer("session_id").references(() => sessions.id),
  written: boolean("written").notNull().default(false),
  marksAwarded: integer("marks_awarded"),
  marksTotal: integer("marks_total"),
  feedback: text("feedback").notNull(),
  createdAt: timestamp("created_at", { withTimezone: true }).notNull().defaultNow(),
});

export const sessions = pgTable(
  "sessions",
  {
    id: serial("id").primaryKey(),
    day: text("day").notNull(), // YYYY-MM-DD in the study timezone
    slot: integer("slot").notNull(), // 1..4 core, 5+ add-on
    addOn: boolean("add_on").notNull().default(false),
    subjectId: text("subject_id").references(() => subjects.id),
    paperId: integer("paper_id").references(() => papers.id),
    chapterIds: jsonb("chapter_ids").$type<number[]>().notNull().default([]),
    focusNote: text("focus_note"),
    state: text("state").notNull(), // pledge | focus | break | proof | done | abandoned
    plannedMinutes: integer("planned_minutes").notNull(),
    focusMs: bigint("focus_ms", { mode: "number" }).notNull().default(0),
    focusResumedAt: timestamp("focus_resumed_at", { withTimezone: true }),
    createdBy: text("created_by").notNull(), // tutor | desk | admin
    createdAt: timestamp("created_at", { withTimezone: true }).notNull().defaultNow(),
    pledgedAt: timestamp("pledged_at", { withTimezone: true }),
    endedAt: timestamp("ended_at", { withTimezone: true }),
    proofSummary: text("proof_summary"),
  },
  (t) => [index("sessions_day").on(t.day)],
);

export const breaks = pgTable(
  "breaks",
  {
    id: serial("id").primaryKey(),
    day: text("day").notNull(),
    sessionId: integer("session_id").references(() => sessions.id),
    kind: text("kind").notNull(), // short | meal | quick
    status: text("status").notNull(), // pending | active | over | denied
    decidedBy: text("decided_by"), // rule | admin
    reason: text("reason"),
    plannedMinutes: integer("planned_minutes").notNull(),
    requestedAt: timestamp("requested_at", { withTimezone: true }).notNull().defaultNow(),
    startedAt: timestamp("started_at", { withTimezone: true }),
    endedAt: timestamp("ended_at", { withTimezone: true }),
  },
  (t) => [index("breaks_day").on(t.day)],
);

export const proofs = pgTable("proofs", {
  id: serial("id").primaryKey(),
  sessionId: integer("session_id").notNull().references(() => sessions.id),
  kind: text("kind").notNull(), // photo | tutor
  url: text("url"),
  summary: text("summary"),
  createdAt: timestamp("created_at", { withTimezone: true }).notNull().defaultNow(),
});

export const devices = pgTable("devices", {
  id: serial("id").primaryKey(),
  name: text("name").notNull(),
  tokenHash: text("token_hash").notNull(),
  pairedAt: timestamp("paired_at", { withTimezone: true }).notNull().defaultNow(),
  lastSeenAt: timestamp("last_seen_at", { withTimezone: true }),
  revoked: boolean("revoked").notNull().default(false),
});

/** Activity feed shown to the guardian. */
export const events = pgTable(
  "events",
  {
    id: serial("id").primaryKey(),
    at: timestamp("at", { withTimezone: true }).notNull().defaultNow(),
    actor: text("actor").notNull(), // tutor | desk | admin | system | phone
    type: text("type").notNull(),
    summary: text("summary").notNull(),
    data: jsonb("data"),
  },
  (t) => [index("events_at").on(t.at)],
);

/** Idempotency receipts for tutor writes. */
export const receipts = pgTable("receipts", {
  requestId: text("request_id").primaryKey(),
  tool: text("tool").notNull(),
  result: jsonb("result").notNull(),
  at: timestamp("at", { withTimezone: true }).notNull().defaultNow(),
});
