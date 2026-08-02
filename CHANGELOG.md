# Changelog

All notable public changes are documented here.

## 1.0.0 - 2026-08-02

### Added

- Independent simultaneous fuel-transfer routes.
- One-source-to-many-target routing with bounded efficiency scaling.
- Draft confirmation, cancellation, finalized-route stop, and target editing.
- Automatic pause/resume for empty sources and full targets.
- Native SFS confirmation button above the staging `+` control.
- Stock percentage gauges, transfer lines, and directional arrows.
- Offline compatibility checks for Steam SFS `1.6.00.16`.

### Stabilized during development

- Prevented camera pan, zoom, and map display from being treated as route
  cancellation.
- Gated global scheduling to one execution per Unity physics step, correcting
  near-instant transfer in worlds containing hundreds of rockets.
- Removed failed custom gauge/arrow renderers and retained the stable stock
  visual bridge.
- Replaced font and polygon checkmarks with an antialiased texture-based icon
  while retaining native SFS button input.
- Normalized negligible source residue to zero to prevent a persistent `0.1%`
  display.
- Consolidated compatibility behavior into one `FuelTransferManager 1.0.0`
  assembly.
