[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$archive = Join-Path $root 'artifacts/icse-companion-desktop-plugin.zip'
if (-not (Test-Path -LiteralPath $archive -PathType Leaf)) {
    throw 'Build the Desktop plugin archive before preparing a pilot.'
}

$pilot = Join-Path $root ('artifacts/desktop-pilot-' + [guid]::NewGuid().ToString('N').Substring(0, 8))
$marketplaceDir = Join-Path $pilot '.agents/plugins'
$pluginDir = Join-Path $pilot 'plugins/icse-companion'

New-Item -ItemType Directory -Path $marketplaceDir,$pluginDir | Out-Null
Expand-Archive -LiteralPath $archive -DestinationPath $pluginDir
$marketplace = @{
    name = 'icse-companion-pilot'
    plugins = @(@{
        name = 'icse-companion'
        source = @{ source = 'local'; path = './plugins/icse-companion' }
        policy = @{ installation = 'AVAILABLE'; authentication = 'ON_INSTALL' }
        category = 'Productivity'
    })
}
$json = ConvertTo-Json -InputObject $marketplace -Depth 6
[IO.File]::WriteAllText((Join-Path $marketplaceDir 'marketplace.json'), $json)
& git init --quiet --initial-branch=main $pilot
if ($LASTEXITCODE -ne 0) { throw 'Could not initialize the pilot workspace.' }

Write-Output $pilot
