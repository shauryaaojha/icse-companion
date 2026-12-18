import path from "node:path";
import { mkdir, readFile, writeFile } from "node:fs/promises";
import { randomBytes } from "node:crypto";

/**
 * Notebook photos. Production stores them as private Vercel Blobs; local development
 * writes them to web/.data/uploads. Either way they are served only to the guardian
 * through /api/admin/photo.
 */
const LOCAL_DIR = path.join(process.cwd(), ".data", "uploads");

export async function savePhoto(sessionId: number, file: Blob): Promise<string> {
  const name = `s${sessionId}-${Date.now()}-${randomBytes(4).toString("hex")}.jpg`;
  if (process.env.BLOB_READ_WRITE_TOKEN) {
    const { put } = await import("@vercel/blob");
    const res = await put(`proofs/${name}`, file, { access: "private", contentType: "image/jpeg", addRandomSuffix: true });
    return res.pathname;
  }
  await mkdir(LOCAL_DIR, { recursive: true });
  await writeFile(path.join(LOCAL_DIR, name), Buffer.from(await file.arrayBuffer()));
  return `local/${name}`;
}

export async function readPhoto(ref: string): Promise<{ body: BodyInit; type: string } | null> {
  if (ref.startsWith("local/")) {
    const name = path.basename(ref);
    try {
      const buf = await readFile(path.join(LOCAL_DIR, name));
      return { body: new Uint8Array(buf), type: "image/jpeg" };
    } catch {
      return null;
    }
  }
  if (!process.env.BLOB_READ_WRITE_TOKEN) return null;
  const { get } = await import("@vercel/blob");
  const res = await get(ref, { access: "private" });
  if (!res || !res.stream) return null;
  return { body: res.stream, type: res.blob?.contentType ?? "image/jpeg" };
}
