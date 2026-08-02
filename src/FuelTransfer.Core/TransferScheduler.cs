using System;
using System.Collections.Generic;

namespace FuelTransfer.Core
{
    public sealed class TransferScheduler
    {
        private const double Epsilon = 0.000000001;
        private readonly List<ITankPort> activeTargets = new List<ITankPort>();
        private readonly List<double> remainingSpaces = new List<double>();
        private readonly List<double> allocations = new List<double>();
        private readonly List<bool> openTargets = new List<bool>();

        public double Tick(TransferRoute route, double baseRate, double fixedDeltaTime)
        {
            if (route == null)
            {
                throw new ArgumentNullException("route");
            }

            ValidateNonNegativeFinite(baseRate, "baseRate");
            ValidateNonNegativeFinite(fixedDeltaTime, "fixedDeltaTime");

            ITankPort source = route.Source;
            if (!IsUsable(source))
            {
                route.State = TransferRouteState.Invalid;
                return 0.0;
            }

            RemoveInvalidTargets(route);
            if (route.Targets.Count == 0)
            {
                route.State = TransferRouteState.Invalid;
                return 0.0;
            }

            double sourceAmount = source.Amount;
            if (sourceAmount <= Epsilon)
            {
                if (sourceAmount > 0.0)
                {
                    source.TakeResource(sourceAmount);
                }

                route.State = TransferRouteState.NoResource;
                return 0.0;
            }

            CollectActiveTargets(route);
            if (activeTargets.Count == 0)
            {
                route.State = TransferRouteState.NoSpace;
                return 0.0;
            }

            double requested = baseRate *
                               TransferPolicy.GetEfficiency(activeTargets.Count) *
                               fixedDeltaTime;
            double budget = Math.Min(Math.Max(0.0, sourceAmount), requested);
            if (budget <= Epsilon)
            {
                route.State = TransferRouteState.NoResource;
                return 0.0;
            }

            double planned = PlanEqualAllocation(budget);
            double taken = source.TakeResource(planned);
            if (taken <= Epsilon)
            {
                route.State = TransferRouteState.NoResource;
                return 0.0;
            }

            double scale = planned <= Epsilon ? 0.0 : Math.Min(1.0, taken / planned);
            double addedTotal = 0.0;
            for (int index = 0; index < activeTargets.Count; index++)
            {
                double requestedForTarget = allocations[index] * scale;
                addedTotal += activeTargets[index].AddResource(requestedForTarget);
            }

            double refund = taken - addedTotal;
            if (refund > Epsilon)
            {
                source.AddResource(refund);
            }

            route.State = addedTotal > Epsilon
                ? TransferRouteState.Active
                : TransferRouteState.NoSpace;
            return addedTotal;
        }

        private static void ValidateNonNegativeFinite(double value, string parameterName)
        {
            if (value < 0.0 || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }

        private static bool IsUsable(ITankPort tank)
        {
            return tank != null &&
                   tank.IsValid &&
                   !string.IsNullOrEmpty(tank.RuntimeId) &&
                   !string.IsNullOrEmpty(tank.ResourceType) &&
                   tank.Capacity >= 0.0;
        }

        private static void RemoveInvalidTargets(TransferRoute route)
        {
            for (int index = route.Targets.Count - 1; index >= 0; index--)
            {
                ITankPort target = route.Targets[index];
                bool valid = IsUsable(target) &&
                             !string.Equals(
                                 route.Source.RuntimeId,
                                 target.RuntimeId,
                                 StringComparison.Ordinal) &&
                             string.Equals(
                                 route.Source.ResourceType,
                                 target.ResourceType,
                                 StringComparison.Ordinal) &&
                             route.Source.CanTransferTo(target);

                if (!valid)
                {
                    route.Targets.RemoveAt(index);
                }
            }
        }

        private void CollectActiveTargets(TransferRoute route)
        {
            activeTargets.Clear();
            remainingSpaces.Clear();
            allocations.Clear();
            openTargets.Clear();

            for (int index = 0; index < route.Targets.Count; index++)
            {
                ITankPort target = route.Targets[index];
                double space = Math.Max(0.0, target.Capacity - target.Amount);
                if (space <= Epsilon)
                {
                    continue;
                }

                activeTargets.Add(target);
                remainingSpaces.Add(space);
                allocations.Add(0.0);
                openTargets.Add(true);
            }
        }

        private double PlanEqualAllocation(double budget)
        {
            double remainingBudget = budget;
            int openCount = activeTargets.Count;

            while (remainingBudget > Epsilon && openCount > 0)
            {
                double share = remainingBudget / openCount;
                double allocatedThisPass = 0.0;

                for (int index = 0; index < activeTargets.Count; index++)
                {
                    if (!openTargets[index])
                    {
                        continue;
                    }

                    double allocated = Math.Min(share, remainingSpaces[index]);
                    allocations[index] += allocated;
                    remainingSpaces[index] -= allocated;
                    allocatedThisPass += allocated;

                    if (remainingSpaces[index] <= Epsilon)
                    {
                        openTargets[index] = false;
                        openCount--;
                    }
                }

                if (allocatedThisPass <= Epsilon)
                {
                    break;
                }

                remainingBudget -= allocatedThisPass;
            }

            double total = 0.0;
            for (int index = 0; index < allocations.Count; index++)
            {
                total += allocations[index];
            }

            return total;
        }
    }
}
