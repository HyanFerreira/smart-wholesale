param(
    [Parameter(Mandatory = $true)][string]$GameDir,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$localDotnet = Join-Path $projectRoot '.tools/dotnet/dotnet.exe'
$dotnetCommand = if (Test-Path -LiteralPath $localDotnet) { $localDotnet } else { 'dotnet' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
Push-Location $projectRoot
try {
    & $dotnetCommand build SmartWholesale.sln --configuration $Configuration "-p:GameDir=$GameDir"
    if ($LASTEXITCODE -ne 0) { throw "Build failed: exit code $LASTEXITCODE" }
} finally {
    Pop-Location
}
