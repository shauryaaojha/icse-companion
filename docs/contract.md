# MCP and local IPC contract v1

MCP stdio initializes and negotiates using the SDK; publish tool names with input and output JSON Schemas. Plugin launcher points to the installed adapter. Use stderr for diagnostics and stdout for protocol messages. Local submission documentation requires approved-partner eligibility. Validate the actual installation route and account before promising availability. [MCP transports](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports) · [OpenAI desktop-only plugins](https://developers.openai.com/plugins/deploy/desktop-only)

## Shared wire conventions

IPC uses UTF-8 JSON, length-prefixed frames, 1 MiB frame limit, schema/version checks and a separate subscription connection. Envelope fields are version=1, correlationId, operation and payload. Responses carry correlationId, revision and either data or a typed error. Clients set a deadline and reconnect on disconnect. Bound lists to 100 per page and use opaque cursors. IDs are service-generated opaque strings; timestamps are service-assigned ISO-8601 UTC. Validate inputs with explicit lengths, object shapes and enums. Never accept client-supplied roles, filesystem paths or timestamps for authoritative state. Windows Home uses a per-user broker and app-level Guardian permissions.

All writes require UUID requestId. Session mutations include expectedSessionVersion when targeting a known session; progress edits include expectedProgressVersion when updating an existing row. Reuse the same requestId and identical payload after timeout. In one transaction look up receipt, verify normalized payload hash, authorize, validate versions, update state and store receipt with committed revision. Matching retries return the original data/revision; mismatched reuse returns REQUEST_CONFLICT. If the revision is stale, fetch context before issuing a fresh command. Serialize break and tutor writes; a tutor write received after pause/break with stale version fails and may be reissued only when permitted by current state. Retrying a committed write checks its receipt before version validation, after authorization.

## Tool definitions

Fields marked ? are optional. Outputs below are tool data; successful mutations also return committed revision through the shared response.

| Tool | Input payload (plus write envelope fields) | Output data |
|---|---|---|
| get_study_context | subjectId?, chapterId?, cursor? | profile, current session and versions, paper/question refs, pending correction, retests, relevant notes/mistakes, nextCursor |
| get_chapter_revision | chapterId, cursor? | concepts with note, source counts, variants, handwriting state, last independent result, due reviews, gaps and nextCursor |
| register_paper | subjectId, publisher?, edition?, setLabel?, chosenPaperId?, questionRefs[], pageIssues[], indexingStatus | paperId, dedup outcome, indexed count, indexing status. Ambiguity returns candidate IDs. Reconcile additional pages in bounded batches. |
| start_or_resume_session | paperId, sessionId?, expectedSessionVersion? | sessionId, state, checkpoint, sessionVersion |
| update_question_progress | sessionId, questionId, stage, feedback?, correction?, expectedProgressVersion? | checkpoint, sessionVersion, progressVersion |
| upsert_chapter_concept | subjectId, chapterId?, conceptId?, title?, noteText, sourceQuestionId, variation?, notebookPage? | conceptId or pendingMappingId, sourceAdded, questionCount, paperCount, noteSaveStatus |
| record_attempt | sessionId, questionId?, retestId?, assistance, hintCount, outcome, elapsedMs?, earned?, possible?, rubricSource?, feedback?, mistakes[]? | attemptId, recorded assistance/outcome, sessionVersion |
| set_session_state | sessionId, targetState | state, checkpoint, elapsedActiveMs, intervalStartAt?, sessionVersion |
| schedule_retest | mistakeId, conceptId?, freshReference, suggestedDelayDays? | retestId, dueAt, state |

Question reference includes normalized question/subpart key, optional parent key, source locator, optional marks and compulsory flag. Paper indexing status is partial or confirmed. On conflict return actionable candidate refs with no merge. A pending concept preserves exact proposed text without changing confirmed counts. Resolve pending entries in Guardian/authorized Companion UI.

Session transitions: active → on_break/paused/finished; on_break → active/paused/finished; paused → active/finished; finished is terminal. Non-active sessions reject new attempt and progress commands. Apply any attempt-derived stage/mistake changes together with the attempt transaction. Confirmed notes and exam-answer attempts are separate writes. An independent attempt requires zero hints and no model answer exposure; incomplete evidence yields unscored outcome. Marks are paired with positive denominator and rubric source. Stages are queued, attempting, guided, completed or needs_review. Attempt outcome is correct, partial, incorrect or unscored.

IPC additionally exposes GetSnapshot, SubscribeUpdates, onboarding/configuration, mapping/handwriting, mock lifecycle, backup/restore and guardian overview operations. Enforce role checks per handler. SubscribeUpdates sends revision invalidations only; on cursor gap, restart with snapshot. No reserved mock answers or rubrics on study tools. Use INVALID_INPUT, FORBIDDEN, NOT_FOUND, AMBIGUOUS, STALE_STATE, REQUEST_CONFLICT, TEMPORARY_UNAVAILABLE and UPGRADE_REQUIRED with safe summaries and retryability. Map domain failures to MCP tool errors, and malformed protocol to protocol errors.

Phase 2 implements a synthetic health/read/write diagnostic in a fixture build. Phase 4 publishes schemas for the nine production tools and validates them against the actual Desktop client before production packaging.

## Implemented local tool behavior

The study adapter launches with `--local` and advertises all nine tools with
structured output schemas. A local successful write returns `revision` and
`data`. Tool failures return the application error code and message. The active
question page accepts `afterQuestionId`. Paper registration takes up to 100
question references per call and uses confirmed publisher, edition and label
or `chosenPaperId`. Use dotted question subparts such as `2.a`. Pass the current
session version to `record_attempt` and set `modelAnswerSeen` explicitly.
When a chapter is unknown, a concept save returns `pendingMappingId`.
Canonical notes remain stable and the reply returns their exact saved text.
Pending mapping resolution and syllabus setup belong to the dashboard phase.