# Windows architecture

## Baseline decisions

- Use Windows 11 Home, C# on .NET 10 LTS, WPF Fluent, MVVM with CommunityToolkit.Mvvm and Microsoft.Data.Sqlite. Pin SDK and packages during initialization. Validate the installed Windows build and selected dependency versions on the laptop.
- Use a per-user local broker on the student standard Windows account and a separate stdio MCP executable. The Companion and MCP executable call the service using local named pipes. The service is the sole SQLite owner.
- Use one solution with feature folders and explicit project references. Introduce new processes only for installation, privilege or integration boundaries.

```text
ICSE.Companion.sln
global.json
Directory.Build.props
Directory.Packages.props
src/
  Companion.Desktop/        App shell, Themes, Features/{Onboarding,Now,Progress,Revision,Next,Mistakes,Calendar,Mocks,Guardian}
  Companion.Domain/         Sessions, Papers, Curriculum, Attempts, Revision, Mocks
  Companion.Application/    Commands, Queries, authorization policies, repository ports
  Companion.Contracts/      DTOs, protocol versions, JSON schemas
  Companion.Infrastructure/ Sqlite/{Migrations,Repositories,Queries}, Clock, Backups, Windows
  Companion.Service/        Per-user broker, IPC endpoints, snapshots/events
  Companion.Mcp/            Stdio host, tool bindings, pipe client
tests/
  Companion.Domain.Tests/
  Companion.Integration.Tests/
  Companion.Contract.Tests/
  Companion.Desktop.Tests/
packaging/                  Windows installer and policy fixtures
docs/
```

Domain has no outer dependencies. Application depends on Domain and defines persistence ports. Infrastructure implements ports. Service composes Application and Infrastructure. Desktop and MCP reference Contracts and use IPC. Develop with the same service contracts and an isolated fixture DB; the broker uses the student account's local profile by default.

## Runtime

```mermaid
flowchart LR
    ChatGPT["ChatGPT Desktop"] <-->|stdio| MCP["MCP adapter"]
    MCP <-->|named pipe| Svc["Per-user broker"]
    UI["WPF Companion"] <-->|named pipe| Svc
    Svc --> DB[("SQLite")]
    Svc --> Vault["Guardian mock assets and backup storage"]
```

Run the broker, WPF app and stdio adapter as the current standard Windows user. Scope the local pipe to the current user and one data profile. Keep production and diagnostic endpoints separate. Study and Mock are app modes. Guardian operations require app-level authorization when implemented. Same-account programs and files remain under that Windows user's control. Use a printed unseen paper or keep digital papers and answer keys in a guardian-owned location until submission. No Windows kiosk policy is required.

The foundation polls an atomic, revisioned snapshot. When subscriptions are implemented, publish invalidations after commit and reload on gaps. Keep UI navigation and timers responsive off the WPF UI thread. Use UTC for persisted instants, monotonic elapsed calculations during a live process, and Asia/Kolkata for exam display. Capture OS lock/suspend and persist checkpoints with a bounded heartbeat so a crash can close an open interval conservatively. A saved active session enters paused on crash recovery.

Microsoft documents WPF Fluent theme and system accent support, and Windows Mica/Acrylic fallback behavior. [WPF Fluent](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net90) · [Windows materials](https://learn.microsoft.com/en-us/windows/apps/develop/ui/materials)
