# Contributing

Contributions are welcome when they preserve fuel conservation, fail safely on
unsupported game versions, and do not redistribute proprietary game files.

## Before opening a pull request

1. Create a focused branch.
2. Follow the [Code of Conduct](CODE_OF_CONDUCT.md).
3. Add or update tests before changing behavior.
4. Run:

   ```powershell
    .\build\Test-PublicRepository.ps1
    .\build\Test-PublicRepositoryBehavior.ps1
   .\build\Test-Core.ps1
   .\build\Test-UiLogic.ps1
   .\build\Test-Desktop-Syntax.ps1
   ```

5. If the desktop adapter changed, build and run the real binding test against
   your legally installed matching Steam game.
6. Do not commit DLLs, APKs, game assemblies, saves, logs containing personal
   paths, or locally generated build output.

## Scope

V1 deliberately excludes bridge routes, many-source routes, shared tanks, and
save persistence. Discuss a design before implementing a change that expands
those boundaries.

Bug reports should include the SFS version, reproduction steps, route layout,
and a sanitized log excerpt. Remove usernames, installation paths, save data,
and unrelated Mod information before posting.
