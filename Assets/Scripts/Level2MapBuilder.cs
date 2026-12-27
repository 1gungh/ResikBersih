using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the expanded 88x50 world-unit Level 2 environment ("Lembah & Tiga Jembatan Kali Melati"):
/// - 1.7x larger area (88x50 vs 52x30) with FullRect unclipped pixel-art assets at consistent 16 PPU
/// - Dense outer forest & cliff perimeter buffer outside playable [-35.5..+35.5] x [-17.5..+17.5]
/// - 6-tile-wide Kali Melati River crossed by 3 wooden plank bridges (North Orchard, Main Avenue, South Park)
/// - 3-Layer ParallaxAtmosphere2D + strict MapBoundaryLock camera/player confinement
/// </summary>
[DefaultExecutionOrder(-200)]
public class Level2MapBuilder : MonoBehaviour
{
    private static Level2MapBuilder instance;
    private bool isBuilt;

    public static void EnsureBuiltForActiveScene()
    {
        if (SceneManager.GetActiveScene().name != "Level2")
            return;

        if (instance != null)
        {
            instance.BuildIfNeeded();
            return;
        }

        Level2MapBuilder existing = FindFirstObjectByType<Level2MapBuilder>();
        if (existing != null)
        {
            instance = existing;
            existing.BuildIfNeeded();
            return;
        }

        GameObject go = new GameObject("Level2_KaliMelati_Map");
        instance = go.AddComponent<Level2MapBuilder>();
        instance.BuildIfNeeded();
    }

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name != "Level2")
            return;

        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        BuildIfNeeded();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public void BuildIfNeeded()
    {
        if (isBuilt) return;
        isBuilt = true;

        DisableLegacyMapObjects();
        BuildBakedGroundAndThreeBridges();
        BuildRiverWaterColliders();
        BuildOuterForestBorderRing();
        BuildVillageBuildingsAndFortressGate();
        BuildTacticalCoverProps();
        BuildInteriorTreesLanternsDucksAndDetails();
        ArrangeGameplayAnchorsAndEncounters();

        ParallaxAtmosphere2D parallax = gameObject.GetOrAddComponent<ParallaxAtmosphere2D>();
        parallax.Initialize(Rect.MinMaxRect(-43f, -24f, 43f, 24f));
    }

    private void DisableLegacyMapObjects()
    {
        string[] legacyNames = { "Level1", "palang_0", "penghalang", "sampah" };
        for (int i = 0; i < legacyNames.Length; i++)
        {
            GameObject old = SceneLookup.FindObjectByName(legacyNames[i]);
            if (old != null && old.activeSelf)
                old.SetActive(false);
        }
    }

    private void BuildBakedGroundAndThreeBridges()
    {
        // 1. Crisp FullRect 88x50 Baked Pixel Terrain (1408x800 px at 16 PPU -> X:[-44..+44], Y:[-25..+25])
        Sprite groundSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/map_l2_ground_baked", 16f);
        if (groundSpr != null)
        {
            SpriteRenderer existingSr = GetComponent<SpriteRenderer>();
            if (existingSr != null)
            {
                transform.position = Vector3.zero;
                existingSr.sprite = groundSpr;
                existingSr.sortingLayerName = "Ground";
                existingSr.sortingOrder = 0;
            }
            else
            {
                GameObject ground = new GameObject("BakedTerrain_KaliMelati_88x50");
                ground.transform.SetParent(transform, false);
                ground.transform.position = Vector3.zero;
                SpriteRenderer sr = ground.AddComponent<SpriteRenderer>();
                sr.sprite = groundSpr;
                sr.sortingLayerName = "Ground";
                sr.sortingOrder = 0;
            }
        }

        // 2. Post-and-Beam Wooden Bridge Railings across 6-tile Kali Melati River (wx = -4..+1)
        for (int x = -4; x <= 1; x++)
        {
            float wx = x + 0.5f;
            // Central Main Ambulance Bridge (y = [0..3])
            SpawnStaticProp("Rail_Main_Top", "Sprites/Map_L2/tile_bridge_rail_top", new Vector2(wx, 3.05f), 1f, "decoration", 6, Vector2.zero);
            SpawnStaticProp("Rail_Main_Bot", "Sprites/Map_L2/tile_bridge_rail_bot", new Vector2(wx, -0.05f), 1f, "Player", 4, Vector2.zero);

            // North Orchard Bridge (y = [9..11])
            SpawnStaticProp("Rail_North_Top", "Sprites/Map_L2/tile_bridge_rail_top", new Vector2(wx, 11.05f), 1f, "decoration", 6, Vector2.zero);
            SpawnStaticProp("Rail_North_Bot", "Sprites/Map_L2/tile_bridge_rail_bot", new Vector2(wx, 8.95f), 1f, "Player", 2, Vector2.zero);

            // South Park Footbridge (y = [-10..-8])
            SpawnStaticProp("Rail_South_Top", "Sprites/Map_L2/tile_bridge_rail_top", new Vector2(wx, -7.95f), 1f, "decoration", 6, Vector2.zero);
            SpawnStaticProp("Rail_South_Bot", "Sprites/Map_L2/tile_bridge_rail_bot", new Vector2(wx, -10.05f), 1f, "Player", 12, Vector2.zero);
        }
    }

    private void BuildRiverWaterColliders()
    {
        GameObject riverRoot = new GameObject("KaliMelati_WaterColliders");
        riverRoot.transform.SetParent(transform, false);

        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer < 0) waterLayer = 4;

        // 4 River Water Segments on Layer 4 ("Water"): blocks walking while bullets fly freely across!
        // River spans X: [-3.6 .. +1.6] (center X = -1.0, width = 5.0)
        // Segment 1: Above North Bridge (y: [11.1 .. 25.0])
        CreateBoxWall(riverRoot.transform, "River_FarNorth", new Vector2(-1.0f, 18.05f), new Vector2(4.9f, 13.9f), waterLayer);
        // Segment 2: Between Main Bridge (y=3.0) and North Bridge (y=9.0)
        CreateBoxWall(riverRoot.transform, "River_UpperMid", new Vector2(-1.0f, 6.0f), new Vector2(4.9f, 5.8f), waterLayer);
        // Segment 3: Between South Bridge (y=-8.0) and Main Bridge (y=0.0)
        CreateBoxWall(riverRoot.transform, "River_LowerMid", new Vector2(-1.0f, -4.0f), new Vector2(4.9f, 7.8f), waterLayer);
        // Segment 4: Below South Bridge (y: [-25.0 .. -10.1])
        CreateBoxWall(riverRoot.transform, "River_FarSouth", new Vector2(-1.0f, -17.55f), new Vector2(4.9f, 14.9f), waterLayer);
    }

    private void BuildOuterForestBorderRing()
    {
        // Dense scenic outer-border forest framing the playable [-35.5..+35.5] x [-17.5..+17.5] valley
        GameObject borderRoot = new GameObject("OuterBorderForest");
        borderRoot.transform.SetParent(transform, false);

        Sprite[] treeFrames =
        {
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f0", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f1", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f2", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f3", 16f)
        };

        int idx = 0;
        // North & South border forest rows (leaving river mouth open at X in [-4.5..+2.5])
        for (float x = -40f; x <= 40f; x += 3.8f)
        {
            if (x > -4.8f && x < 2.8f) continue;

            SpawnBorderTree(borderRoot.transform, $"BorderTree_N_{idx}", treeFrames, new Vector2(x, 19.6f + (idx % 2) * 1.4f), 1.6f);
            SpawnBorderTree(borderRoot.transform, $"BorderTree_S_{idx}", treeFrames, new Vector2(x, -19.2f - (idx % 2) * 1.4f), 1.6f);
            idx++;
        }

        // West & East border forest columns
        for (float y = -16f; y <= 16f; y += 3.6f)
        {
            SpawnBorderTree(borderRoot.transform, $"BorderTree_W_{idx}", treeFrames, new Vector2(-38.2f - (idx % 2) * 1.3f, y), 1.6f);
            SpawnBorderTree(borderRoot.transform, $"BorderTree_E_{idx}", treeFrames, new Vector2(38.2f + (idx % 2) * 1.3f, y), 1.6f);
            idx++;
        }

        // Perimeter wooden fence posts along playable boundary edges for clear visual readability
        for (float fx = -32f; fx <= 32f; fx += 9.5f)
        {
            if (fx > -6f && fx < 4f) continue;
            SpawnYDepthProp("BorderFence_N", "Sprites/Map_L2/prop_fence_h", new Vector2(fx, 17.5f), 1.05f, Vector2.zero);
            SpawnYDepthProp("BorderFence_S", "Sprites/Map_L2/prop_fence_h", new Vector2(fx, -17.3f), 1.05f, Vector2.zero);
        }
    }

    private void SpawnBorderTree(Transform parent, string name, Sprite[] frames, Vector2 pos, float scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingLayerName = "bagian_bawah";
        sr.sortingOrder = Mathf.Clamp(Mathf.RoundToInt(-pos.y * 10f), -400, 400);

        SimpleSpriteAnimator anim = go.AddComponent<SimpleSpriteAnimator>();
        anim.Configure(frames, Random.Range(3.2f, 4.5f));
    }

    private void BuildVillageBuildingsAndFortressGate()
    {
        // Zone 1 (West Posko Evakuasi District) - Generous spacing for full 64x64 Posko & 56x56 Cottages (zero overlap!)
        SpawnYDepthProp("PoskoMedis_Main", "Sprites/Map_L2/prop_posko_medis", new Vector2(-29.2f, 8.8f), 1.25f, new Vector2(3.6f, 2.0f));
        SpawnYDepthProp("PoskoCottage_East", "Sprites/Map_L2/prop_cottage_terracotta", new Vector2(-22.8f, 8.8f), 1.20f, new Vector2(3.0f, 1.8f));
        SpawnYDepthProp("PoskoCottage_South", "Sprites/Map_L2/prop_cottage_blue", new Vector2(-27.8f, -6.2f), 1.20f, new Vector2(3.0f, 1.8f));

        // West Picnic Patio & North Watch Cottage
        SpawnYDepthProp("WestPicnicBench", "Sprites/Map_L2/prop_bench", new Vector2(-13.0f, -7.2f), 1.15f, new Vector2(2.0f, 0.85f));
        SpawnYDepthProp("WestNorthCottage", "Sprites/Map_L2/prop_cottage_green", new Vector2(-9.2f, 13.8f), 1.20f, new Vector2(3.0f, 1.8f));

        // Southeast Roofed-Well Cobblestone Garden
        SpawnYDepthProp("VillageWell_SE", "Sprites/Map_L2/prop_well_roofed", new Vector2(10.0f, -6.8f), 1.35f, new Vector2(2.1f, 1.4f));
        SpawnYDepthProp("GardenBench_L", "Sprites/Map_L2/prop_bench", new Vector2(6.4f, -7.2f), 1.15f, new Vector2(2.0f, 0.85f));
        SpawnYDepthProp("GardenBench_R", "Sprites/Map_L2/prop_bench", new Vector2(13.6f, -7.2f), 1.15f, new Vector2(2.0f, 0.85f));

        // Northeast Village Orchard District (6.2 units apart so full 56x56 cottages have clean garden gaps)
        SpawnYDepthProp("OrchardCottage_1", "Sprites/Map_L2/prop_cottage_green", new Vector2(7.0f, 13.8f), 1.20f, new Vector2(3.0f, 1.8f));
        SpawnYDepthProp("OrchardCottage_2", "Sprites/Map_L2/prop_cottage_terracotta", new Vector2(13.2f, 13.8f), 1.20f, new Vector2(3.0f, 1.8f));
        SpawnYDepthProp("OrchardCottage_3", "Sprites/Map_L2/prop_cottage_blue", new Vector2(19.4f, 13.8f), 1.20f, new Vector2(3.0f, 1.8f));

        // East TPA Outer Stone Fortress Courtyard framing PortalBoss at (31.5, 1.5)
        SpawnYDepthProp("TPAGate_NorthArch", "Sprites/Map_L2/prop_stone_gate", new Vector2(31.5f, 5.6f), 1.35f, new Vector2(4.4f, 1.7f));
        SpawnYDepthProp("TPAGate_NorthWallL", "Sprites/Map_L2/prop_stone_wall", new Vector2(26.2f, 5.8f), 1.25f, new Vector2(3.2f, 1.3f));
        SpawnYDepthProp("TPAGate_SouthWallL", "Sprites/Map_L2/prop_stone_wall", new Vector2(27.8f, -2.6f), 1.25f, new Vector2(3.2f, 1.3f));
        SpawnYDepthProp("TPAGate_SouthWallR", "Sprites/Map_L2/prop_stone_wall", new Vector2(33.2f, -2.6f), 1.25f, new Vector2(3.2f, 1.3f));

        // Directional Signposts
        SpawnYDepthProp("Sign_PoskoExit", "Sprites/Map_L2/prop_signpost", new Vector2(-20.6f, 4.0f), 1.05f, new Vector2(0.9f, 0.7f));
        SpawnYDepthProp("Sign_BridgeWest", "Sprites/Map_L2/prop_signpost", new Vector2(-5.8f, 4.0f), 1.05f, new Vector2(0.9f, 0.7f));
        SpawnYDepthProp("Sign_BridgeEast", "Sprites/Map_L2/prop_signpost", new Vector2(3.2f, 4.0f), 1.05f, new Vector2(0.9f, 0.7f));
        SpawnYDepthProp("Sign_TPAGate", "Sprites/Map_L2/prop_signpost", new Vector2(23.4f, 4.4f), 1.05f, new Vector2(0.9f, 0.7f));
    }

    private void BuildTacticalCoverProps()
    {
        // 14 Tactical Enter-the-Gungeon bullet-blocking cover clusters across all combat lanes
        SpawnYDepthProp("Cover_W1", "Sprites/Map_L2/prop_crate_double", new Vector2(-19.0f, -1.2f), 1.1f, new Vector2(1.7f, 1.3f));
        SpawnYDepthProp("Cover_W2", "Sprites/Map_L2/prop_crate_tall", new Vector2(-10.5f, 3.4f), 1.15f, new Vector2(0.95f, 1.2f));
        SpawnYDepthProp("Cover_W3", "Sprites/Map_L2/prop_barrel", new Vector2(-8.8f, -0.8f), 1.2f, new Vector2(0.9f, 0.8f));
        SpawnYDepthProp("Cover_WS_Picnic", "Sprites/Map_L2/prop_crate_tall", new Vector2(-10.2f, -11.2f), 1.15f, new Vector2(0.95f, 1.2f));

        SpawnYDepthProp("Cover_BridgeE_N", "Sprites/Map_L2/prop_crate_double", new Vector2(4.6f, 3.6f), 1.1f, new Vector2(1.7f, 1.3f));
        SpawnYDepthProp("Cover_BridgeE_S", "Sprites/Map_L2/prop_barrel", new Vector2(5.4f, -0.9f), 1.2f, new Vector2(0.9f, 0.8f));

        SpawnYDepthProp("Cover_MidEast1", "Sprites/Map_L2/prop_crate_double", new Vector2(13.2f, 3.4f), 1.1f, new Vector2(1.7f, 1.3f));
        SpawnYDepthProp("Cover_MidEast2", "Sprites/Map_L2/prop_barrel", new Vector2(17.5f, -0.8f), 1.2f, new Vector2(0.9f, 0.8f));
        SpawnYDepthProp("Cover_Orchard", "Sprites/Map_L2/prop_crate_tall", new Vector2(15.6f, 11.4f), 1.15f, new Vector2(0.95f, 1.2f));
        SpawnYDepthProp("Cover_SE_Well", "Sprites/Map_L2/prop_barrel", new Vector2(15.6f, -11.2f), 1.2f, new Vector2(0.9f, 0.8f));

        // TPA Courtyard 4-corner cover pillars
        SpawnYDepthProp("Cover_TPA_NW", "Sprites/Map_L2/prop_crate_double", new Vector2(25.4f, 4.8f), 1.12f, new Vector2(1.7f, 1.3f));
        SpawnYDepthProp("Cover_TPA_SW", "Sprites/Map_L2/prop_crate_double", new Vector2(25.4f, -2.0f), 1.12f, new Vector2(1.7f, 1.3f));
        SpawnYDepthProp("Cover_TPA_MidN", "Sprites/Map_L2/prop_barrel", new Vector2(28.4f, 3.8f), 1.2f, new Vector2(0.9f, 0.8f));
        SpawnYDepthProp("Cover_TPA_MidS", "Sprites/Map_L2/prop_crate_tall", new Vector2(28.4f, -0.8f), 1.15f, new Vector2(0.95f, 1.2f));
    }

    private void BuildInteriorTreesLanternsDucksAndDetails()
    {
        Sprite[] treeFrames =
        {
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f0", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f1", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f2", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/prop_tree_f3", 16f)
        };

        Vector2[] interiorTrees =
        {
            new Vector2(-32.5f, 12.8f), new Vector2(-18.2f, 13.0f), new Vector2(-20.5f, -12.4f), new Vector2(-31.8f, -12.6f),
            new Vector2(-11.2f, -4.4f), new Vector2(-8.4f, 6.2f), new Vector2(6.4f, 6.2f), new Vector2(6.8f, -3.4f),
            new Vector2(16.2f, 5.8f), new Vector2(20.2f, -8.8f), new Vector2(26.8f, 12.4f), new Vector2(29.5f, -11.8f),
            new Vector2(33.4f, 11.2f), new Vector2(33.2f, -9.8f)
        };
        for (int i = 0; i < interiorTrees.Length; i++)
        {
            GameObject t = SpawnYDepthProp($"ParkTree_{i}", "Sprites/Map_L2/prop_tree_f0", interiorTrees[i], 1.5f, new Vector2(1.1f, 0.9f));
            SimpleSpriteAnimator anim = t.AddComponent<SimpleSpriteAnimator>();
            anim.Configure(treeFrames, Random.Range(3.4f, 4.7f));
        }

        Vector2[] pineSpots =
        {
            new Vector2(-16.0f, 7.6f), new Vector2(-6.2f, 13.4f), new Vector2(3.8f, 13.4f),
            new Vector2(22.6f, 11.6f), new Vector2(19.6f, -4.2f), new Vector2(-22.2f, -6.4f),
            new Vector2(3.6f, -13.6f), new Vector2(16.8f, -13.6f)
        };
        for (int i = 0; i < pineSpots.Length; i++)
            SpawnYDepthProp($"Pine_{i}", "Sprites/Map_L2/prop_pine_tree", pineSpots[i], 1.35f, new Vector2(0.8f, 0.8f));

        // 12 Glowing Village Street Lanterns
        Vector2[] lanternSpots =
        {
            new Vector2(-21.6f, 5.6f), new Vector2(-21.6f, -2.2f), new Vector2(-5.4f, 3.6f), new Vector2(2.6f, 3.6f),
            new Vector2(-5.4f, -7.4f), new Vector2(2.6f, -7.4f), new Vector2(-5.4f, 11.4f), new Vector2(2.6f, 11.4f),
            new Vector2(14.4f, -7.4f), new Vector2(18.6f, 11.4f), new Vector2(23.0f, 5.6f), new Vector2(23.0f, -2.8f)
        };
        Sprite glowSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_vignette_light", 16f);
        for (int i = 0; i < lanternSpots.Length; i++)
        {
            GameObject lamp = SpawnYDepthProp($"Lantern_{i}", "Sprites/Map_L2/prop_street_lantern", lanternSpots[i], 1.18f, new Vector2(0.5f, 0.4f));
            if (glowSpr != null)
            {
                GameObject halo = new GameObject("LanternGlow");
                halo.transform.SetParent(lamp.transform, false);
                halo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                halo.transform.localScale = Vector3.one * 0.78f;
                SpriteRenderer hsr = halo.AddComponent<SpriteRenderer>();
                hsr.sprite = glowSpr;
                hsr.color = new Color(1f, 0.88f, 0.52f, 0.30f);
                hsr.sortingLayerName = "ground_detail";
                hsr.sortingOrder = 3;
            }
        }

        // 4 Animated Swimming Ducks along the wider Kali Melati River
        Sprite[] duckFrames =
        {
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/duck_f0", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/duck_f1", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/duck_f2", 16f),
            ResourceSpriteCache.LoadSprite("Sprites/Map_L2/duck_f3", 16f)
        };
        Vector2[] duckSpots =
        {
            new Vector2(-1.8f, 14.5f), new Vector2(-1.2f, 6.0f), new Vector2(-1.6f, -4.0f), new Vector2(-1.0f, -14.2f)
        };
        for (int i = 0; i < duckSpots.Length; i++)
        {
            GameObject duck = SpawnStaticProp($"Duck_{i}", "Sprites/Map_L2/duck_f0", duckSpots[i], 1.2f, "ground_detail", 5, Vector2.zero);
            SimpleSpriteAnimator dAnim = duck.AddComponent<SimpleSpriteAnimator>();
            dAnim.Configure(duckFrames, 5.2f, verticalSwim: true, distance: 1.5f);
        }

        // 32 Wildflowers, Bushes & River Stones
        string[] detailSprites =
        {
            "Sprites/Map_L2/prop_flower_0", "Sprites/Map_L2/prop_flower_1", "Sprites/Map_L2/prop_flower_2",
            "Sprites/Map_L2/prop_bush_0", "Sprites/Map_L2/prop_bush_1", "Sprites/Map_L2/prop_rock_0", "Sprites/Map_L2/prop_rock_1"
        };
        for (int i = 0; i < 32; i++)
        {
            float angle = i * 1.92f;
            float rx = Mathf.Cos(angle) * (8f + (i % 7) * 3.8f);
            float ry = Mathf.Sin(angle * 1.3f) * (5f + (i % 5) * 2.4f);
            // Keep clear of river channel [-4.5..+2.5]
            if (rx > -4.8f && rx < 2.8f) rx += 7.5f;
            SpawnStaticProp($"Detail_{i}", detailSprites[i % detailSprites.Length], new Vector2(rx, ry), 1.08f, "ground_detail", 2, Vector2.zero);
        }
    }

    private void ArrangeGameplayAnchorsAndEncounters()
    {
        // 1. Player & Camera Spawn at Expanded West Posko Evakuasi Plaza
        Vector3 playerSpawn = new Vector3(-28.5f, 1.5f, 0f);
        Transform player = SceneLookup.FindPlayerTransform();
        if (player != null)
            player.position = playerSpawn;

        Camera mainCam = Camera.main;
        if (mainCam != null)
            mainCam.transform.position = new Vector3(playerSpawn.x, playerSpawn.y, mainCam.transform.position.z);

        GameObject vcam = SceneLookup.FindObjectByName("CinemachineCamera");
        if (vcam != null)
            vcam.transform.position = new Vector3(playerSpawn.x, playerSpawn.y, vcam.transform.position.z);

        // 2. Ambulance_0 (remember Ambulance_0 sub-sprite has bottom-left pivot (0,0) and size ~6.5x13 at scale 1;
        //    at scale 0.40 -> 2.6 x 5.2 units, placing at (-33.4, -1.0) occupies [-33.4..-30.8, -1.0..+4.2], 100% clear!)
        GameObject amb = SceneLookup.FindObjectByName("Ambulance_0");
        if (amb != null)
        {
            amb.transform.position = new Vector3(-33.4f, -1.0f, 0f);
            amb.transform.localScale = new Vector3(0.40f, 0.40f, 1f);
        }

        // 3. Quest NPC, PortalBoss & 4 Tactical Reward Pickups
        RepositionNamedObject("NPC", new Vector3(-24.6f, 3.8f, 0f));
        RepositionNamedObject("PortalBoss", new Vector3(31.5f, 1.5f, 0f));

        RepositionNamedObject("HealPickup_L2_1", new Vector3(8.2f, -10.2f, 0f));
        RepositionNamedObject("ArmorPickup_L2", new Vector3(11.8f, -10.2f, 0f));
        RepositionNamedObject("BlankPickup_L2", new Vector3(13.5f, 10.0f, 0f));
        RepositionNamedObject("HealPickup_L2_2", new Vector3(26.5f, -4.0f, 0f));

        // 4. Curate 26 Well-Spaced Trash Collectibles across the expanded 88x50 valley
        Vector2[] curatedTrashSpots =
        {
            // West Plaza & Main West Road (6)
            new Vector2(-23.5f, 0.6f), new Vector2(-19.5f, 1.8f), new Vector2(-15.5f, 1.2f),
            new Vector2(-11.8f, 1.6f), new Vector2(-7.8f, 1.4f), new Vector2(-25.0f, -1.2f),
            // West South Picnic & South Bridge (4)
            new Vector2(-16.5f, -5.5f), new Vector2(-13.2f, -9.6f), new Vector2(-7.8f, -9.4f), new Vector2(-1.5f, -9.4f),
            // West North Branch & North Bridge (4)
            new Vector2(-12.5f, 6.5f), new Vector2(-8.2f, 9.8f), new Vector2(-1.5f, 9.8f), new Vector2(5.2f, 9.8f),
            // Central Main Bridge & East Bridgehead (3)
            new Vector2(-2.2f, 1.5f), new Vector2(0.4f, 1.8f), new Vector2(6.5f, 1.4f),
            // Southeast Well Garden & Connector (3)
            new Vector2(6.2f, -10.2f), new Vector2(13.8f, -10.0f), new Vector2(14.6f, -4.6f),
            // Northeast Orchard & Mid-East Road (3)
            new Vector2(10.2f, 9.8f), new Vector2(18.5f, 9.8f), new Vector2(15.5f, 1.5f),
            // East TPA Fortress Courtyard (3)
            new Vector2(21.5f, 1.4f), new Vector2(27.2f, 2.8f), new Vector2(27.2f, -0.2f)
        };

        TrashSpawner spawner = FindFirstObjectByType<TrashSpawner>();
        if (spawner != null)
        {
            spawner.transform.position = Vector3.zero;
            int childCount = spawner.transform.childCount;
            for (int i = childCount - 1; i >= 0; i--)
            {
                Transform ch = spawner.transform.GetChild(i);
                if (i < curatedTrashSpots.Length)
                {
                    ch.localPosition = new Vector3(curatedTrashSpots[i].x, curatedTrashSpots[i].y, 0f);
                }
                else
                {
                    ch.tag = "Untagged";
                    DestroyImmediate(ch.gameObject);
                }
            }
        }

        // 5. Curate 11 Tactical Slime Patrols across the expanded map
        Vector2[] curatedSlimeSpots =
        {
            new Vector2(-14.2f, 1.5f),   // West Main Avenue
            new Vector2(-13.0f, -9.5f),  // West Picnic Patio
            new Vector2(-8.5f, 9.8f),    // North Bridge West Approach
            new Vector2(-1.2f, 1.5f),    // Central Main Bridge Guard
            new Vector2(6.8f, 1.6f),     // East Bridgehead
            new Vector2(10.0f, -10.0f),  // Southeast Roofed-Well Guard
            new Vector2(11.5f, 9.8f),    // Northeast Orchard Patrol
            new Vector2(19.2f, 7.2f),    // East North Connector
            new Vector2(16.8f, 1.4f),    // East Avenue Mid
            new Vector2(26.4f, 3.0f),    // TPA Courtyard North Guard
            new Vector2(27.8f, -0.4f)    // TPA Courtyard South Guard
        };

        GameObject monstersRoot = SceneLookup.FindObjectByName("Monters");
        if (monstersRoot != null)
            monstersRoot.transform.position = Vector3.zero;

        SlimeMonster[] slimes = FindObjectsByType<SlimeMonster>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        List<SlimeMonster> sceneSlimes = new List<SlimeMonster>();
        for (int i = 0; i < slimes.Length; i++)
        {
            if (slimes[i] != null && slimes[i].gameObject.scene.IsValid())
                sceneSlimes.Add(slimes[i]);
        }

        for (int i = 0; i < sceneSlimes.Count; i++)
        {
            if (i < curatedSlimeSpots.Length)
                sceneSlimes[i].RelocateSpawnOrigin(curatedSlimeSpots[i]);
            else
                DestroyImmediate(sceneSlimes[i].gameObject);
        }
    }

    private void RepositionNamedObject(string objectName, Vector3 worldPos)
    {
        GameObject obj = SceneLookup.FindObjectByName(objectName);
        if (obj != null)
            obj.transform.position = worldPos;
    }

    private void CreateBoxWall(Transform parent, string name, Vector2 center, Vector2 size, int layer)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.layer = layer;
        wall.transform.position = new Vector3(center.x, center.y, 0f);
        BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
        col.size = size;
    }

    private GameObject SpawnYDepthProp(string name, string resourcePath, Vector2 pos, float scale, Vector2 colliderSize)
    {
        int order = Mathf.Clamp(Mathf.RoundToInt(-pos.y * 10f), -400, 400);
        return SpawnStaticProp(name, resourcePath, pos, scale, "bagian_bawah", order, colliderSize);
    }

    private GameObject SpawnStaticProp(
        string name,
        string resourcePath,
        Vector2 pos,
        float scale,
        string sortingLayer,
        int sortingOrder,
        Vector2 colliderSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * scale;

        Sprite spr = ResourceSpriteCache.LoadSprite(resourcePath, 16f);
        if (spr != null)
        {
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = sortingOrder;
        }

        if (colliderSize.sqrMagnitude > 0.01f)
        {
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize / Mathf.Max(0.1f, scale);
            // Anchor collider on lower building wall footprint so player can walk naturally behind pitched roofs
            col.offset = new Vector2(0f, colliderSize.y >= 1.6f ? -0.55f : -0.18f);
        }

        return go;
    }
}
