import path from "node:path";
import { count } from "drizzle-orm";
import type { PgliteDatabase } from "drizzle-orm/pglite";
import * as schema from "./schema";
import { SYLLABUS } from "@/content/syllabus";

export type DB = PgliteDatabase<typeof schema>;
export { schema };

const g = globalThis as unknown as { __abhyasDb?: Promise<DB> };

/**
 * One database per process. Production uses Neon Postgres (DATABASE_URL).
 * Local development uses an embedded PGlite database in web/.data/pg.
 */
export function getDb(): Promise<DB> {
  g.__abhyasDb ??= open().catch((err) => {
    g.__abhyasDb = undefined;
    throw err;
  });
  return g.__abhyasDb;
}

async function open(): Promise<DB> {
  const migrationsFolder = path.join(process.cwd(), "drizzle");
  const url = process.env.DATABASE_URL;
  let db: DB;
  if (url) {
    const { Pool } = await import("@neondatabase/serverless");
    const { drizzle } = await import("drizzle-orm/neon-serverless");
    const { migrate } = await import("drizzle-orm/neon-serverless/migrator");
    const neonDb = drizzle({ client: new Pool({ connectionString: url }), schema });
    await migrate(neonDb, { migrationsFolder });
    db = neonDb as unknown as DB;
  } else {
    const { PGlite } = await import("@electric-sql/pglite");
    const { drizzle } = await import("drizzle-orm/pglite");
    const { migrate } = await import("drizzle-orm/pglite/migrator");
    const dir = process.env.PGLITE_DIR ?? path.join(process.cwd(), ".data", "pg");
    db = drizzle({ client: new PGlite(dir), schema });
    await migrate(db, { migrationsFolder });
  }
  await seedSyllabus(db);
  return db;
}

/** Inserts the ICSE syllabus once. Later edits by the guardian are kept. */
async function seedSyllabus(db: DB) {
  const [{ n }] = await db.select({ n: count() }).from(schema.subjects);
  if (n > 0) return;
  await db.transaction(async (tx) => {
    for (const [si, s] of SYLLABUS.entries()) {
      await tx.insert(schema.subjects).values({
        id: s.id,
        name: s.name,
        paper: s.paper,
        examAt: new Date(s.examAt),
        examMinutes: s.examMinutes,
        sort: si,
      });
      for (const [ci, c] of s.chapters.entries()) {
        const [row] = await tx
          .insert(schema.chapters)
          .values({
            subjectId: s.id,
            slug: `${s.id}-${String(ci + 1).padStart(2, "0")}`,
            number: ci + 1,
            section: c.section ?? null,
            title: c.title,
            caveat: c.caveat ?? null,
            notePages: c.pages ?? 4,
          })
          .returning({ id: schema.chapters.id });
        if (c.topics.length) {
          await tx.insert(schema.topics).values(c.topics.map((t, ti) => ({ chapterId: row.id, title: t, sort: ti })));
        }
      }
    }
    await tx.insert(schema.events).values({
      actor: "system",
      type: "seeded",
      summary: `Loaded the ICSE 2027 syllabus: ${SYLLABUS.length} subjects, ${SYLLABUS.reduce((a, s) => a + s.chapters.length, 0)} chapters.`,
    });
  });
}
