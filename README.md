# Abhyās · ICSE Companion

[![CI](https://github.com/shauryaaojha/icse-companion/actions/workflows/ci.yml/badge.svg)](https://github.com/shauryaaojha/icse-companion/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A study companion for one ICSE Class X student preparing for the 2027 board exams.
The student learns from sample papers with an AI tutor in a chat app. The tutor uses
this app's MCP connector to save what was studied, start the laptop's study timer and
mark sessions done after a notebook photo. The guardian watches everything live from
any phone.

> *अभ्यासेन तु कौन्तेय वैराग्येण च गृह्यते* — the mind is held by practice and detachment (Gita 6.35). *Abhyās* means practice.

## How a study day works

```mermaid
sequenceDiagram
    participant P as Phone (chat app)
    participant T as AI tutor
    participant A as Abhyās (Vercel)
    participant L as Laptop desk
    participant G as Guardian console
    P->>T: Photo of a sample paper
    T->>A: find_syllabus, register_paper
    T->>A: start_study_session
    A-->>T: LAPTOP_UNREACHABLE (if the laptop is off)
    A->>L: Shloka + pledge (next poll, ≤4 s)
    L->>A: Pledge taken → 2 h focus timer
    T->>A: save_note (repeat → ★×n), record_exam_answer
    L->>A: Break request (earned, meal, quick or needs approval)
    A->>G: Live status, approvals, activity feed
    T->>A: submit_session_proof after the notebook photo
```

- **Sessions:** 4 core sessions of 2 hours a day, plus add-on sessions of 1 hour.
- **Breaks:** one break is earned per 2 hours of focus, at most 4 a day, and one of them can be the 30-minute meal break. Quick 5-minute breaks (water, washroom) are limited to 3 a day. Any other break goes to the guardian for approval. An overrun is logged.
- **Before a session:** a shloka from an Upanishad and a short pledge, taken by press-and-hold.
- **During a session:** a large timer burning down like an incense stick, rotating Gita verses with what they mean at the desk, and encouragement at milestones.
- **After a session:** a notebook photo. The tutor checks it and marks the session done, or the student scans a QR code and uploads it for the guardian.
- **Two notebooks:**
  - The spiral **Notes** notebook has a page range reserved for each chapter. A concept that comes up again gets ★×n instead of being rewritten.
  - The **Exam Answers** notebook holds full board-style answers.
- **Syllabus:** 10 subjects and 140 chapters with topics for ICSE 2027, with the official exam dates from the CISCE timetable.

## Architecture

Two parts: a Windows app on the study laptop, and one Next.js 16 app on Vercel that
holds the data, the tutor connector and the guardian console.

| Part | Where | Who uses it |
|---|---|---|
| Study desk, C# WPF ([desktop/](desktop)) | The study laptop | The student |
| MCP server (10 tools) | Vercel `/api/mcp/<MCP_KEY>` | The AI tutor, on phone and desktop |
| Guardian console | Vercel `/admin` | The guardian, from anywhere |
| Photo upload | Vercel `/snap/<signed token>` | The student's phone |
| Web desk (backup) | Vercel `/desk` | Any browser, if the Windows app is unavailable |

The tutor must be able to reach the connector from the phone, so the connector runs in
the cloud and not on the laptop. The Windows app is a client of the same API as the web
desk. See [docs/desktop.md](docs/desktop.md).

Data lives in Postgres (Neon in production, embedded PGlite locally) through Drizzle.
Notebook photos are private Vercel Blobs that only the signed-in guardian can open.
The laptop polls every 4 seconds, which doubles as its heartbeat. That is how the
tutor knows whether the laptop is reachable. If the laptop goes silent for more than
2 minutes during focus, that time is not counted.

## Run locally

Requires Node.js 22.

```powershell
cd web
npm install
npm run dev
```

Open http://localhost:3000. Locally the guardian password is `abhyas` and the
tutor connector URL is `http://localhost:3000/api/mcp/dev-tutor-key`. Data is stored
in `web/.data/`. To pair the desk, go to **Admin → Settings → Pair a laptop**, then
open `/desk` and enter the code.

Checks: `npm run lint`, `npm run typecheck`, `npm run build`. For the end-to-end
test, start a server and run `npm run smoke`. CI does all four.

The Windows app needs the .NET 10 SDK:

```powershell
dotnet run --project desktop/Abhyas.Desktop            # talks to production
powershell -File desktop/packaging/build-installer.ps1 # builds the installer
```

## Deploy and connect

See [docs/deploy.md](docs/deploy.md). It covers Vercel, Neon, Blob, the env vars,
pairing the laptop, and adding the connector to the tutor.

## Docs

- [Flow, catches and fixes](docs/flow.md)
- [Design system](docs/design.md)
- [Deploy](docs/deploy.md)
- [Windows desk app](docs/desktop.md)
- [Original product plan (v1, WPF)](docs/archive/original-product-plan.md). The v1 Windows app is at tag `v0.7.2-wpf`.

## License

[MIT](LICENSE) © 2026 Shaurya Ojha. Independent project, not affiliated with or endorsed by CISCE.
