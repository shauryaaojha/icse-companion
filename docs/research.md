# Research and architecture decisions

## Documentation baseline

- Spec Kit's constitution, spec, plan and implementation tasks informed the engineering rules, product requirements, technical docs and gated phases. Its consistency check maps to the verification matrix here. [GitHub Spec Kit](https://github.github.com/spec-kit/quickstart.html)
- Record consequential design choices and revisit them when compatibility findings change. [AWS architecture decision records](https://docs.aws.amazon.com/prescriptive-guidance/latest/architectural-decision-records/)
- Use WPF Fluent theme with Windows system materials where supported. Prototype transparency, high contrast and fallback early. [Microsoft WPF Fluent](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net90) · [Windows materials](https://learn.microsoft.com/en-us/windows/apps/develop/ui/materials)
- Use stdio MCP via an installed local adapter and verify Desktop availability directly. OpenAI documents approved-partner access for local submissions. [OpenAI Desktop-only plugins](https://developers.openai.com/plugins/deploy/desktop-only) · [MCP transports](https://modelcontextprotocol.io/specification/2025-11-25/basic/transports)
- Use normalized SQLite with explicit foreign keys and short transactions. Validate the SQLite distribution before enabling WAL on target. [Foreign keys](https://www.sqlite.org/foreignkeys.html) · [SQLite WAL](https://www.sqlite.org/wal.html)

## Decision log

| Decision | Status and reason |
|---|---|
| WPF + Fluent on .NET 10 LTS | Proposed version selection; WPF is in the product source. Keeps Windows-native app and allows modern system theming. |
| Per-user broker + named pipes + SQLite | Windows Home baseline. Companion and MCP share the scoped pipe and the broker owns DB access. Verify standard-user startup on target. |
| Idempotent receipts and revision snapshots | Baseline for retries, ordered breaks and live reconnect. |
| Two stages of MCP | Fixture/eligibility first, production tools after persistence. Direct user-requested dependency ordering. |
| Markdown pack | Chosen to match the existing source and keep docs diffable for agent-assisted coding. |

## Inputs to verify

| Decision input | Owner and gate |
|---|---|
| Registered subjects, language/electives, official exam paper times and personal last paper | Guardian, before real setup |
| Windows edition/build, installer signing route, Home install, app modes and guardian authorization | Implementer and guardian, phases 1–2 and release |
| ChatGPT Desktop build, account eligible installation path and write capability | Implementer, phase 2 and phase 4; real verification pending |
| Oswaal editions, unseen paper selection, mock access and correction sample | Guardian and student, before real rollout |
| Backup destination, retention and offline recovery | Guardian, before policy deployment |

[Source product plan](../icse-2027-windows-app-build-plan.md)
