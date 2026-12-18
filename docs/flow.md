# Flow, catches and fixes

This is the flow as requested, the problems found in it, and what the app does about each one.

## Requested flow

1. Chats are shared between phone and desktop. The student uploads a sample-paper photo on the phone.
2. The tutor calls the MCP tools. It saves the topics studied and the repeated questions, and starts the laptop's study timer. If the laptop is not working, the tutor says it cannot reach it.
3. The laptop goes into study mode: a timer and counted, accepted breaks. There is one break every 2 hours, a 30-minute meal break, 4 breaks a day, and 4 study sessions plus add-ons.
4. There are two notebooks:
   - The spiral **Notes** notebook gives each chapter a heading with 4 pages after it. Short notes from the tutor go here, and repeats get a star and a multiplier.
   - The **Exam Answers** notebook holds full board-style answers with tables, diagrams and flow charts.
5. After every session, the tutor asks for a photo of what was studied and marks it done through MCP.
6. The guardian sees every update from anywhere.
7. The app keeps cheering her on. It shows Gita verses with explanations during sessions, a short pledge before starting, and an Upanishad shloka at the start.

## Catches found

| # | Catch | Impact | What Abhyās does |
|---|---|---|---|
| 1 | **v1 used a local MCP server on the laptop.** A phone chat can never reach a program running on a laptop. | The core flow could not work from the phone. | Rebuilt as a **remote MCP server on Vercel**. Phone and desktop chats call the same URL. The laptop talks to the same server. |
| 2 | **ChatGPT plan limits.** OpenAI's help center (Dec 2026) lists custom MCP servers with full write support only for Business and Enterprise/Edu, connected on the web. It says connecting from the phone is not supported. | On a personal ChatGPT plan, the tutor may not be able to save anything, especially on the phone. | The server is standard MCP and works with any client. **Claude is the recommended tutor**: custom connectors work on Pro, and a connector added on the web is usable in the Claude phone apps. ChatGPT works on a plan that allows write tools. To be confirmed by the guardian against the student's real account. |
| 3 | **"Cannot reach the laptop" needs a definition.** | Without one, the tutor would guess. | The laptop's 4-second poll is a heartbeat. After 45 s of silence, `start_study_session` returns `LAPTOP_UNREACHABLE` with a sentence for the tutor to say. |
| 4 | **Laptop sleeps or loses Wi-Fi mid-session.** | The timer would count time she was not studying. | Gaps over 2 minutes during focus are not counted, and the guardian sees a "laptop unreachable for n min" entry. |
| 5 | **MCP tools cannot receive the photo itself.** The chat app reads the image, but it does not pass the file to tools. | The guardian would never see the notebook. | The tutor checks the photo and records what it saw (`submit_session_proof`). It also gets a signed upload link, and the laptop shows a QR code, so the same photo reaches the guardian privately. |
| 6 | **Phone photos are 3–8 MB.** Vercel functions accept at most 4.5 MB per request. | Uploads would fail. | The upload page shrinks the photo to 1800 px JPEG (~300 KB) in the browser first. |
| 7 | **One spiral notebook cannot hold the syllabus.** 140 chapters × 4 pages is 560 pages. | The notebook runs out halfway through. | Pages per chapter are weighted: 2 for a poem or story, 6 for heavy maths or science chapters. That gives **524 pages**. The notebook map splits them across books of the size set in Settings (default 200 pages, so 3 notebooks) and gives the tutor exact pages for every note. A practical setup is one spiral for each group of subjects. |
| 8 | **Break rules were ambiguous** ("every 2 hours one" and "4 a day"). | The rules could be gamed or read in different ways. | The rules are now precise and editable: one break **earned** per 2 h of focus, at most 4 a day, one of them the 30-min meal break. Quick 5-min breaks are limited to 3 a day. Anything else goes to the guardian for approval. An overrun is logged and pushed. |
| 9 | **Duplicate saves on retries.** The phone loses signal and the tutor retries. | The same paper or note would be saved twice and the stars would inflate. | Every write takes a `request_id`, and a retry replays the stored result. Notes are unique per chapter and concept, and stars count *distinct questions*. |
| 10 | **Hindi: only two of the three books are offered** (Sahitya Sagar, Naya Raasta, Ekanki Sanchay), as the CISCE 2027 prescribed-books list says. | Notes pages would be wasted on a book the school does not teach. | All three are seeded and marked. The guardian disables the one the school does not teach in Admin → Syllabus. |
| 11 | **Syllabus source.** The CISCE subject syllabus PDFs for 2027 could not be fetched from cisce.org. | The chapter lists for some subjects may differ from the school's. | Exam dates and the English and Hindi texts come from the official 2027 PDFs. The other chapters follow the standard CISCE Class X syllabus (Selina / ML Aggarwal order), and uncertain ones are flagged (e.g. Biology › Human Evolution). The guardian can rename, add or disable chapters. |
| 12 | **The desk is a web app, not a lock-down app.** | A web page cannot stop her from opening other apps. | Study mode is full screen with the screen kept awake. The guardian sees focus time, gaps and overruns. If a hard lock is wanted, use Windows Family Safety app limits on the student's account; Assigned Access needs Windows Pro. |
| 13 | **First exam is 15 Feb 2027.** | There is little time to iterate. | The desk, the guardian console and the tutor work end to end today (the end-to-end smoke test runs 35 checks). |

## Exam dates (CISCE timetable, 10 Nov 2026)

| Date | Paper |
|---|---|
| Mon 15 Feb 2027 | English Paper 1 |
| Thu 18 Feb | English Paper 2 (Literature) |
| Mon 22 Feb | Mathematics |
| Fri 26 Feb | History & Civics |
| Mon 1 Mar | Geography |
| Thu 4 Mar | Hindi |
| Mon 8 Mar | Physics |
| Fri 12 Mar | Chemistry |
| Mon 15 Mar | Biology |
| Wed 17 Mar | Computer Applications |

## Extras added

- A press-and-hold pledge, so the sankalp is a deliberate act rather than a stray click.
- An incense-stick progress line with an ember. The timer stays readable from across the room.
- Rotating Gita verses, each with a line on what it means at the desk. Upanishad shlokas run in a daily rotation, and the meal break has its own verse (Taittiriya 3.2.1).
- Encouragement at the 15, 30, 45, 60, 75, 90, 105 and 120-minute marks.
- A temple-bell chime made with Web Audio when a session ends or a break ends.
- Exam countdown and a "next chapters" suggestion for the nearest exam.
- A repeated-concepts list (★×n) for revision, and an Exam Answers log with marks only when the tutor is sure.
- Optional phone alerts for the guardian through ntfy.
- 14-day focus chart against the 8 h target.
