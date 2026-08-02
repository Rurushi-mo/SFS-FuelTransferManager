using System;
using System.Reflection;
using SFS.Input;
using SFS.UI;
using UnityEngine;
using UnityEngine.UI;
using StockButton = SFS.UI.Button;

namespace FuelTransfer.SfsDesktop
{
    internal sealed class NativeConfirmControl
    {
        private const string ConfirmName = "FuelTransferManager.Confirm";

        private readonly SfsBindings bindings;
        private readonly Action onConfirm;
        private StockButton sourceButton;
        private Graphic sourceGlyph;
        private Image sourceBackground;
        private GameObject confirmObject;
        private StockButton confirmButton;
        private Image confirmBackground;
        private SharpCheckmarkGraphic checkmark;
        private RectTransform confirmRect;
        private Canvas rootCanvas;
        private bool warnedMissingStockButton;

        public NativeConfirmControl(
            SfsBindings bindings,
            Action onConfirm)
        {
            if (bindings == null)
            {
                throw new ArgumentNullException("bindings");
            }

            if (onConfirm == null)
            {
                throw new ArgumentNullException("onConfirm");
            }

            this.bindings = bindings;
            this.onConfirm = onConfirm;
        }

        public void Sync(bool visible)
        {
            StockButton current =
                bindings.GetStockAddStageButton() as StockButton;
            if (sourceButton != current)
            {
                Dispose();
            }

            if (!visible)
            {
                if (confirmObject != null)
                {
                    confirmObject.SetActive(false);
                }

                return;
            }

            if (confirmObject == null)
            {
                if (current == null ||
                    current.gameObject == null ||
                    current.transform == null)
                {
                    WarnMissingStockButtonOnce();
                    return;
                }

                CreateFromStockButton(current);
                if (confirmObject == null)
                {
                    WarnMissingStockButtonOnce();
                    return;
                }

                warnedMissingStockButton = false;
            }

            confirmObject.SetActive(true);
            SyncStyleAndLayout();
        }

        public void Dispose()
        {
            if (confirmObject != null)
            {
                confirmObject.SetActive(false);
                UnityEngine.Object.Destroy(confirmObject);
            }

            sourceButton = null;
            sourceGlyph = null;
            sourceBackground = null;
            confirmObject = null;
            confirmButton = null;
            confirmBackground = null;
            checkmark = null;
            confirmRect = null;
            rootCanvas = null;
        }

        private void CreateFromStockButton(StockButton stock)
        {
            GameObject clone = UnityEngine.Object.Instantiate(
                stock.gameObject,
                stock.transform.parent,
                false);
            if (clone == null)
            {
                return;
            }

            clone.name = ConfirmName;
            clone.transform.SetSiblingIndex(stock.transform.GetSiblingIndex());

            StockButton nativeButton = clone.GetComponent<StockButton>();
            if (nativeButton == null)
            {
                UnityEngine.Object.Destroy(clone);
                return;
            }

            DisableCopiedBehaviours(clone, nativeButton);
            ResetNativeEvents(nativeButton);

            Image stockBackground = FindLargestImage(stock.gameObject);
            Image clonedBackground = FindLargestImage(clone);
            if (stockBackground == null || clonedBackground == null)
            {
                UnityEngine.Object.Destroy(clone);
                return;
            }

            Graphic stockGlyph = FindGlyphGraphic(
                stock.gameObject,
                stockBackground);
            CopiedGraphicCleaner.HideAllExcept(
                clone.GetComponentsInChildren<Graphic>(true),
                clonedBackground);

            LayoutElement layout = clone.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = clone.AddComponent<LayoutElement>();
            }
            layout.ignoreLayout = true;

            SharpCheckmarkGraphic sharpCheckmark = CreateCheckmark(clone);
            sourceButton = stock;
            sourceBackground = stockBackground;
            sourceGlyph = stockGlyph;
            confirmObject = clone;
            confirmButton = nativeButton;
            confirmBackground = clonedBackground;
            checkmark = sharpCheckmark;
            confirmRect = clone.GetComponent<RectTransform>();
            rootCanvas = clone.GetComponentInParent<Canvas>();

            confirmButton.clickEvent = new ClickUnityEvent();
            confirmButton.clickEvent.AddListener(HandleNativeClick);
            confirmButton.noClickSound = false;
            confirmButton.skipRaycast = false;
            confirmButton.SetEnabled(true);
            SyncStyleAndLayout();
        }

        private static void DisableCopiedBehaviours(
            GameObject clone,
            StockButton nativeButton)
        {
            MonoBehaviour[] behaviours =
                clone.GetComponentsInChildren<MonoBehaviour>(true);
            for (int index = 0; index < behaviours.Length; index++)
            {
                MonoBehaviour behaviour = behaviours[index];
                if (behaviour == null ||
                    behaviour == nativeButton ||
                    behaviour is Graphic ||
                    behaviour is LayoutElement)
                {
                    continue;
                }

                behaviour.enabled = false;
            }
        }

        private static void ResetNativeEvents(StockButton button)
        {
            Clear(button.onDown);
            Clear(button.onHold);
            Clear(button.onUp);
            Clear(button.onClick);
            Clear(button.onClickDisabled);
            Clear(button.onRightClick);
            Clear(button.onLongClick);
            Clear(button.onScroll);
            Clear(button.onZoom);
            button.clickEvent = new ClickUnityEvent();
        }

        private static void Clear<T>(OptionalDelegate<T> value)
        {
            if (value != null)
            {
                value.Clear();
            }
        }

        private static SharpCheckmarkGraphic CreateCheckmark(GameObject parent)
        {
            GameObject root = new GameObject(
                "FuelTransferManager.Checkmark",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(SharpCheckmarkGraphic));
            root.transform.SetParent(parent.transform, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            SharpCheckmarkGraphic graphic =
                root.GetComponent<SharpCheckmarkGraphic>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private void HandleNativeClick(OnInputEndData data)
        {
            onConfirm();
        }

        private void SyncStyleAndLayout()
        {
            if (sourceButton == null ||
                sourceBackground == null ||
                confirmBackground == null ||
                confirmRect == null)
            {
                return;
            }

            CopyBackgroundStyle(sourceBackground, confirmBackground);
            if (sourceGlyph == null || !sourceGlyph.gameObject.activeInHierarchy)
            {
                sourceGlyph = FindGlyphGraphic(
                    sourceButton.gameObject,
                    sourceBackground);
            }

            if (checkmark != null)
            {
                checkmark.color = sourceGlyph == null
                    ? Color.white
                    : sourceGlyph.color;
                checkmark.SetVerticesDirty();
            }

            RectTransform sourceRect =
                sourceButton.GetComponent<RectTransform>();
            if (sourceRect == null)
            {
                return;
            }

            confirmRect.anchorMin = sourceRect.anchorMin;
            confirmRect.anchorMax = sourceRect.anchorMax;
            confirmRect.pivot = sourceRect.pivot;
            confirmRect.sizeDelta = sourceRect.sizeDelta;
            confirmRect.localScale = sourceRect.localScale;
            confirmRect.localRotation = sourceRect.localRotation;

            float scale = rootCanvas == null
                ? 1.0f
                : rootCanvas.scaleFactor;
            float height = Mathf.Abs(sourceRect.rect.height);
            float verticalOffset = (float)
                ConfirmButtonLayout.GetVerticalOffset(height, scale);
            confirmRect.anchoredPosition = new Vector2(
                sourceRect.anchoredPosition.x,
                sourceRect.anchoredPosition.y + verticalOffset);
            ClampToSafeAreaTop();
        }

        private void ClampToSafeAreaTop()
        {
            if (rootCanvas == null || confirmRect == null)
            {
                return;
            }

            Vector3[] corners = new Vector3[4];
            confirmRect.GetWorldCorners(corners);
            Camera camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : rootCanvas.worldCamera;
            Vector2 topRight = RectTransformUtility.WorldToScreenPoint(
                camera,
                corners[2]);
            float overflow = topRight.y - Screen.safeArea.yMax;
            if (overflow > 0.0f)
            {
                float scale = Mathf.Max(0.0001f, rootCanvas.scaleFactor);
                confirmRect.anchoredPosition -=
                    new Vector2(0.0f, overflow / scale);
            }
        }

        private static void CopyBackgroundStyle(Image source, Image target)
        {
            target.sprite = source.sprite;
            target.overrideSprite = source.overrideSprite;
            target.color = source.color;
            target.material = source.material;
            target.type = source.type;
            target.preserveAspect = source.preserveAspect;
            target.fillCenter = source.fillCenter;
            target.fillMethod = source.fillMethod;
            target.fillAmount = source.fillAmount;
            target.fillClockwise = source.fillClockwise;
            target.fillOrigin = source.fillOrigin;
        }

        private static Image FindLargestImage(GameObject root)
        {
            Image[] images = root.GetComponentsInChildren<Image>(true);
            Image largest = null;
            float largestArea = -1.0f;
            for (int index = 0; index < images.Length; index++)
            {
                Image image = images[index];
                if (image == null)
                {
                    continue;
                }

                Rect rect = image.rectTransform.rect;
                float area = Mathf.Abs(rect.width * rect.height);
                if (area > largestArea)
                {
                    largestArea = area;
                    largest = image;
                }
            }

            return largest;
        }

        private static Graphic FindGlyphGraphic(
            GameObject root,
            Image background)
        {
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            Graphic fallback = null;
            float fallbackScore = float.MinValue;
            for (int index = 0; index < graphics.Length; index++)
            {
                Graphic graphic = graphics[index];
                if (graphic == null || graphic == background)
                {
                    continue;
                }

                string content;
                if (TryReadText(graphic, out content) &&
                    string.Equals(content.Trim(), "+", StringComparison.Ordinal))
                {
                    return graphic;
                }

                Color color = graphic.color;
                float brightness = color.r + color.g + color.b;
                Rect rect = graphic.rectTransform.rect;
                float area = Mathf.Abs(rect.width * rect.height);
                float score = brightness * 100000.0f - area;
                if (score > fallbackScore)
                {
                    fallbackScore = score;
                    fallback = graphic;
                }
            }

            return fallback;
        }

        private static bool TryReadText(
            Component component,
            out string text)
        {
            Text unityText = component as Text;
            if (unityText != null)
            {
                text = unityText.text ?? string.Empty;
                return true;
            }

            PropertyInfo property = component.GetType().GetProperty(
                "text",
                BindingFlags.Instance | BindingFlags.Public) ??
                component.GetType().GetProperty(
                    "Text",
                    BindingFlags.Instance | BindingFlags.Public);
            if (property != null && property.PropertyType == typeof(string))
            {
                text = property.GetValue(component, null) as string ??
                    string.Empty;
                return true;
            }

            text = string.Empty;
            return false;
        }

        private void WarnMissingStockButtonOnce()
        {
            if (warnedMissingStockButton)
            {
                return;
            }

            Debug.LogWarning(
                "[FuelTransferManager] Stock staging add button is unavailable; " +
                "confirmation control is waiting.");
            warnedMissingStockButton = true;
        }
    }
}
