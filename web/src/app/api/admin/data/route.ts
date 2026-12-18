export const dynamic = "force-dynamic";
import { getDb } from "@/db";
import { isAdmin, mcpKey, publicOrigin } from "@/server/auth";
import { adminData } from "@/server/views";
import { guard, json } from "@/server/http";

export async function GET(req: Request) {
  return guard(async () => {
    if (!(await isAdmin())) return json({ error: "LOGIN" }, 401);
    const db = await getDb();
    const key = mcpKey();
    const origin = publicOrigin(req);
    return json({
      ...(await adminData(db)),
      connect: {
        mcpUrl: key ? `${origin}/api/mcp/${key}` : null,
        deskUrl: `${origin}/desk`,
        storage: process.env.DATABASE_URL ? "Neon Postgres" : "Local PGlite (development)",
        photos: process.env.BLOB_READ_WRITE_TOKEN ? "Vercel Blob (private)" : "Local folder (development)",
        phonePush: !!process.env.NTFY_TOPIC,
      },
    });
  });
}
