# Deploy

Everything runs on one Vercel project with free-tier services.

## 1. Vercel project

```powershell
cd web
vercel link            # create or pick the project; root directory = web
```

Add the environment variables (Production):

| Variable | Value |
|---|---|
| `ADMIN_PASSWORD` | Guardian console password |
| `SESSION_SECRET` | Random, 32+ characters |
| `MCP_KEY` | Random, 24+ characters. It is part of the tutor connector URL, so treat it like a password |
| `PUBLIC_URL` | Optional, e.g. `https://abhyas.vercel.app` |
| `NTFY_TOPIC` | Optional. A long random topic name. Install the ntfy app on the guardian's phone and subscribe to it to get alerts for session start and end, break requests, overruns and photos |

Random values: `node -e "console.log(require('crypto').randomBytes(24).toString('base64url'))"`

## 2. Database and photo storage

```powershell
vercel integration add neon      # Postgres; sets DATABASE_URL
vercel blob create-store abhyas-photos --access private --yes --environment production --environment preview   # sets BLOB_READ_WRITE_TOKEN
vercel env pull .env.local       # optional, for local parity
```

The schema migrates itself on first request, and the ICSE syllabus is seeded once.

## 3. Deploy

```powershell
vercel --prod
```

## 4. Pair the laptop

1. On the laptop, open `https://<app>/desk` in Edge.
2. Install it from the browser menu (**Apps → Install this site as an app**). Then right-click its taskbar icon and enable start on sign-in, if Edge offers it.
3. On the guardian's phone, open `/admin`, go to **Settings → Pair a laptop**, and enter the 6-digit code on the laptop.

## 5. Connect the AI tutor

The connector URL and the tutor instructions are in **Admin → Settings → Connect the AI tutor**.

**ChatGPT (chosen):**
1. In ChatGPT on the web, add a custom MCP server from Plugins. Paste the URL and choose no authentication.
2. Create a Project for the student and paste the tutor instructions into it.
3. Chats in that project open on the phone too.

OpenAI's help center (Dec 2026) documents full write support for custom MCP servers on Business and Enterprise/Edu plans, connected on the web. Test a save (for example `register_paper`) on the student's own account and on the phone before relying on it.

**Fallback, Claude:** on claude.ai (web), go to Settings → Connectors, add a custom connector with the same URL, and put the instructions in a Project. A connector added on the web also works in the Claude phone apps.

Test it by saying: "Call get_study_context and tell me if my laptop is reachable."

## Free-tier budget

The laptop polls every 4 s for about 10 h a day, which is about 9,000 function calls a
day, or 270k a month. That is within Vercel Hobby's included invocations. Neon stays
awake while the laptop polls. At 0.25 CU for 10 h a day, that is about 75 CU-hours a
month, inside Neon's free allowance. Check both dashboards after the first week. If
Neon gets close to the limit, raise `POLL_MS` in `web/src/app/desk/Desk.tsx` to 8 s.
