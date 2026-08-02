using System;
using System.Collections.Generic;
using System.Reflection;

public sealed class OptionalDelegate<T>
{
    public void Clear()
    {
    }
}

namespace SFS.Input
{
    public struct OnInputStartData { }
    public struct OnInputStayData { }
    public struct OnInputEndData { }
    public struct OnTouchLongClickData { }
    public struct ZoomData { }
}

namespace SFS.UI
{
    using SFS.Input;
    using UnityEngine;

    public sealed class HoldUnityEvent
    {
    }

    public sealed class ClickUnityEvent
    {
        public void AddListener(Action<OnInputEndData> listener)
        {
        }
    }

    public class Button : MonoBehaviour
    {
        public HoldUnityEvent holdEvent = new HoldUnityEvent();
        public ClickUnityEvent clickEvent = new ClickUnityEvent();
        public OptionalDelegate<OnInputStartData> onDown =
            new OptionalDelegate<OnInputStartData>();
        public OptionalDelegate<OnInputStayData> onHold =
            new OptionalDelegate<OnInputStayData>();
        public OptionalDelegate<OnInputEndData> onUp =
            new OptionalDelegate<OnInputEndData>();
        public OptionalDelegate<OnInputEndData> onClick =
            new OptionalDelegate<OnInputEndData>();
        public OptionalDelegate<OnInputEndData> onClickDisabled =
            new OptionalDelegate<OnInputEndData>();
        public OptionalDelegate<OnInputEndData> onRightClick =
            new OptionalDelegate<OnInputEndData>();
        public OptionalDelegate<OnTouchLongClickData> onLongClick =
            new OptionalDelegate<OnTouchLongClickData>();
        public OptionalDelegate<float> onScroll = new OptionalDelegate<float>();
        public OptionalDelegate<ZoomData> onZoom =
            new OptionalDelegate<ZoomData>();
        public bool noClickSound;
        public bool skipRaycast;

        public void SetEnabled(bool enabled)
        {
        }
    }
}

namespace HarmonyLib
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class HarmonyPatch : Attribute
    {
    }

    public sealed class Harmony
    {
        public Harmony(string id)
        {
        }

        public void PatchAll(Assembly assembly)
        {
        }
    }
}

namespace ModLoader
{
    public abstract class Mod
    {
        public abstract string ModNameID { get; }
        public abstract string DisplayName { get; }
        public abstract string Author { get; }
        public abstract string MinimumGameVersionNecessary { get; }
        public abstract string ModVersion { get; }
        public abstract string Description { get; }
        public abstract Dictionary<string, string> Dependencies { get; }
        public abstract void Early_Load();
        public abstract void Load();
    }
}

namespace ModLoader.Helpers
{
    public static class SceneHelper
    {
#pragma warning disable 0067
        public static event Action OnWorldSceneLoaded;
        public static event Action OnBuildSceneLoaded;
#pragma warning restore 0067
    }
}

namespace UnityEngine
{
    public class Object
    {
        public string name;
        public HideFlags hideFlags;

        public static implicit operator bool(Object value)
        {
            return value != null;
        }

        public static void Destroy(Object value)
        {
        }

        public static Object Instantiate(Object value)
        {
            return value;
        }

        public static T Instantiate<T>(
            T value,
            Transform parent,
            bool worldPositionStays)
            where T : Object
        {
            return value;
        }

        public static T[] FindObjectsOfType<T>() where T : Object
        {
            return new T[0];
        }

        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode)
            where T : Object
        {
            return new T[0];
        }

        public int GetInstanceID()
        {
            return 1;
        }
    }

    public enum FindObjectsSortMode
    {
        None
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform;

        public T GetComponent<T>() where T : Component
        {
            return null;
        }

        public T GetComponentInParent<T>() where T : Component
        {
            return null;
        }

        public T GetComponentInChildren<T>(bool includeInactive)
            where T : Component
        {
            return null;
        }
    }

    public class Behaviour : Component
    {
        public bool enabled;
    }

    public class MonoBehaviour : Behaviour
    {
    }

    public class Transform : Component
    {
        public Transform parent;
        public Vector3 position;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 localScale;
        public int childCount;

        public void SetParent(Transform parent, bool worldPositionStays)
        {
        }

        public int GetSiblingIndex()
        {
            return 0;
        }

        public void SetSiblingIndex(int index)
        {
        }

        public bool IsChildOf(Transform parent)
        {
            return false;
        }

        public Transform Find(string path)
        {
            return null;
        }
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin;
        public Vector2 anchorMax;
        public Vector2 pivot;
        public Vector2 sizeDelta;
        public Vector2 anchoredPosition;
        public Vector2 offsetMin;
        public Vector2 offsetMax;
        public Rect rect;

        public void GetWorldCorners(Vector3[] corners)
        {
        }
    }

    public class GameObject : Object
    {
        public GameObject(string name, params Type[] components)
        {
            this.name = name;
            transform = new RectTransform();
        }

        public Transform transform;
        public bool activeInHierarchy;

        public T AddComponent<T>() where T : Component
        {
            return null;
        }

        public T GetComponent<T>() where T : Component
        {
            return null;
        }

        public T GetComponentInParent<T>() where T : Component
        {
            return null;
        }

        public T[] GetComponentsInChildren<T>(bool includeInactive)
            where T : Component
        {
            return new T[0];
        }

        public void SetActive(bool active)
        {
        }
    }

    public struct Vector2
    {
        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public float x;
        public float y;
        public float magnitude { get { return 0.0f; } }
        public static Vector2 zero { get { return new Vector2(0.0f, 0.0f); } }
        public static Vector2 one { get { return new Vector2(1.0f, 1.0f); } }

        public static Vector2 operator -(Vector2 left, Vector2 right)
        {
            return new Vector2();
        }

        public static Vector2 operator +(Vector2 left, Vector2 right)
        {
            return new Vector2();
        }
    }

    public struct Vector3
    {
        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public float x;
        public float y;
        public float z;

        public float magnitude { get { return 0.0f; } }

        public static Vector3 operator -(Vector3 left, Vector3 right)
        {
            return new Vector3();
        }
    }

    public struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z)
        {
            return new Quaternion();
        }
    }

    public struct Rect
    {
        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
            xMax = x + width;
            yMin = y;
            yMax = y + height;
            size = new Vector2(width, height);
        }

        public float x;
        public float y;
        public float width;
        public float height;
        public float xMax;
        public float yMax;
        public float yMin;
        public Vector2 size;
        public Vector2 center {
            get { return new Vector2(x + width * 0.5f, y + height * 0.5f); }
        }
    }

    public struct Color
    {
        public Color(float r, float g, float b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = 1.0f;
        }

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        public static Color white { get { return new Color(); } }
        public static Color gray { get { return new Color(); } }
        public static Color clear { get { return new Color(); } }
        public float r;
        public float g;
        public float b;
        public float a;
    }

    public struct UIVertex
    {
        public static UIVertex simpleVert { get { return new UIVertex(); } }
        public Color color;
        public Vector3 position;
        public Vector2 uv0;
    }

    public struct Color32
    {
        public Color32(byte r, byte g, byte b, byte a)
        {
        }

        public static implicit operator Color(Color32 value)
        {
            return new Color();
        }
    }

    public static class Time
    {
        public static float fixedDeltaTime;
        public static float unscaledTime;
        public static float fixedTime;
        public static int frameCount;
    }

    public static class Input
    {
        public static Vector3 mousePosition;

        public static bool GetMouseButtonDown(int button)
        {
            return false;
        }

        public static bool GetMouseButton(int button)
        {
            return false;
        }

        public static bool GetMouseButtonUp(int button)
        {
            return false;
        }
    }

    public static class Screen
    {
        public static int width;
        public static int height;
        public static Rect safeArea;
    }

    public static class Debug
    {
        public static void Log(object message)
        {
        }

        public static void LogError(object message)
        {
        }

        public static void LogWarning(object message)
        {
        }
    }

    public static class Resources
    {
        public static T GetBuiltinResource<T>(string path) where T : Object
        {
            return null;
        }
    }

    public class Font : Object
    {
    }

    public class Sprite : Object
    {
    }

    public class Material : Object
    {
    }

    public class Texture : Object
    {
    }

    public class Texture2D : Texture
    {
        public Texture2D(
            int width,
            int height,
            TextureFormat format,
            bool mipChain)
        {
        }

        public TextureWrapMode wrapMode;
        public FilterMode filterMode;

        public void SetPixels(Color[] colors)
        {
        }

        public void SetPixels32(Color32[] colors)
        {
        }

        public void Apply(bool updateMipmaps, bool makeNoLongerReadable)
        {
        }
    }

    public enum TextureFormat
    {
        RGBA32
    }

    public enum TextureWrapMode
    {
        Repeat,
        Clamp
    }

    public enum FilterMode
    {
        Bilinear
    }

    public enum HideFlags
    {
        HideAndDontSave
    }

    public enum ScaleMode
    {
        StretchToFill
    }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;

        public static float Atan2(float y, float x)
        {
            return 0.0f;
        }

        public static float Sqrt(float value)
        {
            return 0.0f;
        }

        public static float Repeat(float value, float length)
        {
            return 0.0f;
        }

        public static float Clamp(float value, float minimum, float maximum)
        {
            return value;
        }

        public static int Clamp(int value, int minimum, int maximum)
        {
            return value;
        }

        public static int RoundToInt(float value)
        {
            return 0;
        }

        public static float Abs(float value)
        {
            return value < 0.0f ? -value : value;
        }

        public static float Max(float first, float second)
        {
            return first > second ? first : second;
        }
    }

    public static class RectTransformUtility
    {
        public static Vector2 WorldToScreenPoint(Camera camera, Vector3 position)
        {
            return new Vector2(position.x, position.y);
        }
    }

    public enum TextAnchor
    {
        MiddleCenter
    }

    public enum FontStyle
    {
        Normal,
        Bold
    }

    public class GUIStyleState
    {
        public Texture2D background;
        public Color textColor;
    }

    public class RectOffset
    {
        public RectOffset(int left, int right, int top, int bottom)
        {
        }
    }

    public class GUIStyle
    {
        public GUIStyle(GUIStyle other)
        {
        }

        public TextAnchor alignment;
        public FontStyle fontStyle;
        public int fontSize;
        public Font font;
        public GUIStyleState normal = new GUIStyleState();
        public GUIStyleState hover = new GUIStyleState();
        public GUIStyleState active = new GUIStyleState();
        public GUIStyleState focused = new GUIStyleState();
        public RectOffset border;
        public RectOffset padding;
    }

    public class GUISkin
    {
        public GUIStyle label = new GUIStyle(null);
        public GUIStyle button = new GUIStyle(null);
    }

    public static class GUI
    {
        public static GUISkin skin = new GUISkin();
        public static Color color;
        public static int depth;
        public static Matrix4x4 matrix;

        public static void Box(Rect rect, string text)
        {
        }

        public static void Label(Rect rect, string text, GUIStyle style)
        {
        }

        public static bool Button(Rect rect, string text, GUIStyle style)
        {
            return false;
        }

        public static void DrawTexture(
            Rect rect,
            Texture2D texture,
            ScaleMode scaleMode,
            bool alphaBlend)
        {
        }

        public static void DrawTextureWithTexCoords(
            Rect rect,
            Texture2D texture,
            Rect textureCoordinates,
            bool alphaBlend)
        {
        }
    }

    public struct Matrix4x4
    {
    }

    public static class GUIUtility
    {
        public static void RotateAroundPivot(float angle, Vector2 pivotPoint)
        {
        }
    }

    public class Camera : Object
    {
        public static Camera main;
        public bool orthographic;
        public float orthographicSize;

        public Vector3 WorldToScreenPoint(Vector3 point)
        {
            return point;
        }
    }

    public enum RenderMode
    {
        ScreenSpaceOverlay
    }

    public class Canvas : Component
    {
        public RenderMode renderMode;
        public Camera worldCamera;
        public float scaleFactor = 1.0f;
    }
}

namespace UnityEngine.UI
{
    using UnityEngine;

    public class Graphic : MonoBehaviour
    {
        public Color color;
        public Material material;
        public RectTransform rectTransform = new RectTransform();
        public bool raycastTarget;
        public static Material defaultGraphicMaterial {
            get { return new Material(); }
        }
        public virtual Texture mainTexture {
            get { return null; }
        }

        public void SetVerticesDirty()
        {
        }
    }

    public class MaskableGraphic : Graphic
    {
        protected virtual void Awake()
        {
        }

        protected virtual void OnPopulateMesh(VertexHelper helper)
        {
        }

        protected Rect GetPixelAdjustedRect()
        {
            return rectTransform.rect;
        }
    }

    public class VertexHelper
    {
        public void Clear()
        {
        }

        public void AddVert(UIVertex vertex)
        {
        }

        public void AddTriangle(int first, int second, int third)
        {
        }
    }

    public class Image : Graphic
    {
        public enum Type
        {
            Simple
        }

        public enum FillMethod
        {
            Horizontal
        }

        public Sprite sprite;
        public Sprite overrideSprite;
        public Type type;
        public bool preserveAspect;
        public bool fillCenter;
        public FillMethod fillMethod;
        public float fillAmount;
        public bool fillClockwise;
        public int fillOrigin;
    }

    public class VerticalLayoutGroup : Component
    {
        public float spacing;
    }

    public class LayoutElement : MonoBehaviour
    {
        public bool ignoreLayout { get; set; }
    }

    public class CanvasRenderer : Component
    {
    }

    public class Selectable : Component
    {
        public enum Transition
        {
            None,
            ColorTint
        }
    }

    public struct ColorBlock
    {
    }

    public class Button : Selectable
    {
        public ButtonClickedEvent onClick = new ButtonClickedEvent();
        public Graphic targetGraphic;
        public ColorBlock colors;
        public Transition transition;

        public sealed class ButtonClickedEvent
        {
            public void RemoveAllListeners()
            {
            }

            public void AddListener(Action listener)
            {
            }
        }
    }

    public class Text : Graphic
    {
        public string text;
        public TextAnchor alignment;
        public int fontSize;
        public Font font;
        public FontStyle fontStyle;
    }
}
