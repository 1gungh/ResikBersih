using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PixelButtonVariant
{
    PrimaryMoss,
    SecondaryWood,
    DangerCrimson
}

/// <summary>
/// Handcrafted indie pixel-art UI design system for Resik:Bersih!.
/// Uses smooth high-resolution SDF typography (Bilinear distance-field anti-aliasing, never jagged RASTER+Point)
/// paired with 9-slice carved-wood & parchment frames, tactile 3-state buttons, and pixel keycap badges.
/// </summary>
public static class PixelUIStyle
{
    // Warm Iron, Carved Wood & Parchment Indie Palette
    public static readonly Color InkShadow = new Color32(16, 11, 10, 185);
    public static readonly Color BackdropDim = new Color32(12, 9, 12, 204);
    public static readonly Color CreamWhite = new Color32(248, 241, 222, 255);
    public static readonly Color SoftBone = new Color32(222, 210, 186, 255);
    public static readonly Color MutedWoodTan = new Color32(182, 158, 128, 255);
    public static readonly Color ParchmentInk = new Color32(46, 28, 18, 255);
    public static readonly Color ParchmentSubInk = new Color32(96, 64, 42, 255);

    public static readonly Color BrassGold = new Color32(240, 194, 84, 255);
    public static readonly Color AmberWarm = new Color32(232, 146, 58, 255);
    public static readonly Color MossBright = new Color32(128, 210, 84, 255);
    public static readonly Color CrimsonBright = new Color32(222, 64, 72, 255);
    public static readonly Color AmmoGold = new Color32(244, 206, 88, 255);
    public static readonly Color WaterClean = new Color32(106, 202, 228, 255);

    // Exact integer pixel scale multipliers for 9-slice UI sprites
    public const float Scale2X = 0.5f;         // 1 sprite pixel = 2x2 UI pixels
    public const float Scale3X = 1f / 3f;      // 1 sprite pixel = 3x3 UI pixels

    private static TMP_FontAsset cachedUIFont;
    private static TMP_FontAsset cachedDisplayFont;

    /// <summary>
    /// Returns a razor-sharp pre-baked SDF font for readable dialogue, buttons, HUD counters, and menus.
    /// Keeps Bilinear filtering on the SDF atlas so TMP reconstructs smooth edges at every font size.
    /// </summary>
    public static TMP_FontAsset GetUIFont()
    {
        if (cachedUIFont != null)
            return cachedUIFont;

        cachedUIFont = TMP_Settings.defaultFontAsset;
        if (cachedUIFont == null)
            cachedUIFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        EnsureBilinearSdfAtlas(cachedUIFont);
        return cachedUIFont;
    }

    /// <summary>
    /// Backward-compatible alias returning the crisp readable UI SDF font.
    /// </summary>
    public static TMP_FontAsset GetPixelFont() => GetUIFont();

    /// <summary>
    /// High-resolution SDF (90pt SDFAA + Bilinear) version of ThaleahFat strictly for large hero display titles (>= 42pt).
    /// </summary>
    public static TMP_FontAsset GetDisplayFont()
    {
        if (cachedDisplayFont != null)
            return cachedDisplayFont;

        Font rawFont = Resources.Load<Font>("UI/Fonts/ThaleahFat");
        if (rawFont != null)
        {
            // Default 1-arg CreateFontAsset uses 90pt SDFAA + Bilinear distance field for crisp artifact-free scaling
            cachedDisplayFont = TMP_FontAsset.CreateFontAsset(rawFont);
            if (cachedDisplayFont != null)
            {
                cachedDisplayFont.name = "ThaleahFat_HighResSDF";
                EnsureBilinearSdfAtlas(cachedDisplayFont);
            }
        }

        if (cachedDisplayFont == null)
            cachedDisplayFont = GetUIFont();

        return cachedDisplayFont;
    }

    private static void EnsureBilinearSdfAtlas(TMP_FontAsset fontAsset)
    {
        if (fontAsset == null) return;

        if (fontAsset.atlasTexture != null)
            fontAsset.atlasTexture.filterMode = FilterMode.Bilinear;

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                if (fontAsset.atlasTextures[i] != null)
                    fontAsset.atlasTextures[i].filterMode = FilterMode.Bilinear;
            }
        }

        if (fontAsset.material != null && fontAsset.material.mainTexture != null)
            fontAsset.material.mainTexture.filterMode = FilterMode.Bilinear;
    }

    public static string SanitizeAscii(string input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;

        return input
            .Replace('\u2014', '-')
            .Replace('\u2013', '-')
            .Replace('\u2022', '|')
            .Replace("\u2026", "...")
            .Replace('\u201C', '"')
            .Replace('\u201D', '"')
            .Replace('\u2018', '\'')
            .Replace('\u2019', '\'');
    }

    /// <summary>
    /// Clears legacy serialized TMP overrides (such as H3 orange StyleSheet tags, negative margins,
    /// or non-uniform RectTransform scales) so text always renders crisp and true to the design system.
    /// </summary>
    public static void ResetTmpLegacyOverrides(TMP_Text tmp)
    {
        if (tmp == null) return;

        if (TMP_Style.NormalStyle != null)
            tmp.textStyle = TMP_Style.NormalStyle;

        tmp.margin = Vector4.zero;
        tmp.enableVertexGradient = false;
        tmp.enableAutoSizing = false;

        RectTransform rt = tmp.rectTransform;
        if (rt != null)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }
    }

    /// <summary>
    /// Styles readable UI labels, buttons, HUD counters, and headers using smooth SDF text.
    /// </summary>
    public static void ApplyPixelText(
        TMP_Text tmp,
        float fontSize,
        Color color,
        bool darkShadow = true,
        float charSpacing = 0.5f,
        float lineSpacing = 2.0f,
        bool bold = true)
    {
        if (tmp == null) return;
        ResetTmpLegacyOverrides(tmp);

        TMP_FontAsset uiFont = GetUIFont();
        if (uiFont != null)
        {
            tmp.font = uiFont;
            EnsureBilinearSdfAtlas(uiFont);
        }

        tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.characterSpacing = charSpacing;
        tmp.lineSpacing = lineSpacing;
        tmp.extraPadding = true;

        if (!string.IsNullOrEmpty(tmp.text))
            tmp.text = SanitizeAscii(tmp.text);

        ConfigureShadow(tmp, darkShadow, new Vector2(1.4f, -1.4f));
    }

    /// <summary>
    /// Styles multi-line paragraphs (NPC dialogue, descriptions, subtitles) with clean normal/semibold weight and no muddy shadow on parchment.
    /// </summary>
    public static void ApplyBodyText(
        TMP_Text tmp,
        float fontSize,
        Color color,
        bool onDarkBackground,
        float lineSpacing = 6.0f)
    {
        if (tmp == null) return;
        ResetTmpLegacyOverrides(tmp);

        TMP_FontAsset uiFont = GetUIFont();
        if (uiFont != null)
        {
            tmp.font = uiFont;
            EnsureBilinearSdfAtlas(uiFont);
        }

        tmp.fontStyle = FontStyles.Bold;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.characterSpacing = 0.2f;
        tmp.lineSpacing = lineSpacing;
        tmp.extraPadding = true;

        if (!string.IsNullOrEmpty(tmp.text))
            tmp.text = SanitizeAscii(tmp.text);

        ConfigureShadow(tmp, enabledShadow: onDarkBackground, new Vector2(1.2f, -1.2f));
    }

    /// <summary>
    /// Styles large hero titles (>= 42pt) with the high-res SDF pixel display font.
    /// </summary>
    public static void ApplyDisplayTitle(TMP_Text tmp, float fontSize, Color color, bool darkShadow = true)
    {
        if (tmp == null) return;
        ResetTmpLegacyOverrides(tmp);

        TMP_FontAsset displayFont = GetDisplayFont();
        if (displayFont != null)
        {
            tmp.font = displayFont;
            EnsureBilinearSdfAtlas(displayFont);
        }

        tmp.fontStyle = FontStyles.Normal;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.characterSpacing = 1.5f;
        tmp.lineSpacing = 2f;
        tmp.extraPadding = true;

        if (!string.IsNullOrEmpty(tmp.text))
            tmp.text = SanitizeAscii(tmp.text);

        ConfigureShadow(tmp, darkShadow, new Vector2(2.5f, -2.5f));
    }

    private static void ConfigureShadow(TMP_Text tmp, bool enabledShadow, Vector2 distance)
    {
        if (!(tmp is Graphic)) return;

        Shadow shadow = tmp.GetComponent<Shadow>();
        if (!enabledShadow)
        {
            if (shadow != null)
                shadow.enabled = false;
            return;
        }

        if (shadow == null)
            shadow = tmp.gameObject.AddComponent<Shadow>();

        shadow.enabled = true;
        shadow.effectColor = InkShadow;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    public static Image ApplySlicedSprite(Image image, string kitSpriteName, float ppuMultiplier = Scale2X)
    {
        if (image == null) return null;
        Sprite spr = ResourceSpriteCache.LoadUISprite(kitSpriteName);
        if (spr != null)
        {
            image.sprite = spr;
            image.color = Color.white;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ppuMultiplier;
        }
        return image;
    }

    public static GameObject CreateSlicedPanel(
        Transform parent,
        string name,
        string kitSpriteName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        float ppuMultiplier = Scale2X,
        bool raycastTarget = false)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Image img = go.AddComponent<Image>();
        img.raycastTarget = raycastTarget;
        ApplySlicedSprite(img, kitSpriteName, ppuMultiplier);
        return go;
    }

    public static TMP_Text CreatePixelLabel(
        Transform parent,
        string name,
        string text,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        bool darkShadow = true)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = SanitizeAscii(text);
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        ApplyPixelText(tmp, fontSize, color, darkShadow);
        return tmp;
    }

    public static GameObject CreateDivider(Transform parent, string name, float width = 256f, float height = 20f)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, height);

        Image img = go.AddComponent<Image>();
        img.sprite = ResourceSpriteCache.LoadUISprite("ui_divider");
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = Color.white;
        return go;
    }

    public static GameObject CreateKeycap(Transform parent, string keyText, float height = 28f, float fontSize = 14f)
    {
        string clean = SanitizeAscii(keyText);
        float width = Mathf.Max(height + 4f, clean.Length * (fontSize * 0.68f) + 18f);

        GameObject cap = new GameObject($"Keycap_{clean}");
        cap.transform.SetParent(parent, false);
        RectTransform rt = cap.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, height);

        LayoutElement le = cap.AddComponent<LayoutElement>();
        le.preferredWidth = width;
        le.preferredHeight = height;

        Image bg = cap.AddComponent<Image>();
        bg.raycastTarget = false;
        ApplySlicedSprite(bg, "ui_keycap", Scale2X);

        TMP_Text lbl = CreatePixelLabel(cap.transform, "KeyLabel", clean, fontSize, ParchmentInk, TextAlignmentOptions.Center, darkShadow: false);
        lbl.rectTransform.offsetMin = new Vector2(2f, 4f);
        lbl.rectTransform.offsetMax = new Vector2(-2f, 0f);
        return cap;
    }

    public static void StyleButton(
        Button button,
        PixelButtonVariant variant,
        string overrideLabel = null,
        float fontSize = 20f,
        float ppuMultiplier = Scale2X)
    {
        if (button == null) return;

        RectTransform btnRt = button.transform as RectTransform;
        if (btnRt != null)
        {
            btnRt.localScale = Vector3.one;
            btnRt.localRotation = Quaternion.identity;
        }

        string baseName;
        switch (variant)
        {
            case PixelButtonVariant.PrimaryMoss:
                baseName = "ui_btn_primary";
                break;
            case PixelButtonVariant.DangerCrimson:
                baseName = "ui_btn_danger";
                break;
            default:
                baseName = "ui_btn_secondary";
                break;
        }

        Image targetImg = button.targetGraphic as Image;
        if (targetImg == null)
            targetImg = button.GetComponent<Image>();
        if (targetImg == null)
            targetImg = button.gameObject.AddComponent<Image>();

        Sprite normalSpr = ResourceSpriteCache.LoadUISprite(baseName);
        Sprite hoverSpr = ResourceSpriteCache.LoadUISprite(baseName + "_hover");
        Sprite pressedSpr = ResourceSpriteCache.LoadUISprite(baseName + "_pressed");
        Sprite disabledSpr = ResourceSpriteCache.LoadUISprite("ui_btn_disabled");

        if (normalSpr != null)
        {
            targetImg.sprite = normalSpr;
            targetImg.color = Color.white;
            targetImg.type = Image.Type.Sliced;
            targetImg.pixelsPerUnitMultiplier = ppuMultiplier;
            targetImg.raycastTarget = true;
            button.targetGraphic = targetImg;

            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState st = new SpriteState
            {
                highlightedSprite = hoverSpr != null ? hoverSpr : normalSpr,
                selectedSprite = hoverSpr != null ? hoverSpr : normalSpr,
                pressedSprite = pressedSpr != null ? pressedSpr : normalSpr,
                disabledSprite = disabledSpr != null ? disabledSpr : normalSpr
            };
            button.spriteState = st;
        }

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null && !string.IsNullOrEmpty(overrideLabel))
        {
            label = CreatePixelLabel(button.transform, "Label", overrideLabel, fontSize, CreamWhite);
        }

        if (label != null)
        {
            if (!string.IsNullOrEmpty(overrideLabel))
                label.text = SanitizeAscii(overrideLabel);

            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            ApplyPixelText(label, fontSize, CreamWhite, darkShadow: true);

            RectTransform lrt = label.rectTransform;
            lrt.localScale = Vector3.one;
            lrt.localRotation = Quaternion.identity;
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 3f);
            lrt.offsetMax = new Vector2(-8f, -3f);
        }

        PixelButtonFX fx = button.gameObject.GetOrAddComponent<PixelButtonFX>();
        fx.RefreshTargetLabel();
    }
}
