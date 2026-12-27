using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adds atmospheric depth per biome: gentle drifting dust/spores/sparks around camera
/// plus a soft lantern aura around the player for realistic lighting feel.
/// </summary>
public class AtmosphereController : MonoBehaviour
{
    private class DriftingMote
    {
        public Transform Transform;
        public SpriteRenderer Renderer;
        public Vector2 Velocity;
        public float Phase;
        public float BaseAlpha;
    }

    private readonly List<DriftingMote> motes = new List<DriftingMote>();
    private Transform cameraTransform;
    private Transform playerLantern;

    public static AtmosphereController EnsureExists()
    {
        AtmosphereController existing = FindFirstObjectByType<AtmosphereController>();
        if (existing != null) return existing;

        GameObject go = new GameObject("AtmosphereController");
        return go.AddComponent<AtmosphereController>();
    }

    private void Start()
    {
        Camera cam = Camera.main;
        cameraTransform = cam != null ? cam.transform : null;

        AttachPlayerLantern();
        SpawnAmbientMotes();
    }

    private void AttachPlayerLantern()
    {
        Transform player = SceneLookup.FindPlayerTransform();
        Sprite glowSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_vignette_light", 16f);
        if (player == null || glowSprite == null) return;

        GameObject aura = new GameObject("LanternAura");
        aura.transform.SetParent(player, false);
        aura.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        aura.transform.localScale = Vector3.one * 0.85f;

        SpriteRenderer sr = aura.AddComponent<SpriteRenderer>();
        sr.sprite = glowSprite;
        sr.sortingLayerName = "ground_detail";
        sr.sortingOrder = 2;

        bool isBossArena = SceneManager.GetActiveScene().name == "FinalBoss";
        sr.color = isBossArena
            ? new Color(1f, 0.86f, 0.65f, 0.28f)
            : new Color(0.95f, 1f, 0.85f, 0.22f);

        playerLantern = aura.transform;
    }

    private void SpawnAmbientMotes()
    {
        Sprite moteSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_sparkle_particle", 16f);
        if (moteSprite == null || cameraTransform == null) return;

        string scene = SceneManager.GetActiveScene().name;
        Color moteTint = scene == "FinalBoss"
            ? new Color(0.75f, 1f, 0.45f, 1f)    // toxic embers in boss arena
            : new Color(1f, 0.96f, 0.72f, 1f);    // warm village sunlight motes

        const int moteCount = 18;
        for (int i = 0; i < moteCount; i++)
        {
            GameObject m = new GameObject($"AmbientMote_{i}");
            m.transform.SetParent(transform, false);
            m.transform.position = cameraTransform.position + new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 6f), 0f);
            float scale = Random.Range(0.22f, 0.45f);
            m.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = moteSprite;
            sr.sortingLayerName = "bagian_atas";
            sr.sortingOrder = 15;

            float baseAlpha = Random.Range(0.18f, 0.42f);
            sr.color = new Color(moteTint.r, moteTint.g, moteTint.b, baseAlpha);

            motes.Add(new DriftingMote
            {
                Transform = m.transform,
                Renderer = sr,
                Velocity = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.18f, 0.55f)),
                Phase = Random.Range(0f, Mathf.PI * 2f),
                BaseAlpha = baseAlpha
            });
        }
    }

    private void Update()
    {
        if (cameraTransform == null)
        {
            Camera cam = Camera.main;
            cameraTransform = cam != null ? cam.transform : null;
            if (cameraTransform == null) return;
        }

        if (playerLantern != null)
        {
            float pulse = 0.85f + 0.04f * Mathf.Sin(Time.time * 3.1f);
            playerLantern.localScale = Vector3.one * pulse;
        }

        Vector3 camPos = cameraTransform.position;
        foreach (DriftingMote mote in motes)
        {
            if (mote.Transform == null) continue;

            Vector3 pos = mote.Transform.position;
            pos += (Vector3)(mote.Velocity * Time.unscaledDeltaTime);

            // Wrap seamlessly around camera viewport bounds
            if (pos.x < camPos.x - 11f) pos.x += 22f;
            else if (pos.x > camPos.x + 11f) pos.x -= 22f;
            if (pos.y < camPos.y - 6.5f) pos.y += 13f;
            else if (pos.y > camPos.y + 6.5f) pos.y -= 13f;

            mote.Transform.position = pos;

            Color c = mote.Renderer.color;
            c.a = mote.BaseAlpha * (0.65f + 0.35f * Mathf.Sin(Time.time * 2.2f + mote.Phase));
            mote.Renderer.color = c;
        }
    }
}
