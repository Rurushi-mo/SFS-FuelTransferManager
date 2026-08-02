using System;
using System.Collections.Generic;
using FuelTransfer.Core;

namespace FuelTransfer.Tests
{
    internal static class TestRunner
    {
        private static int passed;
        private static int failed;

        private static void Main()
        {
            Run("Efficiency preserves the stock rate for one target", EfficiencyForOneTarget);
            Run("Efficiency matches the requested two-target rate", EfficiencyForTwoTargets);
            Run("Efficiency matches the requested three-target rate", EfficiencyForThreeTargets);
            Run("Efficiency increases monotonically and remains below two", EfficiencyIsBounded);
            Run("Single-target transfer uses the stock rate", SingleTargetUsesStockRate);
            Run("Two-target transfer shares a 1.5x total rate", TwoTargetsShareTotalRate);
            Run("Three-target transfer shares a 1.6x total rate", ThreeTargetsShareTotalRate);
            Run("Unused target share is redistributed", UnusedShareIsRedistributed);
            Run("A depleted source never creates fuel", DepletedSourceConservesFuel);
            Run(
                "Numerical source dust is normalized without touching exact zero",
                NumericalSourceDustIsNormalized);
            Run("A blocked route pauses and resumes", BlockedRoutePausesAndResumes);
            Run("Clicking a source twice cancels the draft", SourceClickCancelsDraft);
            Run("Confirming an empty draft cancels it", EmptyDraftConfirmCancels);
            Run("Multiple targets finalize as one route", MultipleTargetsFinalizeTogether);
            Run("Clicking a finalized endpoint stops its route", FinalizedEndpointStopsRoute);
            Run(
                "A draft confirms before editing an existing route target",
                DraftClickingExistingTargetConfirmsAndEdits);
            Run(
                "A draft confirms before stopping an existing route source",
                DraftClickingExistingSourceConfirmsAndStops);
            Run(
                "An empty draft cancels before editing a sole target",
                EmptyDraftClickingSoleTargetCancelsAndEdits);
            Run(
                "An existing endpoint never becomes a draft target",
                ExistingEndpointNeverBecomesDraftTarget);
            Run("Clicking a draft target again removes it", DraftTargetClickTogglesOff);
            Run("Incompatible resources are rejected", IncompatibleResourceIsRejected);
            Run("A draft starts transferring before confirmation", DraftTransfersImmediately);
            Run("Independent routes transfer in the same tick", IndependentRoutesTransferTogether);
            Run("Invalid routes release all tank occupancy", InvalidRouteReleasesOccupancy);
            Run("A short pointer movement remains a click", ShortPointerMovementIsClick);
            Run("A camera drag is not treated as a tank click", CameraDragIsNotClick);
            Run(
                "One physics step advances once across 466 callbacks",
                FixedStepRunsOnceAcross466Callbacks);
            Run(
                "Reset reopens the current physics timestamp",
                FixedStepResetReopensCurrentTimestamp);

            Console.WriteLine();
            Console.WriteLine("{0} passed, {1} failed", passed, failed);
            Environment.ExitCode = failed == 0 ? 0 : 1;
        }

        private static void EfficiencyForOneTarget()
        {
            AssertNear(1.0, TransferPolicy.GetEfficiency(1), 0.000000001);
        }

        private static void EfficiencyForTwoTargets()
        {
            AssertNear(1.5, TransferPolicy.GetEfficiency(2), 0.000000001);
        }

        private static void EfficiencyForThreeTargets()
        {
            AssertNear(1.6, TransferPolicy.GetEfficiency(3), 0.000000001);
        }

        private static void EfficiencyIsBounded()
        {
            double previous = TransferPolicy.GetEfficiency(1);
            for (int count = 2; count <= 10000; count++)
            {
                double current = TransferPolicy.GetEfficiency(count);
                AssertTrue(current > previous, "efficiency must increase");
                AssertTrue(current < 2.0, "efficiency must remain below two");
                previous = current;
            }
        }

        private static void SingleTargetUsesStockRate()
        {
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, target);

            new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(90.0, source.Amount, 0.000000001);
            AssertNear(10.0, target.Amount, 0.000000001);
            AssertEqual(TransferRouteState.Active, route.State);
        }

        private static void TwoTargetsShareTotalRate()
        {
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank targetC = new FakeTank("C", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, targetB, targetC);

            new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(85.0, source.Amount, 0.000000001);
            AssertNear(7.5, targetB.Amount, 0.000000001);
            AssertNear(7.5, targetC.Amount, 0.000000001);
        }

        private static void ThreeTargetsShareTotalRate()
        {
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank targetC = new FakeTank("C", "Fuel", 0.0, 100.0);
            FakeTank targetD = new FakeTank("D", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, targetB, targetC, targetD);

            new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(84.0, source.Amount, 0.000000001);
            AssertNear(16.0 / 3.0, targetB.Amount, 0.000000001);
            AssertNear(16.0 / 3.0, targetC.Amount, 0.000000001);
            AssertNear(16.0 / 3.0, targetD.Amount, 0.000000001);
        }

        private static void UnusedShareIsRedistributed()
        {
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank nearlyFull = new FakeTank("B", "Fuel", 9.0, 10.0);
            FakeTank empty = new FakeTank("C", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, nearlyFull, empty);

            new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(85.0, source.Amount, 0.000000001);
            AssertNear(10.0, nearlyFull.Amount, 0.000000001);
            AssertNear(14.0, empty.Amount, 0.000000001);
        }

        private static void DepletedSourceConservesFuel()
        {
            FakeTank source = new FakeTank("A", "Fuel", 5.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank targetC = new FakeTank("C", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, targetB, targetC);

            new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(0.0, source.Amount, 0.000000001);
            AssertNear(2.5, targetB.Amount, 0.000000001);
            AssertNear(2.5, targetC.Amount, 0.000000001);
            AssertNear(5.0, source.Amount + targetB.Amount + targetC.Amount, 0.000000001);
        }

        private static void NumericalSourceDustIsNormalized()
        {
            FakeTank dust = new FakeTank("A", "fuel", 5e-10, 100.0);
            FakeTank target = new FakeTank("B", "fuel", 0.0, 100.0);
            TransferRoute route = Route(dust, target);

            double moved = new TransferScheduler().Tick(route, 10.0, 1.0);

            AssertNear(0.0, moved, 0.0);
            AssertNear(0.0, dust.Amount, 0.0);
            AssertEqual(1, dust.TakeCallCount);
            AssertNear(0.0, target.Amount, 0.0);
            AssertEqual(TransferRouteState.NoResource, route.State);

            FakeTank zero = new FakeTank("C", "fuel", 0.0, 100.0);
            TransferRoute zeroRoute = Route(zero, target);
            new TransferScheduler().Tick(zeroRoute, 10.0, 1.0);
            AssertEqual(0, zero.TakeCallCount);
        }

        private static void BlockedRoutePausesAndResumes()
        {
            FakeTank source = new FakeTank("A", "Fuel", 0.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);
            TransferRoute route = Route(source, target);
            TransferScheduler scheduler = new TransferScheduler();

            scheduler.Tick(route, 10.0, 1.0);
            AssertEqual(TransferRouteState.NoResource, route.State);

            source.AddResource(20.0);
            scheduler.Tick(route, 10.0, 1.0);
            AssertEqual(TransferRouteState.Active, route.State);
            AssertNear(10.0, target.Amount, 0.000000001);

            target.AddResource(90.0);
            scheduler.Tick(route, 10.0, 1.0);
            AssertEqual(TransferRouteState.NoSpace, route.State);

            target.TakeResource(10.0);
            scheduler.Tick(route, 10.0, 1.0);
            AssertEqual(TransferRouteState.Active, route.State);
            AssertNear(100.0, target.Amount, 0.000000001);
        }

        private static void SourceClickCancelsDraft()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);

            AssertEqual(
                TransferInteractionResult.DraftStarted,
                registry.HandleTankClick(source));
            AssertTrue(registry.DraftRoute != null, "draft must exist");

            AssertEqual(
                TransferInteractionResult.DraftCancelled,
                registry.HandleTankClick(source));
            AssertTrue(registry.DraftRoute == null, "draft must be cleared");
        }

        private static void EmptyDraftConfirmCancels()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            registry.HandleTankClick(source);

            AssertEqual(
                TransferInteractionResult.DraftCancelled,
                registry.ConfirmDraft());
            AssertTrue(registry.DraftRoute == null, "draft must be cleared");
            AssertEqual(0, registry.FinalizedRoutes.Count);
        }

        private static void MultipleTargetsFinalizeTogether()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank targetC = new FakeTank("C", "Fuel", 0.0, 100.0);

            registry.HandleTankClick(source);
            AssertEqual(
                TransferInteractionResult.DraftTargetAdded,
                registry.HandleTankClick(targetB));
            AssertEqual(
                TransferInteractionResult.DraftTargetAdded,
                registry.HandleTankClick(targetC));
            AssertEqual(
                TransferInteractionResult.RouteFinalized,
                registry.ConfirmDraft());

            AssertTrue(registry.DraftRoute == null, "draft must be cleared");
            AssertEqual(1, registry.FinalizedRoutes.Count);
            AssertEqual(2, registry.FinalizedRoutes[0].Targets.Count);
            AssertTrue(registry.IsOccupied("A"), "source must be occupied");
            AssertTrue(registry.IsOccupied("B"), "target B must be occupied");
            AssertTrue(registry.IsOccupied("C"), "target C must be occupied");
        }

        private static void FinalizedEndpointStopsRoute()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, source, target);

            AssertEqual(
                TransferInteractionResult.RouteStopped,
                registry.HandleTankClick(target));
            AssertEqual(0, registry.FinalizedRoutes.Count);
            AssertTrue(!registry.IsOccupied("A"), "source occupancy must be released");
            AssertTrue(!registry.IsOccupied("B"), "target occupancy must be released");

            AssertEqual(
                TransferInteractionResult.DraftStarted,
                registry.HandleTankClick(target));
        }

        private static void DraftClickingExistingTargetConfirmsAndEdits()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank sourceA = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank targetB2 = new FakeTank("B2", "Fuel", 0.0, 100.0);
            FakeTank sourceC = new FakeTank("C", "Fuel", 100.0, 100.0);
            FakeTank targetD = new FakeTank("D", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, sourceA, targetB, targetB2);

            registry.HandleTankClick(sourceC);
            registry.HandleTankClick(targetD);
            AssertEqual(
                TransferInteractionResult.RouteTargetEditStarted,
                registry.HandleTankClick(targetB));

            AssertEqual(1, registry.FinalizedRoutes.Count);
            AssertEqual(
                "C",
                registry.FinalizedRoutes[0].Source.RuntimeId);
            AssertEqual(
                "D",
                registry.FinalizedRoutes[0].Targets[0].RuntimeId);
            AssertTrue(registry.DraftRoute != null, "route edit must be a draft");
            AssertEqual("A", registry.DraftRoute.Source.RuntimeId);
            AssertEqual(1, registry.DraftRoute.Targets.Count);
            AssertEqual("B2", registry.DraftRoute.Targets[0].RuntimeId);
            AssertTrue(registry.IsOccupied("C"), "confirmed C must be occupied");
            AssertTrue(registry.IsOccupied("D"), "confirmed D must be occupied");
            AssertTrue(!registry.IsOccupied("A"), "edited A must be released");
            AssertTrue(!registry.IsOccupied("B"), "removed B must be released");
            AssertTrue(!registry.IsOccupied("B2"), "draft B2 must be released");
        }

        private static void DraftClickingExistingSourceConfirmsAndStops()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank sourceA = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank sourceC = new FakeTank("C", "Fuel", 100.0, 100.0);
            FakeTank targetD = new FakeTank("D", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, sourceA, targetB);
            registry.HandleTankClick(sourceC);
            registry.HandleTankClick(targetD);

            AssertEqual(
                TransferInteractionResult.RouteStopped,
                registry.HandleTankClick(sourceA));

            AssertTrue(registry.DraftRoute == null, "draft C must finalize");
            AssertEqual(1, registry.FinalizedRoutes.Count);
            AssertEqual("C", registry.FinalizedRoutes[0].Source.RuntimeId);
            AssertTrue(!registry.IsOccupied("A"), "stopped A must be released");
            AssertTrue(!registry.IsOccupied("B"), "stopped B must be released");
            AssertTrue(registry.IsOccupied("C"), "confirmed C must be occupied");
            AssertTrue(registry.IsOccupied("D"), "confirmed D must be occupied");
        }

        private static void EmptyDraftClickingSoleTargetCancelsAndEdits()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank sourceA = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank sourceC = new FakeTank("C", "Fuel", 100.0, 100.0);
            FinalizeRoute(registry, sourceA, targetB);
            registry.HandleTankClick(sourceC);

            AssertEqual(
                TransferInteractionResult.RouteTargetEditStarted,
                registry.HandleTankClick(targetB));

            AssertEqual(0, registry.FinalizedRoutes.Count);
            AssertTrue(registry.DraftRoute != null, "source A must remain editable");
            AssertEqual("A", registry.DraftRoute.Source.RuntimeId);
            AssertEqual(0, registry.DraftRoute.Targets.Count);
            AssertTrue(!registry.IsOccupied("A"), "draft A must be released");
            AssertTrue(!registry.IsOccupied("B"), "removed B must be released");
            AssertTrue(!registry.IsOccupied("C"), "cancelled C must be released");
        }

        private static void ExistingEndpointNeverBecomesDraftTarget()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank sourceA = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank sourceC = new FakeTank("C", "Fuel", 100.0, 100.0);
            FakeTank targetD = new FakeTank("D", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, sourceA, targetB);
            registry.HandleTankClick(sourceC);
            registry.HandleTankClick(targetD);

            registry.HandleTankClick(targetB);

            AssertEqual(1, registry.FinalizedRoutes.Count);
            TransferRoute confirmed = registry.FinalizedRoutes[0];
            AssertEqual("C", confirmed.Source.RuntimeId);
            AssertEqual(1, confirmed.Targets.Count);
            AssertEqual("D", confirmed.Targets[0].RuntimeId);
        }

        private static void DraftTargetClickTogglesOff()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);

            registry.HandleTankClick(source);
            registry.HandleTankClick(target);
            AssertEqual(
                TransferInteractionResult.DraftTargetRemoved,
                registry.HandleTankClick(target));
            AssertEqual(0, registry.DraftRoute.Targets.Count);
        }

        private static void IncompatibleResourceIsRejected()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Electricity", 0.0, 100.0);

            registry.HandleTankClick(source);
            AssertEqual(
                TransferInteractionResult.RejectedIncompatible,
                registry.HandleTankClick(target));
            AssertEqual(0, registry.DraftRoute.Targets.Count);
        }

        private static void DraftTransfersImmediately()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);
            registry.HandleTankClick(source);
            registry.HandleTankClick(target);

            new TransferRuntime(registry).Tick(ConstantRate(10.0), 1.0);

            AssertNear(90.0, source.Amount, 0.000000001);
            AssertNear(10.0, target.Amount, 0.000000001);
            AssertEqual(0, registry.FinalizedRoutes.Count);
            AssertTrue(registry.DraftRoute != null, "draft must remain editable");
        }

        private static void IndependentRoutesTransferTogether()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank sourceA = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank targetB = new FakeTank("B", "Fuel", 0.0, 100.0);
            FakeTank sourceC = new FakeTank("C", "Fuel", 100.0, 100.0);
            FakeTank targetD = new FakeTank("D", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, sourceA, targetB);
            FinalizeRoute(registry, sourceC, targetD);

            new TransferRuntime(registry).Tick(ConstantRate(10.0), 1.0);

            AssertNear(90.0, sourceA.Amount, 0.000000001);
            AssertNear(10.0, targetB.Amount, 0.000000001);
            AssertNear(90.0, sourceC.Amount, 0.000000001);
            AssertNear(10.0, targetD.Amount, 0.000000001);
            AssertEqual(2, registry.FinalizedRoutes.Count);
        }

        private static void InvalidRouteReleasesOccupancy()
        {
            TransferRegistry registry = new TransferRegistry();
            FakeTank source = new FakeTank("A", "Fuel", 100.0, 100.0);
            FakeTank target = new FakeTank("B", "Fuel", 0.0, 100.0);
            FinalizeRoute(registry, source, target);
            target.IsValid = false;

            new TransferRuntime(registry).Tick(ConstantRate(10.0), 1.0);

            AssertEqual(0, registry.FinalizedRoutes.Count);
            AssertTrue(!registry.IsOccupied("A"), "source occupancy must be released");
            AssertTrue(!registry.IsOccupied("B"), "invalid target occupancy must be released");
        }

        private static void ShortPointerMovementIsClick()
        {
            PointerGestureGate gate = new PointerGestureGate(12.0);
            gate.Begin(100.0, 100.0);
            gate.Move(106.0, 106.0);

            AssertTrue(gate.End(106.0, 106.0), "small movement must remain a click");
            AssertTrue(!gate.IsDrag, "small movement must not be a drag");
        }

        private static void CameraDragIsNotClick()
        {
            PointerGestureGate gate = new PointerGestureGate(12.0);
            gate.Begin(100.0, 100.0);
            gate.Move(125.0, 100.0);

            AssertTrue(gate.IsDrag, "movement beyond the threshold must be a drag");
            AssertTrue(!gate.End(125.0, 100.0), "a drag must not become a click");
        }

        private static void FixedStepRunsOnceAcross466Callbacks()
        {
            FixedStepTickGate gate = new FixedStepTickGate();
            int allowed = 0;
            for (int index = 0; index < 466; index++)
            {
                if (gate.ShouldRun(12.5f))
                {
                    allowed++;
                }
            }

            AssertEqual(1, allowed);
            AssertTrue(gate.ShouldRun(12.52f), "next physics step must run");
        }

        private static void FixedStepResetReopensCurrentTimestamp()
        {
            FixedStepTickGate gate = new FixedStepTickGate();
            AssertTrue(gate.ShouldRun(8.0f), "first callback must run");
            AssertTrue(!gate.ShouldRun(8.0f), "duplicate callback must stop");

            gate.Reset();

            AssertTrue(
                gate.ShouldRun(8.0f),
                "reset must reopen the same timestamp");
        }

        private static Func<TransferRoute, double> ConstantRate(double rate)
        {
            return delegate(TransferRoute route) { return rate; };
        }

        private static void FinalizeRoute(
            TransferRegistry registry,
            FakeTank source,
            params FakeTank[] targets)
        {
            registry.HandleTankClick(source);
            for (int index = 0; index < targets.Length; index++)
            {
                registry.HandleTankClick(targets[index]);
            }

            registry.ConfirmDraft();
        }

        private static TransferRoute Route(FakeTank source, params FakeTank[] targets)
        {
            List<ITankPort> ports = new List<ITankPort>();
            for (int index = 0; index < targets.Length; index++)
            {
                ports.Add(targets[index]);
            }

            return new TransferRoute(source, ports);
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                passed++;
                Console.WriteLine("PASS  " + name);
            }
            catch (Exception error)
            {
                failed++;
                Console.WriteLine("FAIL  " + name);
                Console.WriteLine("      " + error.Message);
            }
        }

        internal static void AssertNear(double expected, double actual, double tolerance)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new InvalidOperationException(
                    string.Format("Expected {0:R}, got {1:R}", expected, actual));
            }
        }

        internal static void AssertTrue(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        internal static void AssertEqual(object expected, object actual)
        {
            if (!object.Equals(expected, actual))
            {
                throw new InvalidOperationException(
                    string.Format("Expected {0}, got {1}", expected, actual));
            }
        }
    }

    internal sealed class FakeTank : ITankPort
    {
        private double amount;

        public FakeTank(string runtimeId, string resourceType, double amount, double capacity)
        {
            RuntimeId = runtimeId;
            ResourceType = resourceType;
            this.amount = amount;
            Capacity = capacity;
            IsValid = true;
        }

        public string RuntimeId { get; private set; }
        public string ResourceType { get; private set; }
        public double Amount { get { return amount; } }
        public double Capacity { get; private set; }
        public bool IsValid { get; set; }
        public int TakeCallCount { get; private set; }

        public bool CanTransferTo(ITankPort other)
        {
            return other != null &&
                   IsValid &&
                   other.IsValid &&
                   string.Equals(ResourceType, other.ResourceType, StringComparison.Ordinal);
        }

        public double TakeResource(double requestedAmount)
        {
            TakeCallCount++;
            double taken = Math.Min(Math.Max(0.0, requestedAmount), amount);
            amount -= taken;
            return taken;
        }

        public double AddResource(double requestedAmount)
        {
            double space = Math.Max(0.0, Capacity - amount);
            double added = Math.Min(Math.Max(0.0, requestedAmount), space);
            amount += added;
            return added;
        }
    }
}
