import { getDb } from "@/db";
import { deviceFromRequest } from "@/server/auth";
import { endBreak, finishSession, requestBreak, startSession, takePledge } from "@/server/study";
import { guard, json } from "@/server/http";

type Body = { action?: string; subjectId?: string; reason?: string };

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
      default:
        return json({ error: "BAD_ACTION" }, 400);
    }
  });
}
