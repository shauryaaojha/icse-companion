# ICSE Companion

Windows 11 Home desktop study companion. See the [build documentation](docs/README.md), [Windows Home architecture decision](docs/windows-home.md) and [phase plan](docs/build-phases.md).

## Install on Windows Home

Use the self-contained Windows x64 installer in the release artifacts. See [install and recovery](docs/installation.md) for the Start menu workflow, upgrade and backup restore.

## Run locally

Use the SDK in [global.json](global.json). If the SDK is installed per-user at the path used on this laptop, add it to PATH in the current PowerShell session.

```powershell
$env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'ICSECompanionDev/dotnet'
$env:Path = "$env:DOTNET_ROOT;$env:Path"
dotnet restore ICSE.Companion.sln --locked-mode
dotnet build ICSE.Companion.sln --no-restore --warnaserror
```

Start the Home broker in one terminal and the desktop app in a second. Use the same SDK environment and Windows user in both.

```powershell
dotnet run --project src/Companion.Service --no-build -- --local
```

```powershell
dotnet run --project src/Companion.Desktop --no-build
```

Complete Setup to import registered subjects into SQLite. The Now, Progress and Next screens refresh the local snapshot automatically. Once a paper session has started, Now shows active or break time and offers Break, Pause, Resume and Finish. The default profile is `%LOCALAPPDATA%\ICSECompanion\Development`. Set `ICSE_COMPANION_DEV_PROFILE` to the same absolute scratch directory in both terminals to isolate test data. Close the app and stop the broker with Ctrl+C before switching profiles.

## MCP fixture

For MCP protocol diagnostics, run the broker with `--fixture` and point a local stdio MCP test client at the built `Companion.Mcp.exe` with argument `--fixture`. The fixture tools `fixture_status` and `fixture_write_receipt` use a separate pipe and in-memory data. The write requires a UUID request ID and returns the same revision on retry. Real ChatGPT Desktop installation and production tools are separate milestones.


## MCP study preview

With the Home broker running, launch the built Companion.Mcp executable using
`--local` from a local stdio MCP client. Use the same profile and runtime settings
as the broker. The study preview exposes all nine local tools for context, papers, sessions, progress,
chapter notes, attempts and retests. Reuse request IDs after uncertain
writes and read current context before reissuing a stale command.
Build the Desktop plugin archive with `./packaging/Build-DesktopPlugin.ps1`.
The ZIP includes the self-contained Windows x64 adapter and tutor workflow. It
connects to the running Home broker. The local stdio workflow
has been tested with a protocol client. Installation and write tests in the real
ChatGPT Desktop account remain an eligibility gate.
## Review, calendar and printed mocks

Use Library to add registered chapters and verified exam times in India Standard
Time. Revision displays committed notes, pending chapter matches and handwriting
confirmation. It also links source questions to syllabus topics and merges duplicate concepts while retaining their old names. Mistakes shows stored corrections, and Next lists due retests.
Calendar counts down to the next verified paper. Exam dates come from entries
confirmed by the guardian.

In Mocks, the guardian can configure a passphrase, reserve a printed paper,
record a score after submission and create a verified SQLite backup. Mock timers
continue across restart, and Companion study actions are gated while a mock is
open. Keep the actual paper and answer key with the guardian until needed.