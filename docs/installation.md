# Install and recover on Windows 11 Home

## Install

Open the Windows x64 installer from the release artifacts. It installs for the current Windows user under the local Programs folder. The package includes the .NET runtime. Open **ICSE Companion** from Start. The app starts the local broker in the background with the same Windows user. Leave the broker running when using the local MCP adapter. Upgrades stop the old broker before replacing binaries. Close the Companion window first.

The app uses the same profile as the earlier builds under `%LOCALAPPDATA%\ICSECompanion\Development` to preserve existing setup and SQLite data. Uninstall removes the program and Start shortcuts. The study profile and backups stay in the user's local data folder.

## Restore

1. Create a backup in **Mocks → Guardian backup**. Keep a copy in the guardian's chosen storage.
2. Close ICSE Companion. Open **Restore Companion Backup** from Start.
3. Choose a Companion backup and enter the guardian passphrase used in that backup.
4. Confirm the replacement. The recovery window stops the broker, validates and migrates a staging copy, then replaces the live profile. The previous database and setup draft are retained under `Backups`.
5. Close the recovery window and reopen **ICSE Companion**. Check restored subjects, progress and mock history before starting the next paper.

Recovery accepts Companion guardian backups from schema 5 onward up to the schema supported by this build. A guardian backup contains study data and the salted passphrase verifier. Keep it with the guardian.

## Build the artifacts

Install the SDK in [global.json](../global.json) and Inno Setup 6. From the repo root in PowerShell:

```powershell
dotnet restore ICSE.Companion.sln --locked-mode
./packaging/Build-WindowsInstaller.ps1
./packaging/Build-DesktopPlugin.ps1
```

The installer and its SHA-256 digest are written to `artifacts`. The Desktop plugin is a separate ZIP. Its bundled Windows adapter runs with the installed Companion broker. Plugin submission and installation in the intended ChatGPT Desktop account remain separate from app installation. Local MCP submission eligibility is handled through the OpenAI partner process. [Inno Setup per-user mode](https://jrsoftware.org/inno-setup/documentation/topic_setup_privilegesrequired.htm) · [OpenAI Desktop-only plugins](https://developers.openai.com/plugins/deploy/desktop-only)

The current installer is an unsigned local build. Publisher signing, actual ChatGPT Desktop account verification, verified personal exam registration and a real first-paper walkthrough remain release checks.
