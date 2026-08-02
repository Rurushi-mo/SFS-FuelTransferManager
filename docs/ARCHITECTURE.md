# Architecture

## Core layer

`FuelTransfer.Core` has no Unity dependency. Its principal units are:

- `ITankPort`: runtime-neutral tank access contract;
- `TransferRegistry`: draft/finalized route state and exclusive tank ownership;
- `TransferPolicy`: bounded multi-target efficiency;
- `TransferScheduler`: fair allocation with redistribution and conservation;
- `TransferRuntime`: route validation, pause/resume, and per-step execution;
- `FixedStepTickGate`: prevents duplicate global ticks in large worlds;
- `PointerGestureGate`: distinguishes tank clicks from camera gestures.

For `n` active targets, the per-step total budget is:

```text
min(source amount, stock transferRate * E(n) * fixedDeltaTime)
```

Full targets are excluded from `n`. Space-limited shares are redistributed,
then the exact accepted total is removed from the source.

## Steam adapter

`FuelTransfer.SfsDesktop` binds the core to the game:

- Harmony intercepts `ResourceModule.ToggleTransfer()` and the stock resource
  fixed update;
- `SfsTankPort` delegates resource take/add operations to the stock module;
- `SfsBindings` validates the required game types, fields, methods, stock fuel
  drawer, staging controls, and fixed-time source;
- `StockTransferVisualizer` prepares and restores stock percentage gauges,
  lines, and arrows;
- `NativeConfirmControl` clones the active staging add-button presentation but
  owns a separate native SFS click event;
- `CheckmarkRasterizer` and `SharpCheckmarkGraphic` draw a small antialiased
  check without distributing a game texture.

The adapter intentionally does not patch engine `FlowModule` behavior.

## State and lifetime

Routes are session-only. Invalid tank references are pruned, empty/full routes
pause, and a controlled-rocket or flight-scene change clears the registry. No
route is serialized into a world save.
