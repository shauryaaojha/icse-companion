export const dynamic = "force-dynamic";
import { getDb } from "@/db";
import { deviceFromRequest, publicOrigin, snapToken } from "@/server/auth";
import { heartbeat } from "@/server/study";
import { deskState } from "@/server/views";
import { guard, json } from "@/server/http";

export async function GET(req: Request) {
  return guard(async () => {
    const db = await getDb();
    const dev = await deviceFromRequest(db, req);
    if (!dev) return json({ error: "UNPAIRED" }, 401);
    await heartbeat(db, dev.id);
    const origin = publicOrigin(req);
    return json(await deskState(db, origin, (id) => `${origin}/snap/${snapToken(id)}`));
  });
}
