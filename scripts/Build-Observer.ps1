param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [ValidateSet('Debug','Release')][string]$Configuration='Release'
)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$sdk=Join-Path $root '.tools/dotnet/dotnet.exe'
if(!(Test-Path -LiteralPath $sdk)) { $sdk='dotnet' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
& $sdk build (Join-Path $root 'src/SmartWholesale.Observer/SmartWholesale.Observer.csproj') -c $Configuration "-p:GameDir=$GameDir"
if($LASTEXITCODE -ne 0) { throw 'Observer build failed; nothing installed.' }
