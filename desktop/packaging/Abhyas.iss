; Abhyas desktop installer. Built by build-installer.ps1; see docs/desktop.md.
#ifndef StagingDir
  #error StagingDir must point to the published app
#endif
#ifndef OutDir
  #error OutDir must point to the output folder
#endif
#ifndef BuildVersion
  #define BuildVersion "2.0.0"
#endif

[Setup]
AppId={{5B8E2D41-7C3A-4E6B-9F0D-A1B2C3D4E5F6}
AppName=Abhyas
AppVersion={#BuildVersion}
AppPublisher=Abhyas
DefaultDirName={localappdata}\Programs\Abhyas
DisableProgramGroupPage=yes
DisableDirPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.19041
; The app holds this mutex while running; setup asks to close it first.
AppMutex=Abhyas.Desktop.SingleInstance
CloseApplications=yes
OutputDir={#OutDir}
OutputBaseFilename=Abhyas-{#BuildVersion}-setup
SetupIconFile=..\Abhyas.Desktop\Assets\abhyas.ico
UninstallDisplayIcon={app}\Abhyas.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

[Files]
Source: "{#StagingDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\Abhyas"; Filename: "{app}\Abhyas.exe"
Name: "{userdesktop}\Abhyas"; Filename: "{app}\Abhyas.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"

[Registry]
; Start at sign-in. The tray menu can turn this off; uninstall removes it.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Abhyas"; ValueData: """{app}\Abhyas.exe"""; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Abhyas.exe"; Description: "Open Abhyas"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Settings and the device token. The study record itself lives in the cloud.
Type: filesandordirs; Name: "{localappdata}\Abhyas"
