using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Full-screen widescreen animated ending cutscene played immediately after defeating Raja Sampah.
/// Shows the newly cleaned Kampung Melati road & Kali Melati bridge, cheering villagers, and the Ambulance
/// (with flashing red/blue emergency beacons, headlights, and siren) successfully driving across the village!
/// </summary>
public class AmbulanceVictoryCutscene : MonoBehaviour
{
    private class CheeringActor
    {
        public RectTransform Rect;
        public Image Img;
        public Sprite FrameA;
        public Sprite FrameB;
        public Vector2 BasePos;
        public float Phase;
    }

    private Canvas cutsceneCanvas;
    private CanvasGroup rootFadeGroup;
    private RectTransform stageViewport;
    private RectTransform ambulanceRect;
    private Image sirenRedGlow;
    private Image sirenBlueGlow;
    private TMP_Text subtitleText;
    private TMP_Text actBadgeText;

    private readonly List<CheeringActor> actors = new List<CheeringActor>();
    private readonly List<RectTransform> exhaustPuffs = new List<RectTransform>();

    private Action onFinishedCallback;
    private bool skipRequested;
    private bool isFinished;

    public static void Play(Action onComplete)
    {
        GameObject host = new GameObject("AmbulanceVictoryCutscene");
        AmbulanceVictoryCutscene cutscene = host.AddComponent<AmbulanceVictoryCutscene>();
        cutscene.Begin(onComplete);
    }

    private void Begin(Action onComplete)
    {
        onFinishedCallback = onComplete;
        PauseController.SetDialoguePause(false);
        PauseController.SetMenuPause(true);

        BuildCutsceneStage();
        StartCoroutine(PlayMovieRoutine());
    }

    private void Update()
    {
        if (isFinished || skipRequested) return;

        bool keySkip =
            (Keyboard.current != null &&
             (Keyboard.current.spaceKey.wasPressedThisFrame ||
              Keyboard.current.enterKey.wasPressedThisFrame ||
              Keyboard.current.escapeKey.wasPressedThisFrame)) ||
            Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.Escape);

        if (keySkip)
            RequestSkip();
    }

    public void RequestSkip()
    {
        if (skipRequested) return;
        skipRequested = true;
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    private void BuildCutsceneStage()
    {
        GameObject cgo = new GameObject("EndingMovieCanvas");
        cgo.transform.SetParent(transform, false);
        cutsceneCanvas = cgo.AddComponent<Canvas>();
        cutsceneCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        cutsceneCanvas.sortingOrder = 250;

        CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        rootFadeGroup = cgo.AddComponent<CanvasGroup>();
        rootFadeGroup.alpha = 0f;

        // Deep cinema black backdrop
        GameObject blackBg = CreateRect(cgo.transform, "CinemaBackdrop", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image blackImg = blackBg.AddComponent<Image>();
        blackImg.color = new Color32(10, 8, 9, 255);

        // Animated Kampung Melati Widescreen Movie Viewport (between Top & Bottom Cinema Letterbox Bars)
        GameObject viewportGo = CreateRect(cgo.transform, "VillageMovieStage", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -200f));
        viewportGo.AddComponent<RectMask2D>();
        stageViewport = viewportGo.GetComponent<RectTransform>();

        BuildCleanVillagePanorama(stageViewport);
        BuildCheeringVillagers(stageViewport);
        BuildAmbulanceRig(stageViewport);

        // Top Cinema Letterbox Bar (100px)
        GameObject topBar = CreateRect(cgo.transform, "TopLetterbox", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 100f));
        topBar.AddComponent<Image>().color = new Color32(12, 9, 10, 255);
        CreateBrassRule(topBar.transform, isBottomEdge: true);

        GameObject badgePlaque = PixelUIStyle.CreateSlicedPanel(
            topBar.transform,
            "MovieHeaderBadge",
            "ui_nameplate",
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(28f, 0f),
            new Vector2(390f, 44f),
            PixelUIStyle.Scale2X
        );
        actBadgeText = PixelUIStyle.CreatePixelLabel(badgePlaque.transform, "ActBadge", "Adegan Akhir - Kampung Melati", 18f, PixelUIStyle.BrassGold);

        // Skip Video Button in Top-Right
        GameObject skipObj = PixelUIStyle.CreateSlicedPanel(
            topBar.transform,
            "SkipMovieBtn",
            "ui_btn_secondary",
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-28f, 0f),
            new Vector2(226f, 46f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button skipBtn = skipObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(skipBtn, PixelButtonVariant.SecondaryWood, "Lewati Video [Spasi]", 16.5f, PixelUIStyle.Scale2X);
        skipBtn.onClick.AddListener(RequestSkip);

        // Bottom Cinema Letterbox Bar (100px) with Story Subtitle Plaque
        GameObject botBar = CreateRect(cgo.transform, "BottomLetterbox", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 100f));
        botBar.AddComponent<Image>().color = new Color32(12, 9, 10, 255);
        CreateBrassRule(botBar.transform, isBottomEdge: false);

        subtitleText = PixelUIStyle.CreatePixelLabel(
            botBar.transform,
            "MovieSubtitle",
            "",
            21f,
            PixelUIStyle.CreamWhite,
            TextAlignmentOptions.Center,
            darkShadow: true
        );
        PixelUIStyle.ApplyBodyText(subtitleText, 21f, PixelUIStyle.CreamWhite, onDarkBackground: true, lineSpacing: 4f);
        subtitleText.rectTransform.offsetMin = new Vector2(80f, 12f);
        subtitleText.rectTransform.offsetMax = new Vector2(-80f, -12f);
    }

    private void BuildCleanVillagePanorama(RectTransform stage)
    {
        // 1. Sunlit Lush Meadow Grass Base
        GameObject meadow = CreateRect(stage, "LushMeadow", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image meadowImg = meadow.AddComponent<Image>();
        Sprite grassSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/tile_grass_1", 16f);
        if (grassSpr != null)
        {
            meadowImg.sprite = grassSpr;
            meadowImg.type = Image.Type.Tiled;
            meadowImg.pixelsPerUnitMultiplier = 0.22f;
        }
        else
        {
            meadowImg.color = new Color32(92, 174, 76, 255);
        }

        // 2. Sparkling Kali Melati River Crossing Vertically at Center-Left (x = -140)
        GameObject river = CreateRect(stage, "CleanRiver", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-150f, 0f), new Vector2(210f, 0f));
        Image riverImg = river.AddComponent<Image>();
        Sprite waterSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/tile_water_0", 16f);
        if (waterSpr != null)
        {
            riverImg.sprite = waterSpr;
            riverImg.type = Image.Type.Tiled;
            riverImg.pixelsPerUnitMultiplier = 0.22f;
        }
        else
        {
            riverImg.color = new Color32(42, 168, 224, 255);
        }

        // White foam riverbanks
        CreateStripe(river.transform, "WestFoam", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(10f, 0f), new Color32(226, 248, 255, 230));
        CreateStripe(river.transform, "EastFoam", new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(10f, 0f), new Color32(226, 248, 255, 230));

        // 3. Clean Main Village Avenue & Cobblestone Curbs (stretching Left-to-Right across entire screen)
        GameObject curbOuter = CreateRect(stage, "RoadCurb", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(0f, 226f));
        Image curbImg = curbOuter.AddComponent<Image>();
        Sprite cobbleSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/tile_cobble_0", 16f);
        if (cobbleSpr != null)
        {
            curbImg.sprite = cobbleSpr;
            curbImg.type = Image.Type.Tiled;
            curbImg.pixelsPerUnitMultiplier = 0.25f;
        }
        else
        {
            curbImg.color = new Color32(138, 126, 114, 255);
        }

        GameObject roadInner = CreateRect(curbOuter.transform, "CleanRoadSurface", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 178f));
        Image roadImg = roadInner.AddComponent<Image>();
        Sprite dirtSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/tile_dirt_0", 16f);
        if (dirtSpr != null)
        {
            roadImg.sprite = dirtSpr;
            roadImg.type = Image.Type.Tiled;
            roadImg.pixelsPerUnitMultiplier = 0.25f;
        }
        else
        {
            roadImg.color = new Color32(218, 172, 122, 255);
        }

        // Dashed white/cream clean lane centerline
        for (int x = -880; x <= 880; x += 130)
        {
            if (x >= -260 && x <= -40) continue; // skip over wooden bridge planks
            GameObject dash = CreateRect(roadInner.transform, "LaneDash", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(64f, 8f));
            dash.AddComponent<Image>().color = new Color32(246, 236, 208, 155);
        }

        // 4. Sturdy Wooden Plank Bridge Crossing Kali Melati
        GameObject bridge = CreateRect(stage, "WoodenBridge", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-150f, -24f), new Vector2(246f, 214f));
        Image bridgeImg = bridge.AddComponent<Image>();
        Sprite plankSpr = ResourceSpriteCache.LoadSprite("Sprites/Map_L2/tile_bridge_deck", 16f);
        if (plankSpr != null)
        {
            bridgeImg.sprite = plankSpr;
            bridgeImg.type = Image.Type.Tiled;
            bridgeImg.pixelsPerUnitMultiplier = 0.22f;
        }
        else
        {
            bridgeImg.color = new Color32(166, 112, 68, 255);
        }
        CreateStripe(bridge.transform, "TopBridgeBeam", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), new Vector2(0f, 16f), new Color32(114, 72, 40, 255));
        CreateStripe(bridge.transform, "BotBridgeBeam", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 16f), new Color32(114, 72, 40, 255));

        // 5. Village Cottages, Posko Medis Clinic (Right Destination!), Trees & Flowers
        SpawnStageSprite(stage, "CottageWest1", "Sprites/Map_L2/prop_cottage_blue", new Vector2(-700f, 245f), new Vector2(170f, 255f));
        SpawnStageSprite(stage, "CottageWest2", "Sprites/Map_L2/prop_cottage_green", new Vector2(-460f, 245f), new Vector2(170f, 255f));
        SpawnStageSprite(stage, "CottageEast1", "Sprites/Map_L2/prop_cottage_terracotta", new Vector2(210f, 245f), new Vector2(170f, 255f));
        SpawnStageSprite(stage, "VillageWell", "Sprites/Map_L2/prop_well_roofed", new Vector2(440f, 235f), new Vector2(150f, 225f));
        // Destination Clinic on the East side where the Ambulance arrives!
        SpawnStageSprite(stage, "DestinationPosko", "Sprites/Map_L2/prop_posko_medis", new Vector2(710f, 248f), new Vector2(210f, 285f));

        Vector2[] treePositions =
        {
            new Vector2(-840f, 255f), new Vector2(-310f, 250f), new Vector2(40f, 255f), new Vector2(575f, 255f), new Vector2(865f, 250f),
            new Vector2(-810f, -285f), new Vector2(-530f, -295f), new Vector2(110f, -290f), new Vector2(460f, -295f), new Vector2(790f, -285f)
        };
        for (int i = 0; i < treePositions.Length; i++)
            SpawnStageSprite(stage, $"Tree_{i}", "Sprites/Map_L2/prop_tree_f0", treePositions[i], new Vector2(168f, 178f));

        Vector2[] lampPositions = { new Vector2(-600f, 118f), new Vector2(-30f, 118f), new Vector2(340f, 118f), new Vector2(610f, 118f) };
        for (int i = 0; i < lampPositions.Length; i++)
            SpawnStageSprite(stage, $"Lamp_{i}", "Sprites/Map_L2/prop_street_lantern", lampPositions[i], new Vector2(64f, 144f));

        string[] flowers = { "Sprites/Map_L2/prop_flower_0", "Sprites/Map_L2/prop_flower_1", "Sprites/Map_L2/prop_flower_2" };
        Vector2[] flowerSpots =
        {
            new Vector2(-740f, -190f), new Vector2(-420f, -210f), new Vector2(30f, -195f),
            new Vector2(280f, -215f), new Vector2(560f, -190f), new Vector2(680f, -225f)
        };
        for (int i = 0; i < flowerSpots.Length; i++)
            SpawnStageSprite(stage, $"Flower_{i}", flowers[i % flowers.Length], flowerSpots[i], new Vector2(52f, 52f));

        // Warm golden sunlight wash across top-left corner
        Sprite glowSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_vignette_light", 16f);
        if (glowSpr != null)
        {
            Image sun = SpawnStageSprite(stage, "GoldenSunbeam", "Sprites/UI_FX/spr_vignette_light", new Vector2(-580f, 260f), new Vector2(900f, 700f));
            if (sun != null) sun.color = new Color(1f, 0.95f, 0.72f, 0.24f);
        }
    }

    private void BuildCheeringVillagers(RectTransform stage)
    {
        Sprite bima0 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_bima_0", 16f);
        Sprite bima1 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_bima_1", 16f);
        Sprite vilA0 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_villager_a0", 16f);
        Sprite vilA1 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_villager_a1", 16f);
        Sprite vilB0 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_villager_b0", 16f);
        Sprite vilB1 = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_villager_b1", 16f);

        AddCheeringActor(stage, "BimaHero", bima0, bima1, new Vector2(95f, 128f), new Vector2(132f, 132f), 0f);
        AddCheeringActor(stage, "VillagerWest", vilA0, vilA1, new Vector2(-470f, 126f), new Vector2(128f, 128f), 1.1f);
        AddCheeringActor(stage, "VillagerSouth1", vilB0 != null ? vilB0 : vilA0, vilB1 != null ? vilB1 : vilA1, new Vector2(-360f, -176f), new Vector2(96f, 108f), 2.2f);
        AddCheeringActor(stage, "VillagerEast1", vilA0, vilA1, new Vector2(390f, 126f), new Vector2(128f, 128f), 3.4f);
        AddCheeringActor(stage, "VillagerSouth2", vilB0 != null ? vilB0 : bima0, vilB1 != null ? vilB1 : bima1, new Vector2(260f, -176f), new Vector2(96f, 108f), 4.5f);
        AddCheeringActor(stage, "MedicWelcomer", vilA0, vilA1, new Vector2(640f, 126f), new Vector2(128f, 128f), 0.7f);
    }

    private void AddCheeringActor(RectTransform stage, string name, Sprite f0, Sprite f1, Vector2 pos, Vector2 size, float phase)
    {
        if (f0 == null) return;
        GameObject go = CreateRect(stage, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = go.AddComponent<Image>();
        img.sprite = f0;
        img.preserveAspect = true;
        img.raycastTarget = false;

        actors.Add(new CheeringActor
        {
            Rect = go.GetComponent<RectTransform>(),
            Img = img,
            FrameA = f0,
            FrameB = f1 != null ? f1 : f0,
            BasePos = pos,
            Phase = phase
        });
    }

    private void BuildAmbulanceRig(RectTransform stage)
    {
        // Pre-create gentle clean breeze puffs behind wheels
        Sprite puffSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_sparkle_particle", 16f);
        for (int i = 0; i < 5; i++)
        {
            GameObject p = CreateRect(stage, $"BreezePuff_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-1400f, -24f), new Vector2(26f, 26f));
            Image pim = p.AddComponent<Image>();
            pim.sprite = puffSpr;
            pim.color = new Color(1f, 1f, 1f, 0f);
            pim.raycastTarget = false;
            exhaustPuffs.Add(p.GetComponent<RectTransform>());
        }

        // Main Ambulance Vehicle Container
        GameObject ambGo = CreateRect(stage, "HeroAmbulance", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-1220f, -24f), new Vector2(290f, 146f));
        ambulanceRect = ambGo.GetComponent<RectTransform>();

        // Soft Ground Drop Shadow under Ambulance
        Sprite glowSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_vignette_light", 16f);
        if (glowSpr != null)
        {
            GameObject sh = CreateRect(ambulanceRect, "Shadow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-6f, -12f), new Vector2(310f, 165f));
            Image shim = sh.AddComponent<Image>();
            shim.sprite = glowSpr;
            shim.color = new Color(0f, 0f, 0f, 0.38f);
            shim.raycastTarget = false;

            // Dual Warm Headlight Cones projecting right (+X)
            for (int h = -1; h <= 1; h += 2)
            {
                GameObject beam = CreateRect(ambulanceRect, "HeadlightBeam", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-18f, h * 34f), new Vector2(220f, 82f));
                Image bim = beam.AddComponent<Image>();
                bim.sprite = glowSpr;
                bim.color = new Color(1f, 0.96f, 0.72f, 0.32f);
                bim.raycastTarget = false;
            }
        }

        // Ambulance Body Sprite (pointing RIGHT +X)
        GameObject bodyGo = CreateRect(ambulanceRect, "Body", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image bodyImg = bodyGo.AddComponent<Image>();
        bodyImg.sprite = ResourceSpriteCache.LoadSprite("Sprites/Cutscene/cut_ambulance", 100f);
        bodyImg.preserveAspect = true;
        bodyImg.raycastTarget = false;

        // Flashing Red & Blue Roof Emergency Siren Beacons
        if (glowSpr != null)
        {
            GameObject redGo = CreateRect(ambulanceRect, "SirenRed", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 26f), new Vector2(150f, 150f));
            sirenRedGlow = redGo.AddComponent<Image>();
            sirenRedGlow.sprite = glowSpr;
            sirenRedGlow.color = new Color(1f, 0.18f, 0.24f, 0.75f);
            sirenRedGlow.raycastTarget = false;

            GameObject blueGo = CreateRect(ambulanceRect, "SirenBlue", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, -26f), new Vector2(150f, 150f));
            sirenBlueGlow = blueGo.AddComponent<Image>();
            sirenBlueGlow.sprite = glowSpr;
            sirenBlueGlow.color = new Color(0.18f, 0.62f, 1f, 0.15f);
            sirenBlueGlow.raycastTarget = false;
        }
    }

    private IEnumerator PlayMovieRoutine()
    {
        // Fade In to Clean Kampung Melati Panorama
        subtitleText.text = "Raja Sampah berhasil dimurnikan! Seluruh limbah menghilang dan jalan Kampung Melati kembali bersih.";
        float fadeT = 0f;
        while (fadeT < 0.55f && !skipRequested)
        {
            fadeT += Time.unscaledDeltaTime;
            rootFadeGroup.alpha = Mathf.Clamp01(fadeT / 0.55f);
            AnimateSceneActors(Time.unscaledTime, ambulanceSpeedNormalized: 0f);
            yield return null;
        }
        rootFadeGroup.alpha = 1f;

        // Act 1: Clean Village Celebration (0.0s -> 2.0s)
        float act1 = 0f;
        while (act1 < 2.0f && !skipRequested)
        {
            act1 += Time.unscaledDeltaTime;
            AnimateSceneActors(Time.unscaledTime, ambulanceSpeedNormalized: 0f);
            yield return null;
        }

        // Act 2: Ambulance Enters & Drives Smoothly Across Road & Bridge to Posko Medis! (2.0s -> 7.2s)
        if (!skipRequested)
        {
            if (actBadgeText != null)
                actBadgeText.text = "Jalur Evakuasi Terbuka!";
            subtitleText.text = "Tanpa tumpukan sampah yang menghalangi, ambulans medis berhasil melewati jalan desa tepat waktu!";
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayAmbulanceSiren();
        }

        const float driveDuration = 5.2f;
        const float startX = -1180f;
        const float endX = 1180f;
        float driveT = 0f;
        bool secondSirenPlayed = false;
        int puffCursor = 0;
        float puffTimer = 0f;

        while (driveT < driveDuration && !skipRequested)
        {
            float dt = Time.unscaledDeltaTime;
            driveT += dt;
            float u = Mathf.Clamp01(driveT / driveDuration);
            // Smooth ease-in-out with steady cruising speed across the village bridge
            float eased = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.35f);
            float curX = Mathf.Lerp(startX, endX, eased);
            float bounceY = -24f + Mathf.Sin(driveT * 28f) * 2.4f;

            if (ambulanceRect != null)
                ambulanceRect.anchoredPosition = new Vector2(curX, bounceY);

            if (!secondSirenPlayed && u >= 0.48f)
            {
                secondSirenPlayed = true;
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayAmbulanceSiren();
            }

            // Emit subtle road breeze puffs behind rear wheels
            puffTimer += dt;
            if (puffTimer >= 0.16f && exhaustPuffs.Count > 0)
            {
                puffTimer = 0f;
                RectTransform puff = exhaustPuffs[puffCursor % exhaustPuffs.Count];
                puffCursor++;
                StartCoroutine(AnimatePuffRoutine(puff, new Vector2(curX - 148f, bounceY + UnityEngine.Random.Range(-24f, 24f))));
            }

            AnimateSirenLights(driveT);
            AnimateSceneActors(Time.unscaledTime, ambulanceSpeedNormalized: 1f);
            yield return null;
        }

        // Act 3: Victory Epilogue Hold (7.2s -> 9.0s)
        if (!skipRequested)
        {
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayVictory();
            if (actBadgeText != null)
                actBadgeText.text = "Kampung Melati Selamat!";
            subtitleText.text = "Warga berhasil diselamatkan dan udara segar kembali menyelimuti Kampung Melati. Terima kasih, Bima!";
        }

        float epilogueT = 0f;
        while (epilogueT < 2.0f && !skipRequested)
        {
            epilogueT += Time.unscaledDeltaTime;
            AnimateSceneActors(Time.unscaledTime, ambulanceSpeedNormalized: 0.5f);
            yield return null;
        }

        // Smooth Fade Out to Final Victory Summary Plaque
        float outT = 0f;
        while (outT < 0.4f)
        {
            outT += Time.unscaledDeltaTime;
            rootFadeGroup.alpha = 1f - Mathf.Clamp01(outT / 0.4f);
            yield return null;
        }

        FinishCutscene();
    }

    private void AnimateSirenLights(float time)
    {
        bool redPhase = Mathf.Sin(time * 22f) >= 0f;
        if (sirenRedGlow != null)
            sirenRedGlow.color = new Color(1f, 0.16f, 0.22f, redPhase ? 0.82f : 0.12f);
        if (sirenBlueGlow != null)
            sirenBlueGlow.color = new Color(0.16f, 0.62f, 1f, redPhase ? 0.12f : 0.82f);
    }

    private void AnimateSceneActors(float unscaledTime, float ambulanceSpeedNormalized)
    {
        float hopFreq = ambulanceSpeedNormalized > 0.2f ? 9.5f : 5.5f;
        float hopHeight = ambulanceSpeedNormalized > 0.2f ? 16f : 8f;

        for (int i = 0; i < actors.Count; i++)
        {
            CheeringActor a = actors[i];
            if (a.Rect == null) continue;
            float wave = Mathf.Abs(Mathf.Sin(unscaledTime * hopFreq + a.Phase));
            a.Rect.anchoredPosition = a.BasePos + new Vector2(0f, wave * hopHeight);
            if (a.Img != null)
                a.Img.sprite = wave > 0.55f ? a.FrameB : a.FrameA;
        }
    }

    private IEnumerator AnimatePuffRoutine(RectTransform puff, Vector2 startPos)
    {
        if (puff == null) yield break;
        Image img = puff.GetComponent<Image>();
        if (img == null) yield break;

        float t = 0f;
        const float dur = 0.55f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            puff.anchoredPosition = startPos + new Vector2(-k * 55f, k * 14f);
            float sc = Mathf.Lerp(0.7f, 1.6f, k);
            puff.localScale = Vector3.one * sc;
            img.color = new Color(0.95f, 0.98f, 1f, (1f - k) * 0.55f);
            yield return null;
        }
        img.color = new Color(1f, 1f, 1f, 0f);
    }

    private void FinishCutscene()
    {
        if (isFinished) return;
        isFinished = true;

        Action cb = onFinishedCallback;
        onFinishedCallback = null;
        cb?.Invoke();

        Destroy(gameObject);
    }

    private GameObject CreateRect(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPos,
        Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return go;
    }

    private void CreateBrassRule(Transform barParent, bool isBottomEdge)
    {
        GameObject rule = CreateRect(
            barParent,
            "BrassTrim",
            new Vector2(0f, isBottomEdge ? 0f : 1f),
            new Vector2(1f, isBottomEdge ? 0f : 1f),
            new Vector2(0.5f, isBottomEdge ? 0f : 1f),
            Vector2.zero,
            new Vector2(0f, 3f)
        );
        rule.AddComponent<Image>().color = new Color32(168, 126, 58, 235);
    }

    private void CreateStripe(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
    {
        GameObject go = CreateRect(parent, name, anchorMin, anchorMax, new Vector2(0.5f, 0.5f), pos, size);
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private Image SpawnStageSprite(RectTransform stage, string name, string resourcePath, Vector2 pos, Vector2 size)
    {
        Sprite spr = ResourceSpriteCache.LoadSprite(resourcePath, 16f);
        if (spr == null) return null;

        GameObject go = CreateRect(stage, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        Image img = go.AddComponent<Image>();
        img.sprite = spr;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }
}
