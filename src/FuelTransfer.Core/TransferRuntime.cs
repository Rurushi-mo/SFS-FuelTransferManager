using System;

namespace FuelTransfer.Core
{
    public sealed class TransferRuntime
    {
        private readonly TransferRegistry registry;
        private readonly TransferScheduler scheduler;

        public TransferRuntime(TransferRegistry registry)
            : this(registry, new TransferScheduler())
        {
        }

        public TransferRuntime(TransferRegistry registry, TransferScheduler scheduler)
        {
            if (registry == null)
            {
                throw new ArgumentNullException("registry");
            }

            if (scheduler == null)
            {
                throw new ArgumentNullException("scheduler");
            }

            this.registry = registry;
            this.scheduler = scheduler;
        }

        public void Tick(
            Func<TransferRoute, double> baseRateProvider,
            double fixedDeltaTime)
        {
            if (baseRateProvider == null)
            {
                throw new ArgumentNullException("baseRateProvider");
            }

            TransferRoute draft = registry.DraftRoute;
            if (draft != null && draft.Targets.Count > 0)
            {
                scheduler.Tick(draft, baseRateProvider(draft), fixedDeltaTime);
                if (draft.State == TransferRouteState.Invalid)
                {
                    registry.CancelDraft();
                }
            }

            for (int index = registry.FinalizedRoutes.Count - 1; index >= 0; index--)
            {
                TransferRoute route = registry.FinalizedRoutes[index];
                scheduler.Tick(route, baseRateProvider(route), fixedDeltaTime);
                registry.ReconcileOccupancy(route);
                if (route.State == TransferRouteState.Invalid)
                {
                    registry.RemoveRoute(route);
                }
            }
        }
    }
}
