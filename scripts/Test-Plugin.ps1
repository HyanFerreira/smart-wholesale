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
    $pluginType=$plugin.MainModule.Types | Where-Object FullName -eq 'SmartWholesale.Plugin'
    $load=$pluginType.Methods | Where-Object Name -eq 'Load'
    $setting=@($load.Body.Instructions | Where-Object { $_.OpCode.Name -eq 'ldstr' -and $_.Operand -eq 'PhysicalPurchases' })
    if ($setting.Count -ne 1) { throw 'Synchronization setting binding missing/ambiguous.' }
    $position=$load.Body.Instructions.IndexOf($setting[0])
    if ($load.Body.Instructions[$position-1].Operand -ne 'Synchronization' -or $load.Body.Instructions[$position+1].OpCode.Name -ne 'ldc.i4.0') { throw 'PhysicalPurchases default must be false.' }
    if ($load.Body.Instructions.Operand.Name -notcontains 'add_SettingChanged') { throw 'Setting change cancellation handler missing.' }
    $runtime=$plugin.MainModule.Types | Where-Object FullName -eq 'SmartWholesale.WholesaleSyncRuntime'
    foreach ($name in 'EnterLocked','ExitLocked','TickLocked') {
        $method=$runtime.Methods | Where-Object Name -eq $name
        if (@($method.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.FullName -eq 'SmartWholesale.WholesaleSyncConfiguration' -and $_.Operand.Name -eq 'Allow' }).Count -ne 1) { throw "Configuration guard missing: $name" }
    }
    $change=$runtime.Methods | Where-Object Name -eq 'ConfigurationChanged'
    if ($change.Body.Instructions.Operand.Name -notcontains 'RequestCancellation' -or
        @($change.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.DeclaringType.FullName -eq 'System.Threading.Monitor' }).Count -ne 0) { throw 'SettingChanged must invalidate without waiting for runtime Gate.' }
    $stop=$runtime.Methods | Where-Object Name -eq 'Stop'
    $names=@($stop.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] } | ForEach-Object {$_.Operand.Name})
    if ($names.IndexOf('RequestCancellation') -lt 0 -or $names.IndexOf('RequestCancellation') -gt $names.IndexOf('Enter')) { throw 'Stop must request cancellation before runtime lock.' }
    $core=$plugin.MainModule.Types | Where-Object FullName -eq 'SmartWholesale.WholesaleSyncCore'
    $flush=$core.Methods | Where-Object Name -eq 'Flush'
    if ($flush.Body.Instructions.Operand.Name -notcontains 'TryBeginDispatch') { throw 'Dispatch generation validation missing.' }
    if ([string]$plugin.Name.Version -ne [string]$project.Project.PropertyGroup.AssemblyVersion) { throw 'Assembly version mismatch.' }
    Write-Output 'PASS default=false, configuration guards, nonblocking cancellation callback, Stop invalidation before lock and final dispatch generation validation.'
    $hud=$plugin.MainModule.Types | Where-Object FullName -eq 'SmartWholesale.HudBehaviour'
    $gate=$hud.Methods | Where-Object Name -eq 'GameplayAllowed'
    $gateCalls=@($gate.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] } | ForEach-Object { $_.Operand.Name })
    if ($gateCalls -notcontains 'get_CurrentObject' -or $gateCalls -notcontains 'get_activeInHierarchy' -or
        $gateCalls -notcontains 'IsHoldingItem') { throw 'Held item gate must check native object activity.' }
    $update=$hud.Methods | Where-Object Name -eq 'Update'
    $updateCalls=@($update.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] } | ForEach-Object { $_.Operand.Name })
    foreach ($required in 'get_mouseScrollDelta','get_currentSelectedGameObject','CanScroll','Scroll','GameplayAllowed') {
        if ($updateCalls -notcontains $required) { throw "HUD scroll input guard missing: $required" }
    }
    # Preference is separate from the context gate; native UI sampling cannot write it.
    foreach ($method in $hud.Methods | Where-Object Name -ne 'Update') {
        if (@($method.Body.Instructions | Where-Object { $_.OpCode.Name -eq 'stfld' -and $_.Operand.Name -eq '_userVisible' }).Count -ne 0) {
            throw "Context/lifecycle overwrites manual visibility: $method"
        }
    }
    foreach ($type in $plugin.MainModule.Types | Where-Object Name -in 'HudScroll','HudVisibility','HudLayout') {
        foreach ($method in $type.Methods | Where-Object HasBody) {
            foreach ($instruction in $method.Body.Instructions) {
                $operand=$instruction.Operand
                if ($operand -is [Mono.Cecil.MemberReference] -and
                    ($operand.DeclaringType.FullName -match 'CartSnapshot|CartReader|Warehouse|WholesaleSync' -or
                     $operand.DeclaringType.Scope.Name -in 'Assembly-CSharp','PhotonUnityNetworking')) {
                    throw "Visual rules access cart/warehouse/synchronization: $operand"
                }
            }
        }
    }
    Write-Output 'PASS HUD active-object gate, guarded wheel input, separate preference and data-independent visual rules.'
    $nativeReductions = 0
    foreach ($type in Get-Types $plugin.MainModule.Types) {
        if ($type.CustomAttributes.AttributeType.Name -contains 'BepInDependency') {
            throw 'Unexpected hard dependency on another plugin.'
        }
        foreach ($method in $type.Methods) {
            if ($method.IsPInvokeImpl) { throw "Unexpected PInvoke: $method" }
            if ($type.FullName -eq 'SmartWholesale.WholesaleSyncHooks') {
                if (!$method.IsStatic -or $method.ReturnType.FullName -ne 'System.Void') { throw "Hook changes original flow: $method" }
                foreach ($parameter in $method.Parameters) {
                    if ($parameter.ParameterType.IsByReference -and ($parameter.Name -ne '__state' -or !$parameter.IsOut)) { throw "Mutable hook argument: $parameter" }
                    if ($parameter.Name -in '__args','__exception') { throw "Unsafe hook argument: $parameter" }
                }
            }
            if (!$method.HasBody) { continue }
            foreach ($instruction in $method.Body.Instructions) {
                $operand = $instruction.Operand
                if ($operand -is [Mono.Cecil.FieldReference] -and $instruction.OpCode.Name -match '^st' -and $operand.DeclaringType.Scope.Name -in 'Assembly-CSharp','PhotonUnityNetworking') { throw "Native field write: $operand" }
                if ($operand -isnot [Mono.Cecil.MethodReference]) { continue }
                if ($operand.DeclaringType.Scope.Name -eq '0Harmony' -and $type.FullName -notmatch '^SmartWholesale\.WholesaleSyncRuntime') { throw 'Harmony outside synchronization lifecycle.' }
                if ($operand.DeclaringType.FullName -eq 'HarmonyLib.Harmony' -and $operand.Name -eq 'Patch') {
                    $position=$method.Body.Instructions.IndexOf($instruction)
                    if ($position -lt 3 -or @($method.Body.Instructions[($position-3)..($position-1)] | Where-Object { $_.OpCode.Name -ne 'ldnull' }).Count -ne 0) { throw 'Transpiler/finalizer/IL manipulator must be null.' }
                }
                if ($operand.DeclaringType.FullName -eq 'HarmonyLib.Harmony' -and $operand.Name -eq '.ctor') {
                    $position=$method.Body.Instructions.IndexOf($instruction)
                    if ($position -lt 1 -or [string]$method.Body.Instructions[$position-1].Operand -ne 'smartwholesale.sync.localmarket.v040') { throw 'Unexpected Harmony owner.' }
                }
                if ($operand.Name -in 'UnpatchAll','ReversePatch') { throw 'Unsafe patch removal/API.' }
                if ($operand.DeclaringType.FullName -eq 'System.IO.File' -and $operand.Name -ne 'OpenRead') { throw 'Unexpected file mutation/API.' }
                if ($operand.DeclaringType.Scope.Name -ne 'Assembly-CSharp') { continue }
                if ($operand.Name -eq 'ReduceCart') {
                    if ($type.FullName -ne 'SmartWholesale.WholesaleSyncNative' -or $method.Name -ne 'Reduce') { throw 'Reduction outside unique executor.' }
                    $nativeReductions++
                    continue
                }
                $readOnlyMethods = @('GetAllProductBoxCountInCart', 'ProductSO', 'LocalizedProductName',
                    'GetSlotBoxCapacity', 'GetAllRackslotsWithLabel')
                if ($operand.Name -notmatch '^get_' -and $operand.Name -notin $readOnlyMethods) {
                    throw "Unexpected game mutation/call: $operand"
                }
                if ($type.FullName -eq 'SmartWholesale.WholesaleSyncNative' -and $operand.Name -in 'get_CachedMoney','get_UID','get_CartData') { throw "Unsafe computed synchronization getter: $operand" }
                if ($type.FullName -eq 'SmartWholesale.WholesaleSyncNative' -and $operand.DeclaringType.FullName -eq 'MoneyManager' -and $operand.Name -eq 'get_Money') { throw 'Use existing Progression.Money field, not MoneyManager.Money.' }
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
    if ($nativeReductions -ne 1) { throw "Expected one native reduction call site, got $nativeReductions" }
    $manifest = @(
        'PlayerInteraction|Interact|System.Boolean,System.Boolean',
        'PurchasableProduct|HoldingInteract|',
        'PurchasableProduct|Purchase|IPurchaser',
        'PurchasableProduct|CanBePurchased|IPurchaser',
        'PlayerPurchaser|Spend|System.Single',
        'PlayerPurchaser|ApplyTransaction|System.Single',
        'MoneyManager|MoneyTransition|System.Single,MoneyManager/TransitionType,System.Boolean',
        'BoxGenerator|SpawnBoxLocalMarket|ProductSO,UnityEngine.Vector3,UnityEngine.Quaternion',
        'CartManager|AddCart|ItemQuantity,SalesType',
        'CartManager|ReduceCart|ItemQuantity,SalesType',
        'CartManager|SyncCartData_RPC|System.String',
        'CartManager|Initialize|',
        'SaveManager|Clear|',
        'SaveManager|ApplySaveData|'
    )
    foreach ($name in 'TryAddProduct','AddProduct','AddProductNetwork','ReduceProduct','ReduceProductNetwork','RemoveProduct','RemoveProductNetwork') { $manifest += "MarketShoppingCart|$name|ItemQuantity,SalesType" }
    foreach ($name in 'Purchase','PurchaseNetwork') { $manifest += "MarketShoppingCart|$name|System.Boolean" }
    foreach ($name in 'OnItemCountChangedByButtons','OnItemCountChangedByButtonsNetwork','SetItemCountNetwork') { $manifest += "MarketShoppingCart|$name|System.Int32,System.Int32"; $manifest += "CartItem|$name|System.Int32" }
    $manifest += 'MarketShoppingCart|RemoveDisabledProductFromCart|System.Int32','MarketShoppingCart|CleanCart|','CartItem|RemoveProductFromCart|','CartItem|OnItemCountChangedSingle|System.String','CartItem|OnItemCountChangedByInput|System.String'
    foreach ($entry in $manifest) {
        $parts = $entry.Split('|')
        $owner = $game.MainModule.Types | Where-Object FullName -eq $parts[0]
        $matches = @($owner.Methods | Where-Object { $_.Name -eq $parts[1] -and [string]::Join(',', @($_.Parameters | ForEach-Object { $_.ParameterType.FullName })) -eq $parts[2] })
        if ($matches.Count -ne 1) { throw "Native hook signature mismatch: $entry" }
    }
    foreach ($entry in @('SaveManager|get_Progression','SaveManager/ProgressionContainer|get_Money','BoxData|get_m_UID')) {
        $parts=$entry.Split('|')
        $owner=Get-Types $game.MainModule.Types | Where-Object FullName -eq $parts[0]
        $getter=$owner.Methods | Where-Object Name -eq $parts[1]
        if (!$getter.HasBody -or $getter.Body.Instructions.Operand.Name -notcontains 'il2cpp_field_get_offset' -or $getter.Body.Instructions.Operand.Name -contains 'il2cpp_runtime_invoke') { throw "Field-only read not proven: $entry" }
    }
    Write-Output "PASS $($manifest.Count) exact native hook signatures and raw balance/UID field accessors (static verification only)."
    Write-Output 'PASS unique native reduction executor, read-only HUD/warehouse, hook argument contracts, singleton families and no hard mod dependencies.'
} finally {
    $plugin.Dispose()
    $game.Dispose()
}
