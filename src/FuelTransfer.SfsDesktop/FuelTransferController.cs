using System;
using FuelTransfer.Core;
using UnityEngine;

namespace FuelTransfer.SfsDesktop
{
    public sealed class FuelTransferController : MonoBehaviour
    {
        private static FuelTransferController instance;
        private static readonly FixedStepTickGate TickGate =
            new FixedStepTickGate();

        private SfsBindings bindings;
        private TransferRegistry registry;
        private TransferRuntime runtime;
        private StockTransferVisualizer visualizer;
        private NativeConfirmControl confirmControl;
        private readonly PointerGestureGate pointerGesture =
            new PointerGestureGate(12.0);
        private string toast;
        private float toastUntil;
        private int lastPointerReleaseFrame = -1;
        private bool lastPointerReleaseWasClick = true;

        public static void Attach(SfsBindings bindings)
        {
            Detach();
            TickGate.Reset();
            GameObject root = new GameObject("FuelTransferManager.Runtime");
            instance = root.AddComponent<FuelTransferController>();
            instance.Initialize(bindings);
        }

        public static void Detach()
        {
            if (instance != null)
            {
                if (instance.confirmControl != null)
                {
                    instance.confirmControl.Dispose();
                }

                if (instance.visualizer != null)
                {
                    instance.visualizer.Restore();
                }

                if (instance.registry != null)
                {
                    instance.registry.ClearAll();
                }

                Destroy(instance.gameObject);
                instance = null;
            }
        }

        public static bool TryHandleTankClick(object module)
        {
            if (instance == null ||
                !FuelTransferMod.IsCompatible ||
                !instance.bindings.IsResourceModule(module))
            {
                return false;
            }

            if (instance.IsTankClickGesture())
            {
                instance.HandleTankClick(module);
            }

            return true;
        }

        public static void OnControlledRocketChanged()
        {
            if (instance == null)
            {
                return;
            }

            instance.visualizer.Restore();
            instance.registry.ClearAll();
        }

        public static void PrepareStockTransferVisuals(object drawer)
        {
            if (instance == null || !FuelTransferMod.IsCompatible)
            {
                return;
            }

            try
            {
                instance.visualizer.Prepare(drawer, instance.registry);
            }
            catch (Exception error)
            {
                instance.visualizer.Restore();
                Debug.LogError(
                    "[FuelTransferManager] Stock visual preparation failed: " +
                    error);
            }
        }

        public static void CompleteStockTransferVisuals(object drawer)
        {
            if (instance == null || !FuelTransferMod.IsCompatible)
            {
                return;
            }

            try
            {
                instance.visualizer.Complete(drawer);
            }
            catch (Exception error)
            {
                instance.visualizer.Restore();
                Debug.LogError(
                    "[FuelTransferManager] Stock visual drawing failed: " +
                    error);
            }
        }

        public static void RunFixedTick()
        {
            if (instance == null || !FuelTransferMod.IsCompatible)
            {
                return;
            }

            if (!TickGate.ShouldRun(Time.fixedTime))
            {
                return;
            }

            try
            {
                instance.runtime.Tick(
                    instance.GetBaseRate,
                    instance.bindings.GetFixedDeltaTime());
            }
            catch (Exception error)
            {
                Debug.LogError("[FuelTransferManager] Transfer tick failed: " + error);
                instance.registry.ClearAll();
            }
        }

        private void Initialize(SfsBindings value)
        {
            bindings = value;
            registry = new TransferRegistry();
            runtime = new TransferRuntime(registry);
            visualizer = new StockTransferVisualizer(bindings);
            confirmControl = new NativeConfirmControl(bindings, ConfirmDraft);
        }

        private void HandleTankClick(object module)
        {
            TransferInteractionResult result;
            try
            {
                result = registry.HandleTankClick(new SfsTankPort(bindings, module));
            }
            catch (Exception error)
            {
                Debug.LogError("[FuelTransferManager] Tank selection failed: " + error);
                ShowToast("Fuel tank is not compatible");
                return;
            }

            if (result == TransferInteractionResult.RejectedOccupied)
            {
                ShowToast("Tank already belongs to another route");
            }
            else if (result == TransferInteractionResult.RejectedIncompatible)
            {
                ShowToast("Tanks cannot transfer this resource");
            }
            else if (result == TransferInteractionResult.RouteStopped)
            {
                ShowToast("Transfer route stopped");
            }

        }

        private void ConfirmDraft()
        {
            registry.ConfirmDraft();
        }

        private double GetBaseRate(TransferRoute route)
        {
            SfsTankPort source = route.Source as SfsTankPort;
            if (source == null)
            {
                throw new InvalidOperationException("Route source is not an SFS tank.");
            }

            return source.BaseRate;
        }

        private void ShowToast(string message)
        {
            toast = message;
            toastUntil = Time.unscaledTime + 2.0f;
        }

        private void Update()
        {
            UpdatePointerGesture();
            if (confirmControl != null && registry != null)
            {
                confirmControl.Sync(registry.DraftRoute != null);
            }
        }

        private void UpdatePointerGesture()
        {
            Vector3 pointer = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                pointerGesture.Begin(pointer.x, pointer.y);
            }

            if (Input.GetMouseButton(0))
            {
                pointerGesture.Move(pointer.x, pointer.y);
            }

            if (Input.GetMouseButtonUp(0))
            {
                lastPointerReleaseWasClick = pointerGesture.End(pointer.x, pointer.y);
                lastPointerReleaseFrame = Time.frameCount;
            }
        }

        private bool IsTankClickGesture()
        {
            if (pointerGesture.IsActive && pointerGesture.IsDrag)
            {
                return false;
            }

            return lastPointerReleaseFrame != Time.frameCount ||
                   lastPointerReleaseWasClick;
        }

        private void OnGUI()
        {
            int savedDepth = GUI.depth;
            GUI.depth = -1000;
            if (!string.IsNullOrEmpty(toast) && Time.unscaledTime < toastUntil)
            {
                GUI.Box(
                    new Rect((Screen.width - 360.0f) / 2.0f, 36.0f, 360.0f, 42.0f),
                    toast);
            }
            GUI.depth = savedDepth;
        }
    }
}
