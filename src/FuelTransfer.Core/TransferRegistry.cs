using System;
using System.Collections.Generic;

namespace FuelTransfer.Core
{
    public enum TransferInteractionResult
    {
        DraftStarted,
        DraftCancelled,
        DraftTargetAdded,
        DraftTargetRemoved,
        RouteFinalized,
        RouteStopped,
        RouteTargetEditStarted,
        RejectedInvalid,
        RejectedOccupied,
        RejectedIncompatible
    }

    public sealed class TransferRegistry
    {
        private readonly List<TransferRoute> finalizedRoutes =
            new List<TransferRoute>();
        private readonly Dictionary<string, TransferRoute> occupancy =
            new Dictionary<string, TransferRoute>(StringComparer.Ordinal);
        private readonly List<string> occupancyKeysToRelease =
            new List<string>();

        public TransferRoute DraftRoute { get; private set; }
        public IList<TransferRoute> FinalizedRoutes { get { return finalizedRoutes; } }

        public TransferInteractionResult HandleTankClick(ITankPort tank)
        {
            if (!IsSelectable(tank))
            {
                return TransferInteractionResult.RejectedInvalid;
            }

            if (DraftRoute != null)
            {
                TransferRoute existingDuringDraft;
                if (occupancy.TryGetValue(
                    tank.RuntimeId,
                    out existingDuringDraft))
                {
                    return HandleOccupiedClickDuringDraft(
                        tank,
                        existingDuringDraft);
                }

                return HandleDraftClick(tank);
            }

            TransferRoute existing;
            if (occupancy.TryGetValue(tank.RuntimeId, out existing))
            {
                StopRoute(existing);
                return TransferInteractionResult.RouteStopped;
            }

            DraftRoute = new TransferRoute(tank, new ITankPort[0]);
            return TransferInteractionResult.DraftStarted;
        }

        public TransferInteractionResult ConfirmDraft()
        {
            if (DraftRoute == null)
            {
                return TransferInteractionResult.DraftCancelled;
            }

            if (DraftRoute.Targets.Count == 0)
            {
                DraftRoute = null;
                return TransferInteractionResult.DraftCancelled;
            }

            TransferRoute route = DraftRoute;
            DraftRoute = null;
            finalizedRoutes.Add(route);
            Occupy(route.Source.RuntimeId, route);
            for (int index = 0; index < route.Targets.Count; index++)
            {
                Occupy(route.Targets[index].RuntimeId, route);
            }

            return TransferInteractionResult.RouteFinalized;
        }

        public bool IsOccupied(string runtimeId)
        {
            return runtimeId != null && occupancy.ContainsKey(runtimeId);
        }

        public void CancelDraft()
        {
            DraftRoute = null;
        }

        public void ClearAll()
        {
            DraftRoute = null;
            finalizedRoutes.Clear();
            occupancy.Clear();
        }

        public bool RemoveRoute(TransferRoute route)
        {
            if (route == null || !finalizedRoutes.Contains(route))
            {
                return false;
            }

            StopRoute(route);
            return true;
        }

        internal void ReconcileOccupancy(TransferRoute route)
        {
            occupancyKeysToRelease.Clear();
            foreach (KeyValuePair<string, TransferRoute> pair in occupancy)
            {
                if (object.ReferenceEquals(pair.Value, route) &&
                    !RouteContains(route, pair.Key))
                {
                    occupancyKeysToRelease.Add(pair.Key);
                }
            }

            for (int index = 0; index < occupancyKeysToRelease.Count; index++)
            {
                occupancy.Remove(occupancyKeysToRelease[index]);
            }
        }

        private TransferInteractionResult HandleDraftClick(ITankPort tank)
        {
            if (string.Equals(
                DraftRoute.Source.RuntimeId,
                tank.RuntimeId,
                StringComparison.Ordinal))
            {
                DraftRoute = null;
                return TransferInteractionResult.DraftCancelled;
            }

            int targetIndex = FindDraftTarget(tank.RuntimeId);
            if (targetIndex >= 0)
            {
                DraftRoute.Targets.RemoveAt(targetIndex);
                return TransferInteractionResult.DraftTargetRemoved;
            }

            if (occupancy.ContainsKey(tank.RuntimeId))
            {
                return TransferInteractionResult.RejectedOccupied;
            }

            if (!AreCompatible(DraftRoute.Source, tank))
            {
                return TransferInteractionResult.RejectedIncompatible;
            }

            DraftRoute.Targets.Add(tank);
            return TransferInteractionResult.DraftTargetAdded;
        }

        private TransferInteractionResult HandleOccupiedClickDuringDraft(
            ITankPort clickedTank,
            TransferRoute existingRoute)
        {
            bool clickedSource = string.Equals(
                existingRoute.Source.RuntimeId,
                clickedTank.RuntimeId,
                StringComparison.Ordinal);

            ConfirmDraft();

            if (clickedSource)
            {
                StopRoute(existingRoute);
                return TransferInteractionResult.RouteStopped;
            }

            List<ITankPort> remainingTargets = new List<ITankPort>();
            for (int index = 0;
                index < existingRoute.Targets.Count;
                index++)
            {
                ITankPort target = existingRoute.Targets[index];
                if (!string.Equals(
                    target.RuntimeId,
                    clickedTank.RuntimeId,
                    StringComparison.Ordinal))
                {
                    remainingTargets.Add(target);
                }
            }

            ITankPort source = existingRoute.Source;
            StopRoute(existingRoute);
            DraftRoute = new TransferRoute(source, remainingTargets);
            return TransferInteractionResult.RouteTargetEditStarted;
        }

        private int FindDraftTarget(string runtimeId)
        {
            for (int index = 0; index < DraftRoute.Targets.Count; index++)
            {
                if (string.Equals(
                    DraftRoute.Targets[index].RuntimeId,
                    runtimeId,
                    StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return -1;
        }

        private static bool IsSelectable(ITankPort tank)
        {
            return tank != null &&
                   tank.IsValid &&
                   !string.IsNullOrEmpty(tank.RuntimeId) &&
                   !string.IsNullOrEmpty(tank.ResourceType);
        }

        private static bool AreCompatible(ITankPort source, ITankPort target)
        {
            return IsSelectable(source) &&
                   IsSelectable(target) &&
                   string.Equals(
                       source.ResourceType,
                       target.ResourceType,
                       StringComparison.Ordinal) &&
                   source.CanTransferTo(target);
        }

        private void StopRoute(TransferRoute route)
        {
            finalizedRoutes.Remove(route);
            occupancyKeysToRelease.Clear();
            foreach (KeyValuePair<string, TransferRoute> pair in occupancy)
            {
                if (object.ReferenceEquals(pair.Value, route))
                {
                    occupancyKeysToRelease.Add(pair.Key);
                }
            }

            for (int index = 0; index < occupancyKeysToRelease.Count; index++)
            {
                occupancy.Remove(occupancyKeysToRelease[index]);
            }
        }

        private void Occupy(string runtimeId, TransferRoute route)
        {
            occupancy.Add(runtimeId, route);
        }

        private static bool RouteContains(TransferRoute route, string runtimeId)
        {
            if (string.Equals(
                route.Source.RuntimeId,
                runtimeId,
                StringComparison.Ordinal))
            {
                return true;
            }

            for (int index = 0; index < route.Targets.Count; index++)
            {
                if (string.Equals(
                    route.Targets[index].RuntimeId,
                    runtimeId,
                    StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
