using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Text wrapper: TextMeshPro when TMP Essentials are imported, legacy Text otherwise.</summary>
public class UIText
{
    public readonly TMP_Text tmp;
    public readonly Text legacy;
    public UIText(TMP_Text t) { tmp = t; }
    public UIText(Text t) { legacy = t; }

    public string text
    {
        get => tmp != null ? tmp.text : legacy != null ? legacy.text : string.Empty;
        set { if (tmp != null) tmp.text = value; else if (legacy != null) legacy.text = value; }
    }

    public Color color
    {
        set { if (tmp != null) tmp.color = value; else if (legacy != null) legacy.color = value; }
    }

    public GameObject gameObject => tmp != null ? tmp.gameObject : legacy != null ? legacy.gameObject : null;
}

/// <summary>
/// Builds uGUI elements in code (canvas, panels, text, sliders, buttons, on-screen sticks)
/// and generates simple sprites so the HUD works without any imported art.
/// </summary>
public static class UIFactory
{
    static Sprite circle, ring, arrow, star, rounded;
    static Font legacyFont;
    static bool? tmpAvailable;

    public static Sprite CircleSprite => circle != null ? circle : (circle = MakeSprite(64, (x, y, s) => Disc(x, y, s, 0.5f)));
    public static Sprite RingSprite => ring != null ? ring : (ring = MakeSprite(64, (x, y, s) => Mathf.Clamp01(Disc(x, y, s, 0.5f) - Disc(x, y, s, 0.42f))));
    public static Sprite ArrowSprite => arrow != null ? arrow : (arrow = MakeSprite(64, ArrowAlpha));
    public static Sprite StarSprite => star != null ? star : (star = MakeSprite(64, StarAlpha));
    public static Sprite RoundedSprite => rounded != null ? rounded : (rounded = MakeRounded());

    // ---------------- Sprites ----------------

    static Sprite MakeSprite(int size, Func<float, float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f, size)) * 255));
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite MakeRounded()
    {
        const int size = 32;
        var s = MakeSprite(size, (x, y, sz) =>
        {
            float r = 10f;
            float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (sz - r)));
            float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (sz - r)));
            return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
        });
        // 9-slice borders so panels scale cleanly.
        return Sprite.Create(s.texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(11, 11, 11, 11));
    }

    static float Disc(float x, float y, float size, float radius01)
    {
        float c = size * 0.5f;
        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
        return Mathf.Clamp01(size * radius01 - d + 0.5f);
    }

    static float ArrowAlpha(float x, float y, float s)
    {
        // Upward-pointing triangle with a notch.
        float u = x / s, v = y / s;
        float halfWidth = (1f - v) * 0.45f;
        bool inTri = v > 0.05f && v < 0.95f && Mathf.Abs(u - 0.5f) < halfWidth * 1.0f;
        bool notch = v < 0.35f && Mathf.Abs(u - 0.5f) < (0.35f - v) * 0.8f;
        return inTri && !notch ? 1f : 0f;
    }

    static float StarAlpha(float x, float y, float s)
    {
        float c = s * 0.5f;
        float dx = x - c, dy = y - c;
        float ang = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
        float r = Mathf.Sqrt(dx * dx + dy * dy) / c;
        float k = Mathf.Cos(5f * ang);
        float edge = Mathf.Lerp(0.45f, 0.95f, (k + 1f) * 0.5f);
        return Mathf.Clamp01((edge - r) * c);
    }

    // ---------------- Canvas ----------------

    public static Canvas CreateCanvas(string name, int sortingOrder = 0)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        UnityEngine.Object.DontDestroyOnLoad(es);
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>Makes <paramref name="go"/> a RectTransform that fills its parent.</summary>
    public static RectTransform EnsureRectFill(GameObject go)
    {
        var rt = go.transform as RectTransform;
        if (rt == null) rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        return rt;
    }

    public static RectTransform Stretch(Transform parent, string name)
    {
        var rt = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Image(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color, Sprite sprite = null)
    {
        var rt = Rect(parent, name, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
        return img;
    }

    public static UIText Text(Transform parent, string name, string content, int fontSize, Vector2 anchor, Vector2 pivot,
        Vector2 pos, Vector2 size, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
    {
        var rt = Rect(parent, name, anchor, pivot, pos, size);
        Color c = color ?? Color.white;
        if (TmpAvailable())
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = content;
            t.fontSize = fontSize;
            t.color = c;
            t.alignment = ToTmp(align);
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return new UIText(t);
        }
        var txt = rt.gameObject.AddComponent<Text>();
        if (legacyFont == null) legacyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.font = legacyFont;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.color = c;
        txt.alignment = align;
        txt.raycastTarget = false;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
        return new UIText(txt);
    }

    static bool TmpAvailable()
    {
        if (!tmpAvailable.HasValue)
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            tmpAvailable = settings != null && TMP_Settings.defaultFontAsset != null;
        }
        return tmpAvailable.Value;
    }

    static TextAlignmentOptions ToTmp(TextAnchor a)
    {
        switch (a)
        {
            case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
            case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
            case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
            case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
            case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
            default: return TextAlignmentOptions.Center;
        }
    }

    public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 pos,
        Vector2 size, Color color, Action onClick, int fontSize = 30)
    {
        var img = Image(parent, name, anchor, pivot, pos, size, color, RoundedSprite);
        var btn = img.gameObject.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
        colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        btn.colors = colors;
        if (onClick != null) btn.onClick.AddListener(() => onClick());
        if (!string.IsNullOrEmpty(label))
        {
            var t = Text(img.transform, "Label", label, fontSize, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            ((RectTransform)t.gameObject.transform).anchorMin = Vector2.zero;
            ((RectTransform)t.gameObject.transform).anchorMax = Vector2.one;
            ((RectTransform)t.gameObject.transform).sizeDelta = Vector2.zero;
        }
        return btn;
    }

    public static Slider Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color fill, Color back)
    {
        var bg = Image(parent, name, anchor, pivot, pos, size, back, RoundedSprite);
        var fillArea = Stretch(bg.transform, "FillArea");
        fillArea.offsetMin = new Vector2(3f, 3f);
        fillArea.offsetMax = new Vector2(-3f, -3f);
        var fillImg = Image(fillArea, "Fill", Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, fill, RoundedSprite);
        var frt = fillImg.rectTransform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(1f, 1f);
        frt.offsetMin = frt.offsetMax = Vector2.zero;
        var slider = bg.gameObject.AddComponent<Slider>();
        slider.fillRect = frt;
        slider.targetGraphic = null;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        bg.raycastTarget = false;
        fillImg.raycastTarget = false;
        return slider;
    }

    /// <summary>Virtual joystick bound to a Gamepad stick control (e.g. "&lt;Gamepad&gt;/leftStick").</summary>
    public static OnScreenStick Stick(Transform parent, string name, string controlPath, Vector2 anchor, Vector2 pos, float size)
    {
        var bg = Image(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), new Color(1f, 1f, 1f, 0.18f), CircleSprite);
        bg.raycastTarget = false;
        var ring = Image(bg.transform, "Ring", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size), new Color(1f, 1f, 1f, 0.35f), RingSprite);
        ring.raycastTarget = false;
        var knob = Image(bg.transform, "Knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.45f, size * 0.45f), new Color(1f, 1f, 1f, 0.75f), CircleSprite);
        knob.gameObject.SetActive(false);
        var stick = knob.gameObject.AddComponent<OnScreenStick>();
        stick.movementRange = size * 0.4f;
        stick.controlPath = controlPath;
        knob.gameObject.SetActive(true);
        return stick;
    }

    /// <summary>Round touch button bound to a Gamepad button control.</summary>
    public static OnScreenButton TouchButton(Transform parent, string name, string label, string controlPath, Vector2 anchor, Vector2 pos, float size, Color color)
    {
        var img = Image(parent, name, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), color, CircleSprite);
        img.gameObject.SetActive(false);
        var b = img.gameObject.AddComponent<OnScreenButton>();
        b.controlPath = controlPath;
        img.gameObject.SetActive(true);
        Text(img.transform, "Label", label, Mathf.RoundToInt(size * 0.22f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        return b;
    }
}
