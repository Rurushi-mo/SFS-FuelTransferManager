# Android Status

FuelTransferManager V1.0 is a desktop code Mod. Android's normal SFS `.pack`
format can provide supported data such as parts and textures, but it cannot
execute this Mod's Harmony interception, route state machine, UI injection, or
fixed-step scheduler.

Therefore this repository does not provide:

- a fake `FuelTransferManager.pack`;
- a repackaged or modified APK;
- `libil2cpp.so`, metadata, game assemblies, or third-party mobile binaries;
- claims that the Steam DLL can be converted directly to Android.

A future Android port would be a separate, version-bound native engineering
project based only on files exported from a user's own legal installation.
