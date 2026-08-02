namespace FuelTransfer.Core
{
    public sealed class FixedStepTickGate
    {
        private bool hasProcessedStep;
        private float lastProcessedFixedTime;

        public bool ShouldRun(float fixedTime)
        {
            if (hasProcessedStep && fixedTime == lastProcessedFixedTime)
            {
                return false;
            }

            hasProcessedStep = true;
            lastProcessedFixedTime = fixedTime;
            return true;
        }

        public void Reset()
        {
            hasProcessedStep = false;
            lastProcessedFixedTime = 0.0f;
        }
    }
}
