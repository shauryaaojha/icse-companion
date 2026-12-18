import { and, desc, eq, inArray, ne, sql } from "drizzle-orm";
import { type DB, schema } from "@/db";
import { logEvent, type Actor } from "./events";
import { dayKey, getRules, type Rules } from "./settings";

type Session = typeof schema.sessions.$inferSelect;
type Break = typeof schema.breaks.$inferSelect;

export class StudyError extends Error {
  constructor(
    public code: string,
    message: string,
  ) {
    super(message);
  }
}

const LIVE_STATES = ["pledge", "focus", "break", "proof"];

export function focusElapsedMs(s: Pick<Session, "focusMs" | "focusResumedAt">, now = new Date()) {
  return s.focusMs + (s.focusResumedAt ? Math.max(0, now.getTime() - s.focusResumedAt.getTime()) : 0);
}

/** Stops the focus clock and banks the elapsed time. */
function pausedFocus(s: Session, at: Date) {
  return { focusMs: focusElapsedMs(s, at), focusResumedAt: null };
}

// ---------------------------------------------------------------- laptop

export async function laptopStatus(db: DB, rules?: Rules) {
  const r = rules ?? (await getRules(db));
  const [dev] = await db
    .select()
    .from(schema.devices)
    .where(eq(schema.devices.revoked, false))
    .orderBy(desc(schema.devices.lastSeenAt))
    .limit(1);
  const lastSeen = dev?.lastSeenAt ?? null;
  const online = !!lastSeen && Date.now() - lastSeen.getTime() < r.offlineAfterSeconds * 1000;
  return { paired: !!dev, online, lastSeenAt: lastSeen?.toISOString() ?? null, name: dev?.name ?? null };
}

/**
 * Called on every poll from the laptop. If the laptop was silent for over two
 * minutes during focus (sleep, shutdown, no network), that gap is not counted.
 */
export async function heartbeat(db: DB, deviceId: number) {
  const now = new Date();
  const [dev] = await db.select().from(schema.devices).where(eq(schema.devices.id, deviceId));
  const gapMs = dev?.lastSeenAt ? now.getTime() - dev.lastSeenAt.getTime() : 0;
  await db.update(schema.devices).set({ lastSeenAt: now }).where(eq(schema.devices.id, deviceId));
  if (gapMs > 120_000 && dev?.lastSeenAt) {
    const s = await liveSession(db);
    if (s && s.state === "focus" && s.focusResumedAt && s.focusResumedAt < dev.lastSeenAt) {
      // Bank focus only up to the last time we heard from the laptop.
      const banked = s.focusMs + (dev.lastSeenAt.getTime() - s.focusResumedAt.getTime());
      await db
        .update(schema.sessions)
        .set({ focusMs: banked, focusResumedAt: now })
        .where(eq(schema.sessions.id, s.id));
      await logEvent(db, "system", "laptop_gap", `Laptop was unreachable for ${Math.round(gapMs / 60000)} min during focus. That time was not counted.`);
    }
  }
}

// ---------------------------------------------------------------- reads

export async function liveSession(db: DB): Promise<Session | null> {
  const [s] = await db
    .select()
    .from(schema.sessions)
    .where(inArray(schema.sessions.state, LIVE_STATES))
    .orderBy(desc(schema.sessions.id))
    .limit(1);
  return s ?? null;
}

export async function today(db: DB, rules: Rules, now = new Date()) {
  const day = dayKey(now);
  const sessions = await db
    .select()
    .from(schema.sessions)
    .where(and(eq(schema.sessions.day, day), ne(schema.sessions.state, "abandoned")))
    .orderBy(schema.sessions.slot);
  const breaks = await db.select().from(schema.breaks).where(eq(schema.breaks.day, day)).orderBy(schema.breaks.id);
  const focusMs = sessions.reduce((a, s) => a + focusElapsedMs(s, now), 0);
  const counted = breaks.filter((b) => (b.kind === "short" || b.kind === "meal") && (b.status === "active" || b.status === "over"));
  const quickUsed = breaks.filter((b) => b.kind === "quick" && b.status !== "denied").length;
  const earned = Math.min(rules.breaksPerDay, Math.floor(focusMs / (rules.breakEveryMinutes * 60_000)));
  const mealUsed = counted.some((b) => b.kind === "meal");
  const coreDone = sessions.filter((s) => !s.addOn && s.state === "done").length;
  const nextEarnInMs = earned >= rules.breaksPerDay ? null : rules.breakEveryMinutes * 60_000 * (earned + 1) - focusMs;
  return {
    day,
    sessions,
    breaks,
    focusMs,
    breaksUsed: counted.length,
    breaksEarned: earned,
    breaksAvailable: Math.max(0, earned - counted.length),
    mealUsed,
    quickUsed,
    coreDone,
    nextEarnInMs,
    activeBreak: breaks.find((b) => b.status === "active") ?? null,
    pendingBreak: breaks.find((b) => b.status === "pending") ?? null,
  };
}

/** Moves a focus session to proof when its planned time is reached. */
export async function settle(db: DB, now = new Date()) {
  const s = await liveSession(db);
  if (s && s.state === "focus" && focusElapsedMs(s, now) >= s.plannedMinutes * 60_000) {
    await db
      .update(schema.sessions)
      .set({ ...pausedFocus(s, now), focusMs: s.plannedMinutes * 60_000, state: "proof", endedAt: now })
      .where(and(eq(schema.sessions.id, s.id), eq(schema.sessions.state, "focus")));
    await logEvent(db, "system", "session_finished", `Session ${s.slot} finished after ${s.plannedMinutes} min. Waiting for the notebook photo.`, { sessionId: s.id });
  }
}

// ---------------------------------------------------------------- session writes

export async function startSession(
  db: DB,
  by: Actor,
  input: { subjectId?: string | null; paperId?: number | null; chapterIds?: number[]; focusNote?: string | null },
) {
  const rules = await getRules(db);
  const live = await liveSession(db);
  if (live) {
    if (live.state === "pledge" || live.state === "focus" || live.state === "break") {
      // Same subject: treat as a retry and update the focus. Otherwise refuse.
      if (!input.subjectId || live.subjectId === input.subjectId) {
        await setFocus(db, by, live.id, input);
        return (await liveSession(db))!;
      }
      throw new StudyError("SESSION_RUNNING", `Session ${live.slot} (${live.subjectId ?? "no subject"}) is still running. End it first or keep studying in it.`);
    }
    throw new StudyError("PROOF_PENDING", `Session ${live.slot} is waiting for its notebook photo. Submit the proof first.`);
  }
  if (input.subjectId) await assertSubject(db, input.subjectId);
  const t = await today(db, rules);
  const slot = t.sessions.length + 1;
  const addOn = slot > rules.coreSessions;
  const [s] = await db
    .insert(schema.sessions)
    .values({
      day: t.day,
      slot,
      addOn,
      subjectId: input.subjectId ?? null,
      paperId: input.paperId ?? null,
      chapterIds: input.chapterIds ?? [],
      focusNote: input.focusNote ?? null,
      state: "pledge",
      plannedMinutes: addOn ? rules.addOnMinutes : rules.sessionMinutes,
      createdBy: by,
    })
    .returning();
  await logEvent(db, by, "session_started", `${addOn ? "Add-on session" : `Session ${slot} of ${rules.coreSessions}`} opened${input.subjectId ? ` for ${await subjectName(db, input.subjectId)}` : ""}. Waiting for the pledge on the laptop.`, { sessionId: s.id });
  return s;
}

export async function setFocus(
  db: DB,
  by: Actor,
  sessionId: number,
  input: { subjectId?: string | null; paperId?: number | null; chapterIds?: number[]; focusNote?: string | null },
) {
  const patch: Partial<Session> = {};
  if (input.subjectId) {
    await assertSubject(db, input.subjectId);
    patch.subjectId = input.subjectId;
  }
  if (input.paperId) patch.paperId = input.paperId;
  if (input.chapterIds?.length) patch.chapterIds = input.chapterIds;
  if (input.focusNote) patch.focusNote = input.focusNote.slice(0, 200);
  if (Object.keys(patch).length === 0) return;
  await db.update(schema.sessions).set(patch).where(eq(schema.sessions.id, sessionId));
  if (input.chapterIds?.length) await markChapters(db, input.chapterIds, "studying");
}

export async function takePledge(db: DB) {
  const s = await liveSession(db);
  if (!s || s.state !== "pledge") throw new StudyError("NO_PLEDGE", "There is no session waiting for a pledge.");
  const now = new Date();
  await db
    .update(schema.sessions)
    .set({ state: "focus", pledgedAt: now, focusResumedAt: now })
    .where(eq(schema.sessions.id, s.id));
  if (s.chapterIds.length) await markChapters(db, s.chapterIds, "studying");
  await logEvent(db, "desk", "pledge_taken", `Pledge taken. Session ${s.slot} timer started.`, { sessionId: s.id });
}

export async function finishSession(db: DB, by: Actor) {
  const s = await liveSession(db);
  if (!s) throw new StudyError("NO_SESSION", "No session is running.");
  if (s.state === "proof") return s;
  const now = new Date();
  if (s.state === "break") await closeActiveBreak(db, now);
  if (s.state === "pledge") {
    await db.update(schema.sessions).set({ state: "abandoned", endedAt: now }).where(eq(schema.sessions.id, s.id));
    await logEvent(db, by, "session_abandoned", `Session ${s.slot} was closed before the pledge.`);
    return s;
  }
  await db
    .update(schema.sessions)
    .set({ ...pausedFocus(s, now), state: "proof", endedAt: now })
    .where(eq(schema.sessions.id, s.id));
  const mins = Math.round(focusElapsedMs(s, now) / 60000);
  await logEvent(db, by, "session_finished", `Session ${s.slot} ended early after ${mins} of ${s.plannedMinutes} min. Waiting for the notebook photo.`, { sessionId: s.id });
  return s;
}

export async function abandonSession(db: DB, by: Actor, reason?: string) {
  const s = await liveSession(db);
  if (!s) throw new StudyError("NO_SESSION", "No session is running.");
  const now = new Date();
  if (s.state === "break") await closeActiveBreak(db, now);
  await db
    .update(schema.sessions)
    .set({ ...pausedFocus(s, now), state: "abandoned", endedAt: s.endedAt ?? now })
    .where(eq(schema.sessions.id, s.id));
  await logEvent(db, by, "session_abandoned", `Session ${s.slot} was cancelled${reason ? `: ${reason}` : "."}`);
}

export async function submitProof(
  db: DB,
  by: Actor,
  input: { sessionId?: number; kind: "photo" | "tutor" | "admin"; summary?: string; url?: string; chaptersDone?: number[] },
) {
  let s: Session | undefined;
  if (input.sessionId) [s] = await db.select().from(schema.sessions).where(eq(schema.sessions.id, input.sessionId));
  else s = (await liveSession(db)) ?? undefined;
  if (!s) throw new StudyError("NO_SESSION", "No session found for this proof.");
  if (s.state === "focus" || s.state === "break") {
    await finishSession(db, by);
    [s] = await db.select().from(schema.sessions).where(eq(schema.sessions.id, s.id));
  }
  await db.insert(schema.proofs).values({ sessionId: s.id, kind: input.kind, url: input.url ?? null, summary: input.summary ?? null });
  if (s.state === "proof" || (s.state === "done" && input.kind === "photo")) {
    await db
      .update(schema.sessions)
      .set({ state: "done", proofSummary: input.summary?.slice(0, 1000) ?? s.proofSummary })
      .where(eq(schema.sessions.id, s.id));
  }
  if (input.chaptersDone?.length) await markChapters(db, input.chaptersDone, "done");
  const what = input.kind === "photo" ? "Notebook photo uploaded" : input.kind === "tutor" ? "Tutor checked the notebook photo" : "Guardian accepted the session";
  await logEvent(db, by, input.kind === "photo" ? "photo_uploaded" : "session_done", `${what} for session ${s.slot}.${input.summary ? ` ${input.summary}` : ""}`, { sessionId: s.id, url: input.url });
  return s;
}

// ---------------------------------------------------------------- breaks

export async function requestBreak(db: DB, by: Actor, kind: "short" | "meal" | "quick", reason?: string) {
  const rules = await getRules(db);
  const now = new Date();
  await settle(db, now);
  const t = await today(db, rules, now);
  if (t.activeBreak) throw new StudyError("ON_BREAK", "A break is already running.");
  if (t.pendingBreak) return { status: "pending" as const, breakId: t.pendingBreak.id, message: "A break request is already waiting for the guardian." };
  const s = await liveSession(db);
  if (s?.state === "pledge") throw new StudyError("NO_FOCUS", "Take the pledge and start the timer first.");

  const planned = kind === "meal" ? rules.mealBreakMinutes : kind === "quick" ? rules.quickBreakMinutes : rules.shortBreakMinutes;
  let approved = false;
  let message = "";
  if (kind === "quick") {
    approved = t.quickUsed < rules.quickBreaksPerDay;
    message = approved
      ? `Quick ${planned}-minute break started (${t.quickUsed + 1} of ${rules.quickBreaksPerDay} today).`
      : `All ${rules.quickBreaksPerDay} quick breaks are used today. Sent to the guardian.`;
  } else if (kind === "meal" && t.mealUsed) {
    throw new StudyError("MEAL_USED", "The meal break is already used today.");
  } else if (t.breaksUsed >= rules.breaksPerDay) {
    message = `All ${rules.breaksPerDay} breaks are used today. Sent to the guardian.`;
  } else if (t.breaksAvailable > 0) {
    approved = true;
    message = `${kind === "meal" ? "Meal" : "Short"} break of ${planned} min started (${t.breaksUsed + 1} of ${rules.breaksPerDay} today).`;
  } else {
    const mins = t.nextEarnInMs ? Math.ceil(t.nextEarnInMs / 60000) : 0;
    message = `No break earned yet. The next one comes after ${mins} more min of focus. Sent to the guardian for approval.`;
  }

  const [b] = await db
    .insert(schema.breaks)
    .values({
      day: t.day,
      sessionId: s?.id ?? null,
      kind,
      status: approved ? "active" : "pending",
      decidedBy: approved ? "rule" : null,
      reason: reason?.slice(0, 200) ?? null,
      plannedMinutes: planned,
      startedAt: approved ? now : null,
    })
    .returning();
  if (approved && s?.state === "focus") {
    await db.update(schema.sessions).set({ ...pausedFocus(s, now), state: "break" }).where(eq(schema.sessions.id, s.id));
  }
  await logEvent(db, by, approved ? "break_started" : "break_requested", approved ? message : `Break requested (${kind}${reason ? `: ${reason}` : ""}). ${message}`, { breakId: b.id });
  return { status: approved ? ("active" as const) : ("pending" as const), breakId: b.id, message };
}

export async function decideBreak(db: DB, breakId: number, approve: boolean) {
  const [b] = await db.select().from(schema.breaks).where(eq(schema.breaks.id, breakId));
  if (!b || b.status !== "pending") throw new StudyError("NOT_PENDING", "That break request is no longer pending.");
  const now = new Date();
  if (!approve) {
    await db.update(schema.breaks).set({ status: "denied", decidedBy: "admin" }).where(eq(schema.breaks.id, b.id));
    await logEvent(db, "admin", "break_denied", "Guardian declined the break request.");
    return;
  }
  await db.update(schema.breaks).set({ status: "active", decidedBy: "admin", startedAt: now }).where(eq(schema.breaks.id, b.id));
  const s = await liveSession(db);
  if (s?.state === "focus") {
    await db.update(schema.sessions).set({ ...pausedFocus(s, now), state: "break" }).where(eq(schema.sessions.id, s.id));
  }
  await logEvent(db, "admin", "break_started", `Guardian approved a ${b.plannedMinutes}-min ${b.kind} break.`);
}

async function closeActiveBreak(db: DB, now: Date) {
  const day = dayKey(now);
  const [b] = await db
    .select()
    .from(schema.breaks)
    .where(and(eq(schema.breaks.day, day), eq(schema.breaks.status, "active")));
  if (!b) {
    // A break can start late in the evening and end after midnight.
    const [any] = await db.select().from(schema.breaks).where(eq(schema.breaks.status, "active"));
    if (!any) return null;
    return closeBreakRow(db, any, now);
  }
  return closeBreakRow(db, b, now);
}

async function closeBreakRow(db: DB, b: Break, now: Date) {
  await db.update(schema.breaks).set({ status: "over", endedAt: now }).where(eq(schema.breaks.id, b.id));
  const usedMin = b.startedAt ? (now.getTime() - b.startedAt.getTime()) / 60000 : 0;
  const over = Math.round(usedMin - b.plannedMinutes);
  if (over >= 2) await logEvent(db, "system", "break_overrun", `Break ran ${over} min over its ${b.plannedMinutes} min.`);
  return b;
}

export async function endBreak(db: DB, by: Actor) {
  const now = new Date();
  const b = await closeActiveBreak(db, now);
  if (!b) throw new StudyError("NO_BREAK", "No break is running.");
  const s = await liveSession(db);
  if (s?.state === "break") {
    await db.update(schema.sessions).set({ state: "focus", focusResumedAt: now }).where(eq(schema.sessions.id, s.id));
  }
  await logEvent(db, by, "break_ended", `Back from the ${b.kind} break.${s?.state === "break" ? " Timer resumed." : ""}`);
}

// ---------------------------------------------------------------- helpers

async function assertSubject(db: DB, id: string) {
  const [s] = await db.select({ id: schema.subjects.id }).from(schema.subjects).where(eq(schema.subjects.id, id));
  if (!s) throw new StudyError("UNKNOWN_SUBJECT", `Unknown subject "${id}". Use get_study_context to see subject ids.`);
}

async function subjectName(db: DB, id: string) {
  const [s] = await db.select({ name: schema.subjects.name }).from(schema.subjects).where(eq(schema.subjects.id, id));
  return s?.name ?? id;
}

export async function markChapters(db: DB, ids: number[], status: "studying" | "done" | "revise") {
  if (!ids.length) return;
  const now = new Date();
  if (status === "studying") {
    // Never downgrade a finished chapter to "studying".
    await db
      .update(schema.chapters)
      .set({ status: sql`case when ${schema.chapters.status} = 'not_started' then 'studying' else ${schema.chapters.status} end`, lastStudiedAt: now })
      .where(inArray(schema.chapters.id, ids));
  } else {
    await db.update(schema.chapters).set({ status, lastStudiedAt: now }).where(inArray(schema.chapters.id, ids));
  }
}
