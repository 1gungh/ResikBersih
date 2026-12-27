using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Live tactical top-right Minimap radar framed in a carved 9-slice dark wood panel.
/// Displays map bounds, Player (green), NPC (gold), Portal (aqua), Trash (amber), and Monsters/Bosses (crimson)
/// using a pooled UI dot pool updated at 12 Hz for zero GC allocations.
/// </summary>
public class MinimapHUD : MonoBehaviour
{
    private RectTransform radarArea;
    private RectTransform playerDot;
    private readonly List<Image> dotPool = new List<Image>();

    private Sprite whiteSpr;
    private float refreshTimer;

    public static MinimapHUD AttachToHud(Transform hudRoot)
    {
        GameObject frame = PixelUIStyle.CreateSlicedPanel(
            hudRoot,
            "TacticalMinimapFrame",
            "ui_panel_dark",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-22f, -72f),
            new Vector2(186f, 118f),
            PixelUIStyle.Scale2X
        );

        TooltipTrigger tip = frame.AddComponent<TooltipTrigger>();
        tip.Configure("Peta Taktis Area", "Hijau: Bima  |  Emas: Warga  |  Biru: Portal  |  Kuning: Sampah  |  Merah: Monster");
        Image frameImg = frame.GetComponent<Image>();
        if (frameImg != null) frameImg.raycastTarget = true;

        GameObject inner = new GameObject("RadarViewport");
        inner.transform.SetParent(frame.transform, false);
        RectTransform irt = inner.AddComponent<RectTransform>();
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(10f, 10f);
        irt.offsetMax = new Vector2(-10f, -10f);
        Image bg = inner.AddComponent<Image>();
        bg.color = new Color32(22, 34, 24, 220);
        bg.raycastTarget = false;
        inner.AddComponent<RectMask2D>();

        MinimapHUD map = frame.AddComponent<MinimapHUD>();
        map.InitializeRadar(irt);
        return map;
    }

    private void InitializeRadar(RectTransform area)
    {
        radarArea = area;
        whiteSpr = ResourceSpriteCache.LoadUISprite("ui_white");

        GameObject pGo = new GameObject("PlayerBeacon");
        pGo.transform.SetParent(radarArea, false);
        playerDot = pGo.AddComponent<RectTransform>();
        playerDot.sizeDelta = new Vector2(7f, 7f);
        Image pImg = pGo.AddComponent<Image>();
        pImg.sprite = whiteSpr;
        pImg.color = new Color32(118, 248, 104, 255);
        pImg.raycastTarget = false;
    }

    private void Update()
    {
        if (radarArea == null) return;

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.085f;

        RefreshRadarDots();
    }

    private void RefreshRadarDots()
    {
        MapBoundaryLock lockComp = FindFirstObjectByType<MapBoundaryLock>();
        Rect bounds = lockComp != null && lockComp.playableBounds.width > 4f
            ? lockComp.playableBounds
            : Rect.MinMaxRect(-35f, -18f, 35f, 18f);

        int cursor = 0;

        // 1. Active Trash Dots (Amber)
        GameObject[] trashA = GameObject.FindGameObjectsWithTag("trash");
        for (int i = 0; i < trashA.Length && cursor < 60; i++)
        {
            GameObject t = trashA[i];
            if (t == null || !t.activeInHierarchy || t.GetComponent<TrashSpawner>() != null) continue;
            PlaceDot(ref cursor, t.transform.position, bounds, new Color32(236, 188, 72, 210), 3.5f);
        }

        // 2. NPC Quest Givers (Gold)
        QuestNpc[] npcs = FindObjectsByType<QuestNpc>(FindObjectsSortMode.None);
        for (int i = 0; i < npcs.Length; i++)
        {
            if (npcs[i] != null && npcs[i].gameObject.activeInHierarchy)
                PlaceDot(ref cursor, npcs[i].transform.position, bounds, PixelUIStyle.BrassGold, 5.5f);
        }

        // 3. Exit Portals (Aqua)
        LevelPortal[] portals = FindObjectsByType<LevelPortal>(FindObjectsSortMode.None);
        for (int i = 0; i < portals.Length; i++)
        {
            if (portals[i] != null && portals[i].gameObject.activeInHierarchy)
                PlaceDot(ref cursor, portals[i].transform.position, bounds, PixelUIStyle.WaterClean, 6.0f);
        }

        // 4. Monsters & Bosses (Crimson)
        SlimeMonster[] slimes = FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None);
        for (int i = 0; i < slimes.Length; i++)
        {
            if (slimes[i] != null && slimes[i].IsAlive)
                PlaceDot(ref cursor, slimes[i].transform.position, bounds, PixelUIStyle.CrimsonBright, 4.8f);
        }

        WasteMonsterController[] wastes = FindObjectsByType<WasteMonsterController>(FindObjectsSortMode.None);
        for (int i = 0; i < wastes.Length; i++)
        {
            if (wastes[i] != null && wastes[i].IsAlive)
                PlaceDot(ref cursor, wastes[i].transform.position, bounds, PixelUIStyle.CrimsonBright, 5.2f);
        }

        if (BossController.ActiveRaja != null && BossController.ActiveRaja.IsAlive)
            PlaceDot(ref cursor, BossController.ActiveRaja.transform.position, bounds, new Color32(255, 56, 86, 255), 8.0f);

        if (EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive)
            PlaceDot(ref cursor, EldritchHorrorBoss.ActiveInstance.transform.position, bounds, new Color32(224, 68, 255, 255), 8.5f);

        // Hide unused pooled dots
        for (int i = cursor; i < dotPool.Count; i++)
        {
            if (dotPool[i] != null && dotPool[i].gameObject.activeSelf)
                dotPool[i].gameObject.SetActive(false);
        }

        // 5. Player Beacon always on top
        Transform player = SceneLookup.FindPlayerTransform();
        if (player != null && playerDot != null)
        {
            playerDot.anchoredPosition = WorldToRadar(player.position, bounds);
            playerDot.SetAsLastSibling();
        }
    }

    private void PlaceDot(ref int cursor, Vector3 worldPos, Rect bounds, Color color, float size)
    {
        while (dotPool.Count <= cursor)
        {
            GameObject d = new GameObject($"RadarDot_{dotPool.Count}");
            d.transform.SetParent(radarArea, false);
            Image im = d.AddComponent<Image>();
            im.sprite = whiteSpr;
            im.raycastTarget = false;
            dotPool.Add(im);
        }

        Image dot = dotPool[cursor];
        cursor++;
        if (!dot.gameObject.activeSelf)
            dot.gameObject.SetActive(true);

        dot.color = color;
        RectTransform rt = dot.rectTransform;
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = WorldToRadar(worldPos, bounds);
    }

    private Vector2 WorldToRadar(Vector3 worldPos, Rect bounds)
    {
        float nx = Mathf.InverseLerp(bounds.xMin, bounds.xMax, worldPos.x) - 0.5f;
        float ny = Mathf.InverseLerp(bounds.yMin, bounds.yMax, worldPos.y) - 0.5f;
        Vector2 radarSize = radarArea.rect.size;
        if (radarSize.x < 10f) radarSize = new Vector2(166f, 98f);
        return new Vector2(nx * (radarSize.x - 10f), ny * (radarSize.y - 10f));
    }
}
