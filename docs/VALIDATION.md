# Validation

V1.0 uses layered validation:

1. Core allocation/state tests cover efficiency, conservation, redistribution,
   route ownership, edit transitions, pause/resume, fixed-step gating, and
   pointer gesture rejection.
2. UI logic tests cover native-button placement, copied-graphic cleanup, and
   antialiased checkmark raster/layout behavior.
3. Desktop syntax tests compile the adapter against controlled stubs.
4. Real binding tests inspect the user's matching Steam assemblies and the
   candidate Mod with Mono.Cecil.
5. Package tests require one executable DLL, one Mod registration, version
   `1.0.0`, and a matching SHA-256 entry.
6. Repository policy rejects proprietary binaries, logs, archives, personal
   paths, secrets, unapproved images, and missing public documentation.

Manual testing included a small sandbox rocket and a migrated world containing
hundreds of rockets and a large station. The large-world test exposed repeated
per-rocket resource callbacks; `FixedStepTickGate` now permits only one global
route tick per Unity physics step.

Before publishing a release, rerun every automated layer and test installation
from a clean copy of the release archive.
