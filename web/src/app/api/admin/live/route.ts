export const dynamic = "force-dynamic";
import { getDb } from "@/db";
import { isAdmin } from "@/server/auth";
import { deskState, recentEvents } from "@/server/views";
import { guard, json } from "@/server/http";

export async function GET() {
  return guard(async () => {
    if (!(await isAdmin())) return json({ error: "LOGIN" }, 401);
    const db = await getDb();
    const [desk, events] = await Promise.all([deskState(db), recentEvents(db, 80)]);
    return json({ desk, events });
  });
}
