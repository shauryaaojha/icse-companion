# ICSE 2027 Windows study app

> Windows platform update. [Windows 11 Home baseline](docs/windows-home.md) supersedes the Windows Pro, Assigned Access and restricted-profile assumptions below.

Implementation plan for one Class 10 student · Updated 12 December 2026

| Decision | Plan |
|---|---|
| Study starts | 21 December 2026 |
| Board deadline | English Language on 15 February 2027, 56 days after the start. Use her registration to calculate her personal last paper |
| Student entry point | Upload one subject's full sample paper in ChatGPT Desktop |
| ChatGPT | Teach from the paper, tell the student what to write in each of her two notebooks, and save the same chapter concept through MCP |
| Companion | Show live progress, breaks, mistakes, retests, and a chapter-wise revision bank that grows as she solves papers |
| Study schedule | Flexible sessions. The student starts, takes breaks and resumes when ready |
| Paper strategy | About 10 papers per subject. Use 4–5 for concept and answer-writing practice, reserve 1–2 unseen for mocks, and use the remaining sets for gaps and fresh variants |
| Goal | Work toward 80% and measure readiness on unseen, timed attempts |
| Desktop policy | A dedicated study account exposes ChatGPT Desktop and the Companion. The guardian manages Windows restrictions |
| Delivery | One complete app plan, organized by feature dependencies |

## 1. The complete study session

The student starts a study session by uploading a sample paper to ChatGPT. Her guardian configures the registered subjects and Windows profile once. She sets up two physical notebooks once. ChatGPT handles the paper, teaching, instructions for each notebook and Companion writes. The Companion reflects committed changes automatically. She can share a photo of an exam answer in ChatGPT when she wants feedback.

| Step | What the student does | What ChatGPT does | What the Companion shows |
|---|---|---|---|
| Upload | Drops an Oswaal PDF into ChatGPT | Identifies the subject and set from the cover, indexes the questions it can read, and asks one short confirmation if the paper is ambiguous | Subject, set, question count where confirmed and first suggested question |
| First attempt | Tries the first step or explains where she is stuck | Checks what she understands. If needed, teaches the missing concept with a different example | Current question, topic and attempt state |
| Guided solving | Works through the original question | Gives one hint at a time and records the assistance used | Questions attempted and which needed help |
| Chapter notes | Adds the takeaway under the chapter name in her plain, unruled Notes copy | Names the chapter and concept, gives the exact compact note to write, and saves that same note and its source question through MCP | The chapter's concept entry, notebook reference and number of distinct source questions and papers |
| Exam answer | Writes the complete board-style response in a separate Exam Answers copy. Shares a photo in ChatGPT when useful | After her attempt, shows what a complete answer looks like, checks scoring points and saves presentation feedback. Records marks only when the rubric and handwriting support it | Presentation correction, assistance used, and marking source |
| Fresh question | Tries a variant with changed wording, values or source material | Withholds hints during the attempt and records this as independent when warranted | Independent result, errors and next retest |
| Pause or stop | Says “break” in ChatGPT, uses Pause in the Companion, or ends the session | Records the break or completion and saves her place | Break timer, question parked, progress so far and what to resume |
| Next visit | Resumes the upload chat or uploads another subject paper | Reads the latest SQLite study context through MCP and continues from the appropriate question | Last checkpoint and next suggested action |

An unreadable page is flagged until the student shares a clearer image. A diagram, map or scanned page may need a page image, depending on the account and available PDF capabilities. On a fresh chat, the Companion can supply the paper reference, current question ID and earlier feedback. If the actual upload is unavailable in that chat, ask her to reopen the original chat or attach the file again. [ChatGPT Study Mode](https://help.openai.com/en/articles/11780217-using-study-mode-in-chatgpt) · [File uploads](https://help.openai.com/en/articles/8555545-uploading-files-and-audio-to-chatgpt)

### The two notebooks

| Notebook | Set up once | For each solved question |
|---|---|---|
| **Notes copy** | Use a plain white, unruled notebook. Number pages, keep an index, and write each chapter name at the top of a 3–4-page block. Index by subject and chapter. | Write a short reusable rule, explanation, trigger, labelled sketch or common trap under that chapter. Add the set and question reference in the margin if useful. If a chapter runs out of pages, use the next free pages and add a continuation reference to the index. |
| **Exam Answers copy** | Use a separate notebook for question-by-question board-style answers. | Label each answer with subject, paper set, question and marks. Write the full response in the language of the paper. Preserve the first attempt and place any correction or rewrite below it. Use the expected workings, units, paragraph structure or labels for that question. |

After teaching each question, ChatGPT gives two clearly labelled blocks. **Notes copy** names the subject, chapter and exact takeaway to write. **Exam Answers copy** tells her what complete answer to write for this question after her own attempt. During independent practice, the model answer appears after submission. Seeing it first makes the attempt assisted. The tutor saves the same Notes copy text to the chapter bank as soon as it gives the note. A digital save and a confirmed handwritten entry are separate states.

**Example using a practice GST question.** Marked price is ₹1,000, discount is 10%, and GST is 18% on the discounted price.

| Where | What to write or save |
|---|---|
| **Notes copy · Maths · GST** | Calculate the discounted price first. Calculate GST on that amount. Add the GST to the discounted price. |
| **Exam Answers copy · GST practice** | Discount = 10% of ₹1,000 = ₹100. Taxable value = ₹1,000 − ₹100 = ₹900. GST = 18% of ₹900 = ₹162. Amount payable = ₹900 + ₹162 = **₹1,062**. |
| **Companion · Maths → GST → Taxable value after discount** | Save the same Notes copy text and link it to this question. A later question with the same rule increases its occurrence count. Add a variation only when it contributes a new method, condition or mistake worth remembering. |

### Tutoring and presentation

Explanations can be in Hinglish. The board answer uses the language required by that paper. The tutor begins with an attempt, teaches only the missing concept, helps with the solution and then asks her to write it herself. It ends each question with one concrete thing to improve.

- **Maths and numerical science.** Show formula, substitution, workings and units where relevant. Point out the exact missing or unclear step.
- **History and Biology.** Answer the command word, match the required number of points, and label diagrams when asked.
- **Geography.** Include map and topo practice with verified diagrams, legends and directions.
- **English Language and Literature.** Practise formats, timed compositions, direct answers and evidence drawn from the text or extract.
- **Computer Applications, if registered.** Practise Java tracing, output, writing and checking the required program structure.

## 2. Flexible study rhythm and breaks

The curriculum has board dates and due reviews. Daily study follows the student's actual availability. She can start with the subject she uploads, continue while she has energy, pause during a question, change subjects, or end after one useful piece of work. No daily timetable needs to be created or obeyed.

| Situation | App response |
|---|---|
| Starts with 10–15 minutes | Offer a short retest or one answer rewrite from the uploaded subject |
| Can study longer | Offer a guided question, handwritten finish and then a short fresh variant |
| Repeated errors or slowing down | Suggest a short break or switch to a shorter question |
| Takes a break | Freeze active study time, retain the exact question checkpoint, show elapsed or optional countdown time and offer a gentle resume reminder |
| Closes the lid or leaves | Treat OS suspend, session lock or explicit pause as inactive time. While she is writing by hand, keep the active attempt until she pauses, submits or ends it |
| Comes back after a missed day | Bring forward the most useful unanswered question or retest. Keep the board countdown and remove overdue work from the immediate queue when the next paper needs priority |
| Continues after a break | Resume the same question or offer one next suggested question if the prior question is complete |

Suggested lengths are optional and adjustable. Zero completed questions in a short session is valid if she understands a concept or corrects one mistake. No extra work is assigned because she missed a day. The optional no-AI mock keeps the exam's fixed reading and writing durations.

## 3. Use the ten papers deliberately

| Paper allocation per subject | How to use it |
|---|---|
| **4–5 teaching sets** | Upload one at a time. Work through varied question types, explain why the solution works, handwrite the answer and reuse repeated questions as short recall checks |
| **1–2 unseen mock sets** | Keep the full paper and key outside the tutoring flow until the attempt. Use the printed paper with the Companion timer or a paper preloaded by the guardian |
| **Remaining sets** | Pull fresh variants, uncovered compulsory topics and questions on mistakes that recur |

Index each question by subject, set, question number and subpart. Track what the sets cover against her official syllabus. Similar questions reinforce the same topic. An uncovered part of the compulsory section receives targeted practice from another set or an official specimen.

### How repeated concepts become final revision

Keep one canonical concept per registered subject and chapter, with a stable ID and aliases for familiar textbook or tutor wording. A question can link to multiple concepts. If the chapter match or whether two concepts are the same is uncertain, save it as pending a quick confirmation. Chapter changes and merges keep question references and attempt history.

| When | What changes |
|---|---|
| First time a concept appears | Show the Notes copy entry, save identical text, attach the source question and start the count at one |
| Same concept appears in a different question or paper | Keep its original entry, link the new source, and update distinct question and paper counts. Increase revision priority when a frequent concept is also weak or due for recall |
| The same upload or tool call repeats | Keep the existing source links and counts. A new attempt on the same question can add practice history |
| A genuine new twist or common error appears | Append one concise variation or trap under the concept and tell the student exactly which new line to add to her physical notes |
| Fresh variant is solved independently | Record the result and timing separately. Keep occurrence counts independent from mastery |
| Final revision opens | Show the chapter's saved notes, counts, traps, last independent result and a fresh question for recall. Surface concepts she keeps missing, then frequently seen concepts due for review. Show syllabus topics with no practice evidence as gaps |

For example, if the same GST rule appears in four different questions across three sample papers, the chapter entry displays **4 questions · 3 papers**. If her second attempt on one of those questions goes better, that adds an attempt to her history. The concept entry stays easy to revise and retains every meaningful variation.

**80% is a target.** The app reports readiness from independent timed scores, paper coverage and sections attempted. For example, 64/80 is 80% of an 80-mark mock paper. Record raw marks, denominator and marking source, and keep a paper score distinct from final subject marks or overall results. If an unseen mock is below target, the next actions focus on where marks were lost. ICSE 2027 specimens include application and analysis, and the Maths specimen has a compulsory Section A. [CISCE 2027 specimen papers](https://cisce.org/specimen-question-papers-icse-class-x-2027/) · [Official syllabus](https://cisce.org/regulations-and-syllabus-icse-2027/) · [CISCE release coverage](https://news.careers360.com/icse-isc-specimen-questions-answer-key-2027-out-cisce-org-50-pc-competency-based-class-9-10-11-12-sample-papers)

## 4. Companion screens

| Screen | What it displays | Main actions |
|---|---|---|
| Now | Subject, paper, question, session state, elapsed active time, break clock and last sync | Pause, take a break, resume or end |
| Progress | Papers in progress, per-paper questions, guided and independent outcomes, active time and break history | Open subject or paper details |
| Chapter revision | Subject and chapter index, Notes copy text, question and paper frequency, variations, notebook page references when known, last independent result, due review and syllabus gaps | Open a concept, recall it without looking, inspect linked questions, or practise a fresh variant |
| Next | Current question checkpoint, one next suggestion, short alternative and due retests | Resume or choose another uploaded subject |
| Mistakes and presentation | Error type, missed scoring point, feedback and due review | View correction or start independent retest |
| Exam calendar | Registered papers, board countdown and reporting, reading and writing times | View the next paper |
| Mocks | Reading and writing timer, paper reference, submission state, raw marks and review history | Start unseen mock and review after submission |
| Guardian | Registered subjects, restrictions, exceptions, recovery, backup and weekly overview | Maintain settings and approve exceptions |

A paper's progress shows individual questions or confirmed subparts. Display guided, independently correct and due-for-review outcomes individually. Timer and breaks are recorded locally. A pending sync is visible when ChatGPT has yet to commit an update.

## 5. MCP and SQLite contract

```mermaid
flowchart LR
    Upload["Sample paper in ChatGPT"] --> Tutor["Tutor"]
    Tutor <-->|"Local MCP tools"| Service["Companion service"]
    Service <-->|"Transactions"| Database[("SQLite")]
    Service <-->|"Live updates and break controls"| Dashboard["Companion"]
```

Build the desktop Companion in C# with WPF. The private local Desktop plugin uses stdio MCP and a guardian-installed local service with scoped IPC. The service validates JSON, authorizes requests and stores progress in SQLite. Push committed updates to the dashboard and reload the latest snapshot on reconnect. [ChatGPT Desktop plugins](https://help.openai.com/en/articles/20001256-plugins-in-chatgpt) · [Local MCP](https://developers.openai.com/plugins/deploy/desktop-only)

| MCP tool | Responsibility |
|---|---|
| `get_study_context` | Return the current paper, question, pending correction, break state and due retests. When tutoring a chapter, include its relevant notes and previous mistakes |
| `get_chapter_revision` | Read a chapter's Notes copy entries, confirmed source counts, meaningful variants, due reviews and uncovered syllabus topics |
| `register_paper` | Save confirmed subject, edition or set identifier and parsed question references. Ask before merging ambiguous duplicates |
| `start_or_resume_session` | Create or reopen a session for the selected paper and return the existing checkpoint |
| `update_question_progress` | Save question stage, any correction and compact feedback. Validate session, paper and question IDs |
| `upsert_chapter_concept` | Accept subject, chapter, existing concept ID or proposed title, Notes copy text, source question link and an optional new variation or notebook page. Return saved concept ID, whether a new source was added, and distinct question and paper counts |
| `record_attempt` | Store guided or independent outcome, hint count, rubric source, marks with denominator when available and a short feedback summary |
| `set_session_state` | Apply active, on-break, paused or finished state. Companion controls use the same service calls |
| `schedule_retest` | Link a fresh question to the weak topic and return the next review date |

The service owns timestamps and state validation. Use a unique request ID per write, commit session and attempt changes atomically, and apply writes in order if a break and tutor response arrive close together. Duplicate actions must return the existing result. Keep question answers and rubrics unavailable in the Mock account until submission. Store paper references, attempt summaries, timing, feedback, chapter concepts and their source links in SQLite. Put a unique constraint on concept and source-question links, and derive question and distinct-paper counts from those rows. Deduplicate uploads before counting repeated appearances. Use a request ID for atomic notebook-note saves. Record an exam-writing attempt and its marks independently of concept upserts. Confirm a Companion save in ChatGPT only after the service acknowledges it. Store raw uploads in the selected ChatGPT conversation or explicitly imported local mock resources according to the guardian's preferences. A missed MCP call can be retried and remains visibly unsaved until acknowledged.

### Windows restriction and recovery

| Account | Apps | Behaviour |
|---|---|---|
| Study | ChatGPT Desktop and Companion | Guardian-configured Assigned Access applies for this account. Pausing and breaks leave the same allowed apps available |
| Mock | Companion | A locally available or printed paper, timer and post-submit review |
| Guardian | Normal authorized desktop | Controls allowlist, exceptions, backup, policy rollback and offline recovery |

Windows 11 Pro is the target for Assigned Access. Confirm the student's ChatGPT account and desktop build can install the local plugin and invoke write tools. Verify browser and external-link behaviour inside ChatGPT Desktop separately from executable restrictions. If exact lockdown or local MCP is unavailable, document which capability is missing and seek approval before changing the design. [Assigned Access](https://learn.microsoft.com/en-us/windows/configuration/assigned-access/) · [ChatGPT Desktop browser](https://help.openai.com/en/articles/20001277-using-the-built-in-browser-in-the-chatgpt-desktop-app)

## 6. Full build sequence and rollout

The date targets assume the laptop, account and books are available in time. These are engineering targets. The student's own study schedule stays flexible.

| Target | Implement and validate |
|---|---|
| 12–13 December | Windows app foundation, registered subjects, official calendar, SQLite model and backups |
| 14–15 December | ChatGPT upload-to-session flow, paper indexing and duplicate handling, dashboard updates and responsive local controls |
| 16–17 December | Tutor instructions, staged solving, exact instructions for both notebooks, chapter-note sync and repeat counts, presentation feedback, guided and independent scoring |
| 18 December | Flexible sessions, breaks, pause/resume, next suggestions, chapter revision view, full timed mock and guardian overview |
| 19–20 December | Installer, restricted profiles, actual account compatibility, browser restrictions and integrated acceptance |
| 21 December | Configure her actual subject choices, register the guardian controls and study from the first uploaded paper |

Release acceptance covers searchable and scanned papers, ambiguous covers, similar question numbers across sets, correctly handled incomplete indexing, simultaneous break and tutor events, recovery after reboot, no duplicate writes, unseen retest scoring, data restore and offline guardian recovery. Run both a calculation question and an answer-presentation question from upload through both notebooks. Check that the Notes copy text matches its chapter entry. Run a new question on the same concept and verify the count increases without creating a duplicate entry. Replaying the same source or request must preserve the count. Reopen ChatGPT and confirm that the tutor can continue from the chapter's saved note. Verify that revision displays uncovered topics alongside the saved concepts, and an unseen timed mock remains independent.

One-time configuration needs the registered language and electives, Oswaal editions when identifiable, Windows edition and build, ChatGPT Desktop account eligibility and the authorized guardian's recovery configuration. A corrected school answer sheet can calibrate feedback when available.
