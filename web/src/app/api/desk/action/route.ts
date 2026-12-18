import { getDb } from "@/db";
import { deviceFromRequest } from "@/server/auth";
import { endBreak, finishSession, requestBreak, startSession, takePledge } from "@/server/study";
import { guard, json } from "@/server/http";
import { logEvent } from "@/server/events";

type Body = { action?: string; subjectId?: string; reason?: string; apps?: unknown };

export async function POST(req: Request) {
  return guard(async () => {
    const db = await getDb();
    const dev = await deviceFromRequest(db, req);
    if (!dev) return json({ error: "UNPAIRED" }, 401);
    const b = (await req.json().catch(() => ({}))) as Body;
    switch (b.action) {
      case "start":
        await startSession(db, "desk", { subjectId: b.subjectId || null });
        return json({ ok: true });
      case "pledge":
        await takePledge(db);
        return json({ ok: true });
      case "break":
      case "meal":
      case "quick":
        return json(await requestBreak(db, "desk", b.action === "break" ? "short" : b.action, b.reason));
      case "end_break":
        await endBreak(db, "desk");
        return json({ ok: true });
      case "finish":
        await finishSession(db, "desk");
        return json({ ok: true });
      case "apps_closed": {
        // The laptop closed blocked apps during study. Reported for the guardian's log.
        const apps = (Array.isArray(b.apps) ? b.apps : []).map((a) => String(a).slice(0, 60)).slice(0, 20);
        if (apps.length) await logEvent(db, "desk", "apps_closed", `Closed during study: ${apps.join(", ")}`, { apps });
        return json({ ok: true });
      }
      default:
        return json({ error: "BAD_ACTION" }, 400);
    }
  });
}
