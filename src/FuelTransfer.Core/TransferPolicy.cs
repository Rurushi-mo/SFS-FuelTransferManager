using System;

namespace FuelTransfer.Core
{
    public static class TransferPolicy
    {
        public static double GetEfficiency(int activeTargetCount)
        {
            if (activeTargetCount < 1)
            {
                throw new ArgumentOutOfRangeException(
                    "activeTargetCount",
                    "At least one active target is required.");
            }

            if (activeTargetCount == 1)
            {
                return 1.0;
            }

            return 2.0 - (2.0 / (activeTargetCount + 2.0));
        }
    }
}
