# Development

## Requirements

- Windows with .NET Framework 4.8 developer tools or the framework compiler;
- PowerShell 5.1 or newer;
- a legal Steam installation of the exact supported game version for desktop
  compilation and binding verification.

The project references the following files from the developer's local game
`Spaceflight Simulator_Data/Managed` directory and never copies them into a
package:

- `Assembly-CSharp.dll`;
- `0Harmony.dll`;
- required UnityEngine modules;
- `netstandard.dll`;
- `Mono.Cecil.dll` for offline verification only.

## Tests without game files

```powershell
.\build\Test-Core.ps1
.\build\Test-UiLogic.ps1
.\build\Test-Desktop-Syntax.ps1
```

The syntax suite compiles the desktop adapter against limited test stubs. It
does not prove compatibility with a real SFS build.

## Build and real binding verification

```powershell
.\build\Build-Desktop.ps1 -SteamGameRoot "<SteamGameRoot>"
```

The build resolves the game's `Managed` directory, checks required assemblies,
compiles one `FuelTransferManager.dll`, and runs the real binding verifier. A
local `env.props` may set `SfsManagedPath`. Create it from the tracked template:

```powershell
Copy-Item .\src\FuelTransfer.SfsDesktop\env.props.example `
  .\src\FuelTransfer.SfsDesktop\env.props
```

Then replace `$(SFS_MANAGED_PATH)` in the copied file with the absolute path to
your own game's `Spaceflight Simulator_Data\Managed` directory, or define the
`SFS_MANAGED_PATH` environment variable. The copied `env.props` may reveal local
drive letters, usernames, and Steam paths, so it is explicitly ignored by Git
and must never be committed.

Do not add proprietary dependencies to `dependencies/`. The directory contains
documentation only.

## Deployment

Deployment is intentionally explicit and refuses to run while the game is
open:

```powershell
.\build\Deploy-Desktop.ps1 -SteamGameRoot "<SteamGameRoot>"
```

Review the resolved path and package checksum before using deployment scripts.
