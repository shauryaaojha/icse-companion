# Verification, deployment and recovery

## Acceptance matrix

| Case | Requirements | Expected evidence |
|---|---|---|
| Setup restart and real account MCP read/write | R01, R05 | Setup checkpoint survives restart, compatible local plugin route proven, committed revision visible |
| Searchable, scanned and ambiguous PDFs | R02 | Confirm subject/set, flag unreadable pages and ambiguous duplicates; identical question labels in separate sets get separate IDs |
| Calculation with repeated concept | R03, R06 | Notes copy text matches digital note exactly; first link counts once, 4 questions across 3 papers report 4 and 3, replay preserves counts |
| Written answer and photo | R03, R07 | Language and scoring-point correction correct; uncertain evidence leaves marks unset; attempt and note save can retry separately |
| Pause and race | R04, R05 | Concurrent break/tutor write has deterministic committed order; stale command surfaces; sleep, lock and reboot exclude inactive time |
| Reconnect and stale view | R04–R06 | Kill connection after commit and before reply, repeat request, reopen dashboard and chat; recover checkpoint, show missing upload route when needed |
| Concept merge and syllabus | R06 | Confirm pending mapping, merge without losing references, distinct counts valid, uncovered topics displayed |
| Retest and readiness | R07, R08 | Guided results excluded from independent readiness; fresh timed 64/80 appears as 80% of paper with marking source and coverage |
| Mock and roles | R09–R10 | Fixed reading/writing phases persist across restart; pre-submit answer access denied through UI and pipe; review available to authorized principal post-submit |
| Install, policy and restore | R10 | Clean install/upgrade, restart the per-user broker, exercise app permissions, guardian offline recovery and restore reproduce prior data |

Run domain tests for state transitions and ranking, integration tests against real migrated SQLite, contract tests around tools and IPC, WPF smoke tests, and a manual laptop pass at multiple zoom/contrast settings. Keep diagnostics limited to timing, error code, operation and opaque correlation IDs.

## Rollout checklist

1. Verify Windows 11 Home and standard-user startup. Configure guardian recovery and exercise Setup, Study and Mock inside the app on a test profile.
2. Build installer with pinned dependencies, package the per-user broker, verify profile access and smoke-test uninstall/upgrade in a clean Windows environment. Preserve service data during upgrades and standard uninstall; explicit guardian data removal is a separate action.
3. Test ChatGPT browser/external links and real account eligibility. Verify that Mock gates review inside the app. Record how printed papers or guardian-owned resources are kept unseen.
4. Configure real registration, paper dates and resource references with guardian. Verify notebook setup and first paper. Record release build/version, schema version, QA evidence and known blockers.
5. Backup from Guardian, stop/restart service, restore into staging, compare integrity/hash and exercise offline rollback. Keep a recoverable prior build and matching schema backup. In a failed migration preserve original files and refuse normal writes until recovery.

Guardian runbook covers connection diagnostics, local backup and restore. Verify Home behavior and the unseen-mock workflow before real rollout.

## Windows Home release evidence

- Windows x64 per-user setup passed a clean 0.7.0 installation, automatic broker startup, upgrade to 0.7.1, recovery window startup and uninstall. The isolated user profile survived upgrade and uninstall.
- Offline restore rejected an invalid file, a wrong guardian passphrase and a concurrent broker. A schema 7 backup restored into schema 8 with the prior database retained. An interrupted onboarding-draft replacement recovered on broker restart.
- The bundled stdio adapter passed the synthetic study workflow using the same local SQLite contract. Live ChatGPT Desktop installation and write verification, real student setup, and publisher signing are pending.
- Use the [installation and recovery guide](installation.md) for the current commands and guardian recovery workflow.