# FuelTransferManager

[简体中文](README.zh-CN.md) | English

An unofficial multi-route fuel transfer code mod for the Steam edition of
**Spaceflight Simulator**.

FuelTransferManager extends the stock one-route transfer interaction with:

- one source tank feeding multiple target tanks;
- multiple independent transfer routes running at the same time;
- stock-style percentage gauges, transfer lines, and directional arrows;
- a native confirmation control integrated above the staging `+` button;
- deterministic fixed-step scheduling that remains stable in large worlds.

> [!IMPORTANT]
> V1.0 targets Spaceflight Simulator Steam `1.6.00.16` on Windows. It is not an
> Android `.pack` and cannot be converted into one.

![Multiple independent routes on a large station](docs/images/multi-route-overview.png)

## Transfer model

A route has one source and one or more targets:

```text
A -> B, C, D
```

One target uses the stock `transferRate`. Multi-target routes use a bounded
total-efficiency curve:

```text
E(1) = 1
E(n) = 2 - 2/(n + 2), n >= 2
```

Target count to total throughput: `1 -> 1.0x`, `2 -> 1.5x`, `3 -> 1.6x`,
`4 -> 1.667x`. The curve always stays below `2x`. The available budget is
redistributed when a target has insufficient space. The scheduler calculates
all accepted amounts before subtracting the same total from the source,
preserving fuel conservation.

![One source feeding multiple targets](docs/images/one-to-many-detail.png)

## Controls

1. Click an unused fuel tank to start a draft route and show the check button.
2. Click one or more compatible tanks to add targets. Transfer starts
   immediately.
   Transfer is already active while the route is a draft; confirming only locks
   it in to prevent accidental edits.
3. Click a draft target again to remove it.
4. Click the check button to finalize the route; with no targets it cancels.
5. Click a finalized route source to stop the whole route.
6. Click a finalized target to reopen the route for editing and remove that
   target while preserving its source and other targets.

Camera pan, zoom, and map display do not cancel routes. Switching the
controlled rocket, leaving flight, or losing a tank clears invalid session
routes. Empty sources and full targets pause automatically and resume when the
condition changes.

## Installation

Download `FuelTransferManager.dll` from the matching GitHub Release and place
it in exactly this structure:

```text
Spaceflight Simulator Game/
└─ Mods/
   └─ FuelTransferManager/
      └─ FuelTransferManager.dll
```

The Mod Loader should show one enabled entry: `FuelTransferManager 1.0.0`.
Remove the DLL to uninstall. Routes are session-only and are not written to
world saves.

## Building from source

Requirements:

- Windows;
- .NET Framework 4.8 build tools or the Windows .NET Framework C# compiler;
- a legally installed Steam copy of Spaceflight Simulator `1.6.00.16`.

The repository does not distribute game or Unity assemblies. Build against
your own installation:

```powershell
.\build\Build-Desktop.ps1 -SteamGameRoot "<SteamGameRoot>"
```

Dependency-free checks:

```powershell
.\build\Test-PublicRepository.ps1
.\build\Test-Core.ps1
.\build\Test-UiLogic.ps1
.\build\Test-Desktop-Syntax.ps1
```

Real-game binding verification:

```powershell
.\build\Test-Desktop-Bindings.ps1 `
  -SteamGameRoot "<SteamGameRoot>" `
  -ModAssemblyPath "<PathToFuelTransferManager.dll>"
```

See [development](docs/DEVELOPMENT.md),
[architecture](docs/ARCHITECTURE.md), and
[validation](docs/VALIDATION.md) for details.

## V1.0 limits

- A tank can belong to only one route.
- No bridge routes such as `A -> B` together with `B -> C`.
- No many-source route such as `A, B -> C`.
- No route persistence across scenes or saves.
- No Android code-mod package.

## Compatibility and safety

The desktop adapter validates the expected SFS types and signatures. On an
unsupported game build it fails closed instead of guessing method bindings.
The mod does not patch engine fuel flow and does not include game assemblies,
textures, APKs, saves, or blueprints.

See [COMPATIBILITY.md](docs/COMPATIBILITY.md) and
[ANDROID.md](docs/ANDROID.md).

## Governance

Contributors must follow the [Code of Conduct](CODE_OF_CONDUCT.md) and
[contribution guide](CONTRIBUTING.md). Security reports follow
[SECURITY.md](SECURITY.md), and ownership is declared in
[CODEOWNERS](.github/CODEOWNERS). The required remote `main` protection is
documented in [BRANCH_PROTECTION.md](.github/BRANCH_PROTECTION.md).

## License and disclaimer

Original source code and documentation are licensed under the [MIT License](LICENSE).
Screenshots and third-party game content are excluded from that license; see
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

This project is an unofficial community mod and is not affiliated with or
endorsed by the developer or publisher of Spaceflight Simulator.
