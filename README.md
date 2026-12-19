# ICSE Companion

[![Windows build](https://github.com/shauryaaojha/icse-companion/actions/workflows/windows.yml/badge.svg)](https://github.com/shauryaaojha/icse-companion/actions/workflows/windows.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![M8ven Score](https://m8ven.ai/badge/mcp/shauryaaojha-icse-companion-j76e3m?v=a0aedc0f5ed6510c2ffb3f364cb36bae)](https://m8ven.ai/mcp/shauryaaojha-icse-companion-j76e3m?s=readme)

A local-first Windows 11 study companion for ICSE Class 10. It tracks sample-paper
practice, revision notes, mistakes, retests and timed mocks in a local SQLite
database, and exposes that data to AI tutors through a Model Context Protocol (MCP)
server.

## Features

- **Study sessions:** start, pause, take a break and resume, with active and break time tracked separately.
- **Revision bank:** chapter-wise concepts linked to source questions and syllabus topics, with duplicate merging.
- **Mistakes and retests:** stored corrections and a list of due retests.
- **Calendar:** countdown to the next exam entry confirmed by the guardian.
- **Printed mocks:** reading and writing timers that survive a restart. Study actions are gated while a mock is open.
- **Guardian controls:** passphrase-protected mock setup, verified backups and offline restore.
- **MCP server:** nine tools for context, papers, sessions, progress, notes, attempts and retests.

## Architecture

```mermaid
flowchart LR
    Client["MCP client"] <-->|stdio| MCP["Companion.Mcp"]
    MCP <-->|named pipe| Broker["Companion.Service"]
    UI["Companion.Desktop (WPF)"] <-->|named pipe| Broker
    Broker --> DB[("SQLite")]
```

The broker owns the database while the app is running. The desktop app and the MCP
server talk to it over a named pipe restricted to the current Windows user. Writes
carry a request ID, so retrying one does not apply it twice.

Built with C#, .NET 10, WPF, CommunityToolkit.Mvvm, Microsoft.Data.Sqlite and the
MCP C# SDK. See [architecture](docs/architecture.md) and the
[MCP and IPC contract](docs/contract.md).

## Status

Working preview for a single student on one PC.

- The MCP workflow has been tested with a protocol client. It has not yet been verified in a real ChatGPT Desktop account.
- The installer is unsigned and must be built locally. There is no published download yet.
- CI checks that Debug and Release builds compile without warnings. There is no automated test suite yet.

## Run locally

Requires Windows 11 and the .NET SDK version in [global.json](global.json). In PowerShell:

```powershell
git clone https://github.com/shauryaaojha/icse-companion.git
cd icse-companion
dotnet restore ICSE.Companion.sln --locked-mode
dotnet build ICSE.Companion.sln --no-restore --warnaserror
```

Start the broker in one terminal:

```powershell
dotnet run --project src/Companion.Service --no-build -- --local
```

Start the desktop app in a second terminal, as the same Windows user:

```powershell
dotnet run --project src/Companion.Desktop --no-build
```

Complete Setup to import the registered subjects. Data is stored in
`%LOCALAPPDATA%\ICSECompanion\Development`. To keep test data separate, set
`ICSE_COMPANION_DEV_PROFILE` to the same absolute scratch directory in both
terminals. Close the app and stop the broker with Ctrl+C before switching profiles.

## Connect an MCP client

With the broker running, configure a local stdio MCP client to launch the built
`Companion.Mcp.exe` with the argument `--local`. Use the same profile settings as the
broker. Reuse the request ID when retrying an uncertain write, and read the current
context again after a stale-state error.

For protocol diagnostics, run both the broker and the MCP server with `--fixture`.
This uses a separate pipe and in-memory data.

## Build the installer and plugin

Install [Inno Setup 6](https://jrsoftware.org/isinfo.php), then run these after the
restore step above:

```powershell
./packaging/Build-WindowsInstaller.ps1
./packaging/Build-DesktopPlugin.ps1
```

Output goes to `artifacts/`. See [install and recovery](docs/installation.md) for
upgrades and backup restore.

## Documentation

Start with the [documentation index](docs/README.md), which covers requirements, the
data model, the UX, build phases and release checks.

## License

[MIT](LICENSE) © 2026 Shaurya Ojha

This is an independent project. It is not affiliated with or endorsed by CISCE.
