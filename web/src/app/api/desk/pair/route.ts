import { getDb } from "@/db";
import { pairDevice } from "@/server/auth";
import { logEvent } from "@/server/events";
import { guard, json } from "@/server/http";

export async function POST(req: Request) {
  return guard(async () => {
    const body = (await req.json().catch(() => ({}))) as { code?: string; name?: string };
    if (!body.code || !/^\d{6}$/.test(body.code.trim())) return json({ error: "BAD_CODE", message: "Enter the 6-digit code from the Admin page." }, 400);
    const db = await getDb();
    const res = await pairDevice(db, body.code, body.name ?? "Laptop");
    if (!res) return json({ error: "BAD_CODE", message: "That code is wrong or has expired. Make a new one on the Admin page." }, 401);
    await logEvent(db, "desk", "laptop_paired", `Laptop "${body.name || "Laptop"}" was paired.`);
    return json({ token: res.token });
  });
}
