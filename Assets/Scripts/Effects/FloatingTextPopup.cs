using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Object-pooled world-space floating damage & feedback popup (eliminates runtime GameObject/TextMeshPro GC allocations).
/// </summary>
public class FloatingTextPopup : MonoBehaviour
{
    private static readonly Queue<FloatingTextPopup> Pool = new Queue<FloatingTextPopup>();
    private static bool sceneHookRegistered;

    private const float Duration = 0.65f;

    private TextMeshPro cachedText;
    private Vector3 startPos;
    private Color baseColor;
    private float elapsed;
    private bool activeInFlight;

    private static void EnsureSceneHook()
    {
        if (sceneHookRegistered) return;
        sceneHookRegistered = true;
        SceneManager.sceneUnloaded += _ => Pool.Clear();
    }

    public static void Spawn(Vector3 worldPosition, string message, Color color, float fontSize = 4.5f)
    {
        EnsureSceneHook();

        FloatingTextPopup popup = Acquire();
        popup.startPos = worldPosition + new Vector3(Random.Range(-0.18f, 0.18f), 0.48f, 0f);
        popup.transform.position = popup.startPos;
        popup.baseColor = color;
        popup.elapsed = 0f;
        popup.activeInFlight = true;

        TextMeshPro tmp = popup.cachedText;
        TMP_FontAsset uiFont = PixelUIStyle.GetUIFont();
        if (uiFont != null)
            tmp.font = uiFont;

        tmp.text = PixelUIStyle.SanitizeAscii(message);
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
    }

    private static FloatingTextPopup Acquire()
    {
        while (Pool.Count > 0)
        {
            FloatingTextPopup item = Pool.Dequeue();
            if (item != null)
            {
                item.gameObject.SetActive(true);
                return item;
            }
        }

        GameObject go = new GameObject("PooledFloatingText");
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.sortingLayerID = SortingLayer.NameToID("Player");
        tmp.sortingOrder = 55;

        FloatingTextPopup created = go.AddComponent<FloatingTextPopup>();
        created.cachedText = tmp;
        return created;
    }

    private void Update()
    {
        if (!activeInFlight) return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed >= Duration)
        {
            activeInFlight = false;
            gameObject.SetActive(false);
            Pool.Enqueue(this);
            return;
        }

        float t = elapsed / Duration;
        float arc = Mathf.Sin(t * Mathf.PI) * 0.16f;
        transform.position = startPos + new Vector3(0f, t * 0.85f + arc, 0f);
        float alpha = t < 0.62f ? 1f : 1f - ((t - 0.62f) / 0.38f);
        cachedText.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
    }
}
