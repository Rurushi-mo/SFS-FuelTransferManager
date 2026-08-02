using System;

namespace FuelTransfer.Core
{
    public sealed class PointerGestureGate
    {
        private readonly double dragThresholdSquared;
        private double startX;
        private double startY;

        public PointerGestureGate(double dragThreshold)
        {
            if (dragThreshold < 0.0)
            {
                throw new ArgumentOutOfRangeException("dragThreshold");
            }

            dragThresholdSquared = dragThreshold * dragThreshold;
        }

        public bool IsActive { get; private set; }
        public bool IsDrag { get; private set; }

        public void Begin(double x, double y)
        {
            startX = x;
            startY = y;
            IsActive = true;
            IsDrag = false;
        }

        public void Move(double x, double y)
        {
            if (!IsActive || IsDrag)
            {
                return;
            }

            double deltaX = x - startX;
            double deltaY = y - startY;
            IsDrag =
                deltaX * deltaX + deltaY * deltaY >
                dragThresholdSquared;
        }

        public bool End(double x, double y)
        {
            Move(x, y);
            bool isClick = IsActive && !IsDrag;
            IsActive = false;
            return isClick;
        }

        public void Cancel()
        {
            IsActive = false;
            IsDrag = false;
        }
    }
}
