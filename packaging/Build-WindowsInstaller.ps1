[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '0.7.2',
    [string]$Compiler
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifactRoot = Join-Path $root 'artifacts'
$staging = Join-Path $artifactRoot ('installer-' + [guid]::NewGuid().ToString('N'))

if (-not $Compiler) {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { $Compiler = $command.Source }
    if (-not $Compiler) {
        foreach ($base in @((Join-Path $env:LOCALAPPDATA 'Programs'), ${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
            if (-not $base) { continue }
            $candidate = Join-Path $base 'Inno Setup 6/ISCC.exe'
            if (Test-Path -LiteralPath $candidate) { $Compiler = $candidate; break }
        }
    }
}
if (-not $Compiler) { throw 'Install Inno Setup 6 or supply its ISCC.exe using -Compiler.' }

New-Item -ItemType Directory -Path $staging -Force | Out-Null
Push-Location $root
try {
    foreach ($part in @(@{Project='Desktop'; Folder='Desktop'}, @{Project='Service'; Folder='Broker'})) {
        $name = $part.Project
        & dotnet publish "src/Companion.$name/Companion.$name.csproj" --configuration Release --runtime win-x64 `
            --self-contained --output (Join-Path $staging $part.Folder) "-p:Version=$Version" -p:RestoreLockedMode=true --verbosity quiet
        if ($LASTEXITCODE -ne 0) { throw "Publishing Companion.$name failed." }
    }

    & $Compiler /Q "/DArtifactsDir=$artifactRoot" "/DStagingDir=$staging" "/DBuildVersion=$Version" (Join-Path $PSScriptRoot 'Windows.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Windows installer compile failed.' }

    $installer = Join-Path $artifactRoot "ICSE-Companion-$Version-windows-x64.exe"
    (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash |
        Set-Content -LiteralPath "$installer.sha256" -Encoding Ascii
    Write-Output $installer
} finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $staging).Path
    $output = (Resolve-Path -LiteralPath $artifactRoot).Path
    if ((Split-Path -Parent $resolved) -eq $output -and (Split-Path -Leaf $resolved) -like 'installer-*') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
