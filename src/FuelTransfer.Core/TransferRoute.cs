using System;
using System.Collections.Generic;

namespace FuelTransfer.Core
{
    public enum TransferRouteState
    {
        Active,
        NoResource,
        NoSpace,
        Invalid
    }

    public sealed class TransferRoute
    {
        private readonly List<ITankPort> targets;

        public TransferRoute(ITankPort source, IEnumerable<ITankPort> targets)
        {
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            if (targets == null)
            {
                throw new ArgumentNullException("targets");
            }

            Source = source;
            this.targets = new List<ITankPort>(targets);
            State = TransferRouteState.Active;
        }

        public ITankPort Source { get; private set; }
        public IList<ITankPort> Targets { get { return targets; } }
        public TransferRouteState State { get; internal set; }
    }
}
