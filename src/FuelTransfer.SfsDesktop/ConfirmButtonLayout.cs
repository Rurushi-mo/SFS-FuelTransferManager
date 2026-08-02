using System;

namespace FuelTransfer.SfsDesktop
{
    internal static class ConfirmButtonLayout
    {
        private const double GapPixels = 8.0;

        internal static double GetVerticalOffset(
            double buttonHeight,
            double canvasScale)
        {
            double scale = canvasScale;
            if (double.IsNaN(scale) ||
                double.IsInfinity(scale) ||
                scale <= 0.0)
            {
                scale = 1.0;
            }

            return Math.Abs(buttonHeight) + GapPixels / scale;
        }
    }
}
