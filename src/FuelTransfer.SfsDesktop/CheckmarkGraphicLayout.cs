using System;

namespace FuelTransfer.SfsDesktop
{
    internal struct CheckmarkBounds
    {
        internal CheckmarkBounds(
            double left,
            double right,
            double bottom,
            double top)
        {
            Left = left;
            Right = right;
            Bottom = bottom;
            Top = top;
        }

        internal readonly double Left;
        internal readonly double Right;
        internal readonly double Bottom;
        internal readonly double Top;
    }

    internal static class CheckmarkGraphicLayout
    {
        internal static CheckmarkBounds GetBounds(
            double buttonWidth,
            double buttonHeight)
        {
            ValidateDimension(buttonWidth, "buttonWidth");
            ValidateDimension(buttonHeight, "buttonHeight");

            double halfWidth = buttonWidth * 0.40 * 0.5;
            double halfHeight = buttonHeight * 0.30 * 0.5;
            return new CheckmarkBounds(
                -halfWidth,
                halfWidth,
                -halfHeight,
                halfHeight);
        }

        private static void ValidateDimension(
            double value,
            string parameterName)
        {
            if (value < 0.0 || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName);
            }
        }
    }
}
