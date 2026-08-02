using System.Collections.Generic;
using FuelTransfer.SfsDesktop.Patches;
using HarmonyLib;
using ModLoader;
using ModLoader.Helpers;
using UnityEngine;

namespace FuelTransfer.SfsDesktop
{
    public sealed class FuelTransferMod : Mod
    {
        private readonly Dictionary<string, string> dependencies =
            new Dictionary<string, string>();

        public static FuelTransferMod Main { get; private set; }
        public static SfsBindings Bindings { get; private set; }
        public static bool IsCompatible { get; private set; }

        public override string ModNameID { get { return "FuelTransferManager"; } }
        public override string DisplayName { get { return "Multi-path Fuel Transfer"; } }
        public override string Author { get { return "FuelTransferManager contributors"; } }
        public override string MinimumGameVersionNecessary { get { return "1.6.00.16"; } }
        public override string ModVersion { get { return "1.0.0"; } }
        public override string Description
        {
            get
            {
                return "Adds independent and one-to-many fuel transfer routes.";
            }
        }

        public override Dictionary<string, string> Dependencies
        {
            get { return dependencies; }
        }

        public override void Early_Load()
        {
            Main = this;

            string error;
            SfsBindings bindings;
            if (!SfsBindings.TryCreate(out bindings, out error))
            {
                Debug.LogError("[FuelTransferManager] Compatibility check failed: " + error);
                IsCompatible = false;
                return;
            }

            Bindings = bindings;
            IsCompatible = true;

            Harmony harmony = new Harmony(ModNameID);
            harmony.PatchAll(typeof(ResourceModuleTogglePatch).Assembly);

            SceneHelper.OnWorldSceneLoaded += OnWorldSceneLoaded;
            SceneHelper.OnBuildSceneLoaded += OnNonWorldSceneLoaded;
            Debug.Log("[FuelTransferManager] Runtime bindings initialized.");
        }

        public override void Load()
        {
        }

        private void OnWorldSceneLoaded()
        {
            if (IsCompatible)
            {
                FuelTransferController.Attach(Bindings);
            }
        }

        private void OnNonWorldSceneLoaded()
        {
            FuelTransferController.Detach();
        }
    }
}
