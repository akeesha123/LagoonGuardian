using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Shared runtime UI builder for Level 3 and Level 4.
/// Everything is created from code, so the scenes need no manual Canvas setup.
/// </summary>
public static class LagoonUI
{
    // Level 3 / 4 colour theme (mangrove night-teal + warm gold)
    public static readonly Color Deep = new Color(0.04f, 0.13f, 0.18f, 0.90f);
    public static readonly Color DeepSolid = new Color(0.04f, 0.13f, 0.18f, 1f);
    public static readonly Color Teal = new Color(0.11f, 0.62f, 0.46f, 1f);
    public static readonly Color Mint = new Color(0.62f, 0.88f, 0.80f, 1f);
    public static readonly Color Gold = new Color(1.00f, 0.82f, 0.32f, 1f);
    public static readonly Color Coral = new Color(0.94f, 0.45f, 0.36f, 1f);
    public static readonly Color Sky = new Color(0.71f, 0.83f, 0.96f, 1f);
    public static readonly Color White = new Color(0.96f, 0.98f, 1f, 1f);

    private static Font font;
    private static Sprite pill;
    private static Sprite card;
    private static Sprite heart;
    private static Sprite circle;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    public static Sprite Pill { get { if (pill == null) pill = BuildRoundedSprite(128, 64, 31f); return pill; } }
    public static Sprite Card { get { if (card == null) card = BuildRoundedSprite(96, 96, 24f); return card; } }
    public static Sprite Circle { get { if (circle == null) circle = BuildRoundedSprite(64, 64, 32f); return circle; } }
    public static Sprite Heart { get { if (heart == null) heart = BuildHeartSprite(64); return heart; } }
    public static Sprite Star { get { if (star == null) star = BuildStarSprite(96); return star; } }
    private static Sprite star;

    // ---------- Canvas / EventSystem ----------

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ---------- Layout helpers ----------

    public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                     Vector2 pivot, Vector2 anchoredPos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(string name, Transform parent, float padding = 0f)
    {
        RectTransform rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
        return rt;
    }

    public static Image AddImage(GameObject go, Color color, Sprite sprite = null)
    {
        Image img = go.AddComponent<Image>();
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
        }
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color color,
                             TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        RectTransform rt = Stretch("Label", parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = anchor;
        t.fontStyle = style;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>A rounded "pill" with a label inside, e.g. MARKS: 40.</summary>
    public static Text HudPill(Transform parent, string name, Vector2 pos, Vector2 size, Color textColor)
    {
        RectTransform rt = Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
        AddImage(rt.gameObject, Deep, Pill);
        return Label(rt, "", 22, textColor);
    }

    public static Button Button(Transform parent, string label, Vector2 pos, Vector2 size,
                                Color bg, Color fg, UnityAction onClick,
                                Vector2? anchor = null)
    {
        Vector2 a = anchor ?? new Vector2(0.5f, 0.5f);
        RectTransform rt = Rect(label + "Button", parent, a, a, new Vector2(0.5f, 0.5f), pos, size);
        Image img = AddImage(rt.gameObject, bg, Pill);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        if (onClick != null) b.onClick.AddListener(onClick);
        Label(rt, label, 26, fg);
        return b;
    }

    // ---------- Procedural sprites ----------

    public static Sprite BuildRoundedSprite(int w, int h, float radius)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color32[] px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, w - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, h - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        int b = Mathf.FloorToInt(Mathf.Min(radius, Mathf.Min(w, h) * 0.5f - 1f));
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    private static Sprite BuildHeartSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // classic implicit heart curve: (x^2 + y^2 - 1)^3 - x^2 y^3 <= 0
                float u = (x + 0.5f) / size * 2.6f - 1.3f;
                float v = (y + 0.5f) / size * 2.6f - 1.25f;
                float f = Mathf.Pow(u * u + v * v - 1f, 3f) - u * u * v * v * v;
                float a = Mathf.Clamp01(-f * 18f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite BuildStarSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color32[] px = new Color32[size * size];
        Vector2 c = new Vector2(size * 0.5f, size * 0.47f);
        float outer = size * 0.48f, inner = outer * 0.45f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 d = new Vector2(x + 0.5f, y + 0.5f) - c;
                float ang = Mathf.Atan2(d.x, d.y);                     // 0 = straight up
                float seg = Mathf.PI * 2f / 5f;
                float local = 1f - Mathf.Abs(Mathf.Repeat(ang, seg) - seg * 0.5f) / (seg * 0.5f); // 0 at tip, 1 at valley
                float edge = Mathf.Lerp(outer, inner, local);
                float a = Mathf.Clamp01(edge - d.magnitude + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // ---------- Simple runtime materials (URP Lit, falls back to Standard) ----------

    public static Material MakeMaterial(Color color, float smoothness = 0.4f, float metallic = 0f, Color? emission = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emission.HasValue && m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return m;
    }

    /// <summary>Creates a primitive without its collider, parented and coloured.</summary>
    public static GameObject Primitive(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale,
                                       Material mat, Vector3? localEuler = null, string name = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        if (name != null) go.name = name;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c); // immediate: no stray collider for even one physics step
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localRotation = Quaternion.Euler(localEuler ?? Vector3.zero);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }
}
