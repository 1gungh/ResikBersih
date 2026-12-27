using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 3-Layer 2D atmospheric parallax controller for top-down world maps:
/// - Layer 1 (0.18x): Distant horizon tree-line & valley mist along map borders
/// - Layer 2 (0.42x): Soft drifting cloud shadows gliding across the meadow
/// - Layer 3 (0.72x): Foreground sunlit breeze/blossom motes
/// </summary>
public class ParallaxAtmosphere2D : MonoBehaviour
{
    private class ParallaxElement
    {
        public Transform Transform;
        public Vector2 AnchorPos;
        public float ParallaxFactor;
        public Vector2 DriftSpeed;
        public Vector2 DriftOffset;
        public float WrapSpanX;
    }

    private readonly List<ParallaxElement> elements = new List<ParallaxElement>();
    private Transform camTransform;
    private Vector2 camReferenceOrigin;
    private bool initialized;

    public void Initialize(Rect mapBounds)
    {
        if (initialized) return;
        initialized = true;

        Camera cam = Camera.main;
        camTransform = cam != null ? cam.transform : null;
        camReferenceOrigin = camTransform != null ? (Vector2)camTransform.position : Vector2.zero;

        BuildHorizonCanopyLayer(mapBounds);
        BuildCloudShadowLayer(mapBounds);
        BuildForegroundBreezeLayer(mapBounds);
    }

    private void BuildHorizonCanopyLayer(Rect bounds)
    {
        Sprite canopySpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/parallax_canopy", 16f);
        if (canopySpr == null) return;

        GameObject layerRoot = new GameObject("ParallaxLayer1_FarCanopy");
        layerRoot.transform.SetParent(transform, false);

        for (float x = bounds.xMin - 8f; x <= bounds.xMax + 8f; x += 8f)
        {
            GameObject seg = new GameObject("CanopyBand");
            seg.transform.SetParent(layerRoot.transform, false);
            Vector2 anchor = new Vector2(x, bounds.yMax - 1.4f);
            seg.transform.position = anchor;
            seg.transform.localScale = new Vector3(1.05f, 1.35f, 1f);

            SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = canopySpr;
            sr.color = new Color(0.88f, 0.98f, 0.90f, 0.55f);
            sr.sortingLayerName = "ground_detail";
            sr.sortingOrder = 1;

            elements.Add(new ParallaxElement
            {
                Transform = seg.transform,
                AnchorPos = anchor,
                ParallaxFactor = 0.18f,
                DriftSpeed = Vector2.zero,
                WrapSpanX = 0f
            });
        }
    }

    private void BuildCloudShadowLayer(Rect bounds)
    {
        Sprite cloudSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/parallax_cloud", 16f);
        if (cloudSpr == null) return;

        GameObject layerRoot = new GameObject("ParallaxLayer2_CloudShadows");
        layerRoot.transform.SetParent(transform, false);

        const int cloudCount = 14;
        float spanX = bounds.width;
        for (int i = 0; i < cloudCount; i++)
        {
            GameObject cl = new GameObject($"CloudShadow_{i}");
            cl.transform.SetParent(layerRoot.transform, false);
            Vector2 anchor = new Vector2(
                Mathf.Lerp(bounds.xMin + 4f, bounds.xMax - 4f, (i + 0.5f) / cloudCount),
                Mathf.Lerp(bounds.yMin + 4f, bounds.yMax - 4f, ((i * 37) % 100) / 100f)
            );
            cl.transform.position = anchor;
            cl.transform.localScale = Vector3.one * (1.5f + (i % 3) * 0.45f);

            SpriteRenderer sr = cl.AddComponent<SpriteRenderer>();
            sr.sprite = cloudSpr;
            // Subtle dark-cool cloud shadow gliding across sunlit grass
            sr.color = new Color(0.08f, 0.16f, 0.12f, 0.11f);
            sr.sortingLayerName = "ground_detail";
            sr.sortingOrder = 4;

            elements.Add(new ParallaxElement
            {
                Transform = cl.transform,
                AnchorPos = anchor,
                ParallaxFactor = 0.42f,
                DriftSpeed = new Vector2(0.42f + (i % 3) * 0.12f, 0.04f),
                WrapSpanX = spanX
            });
        }
    }

    private void BuildForegroundBreezeLayer(Rect bounds)
    {
        Sprite moteSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_sparkle_particle", 16f);
        if (moteSpr == null) return;

        GameObject layerRoot = new GameObject("ParallaxLayer3_ForegroundLeaves");
        layerRoot.transform.SetParent(transform, false);

        const int leafCount = 18;
        float spanX = bounds.width;
        for (int i = 0; i < leafCount; i++)
        {
            GameObject lf = new GameObject($"SunLeaf_{i}");
            lf.transform.SetParent(layerRoot.transform, false);
            Vector2 anchor = new Vector2(
                Mathf.Lerp(bounds.xMin + 3f, bounds.xMax - 3f, ((i * 53) % 100) / 100f),
                Mathf.Lerp(bounds.yMin + 3f, bounds.yMax - 3f, ((i * 71) % 100) / 100f)
            );
            lf.transform.position = anchor;
            lf.transform.localScale = Vector3.one * (0.32f + (i % 3) * 0.10f);

            SpriteRenderer sr = lf.AddComponent<SpriteRenderer>();
            sr.sprite = moteSpr;
            sr.color = (i % 2 == 0)
                ? new Color(0.82f, 1f, 0.62f, 0.30f)
                : new Color(1f, 0.96f, 0.74f, 0.28f);
            sr.sortingLayerName = "bagian_atas";
            sr.sortingOrder = 12;

            elements.Add(new ParallaxElement
            {
                Transform = lf.transform,
                AnchorPos = anchor,
                ParallaxFactor = 0.72f,
                DriftSpeed = new Vector2(0.65f, -0.14f),
                WrapSpanX = spanX
            });
        }
    }

    private void LateUpdate()
    {
        if (!initialized) return;
        if (camTransform == null)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            camTransform = cam.transform;
        }

        Vector2 camDelta = (Vector2)camTransform.position - camReferenceOrigin;
        float dt = PauseController.IsGamePaused ? 0f : Time.deltaTime;

        for (int i = 0; i < elements.Count; i++)
        {
            ParallaxElement el = elements[i];
            if (el.Transform == null) continue;

            if (dt > 0f && el.DriftSpeed.sqrMagnitude > 0.0001f)
            {
                el.DriftOffset += el.DriftSpeed * dt;
                if (el.WrapSpanX > 1f && el.DriftOffset.x > el.WrapSpanX * 0.5f)
                    el.DriftOffset.x -= el.WrapSpanX;
            }

            Vector2 parallaxShift = camDelta * el.ParallaxFactor;
            Vector2 pos = el.AnchorPos + parallaxShift + el.DriftOffset;
            el.Transform.position = new Vector3(pos.x, pos.y, 0f);
        }
    }
}
