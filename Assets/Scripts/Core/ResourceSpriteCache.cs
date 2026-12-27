using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central sprite loader & cache for Resources sprites with automatic Texture2D fallback,
/// crisp Point filtering, Clamp wrap mode, FullRect mesh guarantee (zero tight-mesh clipping),
/// and 9-slice borders for UI kit assets.
/// </summary>
public static class ResourceSpriteCache
{
    private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

    private static readonly Dictionary<string, Vector4> KnownNineSliceBorders = new Dictionary<string, Vector4>
    {
        { "UI/Kit/ui_panel_dark", new Vector4(7f, 7f, 7f, 7f) },
        { "UI/Kit/ui_panel_parchment", new Vector4(10f, 10f, 10f, 10f) },
        { "UI/Kit/ui_panel_toast", new Vector4(4f, 4f, 4f, 4f) },
        { "UI/Kit/ui_nameplate", new Vector4(5f, 5f, 5f, 5f) },
        { "UI/Kit/ui_slot", new Vector4(5f, 5f, 5f, 5f) },
        { "UI/Kit/ui_keycap", new Vector4(4f, 4f, 4f, 4f) },
        { "UI/Kit/ui_btn_primary", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_primary_hover", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_primary_pressed", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_secondary", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_secondary_hover", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_secondary_pressed", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_danger", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_danger_hover", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_danger_pressed", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_btn_disabled", new Vector4(6f, 6f, 6f, 6f) },
        { "UI/Kit/ui_bar_frame", new Vector4(3f, 3f, 3f, 3f) }
    };

    public static Sprite LoadUISprite(string kitSpriteName)
    {
        if (string.IsNullOrEmpty(kitSpriteName)) return null;
        string path = kitSpriteName.StartsWith("UI/") ? kitSpriteName : "UI/Kit/" + kitSpriteName;
        KnownNineSliceBorders.TryGetValue(path, out Vector4 border);
        return LoadSprite(path, 100f, border);
    }

    public static Sprite LoadSprite(string resourcePath, float pixelsPerUnit = 16f, Vector4 border = default)
    {
        if (string.IsNullOrEmpty(resourcePath)) return null;

        if (border == Vector4.zero)
            KnownNineSliceBorders.TryGetValue(resourcePath, out border);

        string cacheKey = $"{resourcePath}|{pixelsPerUnit:0.##}";
        if (Cache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
            return cached;

        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null)
        {
            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded != null)
                tex = loaded.texture;
        }

        Sprite sprite = null;
        if (tex != null)
        {
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            // Always construct with SpriteMeshType.FullRect so outer pixel edges are never clipped by Tight hulls
            sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0u,
                SpriteMeshType.FullRect,
                border
            );
            sprite.name = tex.name;
        }

        if (sprite != null)
            Cache[cacheKey] = sprite;

        return sprite;
    }
}
