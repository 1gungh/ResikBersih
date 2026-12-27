using UnityEngine;

/// <summary>
/// Crisp pixel-art overhead world-space health bar displayed above monsters when damaged.
/// Uses cached child Transforms & SpriteRenderers with zero GetComponent calls in Update.
/// </summary>
public class MonsterWorldHealthBar : MonoBehaviour
{
    private Transform barRoot;
    private Transform fillTransform;
    private Transform catchupTransform;
    private SpriteRenderer fillRenderer;

    private float targetRatio = 1f;
    private float catchupRatio = 1f;
    private float barWidth = 0.92f;
    private float verticalOffset = 0.82f;
    private bool alwaysVisible;

    public void Configure(float offsetY = 0.82f, float width = 0.92f, bool showWhenFull = false)
    {
        verticalOffset = offsetY;
        barWidth = width;
        alwaysVisible = showWhenFull;
        EnsureVisualsBuilt();
        if (barRoot != null)
        {
            barRoot.localPosition = new Vector3(0f, verticalOffset, 0f);
            barRoot.gameObject.SetActive(alwaysVisible);
        }
    }

    public void SetHealth(int current, int max)
    {
        EnsureVisualsBuilt();
        if (barRoot == null) return;

        float ratio = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
        targetRatio = ratio;

        bool shouldShow = current > 0 && (alwaysVisible || current < max);
        if (barRoot.gameObject.activeSelf != shouldShow)
            barRoot.gameObject.SetActive(shouldShow);

        // Keep at least an 8% sliver visible while current > 0 so a 1-HP enemy never looks 0-HP alive,
        // and immediately hide the bar the instant current <= 0.
        float displayRatio = current > 0 ? Mathf.Max(0.08f, targetRatio) : 0f;
        ApplyFillWidth(fillTransform, displayRatio);
        if (fillRenderer != null)
            fillRenderer.color = ratio > 0.45f ? new Color32(224, 68, 74, 255) : new Color32(244, 152, 52, 255);
    }

    private void LateUpdate()
    {
        if (barRoot == null || !barRoot.gameObject.activeSelf) return;

        // Normalize against parent's lossyScale so Slimes (scale 4.1), WasteMonsters (1.0), and Bosses (0.15)
        // all display a crisp, uniform world-space health bar right above their head.
        Vector3 parentScale = transform.lossyScale;
        float invX = 1f / Mathf.Max(0.05f, Mathf.Abs(parentScale.x));
        float invY = 1f / Mathf.Max(0.05f, Mathf.Abs(parentScale.y));
        barRoot.localScale = new Vector3(parentScale.x < 0f ? -invX : invX, invY, 1f);
        barRoot.localPosition = new Vector3(0f, verticalOffset * invY, 0f);

        float targetDisplay = targetRatio > 0f ? Mathf.Max(0.08f, targetRatio) : 0f;
        if (catchupRatio > targetDisplay)
        {
            catchupRatio = Mathf.MoveTowards(catchupRatio, targetDisplay, Time.deltaTime * 1.4f);
            ApplyFillWidth(catchupTransform, catchupRatio);
        }
        else if (catchupRatio < targetDisplay)
        {
            catchupRatio = targetDisplay;
            ApplyFillWidth(catchupTransform, catchupRatio);
        }
    }

    private void EnsureVisualsBuilt()
    {
        if (barRoot != null) return;

        Sprite whiteSpr = ResourceSpriteCache.LoadSprite("UI/Kit/ui_white", 4f);
        if (whiteSpr == null) return;

        GameObject root = new GameObject("WorldHealthBar");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, verticalOffset, 0f);
        barRoot = root.transform;

        // Outer dark pixel border
        CreateBarQuad(barRoot, "Border", whiteSpr, Vector3.zero, new Vector2(barWidth + 0.08f, 0.17f), new Color32(18, 13, 14, 235), 30);
        // Dark empty trough
        CreateBarQuad(barRoot, "Background", whiteSpr, Vector3.zero, new Vector2(barWidth, 0.11f), new Color32(42, 28, 30, 235), 31);

        // Delayed yellow-white catchup bar
        GameObject catchupGo = CreateBarQuad(barRoot, "Catchup", whiteSpr, Vector3.zero, new Vector2(barWidth, 0.11f), new Color32(246, 224, 152, 235), 32);
        catchupTransform = catchupGo.transform;

        // Active crimson health bar
        GameObject fillGo = CreateBarQuad(barRoot, "Fill", whiteSpr, Vector3.zero, new Vector2(barWidth, 0.11f), new Color32(224, 68, 74, 255), 33);
        fillTransform = fillGo.transform;
        fillRenderer = fillGo.GetComponent<SpriteRenderer>();

        barRoot.gameObject.SetActive(alwaysVisible);
    }

    private GameObject CreateBarQuad(Transform parent, string name, Sprite spr, Vector3 localPos, Vector2 worldSize, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        // ui_white is 4x4 at PPU 4 => 1x1 unit native size!
        go.transform.localScale = new Vector3(worldSize.x, worldSize.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spr;
        sr.color = color;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = order;
        return go;
    }

    private void ApplyFillWidth(Transform fill, float ratio)
    {
        if (fill == null) return;
        float clamped = Mathf.Clamp01(ratio);
        float w = barWidth * clamped;
        fill.localScale = new Vector3(w, 0.11f, 1f);
        fill.localPosition = new Vector3(-(barWidth - w) * 0.5f, 0f, 0f);
    }
}
