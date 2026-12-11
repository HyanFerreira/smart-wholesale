param(
    [Parameter(Mandatory = $true)][string]$GameDir,
    [string]$PluginPath = 'src/SmartWholesale/bin/Release/net6.0/SmartWholesale.dll'
)
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx/core/Mono.Cecil.dll')
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'BepInEx/interop/Assembly-CSharp.dll'))
$plugin = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $PluginPath))
function Get-Types($types) {
    foreach ($type in $types) { $type; Get-Types $type.NestedTypes }
}
try {
    $project = [xml](Get-Content -LiteralPath (Join-Path $PSScriptRoot '../src/SmartWholesale/SmartWholesale.csproj') -Raw)
    $expectedVersion = [string]$project.Project.PropertyGroup.Version
    $metadata = @(Get-Types $plugin.MainModule.Types | ForEach-Object {
        $_.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'BepInPlugin'}
    })
    if ($metadata.Count -ne 1 -or [string]$metadata[0].ConstructorArguments[2].Value -ne $expectedVersion) {
        throw "Plugin metadata version does not match project $expectedVersion; rebuild before validating."
    }
    foreach ($type in Get-Types $plugin.MainModule.Types) {
        if ($type.CustomAttributes.AttributeType.Name -contains 'BepInDependency') {
            throw 'Unexpected hard dependency on another plugin.'
        }
        foreach ($method in $type.Methods) {
            if (!$method.HasBody) { continue }
            foreach ($instruction in $method.Body.Instructions) {
                $operand = $instruction.Operand
                if ($operand -isnot [Mono.Cecil.MethodReference]) { continue }
                if ($operand.DeclaringType.Scope.Name -eq '0Harmony') { throw 'Unexpected Harmony use.' }
                if ($operand.DeclaringType.Scope.Name -ne 'Assembly-CSharp') { continue }
                $readOnlyMethods = @('GetAllProductBoxCountInCart', 'ProductSO', 'LocalizedProductName',
                    'GetSlotBoxCapacity', 'GetAllRackslotsWithLabel')
                if ($operand.Name -notmatch '^get_' -and $operand.Name -notin $readOnlyMethods) {
                    throw "Unexpected game call (read-only contract): $operand"
                }
                $owner = $operand.DeclaringType
                if ($owner -is [Mono.Cecil.GenericInstanceType] -and $owner.ElementType.Name -match '^NoktaSingleton') {
                    $argument = $owner.GenericArguments[0]
                    $nativeType = $game.MainModule.Types | Where-Object FullName -eq $argument.FullName
                    if (!$nativeType -or $nativeType.BaseType.ElementType.FullName -ne $owner.ElementType.FullName) {
                        throw "Wrong native singleton family: $owner; actual base: $($nativeType.BaseType)"
                    }
                }
            }
        }
    }
    Write-Output 'PASS plugin read-only calls, singleton families, no Harmony or hard mod dependencies.'
} finally {
    $plugin.Dispose()
    $game.Dispose()
}
