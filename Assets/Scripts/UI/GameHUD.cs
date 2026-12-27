using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handcrafted Enter-the-Gungeon & indie RPG pixel-art HUD:
/// - Top-Left: Crisp pixel Hearts + inline Armor Shields, Eco-Wave [Q] crystals, and Trash/Slime plaque
/// - Top-Right: Carved wood Zone Nameplate + tactile 3-state pixel Pause Button
/// - Top-Center: Slim Objective strip, slide-in Toast plaque, and ornate Boss Gauge with delayed damage catch-up
/// - Bottom-Right: Recessed Eco-Blaster weapon slot, physical pixel cartridge pips, reload bar, and [SPASI] Dodge gauge
/// </summary>
public class GameHUD : MonoBehaviour
{
    private static GameHUD instance;
    public static GameHUD Instance => instance == null ? null : instance;

    private const int MaxWeaponPips = 12;

    // Top-Left Vitals & Tracker
    private Transform heartsContainer;
    private readonly List<Image> heartSlots = new List<Image>();
    private int lastKnownHealth = -1;
    private Transform armorContainer;
    private Transform blankContainer;
    private TMP_Text trashCountText;
    private TMP_Text slimeCountText;

    // Top-Right Zone & Pause
    private TMP_Text zoneTitleText;

    // Top-Center Objective, Toast & Boss Bar
    private GameObject objectiveRoot;
    private TMP_Text objectiveText;

    private GameObject toastPanel;
    private TMP_Text toastText;
    private Coroutine toastRoutine;

    private GameObject bossBarRoot;
    private Image bossFillImage;
    private Image bossCatchupFillImage;
    private TMP_Text bossTitleText;
    private TMP_Text bossHpValueText;
    private float targetBossPct = 1f;
    private float displayedCatchupPct = 1f;

    // Bottom-Right Weapon & Dodge Dock
    private readonly List<Image> ammoPips = new List<Image>();
    private Sprite pipFullSprite;
    private Sprite pipEmptySprite;
    private TMP_Text ammoCountText;
    private TMP_Text weaponStateText;
    private GameObject reloadBarRoot;
    private Image reloadFillImage;
    private Image dodgeFillImage;

    // Custom Pixel Crosshair
    private RectTransform crosshairRect;

    public static Canvas FindOrCreateOverlayCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        Canvas best = null;
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c != null && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                best = c;
                break;
            }
        }

        if (best != null)
        {
            CanvasScaler existingScaler = best.GetComponent<CanvasScaler>();
            if (existingScaler != null)
            {
                existingScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                existingScaler.referenceResolution = new Vector2(1920f, 1080f);
                existingScaler.matchWidthOrHeight = 0.5f;
            }
            return best;
        }

        GameObject cgo = new GameObject("RuntimeHUDCanvas");
        Canvas canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static GameHUD EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = FindOrCreateOverlayCanvas();
        GameObject hudObj = new GameObject("PixelGameHUD");
        hudObj.transform.SetParent(canvas.transform, false);
        // Place HUD behind modal popups (DialoguePanel, PauseMenu, Win/Lose panels)
        hudObj.transform.SetAsFirstSibling();

        RectTransform rt = hudObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        hudObj.AddComponent<SafeAreaFitter>();

        instance = hudObj.AddComponent<GameHUD>();
        instance.SuppressLegacyHudClutter(canvas.transform);
        instance.BuildUI(hudObj.transform);

        InventoryUI.EnsureExists();
        SettingsUI.EnsureExists();
        TooltipUI.EnsureExists();
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void Start()
    {
        if (transform.parent != null)
            SuppressLegacyHudClutter(transform.parent);

        SyncInitialPlayerState();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    /// <summary>
    /// Hides legacy stretched HUD widgets in the scene Canvas so only one cohesive pixel HUD renders.
    /// </summary>
    public void SuppressLegacyHudClutter(Transform canvasRoot)
    {
        if (canvasRoot == null) return;
        string[] legacyNames = { "HealthBar", "TrashBar", "LevelUI", "ButtonPause" };
        for (int i = 0; i < legacyNames.Length; i++)
        {
            Transform found = canvasRoot.Find(legacyNames[i]);
            if (found != null && found.gameObject.activeSelf)
                found.gameObject.SetActive(false);
        }
    }

    private void SyncInitialPlayerState()
    {
        PlayerHealth ph = FindFirstObjectByType<PlayerHealth>();
        if (ph != null)
            UpdateHealth(ph.GetHealth(), ph.GetMaxHealth());
        else
            UpdateHealth(6, 6);

        UpdateZoneLabel(SceneManager.GetActiveScene().name);
        UpdateTrashProgress(0, 0);
    }

    private void BuildUI(Transform root)
    {
        pipFullSprite = ResourceSpriteCache.LoadUISprite("ui_ammo_pip");
        pipEmptySprite = ResourceSpriteCache.LoadUISprite("ui_ammo_pip_empty");

        BuildTopLeftCluster(root);
        BuildTopRightCluster(root);
        BuildTopCenterCluster(root);
        BuildBottomRightWeaponDock(root);
        BuildCrosshair(root);
    }

    private void BuildTopLeftCluster(Transform root)
    {
        // Row 1: Crisp Pixel Hearts + Inline Armor Shields (floating Gungeon style, no boxy background)
        GameObject vitalsRow = new GameObject("TopLeftVitalsRow");
        vitalsRow.transform.SetParent(root, false);
        RectTransform vr = vitalsRow.AddComponent<RectTransform>();
        vr.anchorMin = new Vector2(0f, 1f);
        vr.anchorMax = new Vector2(0f, 1f);
        vr.pivot = new Vector2(0f, 1f);
        vr.anchoredPosition = new Vector2(24f, -20f);
        vr.sizeDelta = new Vector2(540f, 38f);

        HorizontalLayoutGroup vLayout = vitalsRow.AddComponent<HorizontalLayoutGroup>();
        vLayout.spacing = 10f;
        vLayout.childAlignment = TextAnchor.MiddleLeft;
        vLayout.childControlWidth = false;
        vLayout.childControlHeight = false;
        vLayout.childForceExpandWidth = false;
        vLayout.childForceExpandHeight = false;

        GameObject heartsGo = new GameObject("HeartsRow");
        heartsGo.transform.SetParent(vitalsRow.transform, false);
        RectTransform hrt = heartsGo.AddComponent<RectTransform>();
        hrt.sizeDelta = new Vector2(264f, 36f);
        HorizontalLayoutGroup hLayout = heartsGo.AddComponent<HorizontalLayoutGroup>();
        hLayout.spacing = 6f;
        hLayout.childAlignment = TextAnchor.MiddleLeft;
        hLayout.childControlWidth = false;
        hLayout.childControlHeight = false;
        hLayout.childForceExpandWidth = false;
        hLayout.childForceExpandHeight = false;
        ContentSizeFitter hFitter = heartsGo.AddComponent<ContentSizeFitter>();
        hFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        heartsContainer = heartsGo.transform;

        GameObject armorGo = new GameObject("ArmorRow");
        armorGo.transform.SetParent(vitalsRow.transform, false);
        RectTransform art = armorGo.AddComponent<RectTransform>();
        art.sizeDelta = new Vector2(140f, 36f);
        HorizontalLayoutGroup aLayout = armorGo.AddComponent<HorizontalLayoutGroup>();
        aLayout.spacing = 5f;
        aLayout.childAlignment = TextAnchor.MiddleLeft;
        aLayout.childControlWidth = false;
        aLayout.childControlHeight = false;
        aLayout.childForceExpandWidth = false;
        aLayout.childForceExpandHeight = false;
        ContentSizeFitter aFitter = armorGo.AddComponent<ContentSizeFitter>();
        aFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        armorContainer = armorGo.transform;

        // Row 2: Eco-Wave Blank Crystals + [Q] Keycap
        GameObject blankBar = new GameObject("EcoWaveRow");
        blankBar.transform.SetParent(root, false);
        RectTransform brt = blankBar.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.pivot = new Vector2(0f, 1f);
        brt.anchoredPosition = new Vector2(26f, -64f);
        brt.sizeDelta = new Vector2(260f, 30f);

        HorizontalLayoutGroup bBarLayout = blankBar.AddComponent<HorizontalLayoutGroup>();
        bBarLayout.spacing = 8f;
        bBarLayout.childAlignment = TextAnchor.MiddleLeft;
        bBarLayout.childControlWidth = false;
        bBarLayout.childControlHeight = false;
        bBarLayout.childForceExpandWidth = false;
        bBarLayout.childForceExpandHeight = false;

        PixelUIStyle.CreateKeycap(blankBar.transform, "Q", 26f, 17f);

        GameObject blankIcons = new GameObject("BlankCrystals");
        blankIcons.transform.SetParent(blankBar.transform, false);
        blankIcons.AddComponent<RectTransform>().sizeDelta = new Vector2(140f, 28f);
        HorizontalLayoutGroup biLayout = blankIcons.AddComponent<HorizontalLayoutGroup>();
        biLayout.spacing = 5f;
        biLayout.childAlignment = TextAnchor.MiddleLeft;
        biLayout.childControlWidth = false;
        biLayout.childControlHeight = false;
        biLayout.childForceExpandWidth = false;
        biLayout.childForceExpandHeight = false;
        blankContainer = blankIcons.transform;

        // Row 3: Carved Slate & Wood Mission Counter Plaque (Trash + Slime icons)
        GameObject counterPlaque = PixelUIStyle.CreateSlicedPanel(
            root,
            "MissionCounterPlaque",
            "ui_panel_dark",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(22f, -102f),
            new Vector2(246f, 44f),
            PixelUIStyle.Scale2X
        );

        // Trash Icon + Count
        CreateFixedIcon(counterPlaque.transform, "TrashIcon", ResourceSpriteCache.LoadUISprite("ui_icon_trash"), new Vector2(14f, 0f), new Vector2(24f, 24f));
        trashCountText = PixelUIStyle.CreatePixelLabel(counterPlaque.transform, "TrashCount", "0/0", 19f, PixelUIStyle.CreamWhite, TextAlignmentOptions.MidlineLeft);
        trashCountText.rectTransform.anchorMin = new Vector2(0f, 0f);
        trashCountText.rectTransform.anchorMax = new Vector2(0f, 1f);
        trashCountText.rectTransform.pivot = new Vector2(0f, 0.5f);
        trashCountText.rectTransform.anchoredPosition = new Vector2(44f, 1f);
        trashCountText.rectTransform.sizeDelta = new Vector2(88f, 0f);

        // Brass vertical separator tick
        GameObject sep = new GameObject("Sep");
        sep.transform.SetParent(counterPlaque.transform, false);
        RectTransform sepRt = sep.AddComponent<RectTransform>();
        sepRt.anchorMin = new Vector2(0f, 0.5f);
        sepRt.anchorMax = new Vector2(0f, 0.5f);
        sepRt.anchoredPosition = new Vector2(138f, 0f);
        sepRt.sizeDelta = new Vector2(2f, 20f);
        Image sepImg = sep.AddComponent<Image>();
        sepImg.color = new Color32(110, 84, 58, 220);
        sepImg.raycastTarget = false;

        // Slime Icon + Purified Count
        CreateFixedIcon(counterPlaque.transform, "SlimeIcon", ResourceSpriteCache.LoadUISprite("ui_icon_slime"), new Vector2(150f, 0f), new Vector2(27f, 24f));
        slimeCountText = PixelUIStyle.CreatePixelLabel(counterPlaque.transform, "SlimeCount", "0", 19f, PixelUIStyle.MossBright, TextAlignmentOptions.MidlineLeft);
        slimeCountText.rectTransform.anchorMin = new Vector2(0f, 0f);
        slimeCountText.rectTransform.anchorMax = new Vector2(0f, 1f);
        slimeCountText.rectTransform.pivot = new Vector2(0f, 0.5f);
        slimeCountText.rectTransform.anchoredPosition = new Vector2(183f, 1f);
        slimeCountText.rectTransform.sizeDelta = new Vector2(54f, 0f);
    }

    private void BuildTopRightCluster(Transform root)
    {
        // Tactile Pixel Pause Button
        GameObject pauseBtnObj = PixelUIStyle.CreateSlicedPanel(
            root,
            "PixelPauseButton",
            "ui_btn_secondary",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-22f, -18f),
            new Vector2(48f, 46f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button pauseBtn = pauseBtnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(pauseBtn, PixelButtonVariant.SecondaryWood, null, 22f, PixelUIStyle.Scale2X);
        pauseBtn.onClick.AddListener(TriggerPauseMenu);

        GameObject pauseIcon = new GameObject("PauseIcon");
        pauseIcon.transform.SetParent(pauseBtnObj.transform, false);
        RectTransform pirt = pauseIcon.AddComponent<RectTransform>();
        pirt.anchorMin = new Vector2(0.5f, 0.5f);
        pirt.anchorMax = new Vector2(0.5f, 0.5f);
        pirt.anchoredPosition = new Vector2(0f, 2f);
        pirt.sizeDelta = new Vector2(20f, 20f);
        Image pImg = pauseIcon.AddComponent<Image>();
        pImg.sprite = ResourceSpriteCache.LoadUISprite("ui_icon_pause");
        pImg.preserveAspect = true;
        pImg.raycastTarget = false;
        pauseBtnObj.GetOrAddComponent<PixelButtonFX>().RefreshTargetLabel();

        // Tactile Inventory Button [I]
        GameObject invBtnObj = PixelUIStyle.CreateSlicedPanel(
            root,
            "PixelInventoryButton",
            "ui_btn_secondary",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-76f, -18f),
            new Vector2(54f, 46f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button invBtn = invBtnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(invBtn, PixelButtonVariant.SecondaryWood, "Tas", 15f, PixelUIStyle.Scale2X);
        invBtn.onClick.AddListener(InventoryUI.ToggleInventory);
        invBtnObj.AddComponent<TooltipTrigger>().Configure("Inventaris & Perlengkapan [I]", "Lihat status senjata, kristal Eco-Wave, rompi pelindung, dan statistik operasi.");

        // Carved Wood Zone Nameplate
        GameObject zonePlaque = PixelUIStyle.CreateSlicedPanel(
            root,
            "ZonePlaque",
            "ui_nameplate",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-136f, -20f),
            new Vector2(216f, 42f),
            PixelUIStyle.Scale2X
        );
        zoneTitleText = PixelUIStyle.CreatePixelLabel(zonePlaque.transform, "ZoneName", "Kampung Melati", 17f, PixelUIStyle.BrassGold);
        zoneTitleText.rectTransform.offsetMin = new Vector2(12f, 4f);
        zoneTitleText.rectTransform.offsetMax = new Vector2(-12f, -4f);

        // Live Tactical Minimap Radar right beneath Zone Nameplate & Buttons
        MinimapHUD.AttachToHud(root);
    }

    private void BuildTopCenterCluster(Transform root)
    {
        // Objective Strip
        objectiveRoot = PixelUIStyle.CreateSlicedPanel(
            root,
            "ObjectiveStrip",
            "ui_panel_toast",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -18f),
            new Vector2(650f, 44f),
            PixelUIStyle.Scale2X
        );
        objectiveText = PixelUIStyle.CreatePixelLabel(objectiveRoot.transform, "ObjectiveText", "", 18f, PixelUIStyle.CreamWhite);
        objectiveText.rectTransform.offsetMin = new Vector2(16f, 5f);
        objectiveText.rectTransform.offsetMax = new Vector2(-16f, -5f);
        objectiveRoot.SetActive(false);

        // Toast Notification Plaque
        toastPanel = PixelUIStyle.CreateSlicedPanel(
            root,
            "ToastPlaque",
            "ui_panel_dark",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -68f),
            new Vector2(620f, 44f),
            PixelUIStyle.Scale2X
        );
        toastText = PixelUIStyle.CreatePixelLabel(toastPanel.transform, "ToastText", "", 17.5f, PixelUIStyle.BrassGold);
        toastText.rectTransform.offsetMin = new Vector2(16f, 5f);
        toastText.rectTransform.offsetMax = new Vector2(-16f, -5f);
        toastPanel.SetActive(false);

        // Ornate Boss Health Gauge
        bossBarRoot = new GameObject("BossGaugeRoot");
        bossBarRoot.transform.SetParent(root, false);
        RectTransform bRootRt = bossBarRoot.AddComponent<RectTransform>();
        bRootRt.anchorMin = new Vector2(0.5f, 1f);
        bRootRt.anchorMax = new Vector2(0.5f, 1f);
        bRootRt.pivot = new Vector2(0.5f, 1f);
        bRootRt.anchoredPosition = new Vector2(0f, -118f);
        bRootRt.sizeDelta = new Vector2(600f, 64f);

        GameObject bossNamePlaque = PixelUIStyle.CreateSlicedPanel(
            bossBarRoot.transform,
            "BossNameplate",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, 0f),
            new Vector2(310f, 32f),
            PixelUIStyle.Scale2X
        );
        bossTitleText = PixelUIStyle.CreatePixelLabel(bossNamePlaque.transform, "BossTitle", "Raja Sampah", 18f, PixelUIStyle.BrassGold);

        GameObject barHousing = PixelUIStyle.CreateSlicedPanel(
            bossBarRoot.transform,
            "BossBarFrame",
            "ui_bar_frame",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -30f),
            new Vector2(580f, 30f),
            PixelUIStyle.Scale3X
        );

        // Inner fill viewport
        GameObject fillViewport = new GameObject("FillArea");
        fillViewport.transform.SetParent(barHousing.transform, false);
        RectTransform fvrt = fillViewport.AddComponent<RectTransform>();
        fvrt.anchorMin = Vector2.zero;
        fvrt.anchorMax = Vector2.one;
        fvrt.offsetMin = new Vector2(9f, 7f);
        fvrt.offsetMax = new Vector2(-9f, -7f);

        // Delayed white/gold damage catch-up bar
        GameObject catchupGo = new GameObject("DamageCatchupFill");
        catchupGo.transform.SetParent(fillViewport.transform, false);
        RectTransform crt = catchupGo.AddComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;
        bossCatchupFillImage = catchupGo.AddComponent<Image>();
        bossCatchupFillImage.sprite = ResourceSpriteCache.LoadUISprite("ui_white");
        bossCatchupFillImage.color = new Color32(246, 224, 162, 235);
        bossCatchupFillImage.raycastTarget = false;

        // Primary Crimson HP Fill
        GameObject hpFillGo = new GameObject("CrimsonFill");
        hpFillGo.transform.SetParent(fillViewport.transform, false);
        RectTransform hfrt = hpFillGo.AddComponent<RectTransform>();
        hfrt.anchorMin = Vector2.zero;
        hfrt.anchorMax = Vector2.one;
        hfrt.offsetMin = Vector2.zero;
        hfrt.offsetMax = Vector2.zero;
        bossFillImage = hpFillGo.AddComponent<Image>();
        bossFillImage.sprite = ResourceSpriteCache.LoadUISprite("ui_bar_fill");
        bossFillImage.color = PixelUIStyle.CrimsonBright;
        bossFillImage.raycastTarget = false;

        // 50% Enrage Phase Brass Tick
        GameObject notchGo = new GameObject("PhaseNotch");
        notchGo.transform.SetParent(fillViewport.transform, false);
        RectTransform nrt = notchGo.AddComponent<RectTransform>();
        nrt.anchorMin = new Vector2(0.5f, 0f);
        nrt.anchorMax = new Vector2(0.5f, 1f);
        nrt.sizeDelta = new Vector2(3f, 0f);
        Image notchImg = notchGo.AddComponent<Image>();
        notchImg.color = PixelUIStyle.BrassGold;
        notchImg.raycastTarget = false;

        bossHpValueText = PixelUIStyle.CreatePixelLabel(barHousing.transform, "BossHpNumbers", "32 / 32", 15f, PixelUIStyle.CreamWhite);
        bossBarRoot.SetActive(false);
    }

    private void BuildBottomRightWeaponDock(Transform root)
    {
        GameObject dock = new GameObject("GungeonWeaponDock");
        dock.transform.SetParent(root, false);
        RectTransform drt = dock.AddComponent<RectTransform>();
        drt.anchorMin = new Vector2(1f, 0f);
        drt.anchorMax = new Vector2(1f, 0f);
        drt.pivot = new Vector2(1f, 0f);
        drt.anchoredPosition = new Vector2(-24f, 22f);
        drt.sizeDelta = new Vector2(310f, 118f);

        // Recessed Weapon Frame (Bottom-Right Corner)
        GameObject weaponSlot = PixelUIStyle.CreateSlicedPanel(
            dock.transform,
            "WeaponSlot",
            "ui_slot",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            Vector2.zero,
            new Vector2(114f, 70f),
            PixelUIStyle.Scale3X
        );

        Sprite gunSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_eco_blaster", 22f);
        if (gunSpr != null)
        {
            GameObject gunGo = new GameObject("EcoBlasterSprite");
            gunGo.transform.SetParent(weaponSlot.transform, false);
            RectTransform grt = gunGo.AddComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.5f, 0.5f);
            grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.sizeDelta = new Vector2(82f, 42f);
            Image gim = gunGo.AddComponent<Image>();
            gim.sprite = gunSpr;
            gim.preserveAspect = true;
            gim.raycastTarget = false;
        }

        // Physical Pixel Cartridge Pip Row (above Weapon Slot & Ammo Counter)
        GameObject pipRow = new GameObject("CartridgePipRow");
        pipRow.transform.SetParent(dock.transform, false);
        RectTransform prt = pipRow.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(1f, 0f);
        prt.anchorMax = new Vector2(1f, 0f);
        prt.pivot = new Vector2(1f, 0f);
        prt.anchoredPosition = new Vector2(-2f, 76f);
        prt.sizeDelta = new Vector2(196f, 27f);

        HorizontalLayoutGroup pLayout = pipRow.AddComponent<HorizontalLayoutGroup>();
        pLayout.spacing = 4f;
        pLayout.childAlignment = TextAnchor.MiddleRight;
        pLayout.childControlWidth = false;
        pLayout.childControlHeight = false;
        pLayout.childForceExpandWidth = false;
        pLayout.childForceExpandHeight = false;

        ammoPips.Clear();
        for (int i = 0; i < MaxWeaponPips; i++)
        {
            GameObject pipGo = new GameObject($"Cartridge_{i}");
            pipGo.transform.SetParent(pipRow.transform, false);
            RectTransform pipRt = pipGo.AddComponent<RectTransform>();
            pipRt.sizeDelta = new Vector2(12f, 27f);
            Image pipImg = pipGo.AddComponent<Image>();
            pipImg.sprite = pipFullSprite;
            pipImg.raycastTarget = false;
            ammoPips.Add(pipImg);
        }

        // Left side of Weapon Slot: Ammo Numbers + Dodge Roll Bar
        GameObject infoPlaque = PixelUIStyle.CreateSlicedPanel(
            dock.transform,
            "WeaponInfoPlaque",
            "ui_panel_dark",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-122f, 0f),
            new Vector2(182f, 70f),
            PixelUIStyle.Scale2X
        );

        weaponStateText = PixelUIStyle.CreatePixelLabel(infoPlaque.transform, "WeaponTitle", "Eco-Blaster", 14f, PixelUIStyle.MutedWoodTan, TextAlignmentOptions.TopLeft);
        weaponStateText.rectTransform.offsetMin = new Vector2(12f, 34f);
        weaponStateText.rectTransform.offsetMax = new Vector2(-74f, -7f);

        ammoCountText = PixelUIStyle.CreatePixelLabel(infoPlaque.transform, "AmmoCount", "12/12", 21f, PixelUIStyle.AmmoGold, TextAlignmentOptions.TopRight);
        ammoCountText.rectTransform.offsetMin = new Vector2(72f, 30f);
        ammoCountText.rectTransform.offsetMax = new Vector2(-12f, -5f);

        // Dodge Roll Readiness Gauge + [Spasi] Keycap inside Info Plaque bottom
        GameObject spasiCap = PixelUIStyle.CreateKeycap(infoPlaque.transform, "Spasi", 22f, 12f);
        RectTransform scRt = spasiCap.GetComponent<RectTransform>();
        scRt.anchorMin = new Vector2(0f, 0f);
        scRt.anchorMax = new Vector2(0f, 0f);
        scRt.pivot = new Vector2(0f, 0f);
        scRt.anchoredPosition = new Vector2(10f, 9f);

        GameObject dodgeHousing = PixelUIStyle.CreateSlicedPanel(
            infoPlaque.transform,
            "DodgeBarFrame",
            "ui_bar_frame",
            new Vector2(0f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 0f),
            new Vector2(74f, 12f),
            new Vector2(-86f, 16f),
            PixelUIStyle.Scale2X
        );
        GameObject dodgeFillGo = new GameObject("DodgeFill");
        dodgeFillGo.transform.SetParent(dodgeHousing.transform, false);
        RectTransform dfrt = dodgeFillGo.AddComponent<RectTransform>();
        dfrt.anchorMin = Vector2.zero;
        dfrt.anchorMax = Vector2.one;
        dfrt.offsetMin = new Vector2(4f, 4f);
        dfrt.offsetMax = new Vector2(-4f, -4f);
        dodgeFillImage = dodgeFillGo.AddComponent<Image>();
        dodgeFillImage.sprite = ResourceSpriteCache.LoadUISprite("ui_bar_fill");
        dodgeFillImage.color = PixelUIStyle.MossBright;
        dodgeFillImage.raycastTarget = false;

        // Slim Reload Bar above cartridges (hidden unless reloading)
        reloadBarRoot = PixelUIStyle.CreateSlicedPanel(
            dock.transform,
            "ReloadBarFrame",
            "ui_bar_frame",
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(-2f, 107f),
            new Vector2(196f, 14f),
            PixelUIStyle.Scale2X
        );
        GameObject rFillGo = new GameObject("ReloadFill");
        rFillGo.transform.SetParent(reloadBarRoot.transform, false);
        RectTransform rfrt = rFillGo.AddComponent<RectTransform>();
        rfrt.anchorMin = Vector2.zero;
        rfrt.anchorMax = new Vector2(0f, 1f);
        rfrt.offsetMin = new Vector2(4f, 3f);
        rfrt.offsetMax = new Vector2(-4f, -3f);
        reloadFillImage = rFillGo.AddComponent<Image>();
        reloadFillImage.sprite = ResourceSpriteCache.LoadUISprite("ui_bar_fill");
        reloadFillImage.color = PixelUIStyle.BrassGold;
        reloadFillImage.raycastTarget = false;
        reloadBarRoot.SetActive(false);
    }

    private void BuildCrosshair(Transform root)
    {
        Sprite chSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_crosshair", 16f);
        if (chSprite == null) return;

        GameObject ch = new GameObject("PixelCrosshair");
        ch.transform.SetParent(root, false);
        crosshairRect = ch.AddComponent<RectTransform>();
        crosshairRect.sizeDelta = new Vector2(26f, 26f);

        Image img = ch.AddComponent<Image>();
        img.sprite = chSprite;
        img.raycastTarget = false;
    }

    private void CreateFixedIcon(Transform parent, string name, Sprite sprite, Vector2 leftAnchoredPos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = leftAnchoredPos;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    private void TriggerPauseMenu()
    {
        PauseMenuController pauseCtrl = FindFirstObjectByType<PauseMenuController>();
        if (pauseCtrl != null)
        {
            if (PauseMenuController.isGamePaused)
                pauseCtrl.ResumeGame();
            else
                pauseCtrl.PauseGame();
        }
    }

    public void UpdateZoneLabel(string sceneName)
    {
        if (zoneTitleText == null) return;
        string display;
        if (sceneName == "Village (Level1)") display = "Kampung Melati";
        else if (sceneName == "Level2") display = "Kali Melati";
        else if (sceneName == "FinalBoss") display = "Sarang TPA";
        else display = sceneName;

        zoneTitleText.text = display;
    }

    private void Update()
    {
        if (crosshairRect != null)
        {
            bool visible = !PauseController.IsGamePaused && !GameManager.IsGameEnded && Mouse.current != null;
            if (crosshairRect.gameObject.activeSelf != visible)
                crosshairRect.gameObject.SetActive(visible);
            if (visible)
                crosshairRect.position = Mouse.current.position.ReadValue();
        }

        // Smooth Boss damage catch-up bar
        if (bossBarRoot != null && bossBarRoot.activeSelf && bossCatchupFillImage != null)
        {
            if (displayedCatchupPct > targetBossPct)
            {
                displayedCatchupPct = Mathf.MoveTowards(displayedCatchupPct, targetBossPct, Time.unscaledDeltaTime * 0.55f);
                bossCatchupFillImage.rectTransform.anchorMax = new Vector2(displayedCatchupPct, 1f);
            }
            else if (displayedCatchupPct < targetBossPct)
            {
                displayedCatchupPct = targetBossPct;
                bossCatchupFillImage.rectTransform.anchorMax = new Vector2(displayedCatchupPct, 1f);
            }
        }
    }

    public void UpdateHealth(int currentHealth, int maxHealth)
    {
        if (heartsContainer == null) return;
        int slots = Mathf.Clamp(maxHealth, 1, 10);

        Sprite fullSpr = ResourceSpriteCache.LoadUISprite("ui_heart_full");
        Sprite emptySpr = ResourceSpriteCache.LoadUISprite("ui_heart_empty");

        while (heartSlots.Count < slots)
        {
            GameObject hGo = new GameObject($"Heart_{heartSlots.Count}");
            hGo.transform.SetParent(heartsContainer, false);
            RectTransform rt = hGo.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(39f, 36f);
            LayoutElement le = hGo.AddComponent<LayoutElement>();
            le.preferredWidth = 39f;
            le.preferredHeight = 36f;
            Image img = hGo.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            heartSlots.Add(img);
        }

        for (int i = 0; i < heartSlots.Count; i++)
        {
            Image img = heartSlots[i];
            if (img == null) continue;
            bool inRange = i < slots;
            img.gameObject.SetActive(inRange);
            if (inRange)
                img.sprite = (i < currentHealth) ? fullSpr : emptySpr;
        }

        if (lastKnownHealth != -1 && lastKnownHealth != currentHealth && gameObject.activeInHierarchy)
            StartCoroutine(PunchTransformRoutine(heartsContainer, 1.12f));

        lastKnownHealth = currentHealth;
    }

    public void SetObjective(string text)
    {
        if (objectiveText == null || objectiveRoot == null) return;
        string clean = PixelUIStyle.SanitizeAscii(text);
        objectiveText.text = clean;
        objectiveRoot.SetActive(!string.IsNullOrEmpty(clean));
    }

    public void ShowToast(string message, float duration = 2.6f)
    {
        if (toastPanel == null || toastText == null) return;
        toastText.text = PixelUIStyle.SanitizeAscii(message);
        toastPanel.SetActive(true);
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ShowToastRoutine(duration));
    }

    private IEnumerator ShowToastRoutine(float seconds)
    {
        Transform tr = toastPanel.transform;
        tr.localScale = Vector3.one * 1.06f;
        float t = 0f;
        while (t < 0.12f)
        {
            t += Time.unscaledDeltaTime;
            tr.localScale = Vector3.Lerp(Vector3.one * 1.06f, Vector3.one, t / 0.12f);
            yield return null;
        }
        tr.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(seconds);
        if (toastPanel != null) toastPanel.SetActive(false);
        toastRoutine = null;
    }

    public void UpdateBossHealth(string bossName, int current, int max)
    {
        if (bossBarRoot == null) return;
        if (max <= 0)
        {
            bossBarRoot.SetActive(false);
            return;
        }

        bool wasInactive = !bossBarRoot.activeSelf;
        bossBarRoot.SetActive(true);

        targetBossPct = Mathf.Clamp01((float)current / max);
        if (wasInactive)
        {
            displayedCatchupPct = targetBossPct;
            if (bossCatchupFillImage != null)
                bossCatchupFillImage.rectTransform.anchorMax = new Vector2(displayedCatchupPct, 1f);
        }

        if (bossFillImage != null)
        {
            bossFillImage.rectTransform.anchorMax = new Vector2(targetBossPct, 1f);
            bossFillImage.color = targetBossPct <= 0.5f ? PixelUIStyle.AmberWarm : PixelUIStyle.CrimsonBright;
        }

        if (bossTitleText != null)
            bossTitleText.text = PixelUIStyle.SanitizeAscii(bossName.ToUpperInvariant());

        if (bossHpValueText != null)
            bossHpValueText.text = $"{current} / {max}";
    }

    public void HideBossHealth()
    {
        if (bossBarRoot != null) bossBarRoot.SetActive(false);
    }

    public void UpdateVitals(int armor, int blanks)
    {
        RebuildIconRow(armorContainer, "Sprites/UI_FX/spr_hud_armor", armor, new Vector2(32f, 34f));
        RebuildIconRow(blankContainer, "Sprites/UI_FX/spr_hud_blank", blanks, new Vector2(26f, 26f));
    }

    public void UpdateTrashProgress(int collected, int total)
    {
        if (trashCountText != null)
            trashCountText.text = total > 0 ? $"{collected}/{total}" : "-/-";

        if (slimeCountText != null)
            slimeCountText.text = GameRunStats.SlimesPurified.ToString();
    }

    public void UpdateWeaponHud(int currentAmmo, int maxAmmo, int blanks, bool isReloading)
    {
        if (weaponStateText != null)
        {
            weaponStateText.text = isReloading ? "Isi Ulang..." : "Eco-Blaster";
            weaponStateText.color = isReloading ? PixelUIStyle.AmberWarm : PixelUIStyle.MutedWoodTan;
        }

        if (ammoCountText != null)
        {
            ammoCountText.text = $"{currentAmmo}/{maxAmmo}";
            ammoCountText.color = currentAmmo == 0 ? PixelUIStyle.CrimsonBright : PixelUIStyle.AmmoGold;
        }

        if (reloadBarRoot != null && reloadBarRoot.activeSelf != isReloading)
            reloadBarRoot.SetActive(isReloading);

        for (int i = 0; i < ammoPips.Count; i++)
        {
            if (ammoPips[i] == null) continue;
            bool filled = i < currentAmmo;
            if (pipFullSprite != null && pipEmptySprite != null)
            {
                ammoPips[i].sprite = filled ? pipFullSprite : pipEmptySprite;
                ammoPips[i].color = Color.white;
            }
        }

        if (blankContainer != null)
            RebuildIconRow(blankContainer, "Sprites/UI_FX/spr_hud_blank", blanks, new Vector2(26f, 26f));
    }

    public void UpdateReloadProgress(float normalized)
    {
        if (reloadBarRoot != null)
        {
            bool active = normalized > 0.001f && normalized < 0.999f;
            if (reloadBarRoot.activeSelf != active)
                reloadBarRoot.SetActive(active);
        }

        if (reloadFillImage != null)
            reloadFillImage.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
    }

    public void UpdateDodgeCooldown(float readyNormalized)
    {
        if (dodgeFillImage != null)
        {
            float clamped = Mathf.Clamp01(readyNormalized);
            dodgeFillImage.rectTransform.anchorMax = new Vector2(clamped, 1f);
            dodgeFillImage.color = clamped >= 0.99f ? PixelUIStyle.MossBright : PixelUIStyle.AmberWarm;
        }
    }

    private void RebuildIconRow(Transform container, string spritePath, int count, Vector2 iconSize)
    {
        if (container == null) return;
        for (int i = container.childCount - 1; i >= 0; i--)
            Destroy(container.GetChild(i).gameObject);

        Sprite spr = ResourceSpriteCache.LoadSprite(spritePath, 16f);
        if (spr == null) return;

        for (int i = 0; i < count; i++)
        {
            GameObject icon = new GameObject($"Icon_{i}");
            icon.transform.SetParent(container, false);
            RectTransform rt = icon.AddComponent<RectTransform>();
            rt.sizeDelta = iconSize;
            LayoutElement le = icon.AddComponent<LayoutElement>();
            le.preferredWidth = iconSize.x;
            le.preferredHeight = iconSize.y;
            Image im = icon.AddComponent<Image>();
            im.sprite = spr;
            im.preserveAspect = true;
            im.raycastTarget = false;
        }
    }

    private IEnumerator PunchTransformRoutine(Transform target, float peakScale)
    {
        if (target == null) yield break;
        target.localScale = Vector3.one * peakScale;
        yield return new WaitForSecondsRealtime(0.1f);
        if (target != null) target.localScale = Vector3.one;
    }
}
