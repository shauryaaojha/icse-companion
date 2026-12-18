import { getDb } from "@/db";
import { readSnapToken } from "@/server/auth";
import { savePhoto } from "@/server/photos";
import { submitProof } from "@/server/study";
import { guard, json } from "@/server/http";

export const maxDuration = 30;

export async function POST(req: Request) {
  return guard(async () => {
    const form = await req.formData();
    const sessionId = readSnapToken(String(form.get("token") ?? ""));
    if (!sessionId) return json({ error: "EXPIRED", message: "This upload link has expired. Ask the tutor for a new one." }, 401);
    const file = form.get("photo");
    if (!(file instanceof Blob) || file.size === 0) return json({ error: "NO_PHOTO", message: "Choose a photo first." }, 400);
    if (file.size > 4_000_000) return json({ error: "TOO_BIG", message: "Photo is too large. Try again; the page shrinks it before sending." }, 413);
    const db = await getDb();
    const ref = await savePhoto(sessionId, file);
    const note = String(form.get("note") ?? "").slice(0, 300);
    await submitProof(db, "phone", { sessionId, kind: "photo", url: ref, summary: note || undefined });
    return json({ ok: true });
  });
}
