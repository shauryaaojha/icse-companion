import { createHash, createHmac, randomBytes, randomInt, timingSafeEqual } from "node:crypto";
import { cookies } from "next/headers";
import { and, eq } from "drizzle-orm";
import { type DB, schema } from "@/db";
import { getSetting, putSetting } from "./settings";

const isProd = process.env.NODE_ENV === "production";

function secret() {
  const s = process.env.SESSION_SECRET;
  if (s && s.length >= 32) return s;
  if (isProd) throw new Error("SESSION_SECRET must be set (32+ characters).");
  return "dev-only-session-secret-change-me-0000";
}

export function sha256(s: string) {
  return createHash("sha256").update(s).digest("hex");
}

function sign(payload: string) {
  return createHmac("sha256", secret()).update(payload).digest("base64url");
}

export function safeEqual(a: string, b: string) {
  const x = Buffer.from(a);
  const y = Buffer.from(b);
  return x.length === y.length && timingSafeEqual(x, y);
}

// ---------------------------------------------------------------- guardian (admin)

const ADMIN_COOKIE = "abhyas_admin";

export function adminPasswordConfigured() {
  return !!process.env.ADMIN_PASSWORD || !isProd;
}

export function checkAdminPassword(pw: string) {
  const expected = process.env.ADMIN_PASSWORD ?? (isProd ? null : "abhyas");
  return !!expected && safeEqual(sha256(pw), sha256(expected));
}

export async function setAdminCookie() {
  const exp = Date.now() + 30 * 86_400_000;
  const v = `${exp}.${sign(`admin.${exp}`)}`;
  (await cookies()).set(ADMIN_COOKIE, v, { httpOnly: true, sameSite: "lax", secure: isProd, path: "/", maxAge: 30 * 86400 });
}

export async function clearAdminCookie() {
  (await cookies()).delete(ADMIN_COOKIE);
}

export async function isAdmin() {
  const v = (await cookies()).get(ADMIN_COOKIE)?.value;
  if (!v) return false;
  const [exp, sig] = v.split(".");
  return Number(exp) > Date.now() && safeEqual(sig ?? "", sign(`admin.${exp}`));
}

// ---------------------------------------------------------------- laptop (desk)

export async function createPairingCode(db: DB) {
  const code = String(randomInt(0, 1_000_000)).padStart(6, "0");
  await putSetting(db, "pairing", { hash: sha256(code), expiresAt: Date.now() + 10 * 60_000 });
  return code;
}

export async function pairDevice(db: DB, code: string, name: string) {
  const p = await getSetting<{ hash: string; expiresAt: number }>(db, "pairing");
  if (!p || p.expiresAt < Date.now() || !safeEqual(p.hash, sha256(code.trim()))) return null;
  await putSetting(db, "pairing", { hash: "", expiresAt: 0 });
  const token = randomBytes(32).toString("base64url");
  const [dev] = await db
    .insert(schema.devices)
    .values({ name: name.trim().slice(0, 40) || "Laptop", tokenHash: sha256(token), lastSeenAt: new Date() })
    .returning();
  return { token, deviceId: dev.id };
}

export async function deviceFromRequest(db: DB, req: Request) {
  const h = req.headers.get("authorization") ?? "";
  const token = h.startsWith("Bearer ") ? h.slice(7) : "";
  if (!token) return null;
  const [dev] = await db
    .select()
    .from(schema.devices)
    .where(and(eq(schema.devices.tokenHash, sha256(token)), eq(schema.devices.revoked, false)));
  return dev ?? null;
}

// ---------------------------------------------------------------- tutor (MCP)

export function mcpKey() {
  const k = process.env.MCP_KEY;
  if (k && k.length >= 24) return k;
  return isProd ? null : "dev-tutor-key";
}

// ---------------------------------------------------------------- phone photo upload

export function snapToken(sessionId: number) {
  const exp = Date.now() + 6 * 3600_000;
  return `${sessionId}.${exp}.${sign(`snap.${sessionId}.${exp}`)}`;
}

export function readSnapToken(token: string) {
  const [id, exp, sig] = token.split(".");
  if (!id || !exp || !sig) return null;
  if (Number(exp) < Date.now()) return null;
  if (!safeEqual(sig, sign(`snap.${id}.${exp}`))) return null;
  return Number(id);
}

export function publicOrigin(req: Request) {
  if (process.env.PUBLIC_URL) return process.env.PUBLIC_URL.replace(/\/$/, "");
  const u = new URL(req.url);
  const proto = req.headers.get("x-forwarded-proto") ?? u.protocol.replace(":", "");
  const host = req.headers.get("x-forwarded-host") ?? req.headers.get("host") ?? u.host;
  return `${proto}://${host}`;
}
