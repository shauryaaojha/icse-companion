import { checkAdminPassword, clearAdminCookie, setAdminCookie } from "@/server/auth";
import { json } from "@/server/http";

const attempts = new Map<string, { n: number; until: number }>();

export async function POST(req: Request) {
  const ip = req.headers.get("x-forwarded-for")?.split(",")[0]?.trim() ?? "local";
  const a = attempts.get(ip);
  if (a && a.until > Date.now() && a.n >= 5) return json({ error: "SLOW_DOWN", message: "Too many tries. Wait a minute." }, 429);
  const { password } = (await req.json().catch(() => ({}))) as { password?: string };
  if (!password || !checkAdminPassword(password)) {
    attempts.set(ip, { n: (a && a.until > Date.now() ? a.n : 0) + 1, until: Date.now() + 60_000 });
    return json({ error: "WRONG", message: "Wrong password." }, 401);
  }
  attempts.delete(ip);
  await setAdminCookie();
  return json({ ok: true });
}

export async function DELETE() {
  await clearAdminCookie();
  return json({ ok: true });
}
