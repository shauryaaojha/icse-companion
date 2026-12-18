import { and, eq, max } from "drizzle-orm";
import { getDb, schema } from "@/db";
import { createPairingCode, isAdmin } from "@/server/auth";
import { logEvent } from "@/server/events";
import { saveRules, type Rules } from "@/server/settings";
import { abandonSession, decideBreak, endBreak, finishSession, requestBreak, submitProof } from "@/server/study";
import { guard, json } from "@/server/http";

type Body = {
  action?: string;
  breakId?: number;
  rules?: Partial<Rules>;
  chapterId?: number;
  subjectId?: string;
  patch?: { status?: string; enabled?: boolean; notePages?: number; title?: string; examAt?: string | null };
  title?: string;
  section?: string;
  deviceId?: number;
  kind?: "short" | "meal" | "quick";
};

const STATUSES = new Set(["not_started", "studying", "done", "revise"]);

export async function POST(req: Request) {
  return guard(async () => {
    if (!(await isAdmin())) return json({ error: "LOGIN" }, 401);
    const db = await getDb();
    const b = (await req.json().catch(() => ({}))) as Body;
    switch (b.action) {
      case "approve_break":
      case "deny_break":
        await decideBreak(db, Number(b.breakId), b.action === "approve_break");
        return json({ ok: true });
      case "grant_break":
        // Guardian gives a break directly, e.g. the student asked in person.
        return json(await requestBreak(db, "admin", b.kind ?? "short", "given by guardian").then(async (r) => {
          if (r.status === "pending") await decideBreak(db, r.breakId, true);
          return r;
        }));
      case "end_break":
        await endBreak(db, "admin");
        return json({ ok: true });
      case "finish_session":
        await finishSession(db, "admin");
        return json({ ok: true });
      case "accept_session":
        await submitProof(db, "admin", { kind: "admin", summary: "Accepted by the guardian." });
        return json({ ok: true });
      case "cancel_session":
        await abandonSession(db, "admin", "cancelled by the guardian");
        return json({ ok: true });
      case "pair_code":
        return json({ code: await createPairingCode(db), expiresInMinutes: 10 });
      case "revoke_device":
        await db.update(schema.devices).set({ revoked: true }).where(eq(schema.devices.id, Number(b.deviceId)));
        await logEvent(db, "admin", "laptop_revoked", "A paired laptop was removed.");
        return json({ ok: true });
      case "save_rules": {
        const rules = await saveRules(db, b.rules ?? {});
        await logEvent(db, "admin", "rules_changed", "Study rules were updated.");
        return json({ rules });
      }
      case "chapter": {
        const p = b.patch ?? {};
        const set: Partial<typeof schema.chapters.$inferInsert> = {};
        if (p.status && STATUSES.has(p.status)) set.status = p.status;
        if (typeof p.enabled === "boolean") set.enabled = p.enabled;
        if (p.notePages != null) set.notePages = Math.min(40, Math.max(1, Math.round(p.notePages)));
        if (p.title?.trim()) set.title = p.title.trim().slice(0, 160);
        if (!Object.keys(set).length) return json({ error: "EMPTY" }, 400);
        await db.update(schema.chapters).set(set).where(eq(schema.chapters.id, Number(b.chapterId)));
        return json({ ok: true });
      }
      case "add_chapter": {
        if (!b.subjectId || !b.title?.trim()) return json({ error: "EMPTY" }, 400);
        const [{ n }] = await db.select({ n: max(schema.chapters.number) }).from(schema.chapters).where(eq(schema.chapters.subjectId, b.subjectId));
        const number = (n ?? 0) + 1;
        await db.insert(schema.chapters).values({
          subjectId: b.subjectId,
          slug: `${b.subjectId}-x${Date.now()}`,
          number,
          section: b.section?.trim() || null,
          title: b.title.trim().slice(0, 160),
        });
        await logEvent(db, "admin", "chapter_added", `Chapter "${b.title.trim()}" added.`);
        return json({ ok: true });
      }
      case "subject": {
        const p = b.patch ?? {};
        const set: Partial<typeof schema.subjects.$inferInsert> = {};
        if (typeof p.enabled === "boolean") set.enabled = p.enabled;
        if (p.examAt !== undefined) set.examAt = p.examAt ? new Date(p.examAt) : null;
        if (!Object.keys(set).length) return json({ error: "EMPTY" }, 400);
        await db.update(schema.subjects).set(set).where(and(eq(schema.subjects.id, String(b.subjectId))));
        return json({ ok: true });
      }
      default:
        return json({ error: "BAD_ACTION" }, 400);
    }
  });
}
