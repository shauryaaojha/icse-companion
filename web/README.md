# Abhyās web app

Next.js 16 app: MCP server, study desk, guardian console and photo upload. See the [root README](../README.md) for the product and [docs/deploy.md](../docs/deploy.md) for deployment.

```powershell
npm install
npm run dev        # http://localhost:3000, guardian password "abhyas"
npm run lint
npm run typecheck
npm run build
npm run smoke      # against a running server: BASE, ADMIN_PASSWORD, MCP_KEY
```

| Folder | Contents |
|---|---|
| `src/server` | Study engine (sessions, breaks, heartbeat), library (syllabus, papers, notes), views, auth |
| `src/app/api/mcp/[key]` | MCP tools for the tutor |
| `src/app/desk` | Laptop study screens |
| `src/app/admin` | Guardian console |
| `src/content` | Syllabus seed, verses, pledge, tutor instructions |
| `src/db` | Drizzle schema and connection; migrations in `drizzle/` |

After changing `src/db/schema.ts`, run `npm run db:generate` and commit the new migration.
