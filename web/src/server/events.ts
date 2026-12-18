import { waitUntil } from "@vercel/functions";
import { type DB, schema } from "@/db";

export type Actor = "tutor" | "desk" | "admin" | "system" | "phone";

/** Types that also go to the guardian's phone when NTFY_TOPIC is set. */
const PUSH_TYPES = new Set([
  "session_started",
  "session_finished",
  "session_done",
  "break_requested",
  "break_overrun",
  "laptop_gap",
  "photo_uploaded",
  "session_abandoned",
]);

export async function logEvent(db: DB, actor: Actor, type: string, summary: string, data?: unknown) {
  await db.insert(schema.events).values({ actor, type, summary, data: data ?? null });
  if (PUSH_TYPES.has(type)) waitUntil(push(summary));
}

/** Optional phone notification through ntfy.sh. The topic name is the secret. */
async function push(text: string) {
  const topic = process.env.NTFY_TOPIC;
  if (!topic) return;
  try {
    await fetch(`https://ntfy.sh/${encodeURIComponent(topic)}`, {
      method: "POST",
      body: text,
      headers: { Title: "Abhyas", Tags: "books" },
      signal: AbortSignal.timeout(4000),
    });
  } catch {
    // Notifications are best effort.
  }
}
