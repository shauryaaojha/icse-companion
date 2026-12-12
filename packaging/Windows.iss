#ifndef ArtifactsDir
  #error ArtifactsDir must point to the release output directory
#endif
#ifndef StagingDir
  #error StagingDir must point to the published application files
#endif
#ifndef BuildVersion
  #define BuildVersion "0.7.1"
#endif

[Setup]
AppId={{C7BA488C-465B-490D-BDD7-92D42E232F4F}
AppName=ICSE Companion
AppVersion={#BuildVersion}
AppPublisher=ICSE Companion
DefaultDirName={localappdata}\Programs\ICSE Companion
DefaultGroupName=ICSE Companion
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
AppMutex=Local\ICSE.Companion.Desktop.Windows
CloseApplications=no
OutputDir={#ArtifactsDir}
OutputBaseFilename=ICSE-Companion-{#BuildVersion}-windows-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Desktop\Companion.Desktop.exe

[Files]
Source: "{#StagingDir}\Desktop\*"; DestDir: "{app}\Desktop"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#StagingDir}\Broker\*"; DestDir: "{app}\Broker"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\ICSE Companion"; Filename: "{app}\Desktop\Companion.Desktop.exe"
Name: "{group}\Restore Companion Backup"; Filename: "{app}\Desktop\Companion.Desktop.exe"; Parameters: "--recover"

[Run]
Filename: "{app}\Desktop\Companion.Desktop.exe"; Description: "Open ICSE Companion"; Flags: nowait postinstall skipifsilent

[Code]
function StopCompanionBroker(): Boolean;
var
  Broker: String;
  ExitCode: Integer;
begin
  Broker := ExpandConstant('{app}\Broker\Companion.Service.exe');
  if not FileExists(Broker) then
  begin
    Result := True;
    exit;
  end;

  Result := Exec(Broker, '--shutdown-local', '', SW_HIDE, ewWaitUntilTerminated, ExitCode) and (ExitCode = 0);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not StopCompanionBroker() then
    Result := 'The Companion broker could not be stopped. Close Companion and retry setup.';
end;

function InitializeUninstall(): Boolean;
begin
  Result := StopCompanionBroker();
  if not Result then
    SuppressibleMsgBox('The Companion broker could not be stopped. Close Companion and retry uninstall.',
      mbError, MB_OK, IDOK);
end;
