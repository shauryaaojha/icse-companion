# Publishes a self-contained Abhyas.exe and wraps it in an Inno Setup installer.
# Usage: powershell -File desktop\packaging\build-installer.ps1 [-Version 2.0.0]
param([string]$Version = "2.0.0")
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path $root "artifacts\stage"
$out = Join-Path $root "artifacts"
if (Test-Path $stage) { Remove-Item -Recurse -Force $stage }

dotnet publish (Join-Path $root "Abhyas.Desktop") -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=$Version -o $stage
if ($LASTEXITCODE -ne 0) { throw "publish failed" }

$iscc = @(
  "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
  "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
  "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 not found. Install it with: winget install JRSoftware.InnoSetup" }

& $iscc "/DStagingDir=$stage" "/DOutDir=$out" "/DBuildVersion=$Version" (Join-Path $PSScriptRoot "Abhyas.iss")
if ($LASTEXITCODE -ne 0) { throw "installer build failed" }
Get-Item (Join-Path $out "Abhyas-$Version-setup.exe")
