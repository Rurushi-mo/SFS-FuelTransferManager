# Compatibility

## Supported baseline

| Component | Supported baseline |
|---|---|
| Game | Spaceflight Simulator Steam `1.6.00.16` |
| Platform | Windows Steam desktop build |
| Runtime | .NET Framework 4.8 / Mono Mod Loader |
| Package | One `FuelTransferManager.dll` |
| Android | Not supported |

The compatibility test verifies exact resource APIs, stock fixed time, resource
manager selection, fuel drawer integration, staging controls, Mod identity,
fixed-step gating, native confirmation input, and stock visualization bridge.

Game updates can change private or public type signatures. The Mod refuses to
enable its transfer behavior when required bindings do not match. Compatibility
with later SFS versions must be established by rebuilding and rerunning the
real assembly checks; version numbers must not be changed without evidence.

Other code Mods that replace `ResourceModule.ToggleTransfer`, the stock fuel
drawer, or staging controls may conflict. Resource/part packs that only use
stock modules are generally outside this Mod's patch surface.
