# Abhyās desk for Windows

The study laptop runs a native C# WPF app (`desktop/Abhyas.Desktop`, .NET 10). It shows
the same screens as the web desk and talks to the same Vercel API, so the guardian
console and the tutor see one record.

## What it adds over the web desk

| Feature | How |
|---|---|
| Starts at sign-in | The installer writes `HKCU\...\Run\Abhyas`. The tray menu's **Start with Windows** turns it on or off. |
| Keeps running | Closing the window hides it to the tray. The heartbeat continues, so the tutor still sees the laptop as online. **Quit** is in the tray menu. |
| Study mode | Pledge, focus, break and proof screens go full screen and stay on top. **Exit full screen** is in the top-right corner. |
| No sleep during study | `SetThreadExecutionState` keeps the PC and display awake while a session is live. |
| Chime | A soft bell when a session starts, a break ends or the session is complete. |
| Offline | The focus and break clocks keep counting locally. Actions wait for the connection; a banner says so. |
| One copy | A second launch brings the running window forward. |
| Closes distractions | From the pledge until a break, every 2 s it force-closes the apps in **Admin → Settings → Apps closed during a session** (default: Brave, Chrome, Edge, Firefox, Opera, Vivaldi, WhatsApp, Telegram, Discord). ChatGPT, Explorer and Abhyas are never closed. Each closing is logged for the guardian. Breaks and the proof screen leave apps alone. |

It closes listed apps but does not block everything: an app not on the list, or one
running as administrator, stays open. The browsers restore their tabs when reopened.
The web desk (`/desk`) cannot close apps.

## Files

| Path | What |
|---|---|
| `Services/ApiClient.cs` | `/api/desk/pair`, `/state`, `/action`. The device token is stored with Windows DPAPI in `%LOCALAPPDATA%\Abhyas\device.bin`. |
| `Services/Platform.cs` | Keep-awake, chime, autostart, QR code, the embedded verses. |
| `ViewModels/MainViewModel.cs` | Polls every 4 s, ticks the clocks every second, picks the screen. |
| `MainWindow.xaml` | All screens. Paper theme for planning, night-desk theme for study. |
| `Themes/` | Design tokens, the same values as `web/src/app/globals.css`. |
| `Content/wisdom.json` | Shlokas, Gita verses and cheers, exported from `web/src/content/wisdom.ts` by `npm run export:desktop`. Re-run it after editing the verses. |
| `packaging/` | Inno Setup script and `build-installer.ps1`. |

Fonts: Fraunces and Tiro Devanagari Sanskrit, both under the SIL Open Font License
(licenses in `Assets/Fonts`).

## Install on the study laptop

1. On the student's laptop, open **https://abhyas-kohl.vercel.app/download** in any
   browser. It downloads `Abhyas-setup.exe`, the latest installer from
   [GitHub Releases](https://github.com/shauryaaojha/icse-companion/releases/latest).
2. Run it. Windows SmartScreen shows "Windows protected your PC" because the installer
   is not code-signed: choose **More info → Run anyway**. It installs for the current
   user, needs no admin rights and no .NET install, and opens the app.
3. In the guardian console, open **Settings → Pair a laptop** and type the 6-digit
   code into the app.

From then on it starts at sign-in and lives in the tray. Uninstall it from Windows
Settings → Apps; that removes the app, the startup entry and the local token. The study
record stays in the cloud.

To publish a new version: bump the version, run
`powershell -File desktop/packaging/build-installer.ps1 -Version x.y.z`, and attach the
setup file to a new GitHub release under the name `Abhyas-setup.exe` so the download
link keeps working. The installed app is replaced in place.

## Test runs

Two environment variables keep a test away from the real setup:

- `ABHYAS_HOME`: a folder for `settings.json` and the token instead of `%LOCALAPPDATA%\Abhyas`.
- `ABHYAS_WINDOWED=1`: never go full screen.

To point the app at a local server, put `{"server":"http://localhost:3000"}` in
`settings.json`, or open **Server** on the pairing screen.
