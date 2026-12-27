using System.Collections;
using UnityEngine;

/// <summary>
/// Expanding shockwave ring spawned when activating Eco-Wave (Enter the Gungeon Blank).
/// </summary>
public class EcoWaveRing : MonoBehaviour
{
    public static void Spawn(Vector3 center, float maxRadius = 11f)
    {
        Sprite ringSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_eco_wave_ring", 16f);
        if (ringSprite == null) return;

        GameObject go = new GameObject("EcoWaveRing");
        go.transform.position = center;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ringSprite;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 30;
        sr.color = new Color(0.75f, 0.98f, 1f, 0.95f);

        EcoWaveRing ring = go.AddComponent<EcoWaveRing>();
        ring.StartCoroutine(ring.ExpandRoutine(sr, maxRadius));
    }

    private IEnumerator ExpandRoutine(SpriteRenderer sr, float maxRadius)
    {
        const float duration = 0.42f;
        float elapsed = 0f;
        // 64px @ 16ppu = 4 world units wide (radius 2)
        float maxScale = maxRadius / 2f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            transform.localScale = Vector3.one * Mathf.Lerp(0.4f, maxScale, eased);
            sr.color = new Color(0.75f, 0.98f, 1f, 1f - t);
            yield return null;
        }

        Destroy(gameObject);
    }
}
