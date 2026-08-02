using UnityEngine.UI;

namespace FuelTransfer.SfsDesktop
{
    internal static class CopiedGraphicCleaner
    {
        internal static void HideAllExcept(
            Graphic[] graphics,
            Graphic background)
        {
            if (graphics == null)
            {
                return;
            }

            for (int index = 0; index < graphics.Length; index++)
            {
                Graphic graphic = graphics[index];
                if (graphic != null && graphic != background)
                {
                    graphic.enabled = false;
                }
            }
        }
    }
}
