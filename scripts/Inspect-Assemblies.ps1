param(
    [Parameter(Mandatory = $true)][string]$GameDir,
    [string]$OutputDir
)
$ErrorActionPreference = 'Stop'
if (!$OutputDir) { $OutputDir = Join-Path $PSScriptRoot '../artifacts/investigation' }
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
# Cecil reads metadata and IL without executing the inspected assemblies.
Add-Type -Path (Join-Path $GameDir 'BepInEx/core/Mono.Cecil.dll')
$resolver = New-Object Mono.Cecil.DefaultAssemblyResolver
foreach ($directory in 'BepInEx/core', 'BepInEx/interop', 'BepInEx/plugins') {
    $resolver.AddSearchDirectory((Join-Path $GameDir $directory))
}
$readerParameters = New-Object Mono.Cecil.ReaderParameters
$readerParameters.AssemblyResolver = $resolver
function Get-AllTypes($Types) {
    foreach ($type in $Types) {
        $type
        Get-AllTypes $type.NestedTypes
    }
}
$pluginFiles = @(Get-ChildItem (Join-Path $GameDir 'BepInEx/plugins') -Filter *.dll -Recurse -Force)
$inventory = foreach ($file in $pluginFiles) {
    $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName, $readerParameters)
    try {
        $types = @(Get-AllTypes $assembly.MainModule.Types)
        $plugins = foreach ($type in $types) {
            foreach ($attribute in $type.CustomAttributes) {
                if ($attribute.AttributeType.Name -eq 'BepInPlugin') {
                    [pscustomobject]@{
                        Type = $type.FullName
                        Metadata = @($attribute.ConstructorArguments | ForEach-Object { [string]$_.Value })
                        Dependencies = @($type.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'BepInDependency'} | ForEach-Object { @($_.ConstructorArguments | ForEach-Object { [string]$_.Value }) -join ' | ' })
                    }
                }
            }
        }
        $calls = foreach ($type in $types) {
            foreach ($method in $type.Methods) {
                foreach ($attribute in $method.CustomAttributes) {
                    if ($attribute.AttributeType.FullName -match 'Harmony') {
                        'ATTRIBUTE ' + $method.FullName + ' | ' + (($attribute.ConstructorArguments | ForEach-Object { [string]$_.Value }) -join ' | ')
                    }
                }
                foreach ($attribute in $type.CustomAttributes) {
                    if ($attribute.AttributeType.FullName -match 'Harmony') {
                        'TYPE ATTRIBUTE ' + $type.FullName + ' | ' + (($attribute.ConstructorArguments | ForEach-Object { [string]$_.Value }) -join ' | ')
                    }
                }
                if (!$method.HasBody) { continue }
                foreach ($instruction in $method.Body.Instructions) {
                    if ($instruction.OpCode.Name -in @('call','callvirt','newobj','ldstr','ldtoken')) {
                        $method.FullName + ' | ' + $instruction.OpCode.Name + ' | ' + [string]$instruction.Operand
                    }
                }
            }
        }
        $calls | Set-Content (Join-Path $OutputDir ($file.BaseName + '.calls.txt')) -Encoding UTF8
        [pscustomobject]@{
            File = $file.FullName.Substring($GameDir.TrimEnd('\','/').Length + 1)
            Assembly = $assembly.Name.FullName
            TargetFramework = @($assembly.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'TargetFrameworkAttribute'} | ForEach-Object { $_.ConstructorArguments[0].Value })
            Plugins = @($plugins)
            References = @($assembly.MainModule.AssemblyReferences | ForEach-Object {$_.FullName})
            Sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        }
    } finally { $assembly.Dispose() }
}
$inventory | ConvertTo-Json -Depth 8 | Set-Content (Join-Path $OutputDir 'plugins.json') -Encoding UTF8
$assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'BepInEx/interop/Assembly-CSharp.dll'))
try {
    $types = @(Get-AllTypes $assembly.MainModule.Types)
    $types.FullName | Set-Content (Join-Path $OutputDir 'game-types.txt') -Encoding UTF8
    $signatures = foreach ($type in $types) {
        if ($type.FullName -notmatch 'Cart|ItemQuantity|ProductSO|WeightedProduct|Rack|BoxData|BoxSO|Purchas|LocalMarket|WholeSale|InventoryManager|IDManager|SaveManager|MoneyManager|Scanner|PlayerInteraction|Delivery|ProductViewer|DayCycle|UIManager|HUD|Canvas|Localization|ProductCategory') { continue }
        'TYPE ' + $type.FullName + ' : ' + $type.BaseType
        $type.Properties | ForEach-Object {' PROPERTY ' + $_.FullName}
        $type.Events | ForEach-Object {' EVENT ' + $_.FullName}
        $type.Methods | Where-Object {$_.Name -notmatch '^get_|^set_|^\.c'} | ForEach-Object {
            ' METHOD ' + $_.FullName + ' [' + (($_.Parameters | ForEach-Object {$_.Name}) -join ', ') + ']'
        }
    }
    $signatures | Set-Content (Join-Path $OutputDir 'game-signatures.txt') -Encoding UTF8
} finally { $assembly.Dispose() }
Write-Output "Metadata saved to $OutputDir"
