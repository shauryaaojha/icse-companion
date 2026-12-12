# ICSE Companion build documentation

Start with the [original product plan](../icse-2027-windows-app-build-plan.md) and [build phases](build-phases.md). This pack is the implementation baseline for a single-student Windows desktop app.

| Document | Use |
|---|---|
| [Product requirements](product.md) | Scope, flows, feature IDs and acceptance |
| [Architecture](architecture.md) | Stack, project layout, boundaries and decisions |
| [Windows Home baseline](windows-home.md) | Target environment and app-level operating model |
| [UX and design system](ux.md) | Onboarding, screen states, Liquid Glass-inspired Fluent UI |
| [SQLite data model](data.md) | Tables, keys, migrations, queries and recovery |
| [MCP and IPC contract](contract.md) | Versioned messages, tools and race behavior |
| [Tutor instructions](tutor.md) | ChatGPT workflow and notebook output |
| [Build phases](build-phases.md) | Ordered tasks, dependencies and phase gates |
| [Verification and release](release.md) | Test matrix, Windows Home installation and restore |
| [Install and recover](installation.md) | Installer, recovery workflow and artifact builds |
| [First-paper pilot](rollout.md) | Account verification and the first study-session acceptance checks |
| [Research and decisions](research.md) | Sources, assumptions and open decisions |

GitHub Spec Kit recommends a constitution, specification, technical plan and executable tasks, with a consistency check before implementation. Here those are supplemented with desktop UX, data and integration specs plus verification and rollout because the app spans Windows accounts, a local database and ChatGPT. [GitHub Spec Kit quickstart](https://github.github.com/spec-kit/quickstart.html)

## Engineering rules

- Trace each change to a product requirement, contract and phase gate. Update affected documentation when behavior changes.
- Keep application rules inside the service and domain. UI and MCP adapters share application commands.
- Use synthetic student data in source control, tests and screenshots. Keep real settings and backups on the authorized device.
- Ship one verified slice at a time. Preserve migration compatibility, retries and recoverable session checkpoints.
- Build with the fixture profile from day one. Production readiness requires a real ChatGPT Desktop and Windows account run.
