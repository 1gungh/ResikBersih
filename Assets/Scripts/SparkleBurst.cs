using System.Collections;
using UnityEngine;

/// <summary>
/// Spawns a lightweight pixel sparkle burst at a world position using cached sprite lookup.
/// </summary>
public class SparkleBurst : MonoBehaviour
{
    public static void Spawn(Vector3 worldPos, Color color, int count = 8, float speed = 2.6f)
    {
        Sprite sparkleSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_sparkle_particle", 16f);
        if (sparkleSprite == null) return;

        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("Sparkle");
            p.transform.position = worldPos;
            float angle = (360f / count) * i + Random.Range(-15f, 15f);
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = sparkleSprite;
            sr.color = color;
            sr.sortingLayerName = "Player";
            sr.sortingOrder = 25;

            SparkleBurst burst = p.AddComponent<SparkleBurst>();
            burst.StartCoroutine(burst.AnimateRoutine(sr, dir * Random.Range(speed * 0.6f, speed * 1.2f), Random.Range(0.32f, 0.55f)));
        }
    }

    private IEnumerator AnimateRoutine(SpriteRenderer sr, Vector2 velocity, float life)
    {
        float t = 0f;
        Color baseColor = sr.color;
        float startScale = Random.Range(0.45f, 0.85f);
        transform.localScale = Vector3.one * startScale;

        while (t < life)
        {
            t += Time.unscaledDeltaTime;
            float p = t / life;
            transform.position += (Vector3)(velocity * Time.unscaledDeltaTime * (1f - p * 0.5f));
            transform.Rotate(0f, 0f, 180f * Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, 0.1f, p);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - p);
            yield return null;
        }
        Destroy(gameObject);
    }
}
