using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Small runtime UI kit shared by the HUD, onboarding and scene polish.
/// Everything is built in code so the lecture scenes stay untouched.</summary>
public static class PolishUI
{
    public static readonly Color Ink = new Color(0.16f, 0.10f, 0.06f);
    public static readonly Color Gold = new Color(0.95f, 0.80f, 0.47f);
    public static readonly Color Paper = new Color(0.95f, 0.90f, 0.78f);
    public static readonly Color PaperDim = new Color(0.80f, 0.76f, 0.66f);
    public static readonly Color Panel = new Color(0.05f, 0.08f, 0.09f, 0.9f);
    public static readonly Color Backing = new Color(0.04f, 0.055f, 0.063f, 0.86f);
    public static readonly Color PanelEdge = new Color(0.95f, 0.80f, 0.47f, 0.55f);
    public static readonly Color Good = new Color(0.45f, 0.95f, 0.55f);
    public static readonly Color Bad = new Color(1f, 0.50f, 0.42f);
    public static readonly Color Wait = new Color(1f, 0.78f, 0.35f);

    private static Sprite rounded, ring, circle, arrow, softGlow;

    public static Sprite Art(string path) => Resources.Load<Sprite>("Assignment/" + path);

    /// <summary>9-sliced rounded rectangle, generated once.</summary>
    public static Sprite Rounded => rounded != null ? rounded : rounded = RoundedSprite("Polish rounded", 0f);

    /// <summary>9-sliced 2-pixel rounded outline: a card border that leaves the fill untinted.</summary>
    public static Sprite RoundedRing => ring != null ? ring : ring = RoundedSprite("Polish rounded ring", 2f);

    private static Sprite RoundedSprite(string name, float thickness)
    {
        const int size = 32, radius = 10;
        var tex = NewTexture(size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius));
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius));
                // Signed distance to the rounded edge: negative inside.
                float d = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                if (thickness > 0f) a *= Mathf.Clamp01(d + thickness + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        tex.Apply(false, true);
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        sprite.name = name;
        return sprite;
    }

    public static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int size = 64;
            var tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(size / 2f - d)));
                }
            tex.Apply(false, true);
            circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            circle.name = "Polish circle";
            return circle;
        }
    }

    /// <summary>Right-pointing chevron arrow. Rotate the Image to aim it.</summary>
    public static Sprite Arrow
    {
        get
        {
            if (arrow != null) return arrow;
            const int size = 64;
            var tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = Mathf.Abs((y + 0.5f) / size - 0.5f) * 2f;
                    // Triangle head on the right, short shaft on the left.
                    bool head = u > 0.45f && v < (1f - u) / 0.55f;
                    bool shaft = u <= 0.47f && u > 0.05f && v < 0.32f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, head || shaft ? 1f : 0f));
                }
            tex.Apply(false, true);
            arrow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            arrow.name = "Polish arrow";
            return arrow;
        }
    }

    public static Sprite SoftGlow
    {
        get
        {
            if (softGlow != null) return softGlow;
            const int size = 64;
            var tex = NewTexture(size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            tex.Apply(false, true);
            softGlow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            softGlow.name = "Polish glow";
            return softGlow;
        }
    }

    private static Texture2D NewTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.hideFlags = HideFlags.DontSave;
        return tex;
    }

    public static Canvas OverlayCanvas(Transform parent, string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static RectTransform Rect(Transform parent, string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Anchor a rect. Offsets are in reference pixels relative to the anchors.</summary>
    public static RectTransform Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.localScale = Vector3.one;
        return rect;
    }

    /// <summary>Fixed-size rect pinned to one anchor point.</summary>
    public static RectTransform Pin(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        return rect;
    }

    public static void Stretch(RectTransform rect, float inset = 0)
    {
        Place(rect, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
    }

    public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = raycast;
        if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }

    /// <summary>Dark rounded card with a thin gold edge. The edge is an outline, so the gold does not
    /// tint the fill; the fill overlaps the outline's inner pixel to avoid a seam.</summary>
    public static Image Card(Transform parent, string name, bool raycast = true)
    {
        Image edge = Image(parent, name, RoundedRing, PanelEdge, raycast);
        Image fill = Image(edge.transform, "Fill", Rounded, Panel);
        Stretch(fill.rectTransform, 1.5f);
        return edge;
    }

    /// <summary>Bold text on a dark rounded backing that hugs it. Use this instead of TMP's
    /// &lt;mark&gt; tag, which draws its colour over the glyphs and dims them.</summary>
    public static TextMeshProUGUI PillText(Transform parent, string name, string value, float size, Color color, out Image pill)
    {
        pill = Image(parent, name, Rounded, Backing);
        var text = Text(pill.transform, "Text", value, size, color, TextAlignmentOptions.Center);
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        FitPill(pill.rectTransform, text);
        return text;
    }

    /// <summary>Resize a PillText backing to its current text.</summary>
    public static void FitPill(RectTransform pill, TMP_Text text)
    {
        Vector2 size = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity);
        pill.sizeDelta = new Vector2(Mathf.Ceil(size.x) + 28f, Mathf.Ceil(size.y) + 10f);
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string value, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        Stretch(text.rectTransform);
        return text;
    }

    public static Button Button(Transform parent, string name, string label, Action click, bool primary = true, float fontSize = 24)
    {
        var rect = Rect(parent, name);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = Art(primary ? "Panels/button-primary" : "Panels/button-secondary");
        image.color = Color.white;
        image.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.90f, 0.66f);
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.70f, 0.58f, 0.38f);
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.55f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        // Keyboard focus would otherwise keep the last clicked button "selected".
        var nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        if (click != null) button.onClick.AddListener(() => click());
        var text = Text(rect, "Label", label, fontSize, Paper, TextAlignmentOptions.Center);
        text.enableAutoSizing = true;
        text.fontSizeMin = 12;
        text.fontSizeMax = fontSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.offsetMin = new Vector2(10, 4);
        text.rectTransform.offsetMax = new Vector2(-10, -4);
        return button;
    }

    public static void SetLabel(Button button, string value)
    {
        var text = button.GetComponentInChildren<TMP_Text>(true);
        if (text != null && text.text != value) text.text = value;
    }

    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        t = Mathf.Clamp01(t) - 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    public static float EaseOutCubic(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    /// <summary>Frame-rate independent smoothing factor.</summary>
    public static float Damp(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
}
