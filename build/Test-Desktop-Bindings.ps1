param(
    [Parameter(Mandatory = $true)]
    [string]$SteamGameRoot,

    [string]$ModAssemblyPath
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$resolvedGameRoot = [System.IO.Path]::GetFullPath($SteamGameRoot)
$managedPath = Join-Path $resolvedGameRoot "Spaceflight Simulator_Data\Managed"
if (-not (Test-Path -LiteralPath $managedPath)) {
    $nestedRoot = Join-Path $resolvedGameRoot "Spaceflight Simulator Game"
    $nestedManaged = Join-Path $nestedRoot "Spaceflight Simulator_Data\Managed"
    if (Test-Path -LiteralPath $nestedManaged) {
        $resolvedGameRoot = $nestedRoot
        $managedPath = $nestedManaged
    }
}

$cecilPath = Join-Path $managedPath "Mono.Cecil.dll"
$gameAssemblyPath = Join-Path $managedPath "Assembly-CSharp.dll"
$globalManagersPath = Join-Path $resolvedGameRoot `
    "Spaceflight Simulator_Data\globalgamemanagers"
if ([string]::IsNullOrWhiteSpace($ModAssemblyPath)) {
    $modAssemblyPath = Join-Path $projectRoot `
        "dist\FuelTransferManager-v1.0.0\FuelTransferManager.dll"
}
else {
    $modAssemblyPath = [System.IO.Path]::GetFullPath($ModAssemblyPath)
}
foreach ($path in @(
    $cecilPath,
    $gameAssemblyPath,
    $globalManagersPath,
    $modAssemblyPath
)) {
    if (-not (Test-Path -LiteralPath $path)) {
        throw "Required compatibility-test file is missing: $path"
    }
}

Add-Type -Path $cecilPath
$gameAssembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($gameAssemblyPath)
$modAssembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($modAssemblyPath)

try {
    $resourceModule = $gameAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "SFS.Parts.Modules.ResourceModule" } |
        Select-Object -First 1
    if (-not $resourceModule) {
        throw "SFS.Parts.Modules.ResourceModule is missing."
    }

    $requiredResourceMethods = @(
        "System.Double SFS.Parts.Modules.ResourceModule::get_ResourceAmount()",
        "System.Double SFS.Parts.Modules.ResourceModule::get_ResourceSpace()",
        "System.Void SFS.Parts.Modules.ResourceModule::TakeResource(System.Double)",
        "System.Void SFS.Parts.Modules.ResourceModule::AddResource(System.Double)",
        "System.Void SFS.Parts.Modules.ResourceModule::ToggleTransfer()"
    )
    $resourceMethods = @($resourceModule.Methods | ForEach-Object { $_.FullName })
    foreach ($signature in $requiredResourceMethods) {
        if ($resourceMethods -notcontains $signature) {
            throw "Required fuel API signature is missing: $signature"
        }
    }

    $resourceType = $gameAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "SFS.Parts.Modules.ResourceType" } |
        Select-Object -First 1
    if (-not $resourceType -or
        @($resourceType.Fields | ForEach-Object { $_.FullName }) -notcontains
            "System.Double SFS.Parts.Modules.ResourceType::transferRate") {
        throw "ResourceType.transferRate is missing or has an incompatible type."
    }

    $worldTime = $gameAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "SFS.World.WorldTime" } |
        Select-Object -First 1
    $worldTimeGetter =
        "System.Single SFS.World.WorldTime::get_FixedDeltaTime()"
    if (-not $worldTime -or
        @($worldTime.Methods | ForEach-Object { $_.FullName }) -notcontains
            $worldTimeGetter) {
        throw "The stock WorldTime.FixedDeltaTime getter is missing."
    }

    $fuelManagers = @(
        $gameAssembly.MainModule.Types |
            Where-Object {
                $_.Fields.Name -contains "transfers" -and
                @($_.Methods | Where-Object {
                    $_.Name -eq "FixedUpdate" -and
                    -not $_.IsStatic -and
                    $_.Parameters.Count -eq 0
                }).Count -gt 0
            }
    )
    if ($fuelManagers.Count -ne 1 -or
        $fuelManagers[0].FullName -ne "SFS.World.Resources") {
        throw "Expected exactly one compatible SFS.World.Resources manager."
    }

    $drawer = $gameAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "_Game.Drawers.FuelTransferDrawer"
        } |
        Select-Object -First 1
    $drawerMethods = @($drawer.Methods | ForEach-Object { $_.Name })
    if (-not $drawer -or
        $drawerMethods -notcontains "LateUpdate" -or
        $drawerMethods -notcontains "OnPlayerChange") {
        throw "The stock fuel-transfer drawer API is incompatible."
    }

    $stagingDrawer = $gameAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "SFS.World.StagingDrawer" } |
        Select-Object -First 1
    if (-not $stagingDrawer) {
        throw "SFS.World.StagingDrawer is missing."
    }
    foreach ($name in @("stagesGroup", "stagesWindow", "stagesHolder")) {
        if ($stagingDrawer.Fields.Name -notcontains $name) {
            throw "StagingDrawer.$name is missing."
        }
    }

    $bindingsType = $modAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "FuelTransfer.SfsDesktop.SfsBindings" } |
        Select-Object -First 1
    $controllerType = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.FuelTransferController"
        } |
        Select-Object -First 1
    $fixedDeltaMethod = $bindingsType.Methods |
        Where-Object {
            $_.Name -eq "GetFixedDeltaTime" -and
            $_.Parameters.Count -eq 0
        } |
        Select-Object -First 1
    if (-not $fixedDeltaMethod) {
        throw "The mod does not expose the validated stock fixed-time source."
    }
    foreach ($name in @(
        "GetStockStagesGroup",
        "GetStockStagesWindow",
        "GetStockStagesHolder"
    )) {
        if ($bindingsType.Methods.Name -notcontains $name) {
            throw "The Mod does not expose $name."
        }
    }

    $runFixedTick = $controllerType.Methods |
        Where-Object { $_.Name -eq "RunFixedTick" } |
        Select-Object -First 1
    $callsStockTimeBinding = @(
        $runFixedTick.Body.Instructions |
            Where-Object {
                $_.Operand -and
                $_.Operand.ToString() -match
                    "SfsBindings::GetFixedDeltaTime\(\)"
            }
    ).Count -gt 0
    if (-not $callsStockTimeBinding) {
        throw "RunFixedTick does not use the validated stock fixed-time source."
    }

    $runFixedTickCalls = @(
        $runFixedTick.Body.Instructions |
            Where-Object { $_.Operand } |
            ForEach-Object { $_.Operand.ToString() }
    )
    if (-not ($runFixedTickCalls -match
            "FixedStepTickGate::ShouldRun\(System.Single\)")) {
        throw "RunFixedTick does not gate duplicate per-rocket callbacks."
    }

    $attachMethod = $controllerType.Methods |
        Where-Object { $_.Name -eq "Attach" } |
        Select-Object -First 1
    $attachCalls = @(
        $attachMethod.Body.Instructions |
            Where-Object { $_.Operand } |
            ForEach-Object { $_.Operand.ToString() }
    )
    if (-not ($attachCalls -match "FixedStepTickGate::Reset\(\)")) {
        throw "Controller attach does not reset the fixed-step gate."
    }

    $customOverlay = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.TransferOverlayRenderer"
        } |
        Select-Object -First 1
    if ($customOverlay) {
        throw "The failed custom transfer overlay is still compiled."
    }
    if (-not ($bindingsType.Methods.Name -contains "GetStockAddStageButton")) {
        throw "The mod does not bind the stock StagingDrawer add-stage button."
    }

    $nativeControl = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.NativeConfirmControl"
        } |
        Select-Object -First 1
    if (-not $nativeControl) {
        throw "The Mod does not contain NativeConfirmControl."
    }
    foreach ($name in @("Sync", "Dispose", "CreateFromStockButton")) {
        if ($nativeControl.Methods.Name -notcontains $name) {
            throw "NativeConfirmControl.$name is missing."
        }
    }

    $nativeInstructions = @(
        $nativeControl.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object { $_.Operand } |
            ForEach-Object { $_.Operand.ToString() }
    )
    if (-not ($nativeInstructions -match
            "SfsBindings::GetStockAddStageButton") -or
        -not ($nativeInstructions -match
            "UnityEngine.Transform::SetSiblingIndex") -or
        $nativeInstructions -match
            "TransferRegistry::(ClearAll|ConfirmDraft|HandleTankClick)") {
        throw "NativeConfirmControl does not safely isolate stock-button behavior."
    }

    if (-not ($nativeInstructions -match "SFS.UI.Button::clickEvent") -or
        -not ($nativeInstructions -match "SFS.UI.ClickUnityEvent::.ctor") -or
        -not ($nativeInstructions -match
            "CopiedGraphicCleaner::HideAllExcept") -or
        -not ($nativeInstructions -match
            "UnityEngine.UI.LayoutElement::set_ignoreLayout") -or
        -not ($nativeInstructions -match
            "ConfirmButtonLayout::GetVerticalOffset")) {
        throw "NativeConfirmControl is not wired into the stock SFS button system."
    }
    if ($nativeInstructions -match "UnityEngine.UI.Button::get_onClick" -or
        $nativeInstructions -match "ButtonClickedEvent::AddListener") {
        throw "NativeConfirmControl still uses a Unity click overlay."
    }

    $sharpGraphic = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.SharpCheckmarkGraphic"
        } |
        Select-Object -First 1
    if (-not $sharpGraphic -or
        $sharpGraphic.BaseType.FullName -ne "UnityEngine.UI.MaskableGraphic") {
        throw "The sharp checkmark Graphic is missing or has the wrong base."
    }
    $sharpInstructions = @(
        $sharpGraphic.Methods |
            Where-Object { $_.HasBody } |
            ForEach-Object { $_.Body.Instructions } |
            Where-Object { $_.Operand } |
            ForEach-Object { $_.Operand.ToString() }
    )
    $legacyGeometry = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.SharpCheckmarkGeometry"
        } |
        Select-Object -First 1
    if ($legacyGeometry -or
        -not ($sharpInstructions -match
            "CheckmarkRasterizer::CreateAlphaMask") -or
        -not ($sharpInstructions -match
            "CheckmarkGraphicLayout::GetBounds") -or
        -not ($sharpInstructions -match "UnityEngine.Texture2D::.ctor") -or
        -not ($sharpInstructions -match
            "UnityEngine.Texture2D::SetPixels32") -or
        -not ($sharpInstructions -match
            "UnityEngine.UI.VertexHelper::AddVert") -or
        -not ($sharpInstructions -match
            "UnityEngine.UI.VertexHelper::AddTriangle")) {
        throw "SharpCheckmarkGraphic is not the tested texture-quad renderer."
    }

    $initializeMethod = $controllerType.Methods |
        Where-Object { $_.Name -eq "Initialize" } |
        Select-Object -First 1
    $updateMethod = $controllerType.Methods |
        Where-Object { $_.Name -eq "Update" } |
        Select-Object -First 1
    $detachMethod = $controllerType.Methods |
        Where-Object { $_.Name -eq "Detach" } |
        Select-Object -First 1
    $controllerLifecycle = @(
        $initializeMethod,
        $updateMethod,
        $detachMethod
    ) | ForEach-Object {
        $_.Body.Instructions |
            Where-Object { $_.Operand } |
            ForEach-Object { $_.Operand.ToString() }
    }
    if (-not ($controllerLifecycle -match
            "NativeConfirmControl::.ctor") -or
        -not ($controllerLifecycle -match
            "NativeConfirmControl::Sync") -or
        -not ($controllerLifecycle -match
            "NativeConfirmControl::Dispose")) {
        throw "The native confirmation control lifecycle is incomplete."
    }

    $stockBridgeType = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.StockTransferVisualizer"
        } |
        Select-Object -First 1
    $stockDrawerPatch = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq (
                "FuelTransfer.SfsDesktop.Patches." +
                "FuelTransferDrawerLateUpdatePatch"
            )
        } |
        Select-Object -First 1
    if (-not $stockBridgeType -or -not $stockDrawerPatch) {
        throw "The verified stock transfer visual bridge is incomplete."
    }

    foreach ($name in @("Prepare", "Complete", "Restore")) {
        if ($stockBridgeType.Methods.Name -notcontains $name) {
            throw "StockTransferVisualizer.$name is missing."
        }
    }

    $tankPortType = $modAssembly.MainModule.Types |
        Where-Object {
            $_.FullName -eq "FuelTransfer.SfsDesktop.SfsTankPort"
        } |
        Select-Object -First 1
    $tankConstructor = $tankPortType.Methods |
        Where-Object { $_.IsConstructor -and -not $_.IsStatic } |
        Select-Object -First 1
    $usesTransferGroup = @(
        $tankConstructor.Body.Instructions |
            Where-Object {
                $_.Operand -and
                $_.Operand.ToString() -match
                    "SfsBindings::GetTransferModule\(System.Object\)"
            }
    ).Count -gt 0
    if (-not $usesTransferGroup) {
        throw "SfsTankPort does not use the stock parent resource group."
    }

    $globalManagersText = [System.Text.Encoding]::ASCII.GetString(
        [System.IO.File]::ReadAllBytes($globalManagersPath))
    $gameVersions = @(
        [regex]::Matches($globalManagersText, "1\.6\.\d+\.\d+") |
            ForEach-Object { $_.Value } |
            Select-Object -Unique
    )
    if ($gameVersions.Count -ne 1) {
        throw "Could not determine one unambiguous SFS 1.6 game version."
    }

    $modType = $modAssembly.MainModule.Types |
        Where-Object { $_.FullName -eq "FuelTransfer.SfsDesktop.FuelTransferMod" } |
        Select-Object -First 1
    $minimumVersionGetter = $modType.Methods |
        Where-Object { $_.Name -eq "get_MinimumGameVersionNecessary" } |
        Select-Object -First 1
    $declaredVersions = @(
        $minimumVersionGetter.Body.Instructions |
            Where-Object {
                $_.OpCode.Code -eq [Mono.Cecil.Cil.Code]::Ldstr
            } |
            ForEach-Object { [string]$_.Operand }
    )
    if ($declaredVersions -notcontains $gameVersions[0]) {
        throw (
            "Mod minimum version does not match this Steam build. " +
            "Game=$($gameVersions[0]), Mod=$($declaredVersions -join ',')"
        )
    }

    Write-Output "PASS  Real Steam fuel API signatures"
    Write-Output "PASS  Real Steam fuel manager binding"
    Write-Output "PASS  Stock WorldTime fixed-step binding"
    Write-Output "PASS  Stock transfer drawer and parent resource-group binding"
    Write-Output "PASS  Target game version $($gameVersions[0])"
}
finally {
    $modAssembly.Dispose()
    $gameAssembly.Dispose()
}
