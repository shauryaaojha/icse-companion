export const dynamic = "force-dynamic";
import { isAdmin } from "@/server/auth";
import { readPhoto } from "@/server/photos";

export async function GET(req: Request) {
  if (!(await isAdmin())) return new Response("Login required", { status: 401 });
  const ref = new URL(req.url).searchParams.get("ref") ?? "";
  if (!/^(local|proofs)\/[\w.\-]+$/.test(ref)) return new Response("Bad ref", { status: 400 });
  const photo = await readPhoto(ref);
  if (!photo) return new Response("Not found", { status: 404 });
  return new Response(photo.body, { headers: { "content-type": photo.type, "cache-control": "private, max-age=3600" } });
}
