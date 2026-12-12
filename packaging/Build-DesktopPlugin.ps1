[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'artifacts'
$staging = Join-Path $out ('plugin-' + [guid]::NewGuid().ToString('N'))
$server = Join-Path $staging 'server'
$skill = Join-Path $staging 'skills/icse-tutor'
$package = Join-Path $out 'icse-companion-desktop-plugin.zip'

New-Item -ItemType Directory -Path $skill -Force | Out-Null
try {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'plugin/plugin.json'),(Join-Path $PSScriptRoot 'plugin/mcp.json') -Destination $staging
    $tutor = Get-Content -LiteralPath (Join-Path $root 'docs/tutor.md') -Raw -Encoding UTF8
    $frontMatter = @(
        '---'
        'name: icse-tutor'
        'description: Work through an ICSE practice paper in ChatGPT and record learning in the Windows Companion.'
        '---'
        ''
    ) -join [Environment]::NewLine
    $instructions = $tutor.Replace('Use this as the implementation source for the plugin tutoring instructions.', '')
    [IO.File]::WriteAllText((Join-Path $skill 'SKILL.md'), $frontMatter + $instructions)

    Push-Location $root
    try {
        & dotnet publish 'src/Companion.Mcp/Companion.Mcp.csproj' --configuration Release --runtime win-x64 --self-contained --output $server -p:RestoreLockedMode=true
        if ($LASTEXITCODE -ne 0) { throw 'Companion.Mcp publish failed.' }
    } finally {
        Pop-Location
    }

    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $package -Force
    Write-Output $package
} finally {
    # Remove only the unique staging directory created by this invocation.
    $resolved = (Resolve-Path -LiteralPath $staging).Path
    $outputRoot = (Resolve-Path -LiteralPath $out).Path
    if ((Split-Path -Parent $resolved) -eq $outputRoot -and (Split-Path -Leaf $resolved) -like 'plugin-*') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
