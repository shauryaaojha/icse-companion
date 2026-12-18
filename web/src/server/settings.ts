import { eq } from "drizzle-orm";
import { type DB, schema } from "@/db";
import { DEFAULT_PLEDGE } from "@/content/wisdom";

export const TZ = "Asia/Kolkata";

export type Rules = {
  studentName: string;
  sessionMinutes: number; // one core session
  coreSessions: number; // per day
  addOnMinutes: number; // each add-on session after the core ones
  breakEveryMinutes: number; // one break is earned per this much focus
  breaksPerDay: number; // short + meal
  shortBreakMinutes: number;
  mealBreakMinutes: number;
  quickBreakMinutes: number; // water / washroom
  quickBreaksPerDay: number;
  offlineAfterSeconds: number; // laptop is unreachable after this silence
  notebookPages: number; // pages in one Notes notebook
  pledge: string;
  // Windows process names (without .exe) the laptop force-closes during pledge and focus.
  blockedApps: string[];
};

export const DEFAULT_BLOCKED_APPS = ["brave", "chrome", "msedge", "firefox", "opera", "vivaldi", "WhatsApp", "WhatsApp.Root", "Telegram", "Discord"];

export const DEFAULT_RULES: Rules = {
  studentName: "",
  sessionMinutes: 120,
  coreSessions: 4,
  addOnMinutes: 60,
  breakEveryMinutes: 120,
  breaksPerDay: 4,
  shortBreakMinutes: 15,
  mealBreakMinutes: 30,
  quickBreakMinutes: 5,
  quickBreaksPerDay: 3,
  offlineAfterSeconds: 45,
  notebookPages: 200,
  pledge: DEFAULT_PLEDGE,
  blockedApps: DEFAULT_BLOCKED_APPS,
};

/** Never closable: the tutor app, the shell, and this app itself. */
const PROTECTED_APPS = new Set(["chatgpt", "abhyas", "explorer", "msedgewebview2", "dwm", "winlogon", "csrss", "svchost", "system", "taskmgr"]);

export function cleanAppList(v: unknown): string[] {
  const raw = Array.isArray(v) ? v : typeof v === "string" ? v.split(/[\n,]+/) : [];
  const out: string[] = [];
  for (const item of raw) {
    const name = String(item).trim().replace(/\.exe$/i, "");
    if (!/^[\w .-]{1,60}$/.test(name) || PROTECTED_APPS.has(name.toLowerCase())) continue;
    if (!out.some((o) => o.toLowerCase() === name.toLowerCase())) out.push(name);
  }
  return out.slice(0, 40);
}

const NUMERIC: (keyof Rules)[] = [
  "sessionMinutes",
  "coreSessions",
  "addOnMinutes",
  "breakEveryMinutes",
  "breaksPerDay",
  "shortBreakMinutes",
  "mealBreakMinutes",
  "quickBreakMinutes",
  "quickBreaksPerDay",
  "offlineAfterSeconds",
  "notebookPages",
];

export async function getRules(db: DB): Promise<Rules> {
  const [row] = await db.select().from(schema.settings).where(eq(schema.settings.key, "rules"));
  return { ...DEFAULT_RULES, ...((row?.value as Partial<Rules>) ?? {}) };
}

export async function saveRules(db: DB, patch: Partial<Rules>): Promise<Rules> {
  const next = { ...(await getRules(db)) };
  for (const k of NUMERIC) {
    const v = patch[k];
    if (v !== undefined) {
      const n = Math.round(Number(v));
      if (!Number.isFinite(n) || n < 0 || n > 10000) throw new Error(`Invalid value for ${k}`);
      (next[k] as number) = n;
    }
  }
  if (typeof patch.pledge === "string" && patch.pledge.trim()) next.pledge = patch.pledge.trim().slice(0, 600);
  if (typeof patch.studentName === "string") next.studentName = patch.studentName.trim().slice(0, 60);
  if (patch.blockedApps !== undefined) next.blockedApps = cleanAppList(patch.blockedApps);
  await db
    .insert(schema.settings)
    .values({ key: "rules", value: next })
    .onConflictDoUpdate({ target: schema.settings.key, set: { value: next, updatedAt: new Date() } });
  return next;
}

export async function getSetting<T>(db: DB, key: string): Promise<T | undefined> {
  const [row] = await db.select().from(schema.settings).where(eq(schema.settings.key, key));
  return row?.value as T | undefined;
}

export async function putSetting(db: DB, key: string, value: unknown) {
  await db
    .insert(schema.settings)
    .values({ key, value })
    .onConflictDoUpdate({ target: schema.settings.key, set: { value, updatedAt: new Date() } });
}

/** YYYY-MM-DD in the study timezone. */
export function dayKey(d: Date = new Date()): string {
  return new Intl.DateTimeFormat("en-CA", { timeZone: TZ, year: "numeric", month: "2-digit", day: "2-digit" }).format(d);
}

/** Stable index for "verse of the day". */
export function dayIndex(d: Date = new Date()): number {
  const [y, m, dd] = dayKey(d).split("-").map(Number);
  return Math.floor(Date.UTC(y, m - 1, dd) / 86_400_000);
}
