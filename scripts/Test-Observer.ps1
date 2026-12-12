param(
    [Parameter(Mandatory=$true)][string]$GameDir,
    [string]$PluginPath='src/SmartWholesale.Observer/bin/Release/net6.0/SmartWholesale.Observer.dll'
)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $GameDir 'BepInEx/core/Mono.Cecil.dll')
function AllTypes($items) { foreach($t in $items) { $t; AllTypes $t.NestedTypes } }
$game=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GameDir 'BepInEx/interop/Assembly-CSharp.dll'))
$plugin=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $PluginPath).Path)
try {
    $types=@(AllTypes $plugin.MainModule.Types)
    $metadata=@($types | ForEach-Object { $_.CustomAttributes | Where-Object {$_.AttributeType.Name -eq 'BepInPlugin'} })
    if($metadata.Count -ne 1) {throw 'Expected one plugin identity'}
    $guid=[string]$metadata[0].ConstructorArguments[0].Value
    if($guid -ne 'smartwholesale.observer.phase051' -or [string]$metadata[0].ConstructorArguments[2].Value -ne '0.1.0') {throw 'Unexpected observer identity'}
    foreach($file in Get-ChildItem -LiteralPath (Join-Path $GameDir 'BepInEx/plugins') -Filter '*.dll' -File -Recurse -Force) {
        $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)
        try { foreach($t in AllTypes $a.MainModule.Types) {foreach($attribute in $t.CustomAttributes) {
            if($attribute.AttributeType.Name -eq 'BepInPlugin' -and [string]$attribute.ConstructorArguments[0].Value -eq $guid) {throw "GUID collision in $($file.Name)"}
        }}} finally {$a.Dispose()}
    }
    $allowedRefs=@('System.Runtime','System.Collections','System.Linq','System.Threading','System.Diagnostics.TraceSource',
        'System.Diagnostics.StackTrace','System.Diagnostics.Debug','System.Diagnostics.Process','System.Console',
        'System.Diagnostics.Tools','System.Reflection','System.Threading.Thread','BepInEx.Core','BepInEx.Unity.IL2CPP',
        'Il2CppInterop.Runtime','0Harmony','Assembly-CSharp','PhotonUnityNetworking','PhotonRealtime','Il2Cppmscorlib','UnityEngine.CoreModule')
    foreach($reference in $plugin.MainModule.AssemblyReferences) {
        if($reference.Name -notin $allowedRefs) {throw "Unexpected reference: $($reference.Name)"}
    }
    foreach($t in $types) {
        if($t.CustomAttributes.AttributeType.Name -contains 'BepInDependency') {throw 'Unexpected mod dependency'}
        foreach($m in $t.Methods) {
            if($m.IsPInvokeImpl) {throw 'Unexpected PInvoke'}
            if($t.FullName -eq 'SmartWholesale.Observer.Hooks') {
                if(!$m.IsStatic -or $m.ReturnType.FullName -ne 'System.Void') {throw "Hook can alter flow: $m"}
                foreach($p in $m.Parameters) {
                    if($p.ParameterType.IsByReference -and ($p.Name -ne '__state' -or !$p.IsOut)) {throw "Hook has mutable native parameter: $m / $p"}
                    if($p.Name -in '__args','__exception') {throw "Forbidden hook parameter: $p"}
                }
            }
            if(!$m.HasBody) {continue}
            $instructions=$m.Body.Instructions
            for($index=0;$index -lt $instructions.Count;$index++) {
                $i=$instructions[$index]
                $operand=$i.Operand
                if($operand -is [Mono.Cecil.FieldReference] -and $i.OpCode.Name -match '^st' -and $operand.DeclaringType.Scope.Name -in 'Assembly-CSharp','PhotonUnityNetworking','PhotonRealtime') {throw "Native field write: $operand"}
                if($operand -is [Mono.Cecil.FieldReference] -and $i.OpCode.Name -match '^st' -and $operand.DeclaringType.FullName -eq 'HarmonyLib.HarmonyMethod' -and $operand.Name -in 'priority','before','after') {throw 'Unexpected patch ordering write'}
                if($operand -isnot [Mono.Cecil.MethodReference]) {continue}
                if($operand.DeclaringType.FullName -eq 'HarmonyLib.Harmony' -and $operand.Name -eq 'Patch') {
                    if($index -lt 3 -or @($instructions[($index-3)..($index-1)] | Where-Object {$_.OpCode.Name -ne 'ldnull'}).Count -ne 0) {throw 'Transpiler/finalizer/IL manipulator must be null'}
                }
                if($operand.DeclaringType.FullName -eq 'HarmonyLib.Harmony' -and ($operand.Name -eq 'Unpatch' -or $operand.Name -eq '.ctor')) {
                    if($index -lt 1 -or [string]$instructions[$index-1].Operand -ne $guid) {throw 'Harmony creation/removal is not restricted to observer owner'}
                }
                if($operand.Name -in 'UnpatchAll','ReversePatch' -or $operand.Name -match '^set_(priority|before|after)$') {throw "Forbidden patch API: $operand"}
                if($operand.DeclaringType.FullName -match '^System.Reflection\.' -and $operand.Name -eq 'Invoke') {throw 'Unexpected reflected invocation'}
                if($operand.DeclaringType.Scope.Name -eq 'Assembly-CSharp') {
                    if($operand.Name -notmatch '^get_') {throw "Artificial game method call: $operand"}
                    if($operand.Name -notin 'get_Instance','get_HasInstance','get_FirstItemID') {
                        $definition=$game.MainModule.Types | Where-Object FullName -eq $operand.DeclaringType.FullName
                        $getter=$definition.Methods | Where-Object Name -eq $operand.Name | Select-Object -First 1
                        if(!$getter -or !$getter.HasBody -or $getter.Body.Instructions.Operand.Name -notcontains 'il2cpp_field_get_offset') {throw "Unproven game getter: $operand"}
                    }
                }
                if($operand.DeclaringType.Scope.Name -in 'PhotonUnityNetworking','PhotonRealtime' -and $operand.Name -match '^set_') {throw "Network write: $operand"}
            }
        }
    }
    # Independently check the exact signatures prepared by Targets.All; no target is invoked.
    $manifest=@(
        @('PurchasableProduct','CanBePurchased','IPurchaser','System.Boolean'),
        @('PurchasableProduct','Purchase','IPurchaser','System.Void'),
        @('BoxGenerator','SpawnBoxLocalMarket','ProductSO,UnityEngine.Vector3,UnityEngine.Quaternion','Box'),
        @('PlayerPurchaser','Spend','System.Single','System.Void'),
        @('PlayerPurchaser','ApplyTransaction','System.Single','System.Void'),
        @('PlayerPurchaser','RequestPurhcase_RPC','System.Single','System.Void'),
        @('NetworkBox','Setup_Broadcast','System.Int32,System.Boolean','System.Void'),
        @('PlayerInteraction','Interact','System.Boolean,System.Boolean','System.Void'),
        @('CartManager','AddCart','ItemQuantity,SalesType','System.Void'),
        @('CartManager','ReduceCart','ItemQuantity,SalesType','System.Void'),
        @('MarketShoppingCart','ReduceProduct','ItemQuantity,SalesType','System.Void'),
        @('MarketShoppingCart','ReduceProductNetwork','ItemQuantity,SalesType','System.Void'),
        @('MarketShoppingCart','RemoveProduct','ItemQuantity,SalesType','System.Void'),
        @('MarketShoppingCart','RemoveProductNetwork','ItemQuantity,SalesType','System.Void'),
        @('MarketShoppingCart','SetItemCountNetwork','System.Int32,System.Int32','System.Void'),
        @('MarketShoppingCart','Purchase','System.Boolean','System.Void'),
        @('MarketShoppingCart','CleanCart','','System.Void'),
        @('CartManager','SyncCartData_RPC','System.String','System.Void'),
        @('CartManager','Initialize','','System.Void'),
        @('SaveManager','Clear','','System.Void'),
        @('SaveManager','ApplySaveData','','System.Void')
    )
    foreach($entry in $manifest) {
        $nativeType=$game.MainModule.Types | Where-Object FullName -eq $entry[0]
        $method=@($nativeType.Methods | Where-Object { $_.Name -eq $entry[1] -and ($_.Parameters.ParameterType.FullName -join ',') -eq $entry[2] -and $_.ReturnType.FullName -eq $entry[3] })
        if($method.Count -ne 1) {throw "Native signature missing/ambiguous: $($entry -join ' / ')"}
    }
    $hooks=($types | Where-Object FullName -eq 'SmartWholesale.Observer.Hooks').Methods
    $runtime=$types | Where-Object FullName -eq 'SmartWholesale.Observer.ObserverRuntime'
    foreach($name in 'Enter','Exit','Notice') {
        $method=$runtime.Methods | Where-Object Name -eq $name
        if(!$method.Body.ExceptionHandlers -or $method.Body.ExceptionHandlers.HandlerType -notcontains 'Catch') {throw "Missing observer error boundary: $name"}
    }
    $project=[xml](Get-Content (Join-Path $PSScriptRoot '../src/SmartWholesale.Observer/SmartWholesale.Observer.csproj') -Raw)
    if($project.Project.ItemGroup.PackageReference) {throw 'Unexpected package dependency'}
    foreach($reference in $project.Project.ItemGroup.Reference) {if($reference.Private -ne 'false') {throw 'Reference would copy a library'}}
    Write-Output "PASS $($manifest.Count) native signatures; GUID unique; local references; hooks void/read-only; no artificial game calls, setters, PInvoke or global unpatch."
    Write-Output 'LIMIT: metadata/IL validation does not execute native detours or prove runtime compatibility.'
} finally {$plugin.Dispose();$game.Dispose()}
