# Windows 11 Home baseline

This decision supersedes the original plan's Windows 11 Pro, Assigned Access and restricted profile assumptions. Windows 11 Home is the target user environment.

| Area | Home implementation |
|---|---|
| Installation | Run the WPF app and per-user broker under a standard user. Package per-user startup in the release phase. |
| Local data | Store SQLite in the student account's local profile. The broker arbitrates app reads and writes on a same-user named pipe. |
| Study | Open Companion and ChatGPT Desktop using the normal Windows desktop. Companion manages sessions and timers. |
| Mock | Use app-level timed mock and review gates. Use a printed unseen paper, or keep digital resources and answers with the guardian until authorized. Windows Home continues to allow the student to switch apps. |
| Guardian | Guardian settings and recovery will have app-level access controls. Use a separate guardian-held location or Windows account for files that must stay inaccessible to the student. |
| MCP | Keep the development fixture separate. Production adapter will use the Home broker. The ChatGPT Desktop account still needs to pass local plugin installation and write verification. |

## Implemented foundation

The Home broker creates the normalized registration and study tables through embedded SQLite migrations. It imports a completed onboarding draft transactionally with a monotonic sequence and returns a revisioned dashboard snapshot. Now, Progress and Next poll the snapshot, preserve the last received data during a disconnect, and reconnect automatically. Legacy saved drafts are importable as sequence zero. The current schema covers the registration, paper, session and progress foundation; attempts, revision bank, retests, mocks and guardian features follow their own phases.

SQLite uses the default rollback journal for this foundation. The broker serializes requests and owns the database in one process. It takes a validated database backup before upgrading an existing schema. Finish guardian backup/restore and assess WAL alongside production workloads.

