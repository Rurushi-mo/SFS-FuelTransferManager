using System.Reflection;
using HarmonyLib;

namespace FuelTransfer.SfsDesktop.Patches
{
    [HarmonyPatch]
    internal static class ResourceModuleTogglePatch
    {
        private static MethodBase TargetMethod()
        {
            return FuelTransferMod.Bindings.ToggleTransferMethod;
        }

        private static bool Prefix(object __instance)
        {
            return !FuelTransferController.TryHandleTankClick(__instance);
        }
    }

    [HarmonyPatch]
    internal static class FuelManagerFixedUpdatePatch
    {
        private static MethodBase TargetMethod()
        {
            return FuelTransferMod.Bindings.FuelManagerFixedUpdateMethod;
        }

        private static void Postfix()
        {
            FuelTransferController.RunFixedTick();
        }
    }

    [HarmonyPatch]
    internal static class FuelTransferDrawerPlayerChangePatch
    {
        private static MethodBase TargetMethod()
        {
            return FuelTransferMod.Bindings.FuelTransferDrawerPlayerChangeMethod;
        }

        private static void Postfix()
        {
            FuelTransferController.OnControlledRocketChanged();
        }
    }

    [HarmonyPatch]
    internal static class FuelTransferDrawerLateUpdatePatch
    {
        private static MethodBase TargetMethod()
        {
            return FuelTransferMod.Bindings.FuelTransferDrawerLateUpdateMethod;
        }

        private static void Prefix(object __instance)
        {
            FuelTransferController.PrepareStockTransferVisuals(__instance);
        }

        private static void Postfix(object __instance)
        {
            FuelTransferController.CompleteStockTransferVisuals(__instance);
        }
    }
}
