using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Automatically restyles existing scene Canvas hierarchies (SplashScreen, MainMenu, HelpPanel, AboutPanel,
/// DialoguePanel, PauseMenu, WiningPanel, LosePanel) into one cohesive handcrafted pixel-art UI language.
/// </summary>
public static class SceneUIRestyler
{
    private const string RestyledMarkerName = "__PixelRestyled";

    public static void ApplyToActiveScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        // Upgrade every TMP_Text currently in the scene to crisp ThaleahFat pixel font
        UpgradeAllSceneTypography();

        if (sceneName == "splash_screen")
        {
            RestyleSplashScreen();
            return;
        }

        if (sceneName == "MainMenu")
        {
            RestyleMainMenu();
            return;
        }

        RestyleGameplayModals();
    }

    private static void UpgradeAllSceneTypography()
    {
        TMP_FontAsset uiFont = PixelUIStyle.GetUIFont();
        if (uiFont == null) return;

        TMP_Text[] allTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < allTexts.Length; i++)
        {
            TMP_Text t = allTexts[i];
            if (t == null) continue;
            if (TMP_Style.NormalStyle != null)
                t.textStyle = TMP_Style.NormalStyle;
            t.font = uiFont;
            if (!string.IsNullOrEmpty(t.text))
                t.text = PixelUIStyle.SanitizeAscii(t.text);
        }
    }

    private static bool MarkIfNotRestyled(Transform target)
    {
        if (target == null) return false;
        if (target.Find(RestyledMarkerName) != null) return false;

        GameObject marker = new GameObject(RestyledMarkerName);
        marker.transform.SetParent(target, false);
        marker.SetActive(false);
        return true;
    }

    private static void RestyleSplashScreen()
    {
        Camera cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = new Color32(18, 14, 15, 255);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || !MarkIfNotRestyled(canvas.transform)) return;

        NormalizeCanvasScaler(canvas);

        // Subtle pixel vignette frame around splash screen
        Sprite vigSpr = ResourceSpriteCache.LoadUISprite("ui_vignette");
        if (vigSpr != null)
        {
            GameObject vig = new GameObject("SplashVignette");
            vig.transform.SetParent(canvas.transform, false);
            vig.transform.SetAsFirstSibling();
            RectTransform vrt = vig.AddComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;
            Image vImg = vig.AddComponent<Image>();
            vImg.sprite = vigSpr;
            vImg.color = new Color(1f, 1f, 1f, 0.85f);
            vImg.raycastTarget = false;
        }

        Transform logoGroup = canvas.transform.Find("LogoGroup");
        if (logoGroup != null)
        {
            Transform logoImgTr = logoGroup.Find("LogoImage");
            if (logoImgTr != null)
            {
                Image li = logoImgTr.GetComponent<Image>();
                if (li != null && li.sprite != null && li.sprite.texture != null)
                    li.sprite.texture.filterMode = FilterMode.Point;
            }

            Transform subTr = logoGroup.Find("SubtitleText");
            if (subTr != null)
            {
                TMP_Text subTmp = subTr.GetComponent<TMP_Text>();
                if (subTmp != null)
                {
                    subTmp.text = "Operasi Pembersihan Kampung Melati";
                    PixelUIStyle.ApplyPixelText(subTmp, 24f, PixelUIStyle.BrassGold, darkShadow: true, charSpacing: 1.5f);
                }
            }

            GameObject divider = PixelUIStyle.CreateDivider(logoGroup, "SplashDivider", 280f, 22f);
            RectTransform drt = divider.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 0.5f);
            drt.anchorMax = new Vector2(0.5f, 0.5f);
            drt.anchoredPosition = new Vector2(0f, -118f);

            Transform hintTr = logoGroup.Find("HintText");
            if (hintTr != null)
            {
                TMP_Text hintTmp = hintTr.GetComponent<TMP_Text>();
                if (hintTmp != null)
                {
                    hintTmp.text = "Tekan Spasi atau Klik untuk Mulai";
                    PixelUIStyle.ApplyPixelText(hintTmp, 18f, PixelUIStyle.MutedWoodTan, darkShadow: true, charSpacing: 1f);
                }
            }
        }
    }

    private static void RestyleMainMenu()
    {
        Camera cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = new Color32(17, 24, 39, 255);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null || !MarkIfNotRestyled(canvas.transform)) return;

        NormalizeCanvasScaler(canvas);
        MainMenuController menuCtrl = Object.FindFirstObjectByType<MainMenuController>();

        // 0. Scenic 16-bit Pixel-Art Kampung Melati Panorama Backdrop + Drifting Clouds
        CreateMainMenuScenicBackdrop(canvas.transform);

        // 1. Style Hero Title Lockup (reset legacy 5.34x scale & margins!)
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform ch = canvas.transform.GetChild(i);
            if (ch.name == "Text (TMP)")
            {
                TMP_Text heroTitle = ch.GetComponent<TMP_Text>();
                if (heroTitle != null)
                {
                    PixelUIStyle.ResetTmpLegacyOverrides(heroTitle);
                    RectTransform hrt = heroTitle.rectTransform;
                    hrt.localScale = Vector3.one;
                    hrt.localRotation = Quaternion.identity;
                    hrt.anchorMin = new Vector2(0.5f, 1f);
                    hrt.anchorMax = new Vector2(0.5f, 1f);
                    hrt.pivot = new Vector2(0.5f, 1f);
                    hrt.anchoredPosition = new Vector2(0f, -86f);
                    hrt.sizeDelta = new Vector2(980f, 92f);
                    heroTitle.alignment = TextAlignmentOptions.Center;
                    heroTitle.text = "RESIK:BERSIH!";
                    PixelUIStyle.ApplyDisplayTitle(heroTitle, 76f, PixelUIStyle.CreamWhite, darkShadow: true);

                    Shadow sh = heroTitle.GetComponent<Shadow>();
                    if (sh != null) sh.effectDistance = new Vector2(4f, -4f);

                    // Subtitle plaque directly beneath hero title
                    GameObject tagPlaque = PixelUIStyle.CreateSlicedPanel(
                        canvas.transform,
                        "HeroTagPlaque",
                        "ui_nameplate",
                        new Vector2(0.5f, 1f),
                        new Vector2(0.5f, 1f),
                        new Vector2(0.5f, 1f),
                        new Vector2(0f, -184f),
                        new Vector2(440f, 42f),
                        PixelUIStyle.Scale2X
                    );
                    PixelUIStyle.CreatePixelLabel(tagPlaque.transform, "SubLabel", "Operasi Kampung Melati", 19f, PixelUIStyle.BrassGold);
                }
                break;
            }
        }

        // 2. Restyle Main Menu Button Card & Buttons (disable legacy VerticalLayoutGroup & 1.58x scale!)
        Transform menuGroup = canvas.transform.Find("Main Menu");
        if (menuGroup != null)
        {
            DisableLegacyLayoutControllers(menuGroup);

            RectTransform mgrt = menuGroup.GetComponent<RectTransform>();
            if (mgrt != null)
            {
                mgrt.localScale = Vector3.one;
                mgrt.localRotation = Quaternion.identity;
                mgrt.anchorMin = new Vector2(0.5f, 0.5f);
                mgrt.anchorMax = new Vector2(0.5f, 0.5f);
                mgrt.pivot = new Vector2(0.5f, 0.5f);
                mgrt.anchoredPosition = new Vector2(0f, -18f);
                mgrt.sizeDelta = new Vector2(396f, 352f);
            }

            Image cardBg = menuGroup.gameObject.GetOrAddComponent<Image>();
            PixelUIStyle.ApplySlicedSprite(cardBg, "ui_panel_dark", PixelUIStyle.Scale3X);

            GameObject cardDivTop = PixelUIStyle.CreateDivider(menuGroup, "MenuTopOrnament", 240f, 18f);
            RectTransform cdrt = cardDivTop.GetComponent<RectTransform>();
            cdrt.anchorMin = new Vector2(0.5f, 1f);
            cdrt.anchorMax = new Vector2(0.5f, 1f);
            cdrt.pivot = new Vector2(0.5f, 1f);
            cdrt.anchoredPosition = new Vector2(0f, -18f);

            StyleMenuChildButton(menuGroup, "PlayButton", "Mulai Bermain", PixelButtonVariant.PrimaryMoss, new Vector2(0f, -52f));
            StyleMenuChildButton(menuGroup, "HelpButton", "Petunjuk Kontrol", PixelButtonVariant.SecondaryWood, new Vector2(0f, -118f));
            StyleMenuChildButton(menuGroup, "AboutButton", "Tentang Game", PixelButtonVariant.SecondaryWood, new Vector2(0f, -184f));
            StyleMenuChildButton(menuGroup, "ExitButton", "Keluar", PixelButtonVariant.DangerCrimson, new Vector2(0f, -250f));

            GameObject cardDivBot = PixelUIStyle.CreateDivider(menuGroup, "MenuBottomOrnament", 180f, 14f);
            RectTransform cbrt = cardDivBot.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(0.5f, 0f);
            cbrt.anchorMax = new Vector2(0.5f, 0f);
            cbrt.pivot = new Vector2(0.5f, 0f);
            cbrt.anchoredPosition = new Vector2(0f, 18f);

            Transform playBtnTr = menuGroup.Find("PlayButton");
            if (playBtnTr != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(playBtnTr.gameObject);
        }

        // Bottom subtle edition & input footer
        TMP_Text footer = PixelUIStyle.CreatePixelLabel(
            canvas.transform,
            "MainMenuFooter",
            "Edisi Kampung Melati  |  Navigasi: Mouse, Keyboard, atau Gamepad",
            15f,
            PixelUIStyle.SoftBone,
            TextAlignmentOptions.Center,
            darkShadow: true
        );
        footer.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        footer.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        footer.rectTransform.pivot = new Vector2(0.5f, 0f);
        footer.rectTransform.anchoredPosition = new Vector2(0f, 18f);
        footer.rectTransform.sizeDelta = new Vector2(760f, 28f);

        // 3. Top-Right Safe-Area Settings Button on MainMenu
        SettingsUI.EnsureExists();
        TooltipUI.EnsureExists();
        CreateSettingsCornerButton(canvas.transform);

        // 4. Restyle HelpPanel & AboutPanel into Handcrafted Parchment Boards
        Transform helpTr = FindPanelTransform(canvas.transform, "HelpPanel", menuCtrl != null ? menuCtrl.helpPanel : null);
        if (helpTr != null)
            RebuildHelpPanel(helpTr, menuCtrl);

        Transform aboutTr = FindPanelTransform(canvas.transform, "AboutPanel", menuCtrl != null ? menuCtrl.aboutPanel : null);
        if (aboutTr != null)
            RebuildAboutPanel(aboutTr, menuCtrl);

        // Ensure modals stay above the main menu card
        if (helpTr != null) helpTr.SetAsLastSibling();
        if (aboutTr != null) aboutTr.SetAsLastSibling();
    }

    private static void DisableLegacyLayoutControllers(Transform target)
    {
        if (target == null) return;
        LayoutGroup[] groups = target.GetComponents<LayoutGroup>();
        for (int i = 0; i < groups.Length; i++)
        {
            if (groups[i] != null)
            {
                groups[i].enabled = false;
                Object.Destroy(groups[i]);
            }
        }

        ContentSizeFitter[] fitters = target.GetComponents<ContentSizeFitter>();
        for (int i = 0; i < fitters.Length; i++)
        {
            if (fitters[i] != null)
            {
                fitters[i].enabled = false;
                Object.Destroy(fitters[i]);
            }
        }
    }

    private static void CreateMainMenuScenicBackdrop(Transform canvasRoot)
    {
        Sprite bgSpr = ResourceSpriteCache.LoadUISprite("ui_mainmenu_bg");
        if (bgSpr == null) return;

        GameObject bgObj = new GameObject("MainMenuScenicBackdrop");
        bgObj.transform.SetParent(canvasRoot, false);
        bgObj.transform.SetAsFirstSibling();

        RectTransform rt = bgObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = bgObj.AddComponent<Image>();
        img.sprite = bgSpr;
        img.color = Color.white;
        img.raycastTarget = false;

        AspectRatioFitter arf = bgObj.AddComponent<AspectRatioFitter>();
        arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        arf.aspectRatio = 16f / 9f;
    }

    private static Transform FindPanelTransform(Transform canvasRoot, string fallbackName, GameObject assignedRef)
    {
        if (assignedRef != null) return assignedRef.transform;
        return canvasRoot.Find(fallbackName);
    }

    private static void StyleMenuChildButton(Transform menuGroup, string childName, string label, PixelButtonVariant variant, Vector2 topOffset)
    {
        Transform btnTr = menuGroup.Find(childName);
        if (btnTr == null) return;

        RectTransform rt = btnTr.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = topOffset;
            rt.sizeDelta = new Vector2(316f, 54f);
        }

        Button btn = btnTr.GetComponent<Button>();
        if (btn != null)
            PixelUIStyle.StyleButton(btn, variant, label, 21f, PixelUIStyle.Scale2X);
    }

    private static void CreateSettingsCornerButton(Transform canvasRoot)
    {
        GameObject safeRoot = new GameObject("MainMenuSafeArea");
        safeRoot.transform.SetParent(canvasRoot, false);
        RectTransform srt = safeRoot.AddComponent<RectTransform>();
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.one;
        srt.offsetMin = Vector2.zero;
        srt.offsetMax = Vector2.zero;
        safeRoot.AddComponent<SafeAreaFitter>();

        GameObject btnObj = PixelUIStyle.CreateSlicedPanel(
            safeRoot.transform,
            "SettingsCornerBtn",
            "ui_btn_secondary",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-24f, -22f),
            new Vector2(212f, 48f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button btn = btnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(btn, PixelButtonVariant.SecondaryWood, "Pengaturan", 18f, PixelUIStyle.Scale2X);
        TooltipTrigger tip = btnObj.AddComponent<TooltipTrigger>();
        tip.Configure("Pengaturan Permainan", "Atur volume musik/SFX, layar penuh, VSync, dan getaran kamera.");
        btn.onClick.AddListener(SettingsUI.Toggle);
    }

    private static void RebuildHelpPanel(Transform helpPanel, MainMenuController menuCtrl)
    {
        StretchAsDimBackdrop(helpPanel);

        // Preserve CloseDialogue button if present, hide legacy stretched labels/images
        Button closeBtn = HideLegacyChildrenExceptClose(helpPanel);

        GameObject board = PixelUIStyle.CreateSlicedPanel(
            helpPanel,
            "ParchmentHelpBoard",
            "ui_panel_parchment",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(800f, 486f),
            PixelUIStyle.Scale3X,
            raycastTarget: true
        );

        UIPanelAnimator helpAnim = helpPanel.gameObject.GetOrAddComponent<UIPanelAnimator>();
        helpAnim.animatedCard = board.GetComponent<RectTransform>();

        // Perched Wood Header Ribbon
        GameObject headerRibbon = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "HeaderNameplate",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -4f),
            new Vector2(360f, 48f),
            PixelUIStyle.Scale2X
        );
        PixelUIStyle.CreatePixelLabel(headerRibbon.transform, "HeaderTitle", "Petunjuk Permainan", 21f, PixelUIStyle.BrassGold);

        AttachOrCreateCloseButton(board.transform, closeBtn, () =>
        {
            if (menuCtrl != null) menuCtrl.CloseAllPanels();
            else helpPanel.gameObject.SetActive(false);
        });

        GameObject div = PixelUIStyle.CreateDivider(board.transform, "HelpDivider", 260f, 20f);
        RectTransform drt = div.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.5f, 1f);
        drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -44f);

        // 2-Column Visual Pixel Keycap Grid
        (string key, string desc)[] controls =
        {
            ("WASD", "Bergerak 4 Arah"),
            ("Klik Kiri", "Tembak Eco-Blaster"),
            ("Shift", "Lari Cepat"),
            ("Spasi", "Dodge Roll (Kebal)"),
            ("E", "Bicara dengan Warga"),
            ("Q", "Eco-Wave Hapus Peluru"),
            ("I / Tab", "Inventaris & Statistik"),
            ("Esc / R", "Menu Jeda / Isi Peluru")
        };

        for (int i = 0; i < controls.Length; i++)
        {
            int col = i % 2;
            int row = i / 2;
            float x = col == 0 ? 44f : 416f;
            float y = -88f - (row * 72f);

            CreateControlLegendRow(board.transform, controls[i].key, controls[i].desc, new Vector2(x, y));
        }

        TMP_Text tip = PixelUIStyle.CreatePixelLabel(
            board.transform,
            "MissionTip",
            "Tujuan: Temui warga, bersihkan seluruh sampah & Slime, lalu kalahkan Raja Sampah agar ambulans bisa lewat!",
            17f,
            PixelUIStyle.ParchmentSubInk,
            TextAlignmentOptions.Center,
            darkShadow: false
        );
        tip.rectTransform.anchorMin = new Vector2(0f, 0f);
        tip.rectTransform.anchorMax = new Vector2(1f, 0f);
        tip.rectTransform.pivot = new Vector2(0.5f, 0f);
        tip.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        tip.rectTransform.sizeDelta = new Vector2(-64f, 48f);
    }

    private static void CreateControlLegendRow(Transform parent, string keyLabel, string actionDesc, Vector2 topLeftPos)
    {
        GameObject row = new GameObject($"Row_{keyLabel}");
        row.transform.SetParent(parent, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeftPos;
        rt.sizeDelta = new Vector2(340f, 54f);

        GameObject cap = PixelUIStyle.CreateKeycap(row.transform, keyLabel, 34f, 15f);
        RectTransform capRt = cap.GetComponent<RectTransform>();
        capRt.anchorMin = new Vector2(0f, 0.5f);
        capRt.anchorMax = new Vector2(0f, 0.5f);
        capRt.pivot = new Vector2(0f, 0.5f);
        capRt.anchoredPosition = Vector2.zero;

        float textLeft = capRt.sizeDelta.x + 14f;
        TMP_Text desc = PixelUIStyle.CreatePixelLabel(
            row.transform,
            "Desc",
            actionDesc,
            18f,
            PixelUIStyle.ParchmentInk,
            TextAlignmentOptions.MidlineLeft,
            darkShadow: false
        );
        desc.rectTransform.offsetMin = new Vector2(textLeft, 0f);
        desc.rectTransform.offsetMax = Vector2.zero;
    }

    private static void RebuildAboutPanel(Transform aboutPanel, MainMenuController menuCtrl)
    {
        StretchAsDimBackdrop(aboutPanel);
        Button closeBtn = HideLegacyChildrenExceptClose(aboutPanel);

        GameObject board = PixelUIStyle.CreateSlicedPanel(
            aboutPanel,
            "ParchmentAboutBoard",
            "ui_panel_parchment",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(730f, 420f),
            PixelUIStyle.Scale3X,
            raycastTarget: true
        );

        UIPanelAnimator aboutAnim = aboutPanel.gameObject.GetOrAddComponent<UIPanelAnimator>();
        aboutAnim.animatedCard = board.GetComponent<RectTransform>();

        GameObject headerRibbon = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "HeaderNameplate",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -4f),
            new Vector2(360f, 48f),
            PixelUIStyle.Scale2X
        );
        PixelUIStyle.CreatePixelLabel(headerRibbon.transform, "HeaderTitle", "Tentang Resik:Bersih!", 21f, PixelUIStyle.BrassGold);

        AttachOrCreateCloseButton(board.transform, closeBtn, () =>
        {
            if (menuCtrl != null) menuCtrl.CloseAllPanels();
            else aboutPanel.gameObject.SetActive(false);
        });

        GameObject div = PixelUIStyle.CreateDivider(board.transform, "AboutDivider", 260f, 20f);
        RectTransform drt = div.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.5f, 1f);
        drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -46f);

        string storyCopy =
            "Resik:Bersih! adalah game aksi petualangan 2D bertema peduli lingkungan.\n\n" +
            "Ikuti perjuangan relawan Bima membawa Eco-Blaster untuk membersihkan Kampung Melati dari serbuan limbah Slime, membuka jalur jembatan agar ambulans warga dapat melintas, hingga mengalahkan Raja Sampah di pusat TPA.\n\n" +
            "Terima kasih kepada seluruh tim pengembang dan pemain yang ikut menjaga kebersihan lingkungan kita!";

        TMP_Text body = PixelUIStyle.CreatePixelLabel(
            board.transform,
            "AboutBody",
            storyCopy,
            18.5f,
            PixelUIStyle.ParchmentInk,
            TextAlignmentOptions.Center,
            darkShadow: false
        );
        PixelUIStyle.ApplyBodyText(body, 18.5f, PixelUIStyle.ParchmentInk, onDarkBackground: false, lineSpacing: 8f);
        body.rectTransform.offsetMin = new Vector2(46f, 44f);
        body.rectTransform.offsetMax = new Vector2(-46f, -76f);
    }

    private static void RestyleGameplayModals()
    {
        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        if (canvas != null)
            NormalizeCanvasScaler(canvas);

        GameObject dialogueObj = SceneLookup.FindObjectByName("DialoguePanel");
        if (dialogueObj != null)
            RestyleDialoguePanel(dialogueObj.transform);

        GameObject pauseObj = SceneLookup.FindObjectByName("PauseMenu");
        if (pauseObj != null)
            RestylePauseMenu(pauseObj.transform);

        GameObject winObj = SceneLookup.FindObjectByName("WiningPanel");
        if (winObj == null) winObj = SceneLookup.FindObjectByName("WinPanel");
        if (winObj != null)
            RestyleResultPanel(winObj, isVictory: true);

        GameObject loseObj = SceneLookup.FindObjectByName("LosePanel");
        if (loseObj != null)
            RestyleResultPanel(loseObj, isVictory: false);
    }

    public static void RestyleDialoguePanel(Transform dialoguePanel)
    {
        if (!MarkIfNotRestyled(dialoguePanel)) return;

        RectTransform panelRt = dialoguePanel.GetComponent<RectTransform>();
        if (panelRt != null)
        {
            panelRt.anchorMin = new Vector2(0.5f, 0f);
            panelRt.anchorMax = new Vector2(0.5f, 0f);
            panelRt.pivot = new Vector2(0.5f, 0f);
            panelRt.anchoredPosition = new Vector2(0f, 26f);
            panelRt.sizeDelta = new Vector2(890f, 202f);
            panelRt.localScale = Vector3.one;
        }

        Image bgImg = dialoguePanel.gameObject.GetOrAddComponent<Image>();
        PixelUIStyle.ApplySlicedSprite(bgImg, "ui_panel_parchment", PixelUIStyle.Scale3X);

        UIPanelAnimator dlgAnim = dialoguePanel.gameObject.GetOrAddComponent<UIPanelAnimator>();
        dlgAnim.duration = 0.14f;

        // Recessed Portrait Slot on Left
        GameObject portraitSlot = PixelUIStyle.CreateSlicedPanel(
            dialoguePanel,
            "PortraitSlotFrame",
            "ui_slot",
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(28f, 0f),
            new Vector2(138f, 138f),
            PixelUIStyle.Scale3X
        );

        Transform portraitTr = dialoguePanel.Find("DialoguePotrait");
        if (portraitTr != null)
        {
            portraitTr.SetParent(portraitSlot.transform, false);
            RectTransform prt = portraitTr.GetComponent<RectTransform>();
            if (prt != null)
            {
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.offsetMin = new Vector2(12f, 12f);
                prt.offsetMax = new Vector2(-12f, -12f);
                prt.localScale = Vector3.one;
            }
            Image pImg = portraitTr.GetComponent<Image>();
            if (pImg != null)
            {
                pImg.preserveAspect = true;
                if (pImg.sprite != null && pImg.sprite.texture != null)
                    pImg.sprite.texture.filterMode = FilterMode.Point;
            }
        }

        // Perched Speaker Nameplate Ribbon on Top-Left
        GameObject nameplate = PixelUIStyle.CreateSlicedPanel(
            dialoguePanel,
            "SpeakerNameplate",
            "ui_nameplate",
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 0.5f),
            new Vector2(182f, -2f),
            new Vector2(286f, 44f),
            PixelUIStyle.Scale2X
        );

        Transform npcNameTr = dialoguePanel.Find("NPCName");
        if (npcNameTr != null)
        {
            npcNameTr.SetParent(nameplate.transform, false);
            RectTransform nrt = npcNameTr.GetComponent<RectTransform>();
            if (nrt != null)
            {
                nrt.anchorMin = Vector2.zero;
                nrt.anchorMax = Vector2.one;
                nrt.offsetMin = new Vector2(12f, 4f);
                nrt.offsetMax = new Vector2(-12f, -4f);
                nrt.localScale = Vector3.one;
            }
            TMP_Text nameTmp = npcNameTr.GetComponent<TMP_Text>();
            if (nameTmp != null)
            {
                nameTmp.alignment = TextAlignmentOptions.Center;
                PixelUIStyle.ApplyPixelText(nameTmp, 19f, PixelUIStyle.BrassGold, darkShadow: true);
            }
        }

        // Dialogue Body Text on Warm Parchment
        Transform dlgTextTr = dialoguePanel.Find("DialogueText");
        if (dlgTextTr != null)
        {
            RectTransform drt = dlgTextTr.GetComponent<RectTransform>();
            if (drt != null)
            {
                drt.anchorMin = Vector2.zero;
                drt.anchorMax = Vector2.one;
                drt.offsetMin = new Vector2(186f, 40f);
                drt.offsetMax = new Vector2(-46f, -30f);
                drt.localScale = Vector3.one;
            }
            TMP_Text dlgTmp = dlgTextTr.GetComponent<TMP_Text>();
            if (dlgTmp != null)
            {
                dlgTmp.alignment = TextAlignmentOptions.TopLeft;
                dlgTmp.textWrappingMode = TextWrappingModes.Normal;
                PixelUIStyle.ApplyBodyText(dlgTmp, 20f, PixelUIStyle.ParchmentInk, onDarkBackground: false, lineSpacing: 7f);
            }
        }

        // Restyle Top-Right [X] Close Button
        Transform closeTr = dialoguePanel.Find("CloseDialogue");
        if (closeTr != null)
        {
            RectTransform crt = closeTr.GetComponent<RectTransform>();
            if (crt != null)
            {
                crt.anchorMin = new Vector2(1f, 1f);
                crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-14f, -14f);
                crt.sizeDelta = new Vector2(40f, 38f);
                crt.localScale = Vector3.one;
            }
            Button closeBtn = closeTr.GetComponent<Button>();
            if (closeBtn != null)
                PixelUIStyle.StyleButton(closeBtn, PixelButtonVariant.DangerCrimson, "X", 22f, PixelUIStyle.Scale2X);
        }

        // Bottom-Right [E] LANJUT Prompt + Pixel Next Triangle
        GameObject promptRow = new GameObject("ContinuePrompt");
        promptRow.transform.SetParent(dialoguePanel, false);
        RectTransform prRowRt = promptRow.AddComponent<RectTransform>();
        prRowRt.anchorMin = new Vector2(1f, 0f);
        prRowRt.anchorMax = new Vector2(1f, 0f);
        prRowRt.pivot = new Vector2(1f, 0f);
        prRowRt.anchoredPosition = new Vector2(-28f, 14f);
        prRowRt.sizeDelta = new Vector2(170f, 28f);

        HorizontalLayoutGroup hlg = promptRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleRight;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        PixelUIStyle.CreateKeycap(promptRow.transform, "E", 24f, 14f);

        GameObject lblGo = new GameObject("PromptText");
        lblGo.transform.SetParent(promptRow.transform, false);
        lblGo.AddComponent<RectTransform>().sizeDelta = new Vector2(68f, 24f);
        TextMeshProUGUI pTmp = lblGo.AddComponent<TextMeshProUGUI>();
        pTmp.text = "Lanjut";
        pTmp.alignment = TextAlignmentOptions.MidlineLeft;
        pTmp.raycastTarget = false;
        PixelUIStyle.ApplyPixelText(pTmp, 16f, PixelUIStyle.ParchmentSubInk, darkShadow: false);

        Sprite nextSpr = ResourceSpriteCache.LoadUISprite("ui_arrow_next");
        if (nextSpr != null)
        {
            GameObject arrGo = new GameObject("NextArrow");
            arrGo.transform.SetParent(promptRow.transform, false);
            arrGo.AddComponent<RectTransform>().sizeDelta = new Vector2(16f, 18f);
            Image arrImg = arrGo.AddComponent<Image>();
            arrImg.sprite = nextSpr;
            arrImg.preserveAspect = true;
            arrImg.raycastTarget = false;
        }
    }

    public static void RestylePauseMenu(Transform pauseMenu)
    {
        if (!MarkIfNotRestyled(pauseMenu)) return;

        StretchAsDimBackdrop(pauseMenu);
        PauseMenuController pauseCtrl = Object.FindFirstObjectByType<PauseMenuController>();

        Transform resumeTr = pauseMenu.Find("Kembali");
        Transform mainMenuTr = pauseMenu.Find("Menu Utama");
        Transform quitTr = pauseMenu.Find("Keluar");

        // Hide old stretched decoration children ("Panel", "Pause Menu", "Image")
        for (int i = 0; i < pauseMenu.childCount; i++)
        {
            Transform ch = pauseMenu.GetChild(i);
            if (ch.name == RestyledMarkerName || ch == resumeTr || ch == mainMenuTr || ch == quitTr)
                continue;
            ch.gameObject.SetActive(false);
        }

        GameObject card = PixelUIStyle.CreateSlicedPanel(
            pauseMenu,
            "CarvedPauseCard",
            "ui_panel_dark",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(440f, 504f),
            PixelUIStyle.Scale3X,
            raycastTarget: true
        );

        UIPanelAnimator pauseAnim = pauseMenu.gameObject.GetOrAddComponent<UIPanelAnimator>();
        pauseAnim.animatedCard = card.GetComponent<RectTransform>();

        GameObject headerRibbon = PixelUIStyle.CreateSlicedPanel(
            card.transform,
            "PauseHeader",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -4f),
            new Vector2(300f, 46f),
            PixelUIStyle.Scale2X
        );
        PixelUIStyle.CreatePixelLabel(headerRibbon.transform, "Title", "Jeda Permainan", 21f, PixelUIStyle.BrassGold);

        GameObject div = PixelUIStyle.CreateDivider(card.transform, "PauseDivider", 240f, 18f);
        RectTransform drt = div.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.5f, 1f);
        drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -40f);

        // 1. Lanjutkan
        ReparentAndStylePauseButton(card.transform, resumeTr, "ResumeBtn", "Lanjutkan", PixelButtonVariant.PrimaryMoss, -76f, () =>
        {
            if (pauseCtrl != null) pauseCtrl.ResumeGame();
        });

        // 2. Inventaris & Statistik [I]
        CreateActionButton(card.transform, "InventoryPauseBtn", "Inventaris [I]", PixelButtonVariant.SecondaryWood, new Vector2(0f, -138f), new Vector2(304f, 48f), InventoryUI.ToggleInventory);

        // 3. Pengaturan (Audio, Grafis, Kontrol)
        CreateActionButton(card.transform, "SettingsPauseBtn", "Pengaturan", PixelButtonVariant.SecondaryWood, new Vector2(0f, -200f), new Vector2(304f, 48f), SettingsUI.Toggle);

        // 4. Ulangi Level
        CreateActionButton(card.transform, "RestartLevelBtn", "Ulangi Level", PixelButtonVariant.SecondaryWood, new Vector2(0f, -262f), new Vector2(304f, 48f), () =>
        {
            if (pauseCtrl != null) pauseCtrl.RestartLevel();
        });

        // 5. Menu Utama
        ReparentAndStylePauseButton(card.transform, mainMenuTr, "MainMenuBtn", "Menu Utama", PixelButtonVariant.SecondaryWood, -324f, () =>
        {
            if (pauseCtrl != null) pauseCtrl.LoadMainMenu();
        });

        // 6. Keluar
        ReparentAndStylePauseButton(card.transform, quitTr, "QuitBtn", "Keluar", PixelButtonVariant.DangerCrimson, -386f, () =>
        {
            if (pauseCtrl != null) pauseCtrl.QuitGame();
        });
    }

    private static void ReparentAndStylePauseButton(
        Transform cardParent,
        Transform existingBtnTr,
        string fallbackName,
        string label,
        PixelButtonVariant variant,
        float topY,
        UnityAction fallbackAction)
    {
        if (existingBtnTr != null)
        {
            existingBtnTr.SetParent(cardParent, false);
            existingBtnTr.gameObject.SetActive(true);
            RectTransform rt = existingBtnTr.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, topY);
                rt.sizeDelta = new Vector2(300f, 50f);
                rt.localScale = Vector3.one;
            }
            Button btn = existingBtnTr.GetComponent<Button>();
            if (btn != null)
            {
                PixelUIStyle.StyleButton(btn, variant, label, 20f, PixelUIStyle.Scale2X);
                if (btn.onClick.GetPersistentEventCount() == 0 && fallbackAction != null)
                    btn.onClick.AddListener(fallbackAction);
            }
            return;
        }

        CreateActionButton(cardParent, fallbackName, label, variant, new Vector2(0f, topY), new Vector2(300f, 50f), fallbackAction);
    }

    /// <summary>
    /// Restyles or constructs a handcrafted Victory (parchment) or Defeat (dark slate) result modal.
    /// </summary>
    public static void RestyleResultPanel(GameObject panelObj, bool isVictory)
    {
        if (panelObj == null) return;
        Transform root = panelObj.transform;

        if (MarkIfNotRestyled(root))
        {
            StretchAsDimBackdrop(root);

            // Hide all legacy children so we render one clean, unified plaque
            for (int i = 0; i < root.childCount; i++)
            {
                Transform ch = root.GetChild(i);
                if (ch.name != RestyledMarkerName)
                    ch.gameObject.SetActive(false);
            }

            string sceneName = SceneManager.GetActiveScene().name;
            bool isFinalVictory = isVictory && sceneName == "FinalBoss";

            Vector2 cardSize = isFinalVictory ? new Vector2(680f, 486f) : new Vector2(600f, 360f);
            string cardKit = isVictory ? "ui_panel_parchment" : "ui_panel_dark";

            GameObject card = PixelUIStyle.CreateSlicedPanel(
                root,
                "PixelResultCard",
                cardKit,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                cardSize,
                PixelUIStyle.Scale3X,
                raycastTarget: true
            );

            UIPanelAnimator resAnim = root.gameObject.GetOrAddComponent<UIPanelAnimator>();
            resAnim.animatedCard = card.GetComponent<RectTransform>();

            // Top Nameplate Ribbon
            string ribbonLabel = isFinalVictory
                ? "Operasi Tuntas!"
                : (isVictory ? "Misi Berhasil!" : "Operasi Terhenti");

            GameObject ribbon = PixelUIStyle.CreateSlicedPanel(
                card.transform,
                "ResultRibbon",
                "ui_nameplate",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -4f),
                new Vector2(340f, 46f),
                PixelUIStyle.Scale2X
            );
            PixelUIStyle.CreatePixelLabel(ribbon.transform, "RibbonText", ribbonLabel, 20f, PixelUIStyle.BrassGold);

            // Main Heading
            string headingText = isFinalVictory
                ? "KAMPUNG MELATI SELAMAT!"
                : (isVictory ? "AREA BERHASIL BERSIH!" : "BIMA TUMBANG!");

            Color headingColor = isVictory ? PixelUIStyle.ParchmentInk : PixelUIStyle.CrimsonBright;
            TMP_Text heading = PixelUIStyle.CreatePixelLabel(
                card.transform,
                "ResultHeading",
                headingText,
                40f,
                headingColor,
                TextAlignmentOptions.Center,
                darkShadow: !isVictory
            );
            PixelUIStyle.ApplyDisplayTitle(heading, 42f, headingColor, darkShadow: !isVictory);
            heading.rectTransform.anchorMin = new Vector2(0f, 1f);
            heading.rectTransform.anchorMax = new Vector2(1f, 1f);
            heading.rectTransform.pivot = new Vector2(0.5f, 1f);
            heading.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            heading.rectTransform.sizeDelta = new Vector2(-48f, 52f);

            GameObject div = PixelUIStyle.CreateDivider(card.transform, "ResultDivider", 260f, 20f);
            RectTransform drt = div.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0.5f, 1f);
            drt.anchorMax = new Vector2(0.5f, 1f);
            drt.pivot = new Vector2(0.5f, 1f);
            drt.anchoredPosition = new Vector2(0f, -98f);

            // Subtitle copy
            string subCopy = isFinalVictory
                ? "Raja Sampah telah dimurnikan dan ambulans berhasil melintasi Kampung Melati!"
                : (isVictory
                    ? "Jalur sudah aman! Bersiaplah melanjutkan operasi ke zona berikutnya."
                    : "Jangan menyerah! Warga Kampung Melati masih membutuhkan bantuanmu.");

            Color subColor = isVictory ? PixelUIStyle.ParchmentSubInk : PixelUIStyle.SoftBone;
            TMP_Text subtitle = PixelUIStyle.CreatePixelLabel(
                card.transform,
                "ResultSubtitle",
                subCopy,
                18f,
                subColor,
                TextAlignmentOptions.Center,
                darkShadow: !isVictory
            );
            PixelUIStyle.ApplyBodyText(subtitle, 18f, subColor, onDarkBackground: !isVictory, lineSpacing: 5f);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            subtitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            subtitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, -128f);
            subtitle.rectTransform.sizeDelta = new Vector2(-72f, 68f);

            if (isFinalVictory)
            {
                GameObject statsPlaque = PixelUIStyle.CreateSlicedPanel(
                    card.transform,
                    "CampaignReportCard",
                    "ui_panel_dark",
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(0f, -198f),
                    new Vector2(588f, 174f),
                    PixelUIStyle.Scale2X
                );
                TMP_Text statsTmp = PixelUIStyle.CreatePixelLabel(
                    statsPlaque.transform,
                    "ReportText",
                    "",
                    17.5f,
                    PixelUIStyle.CreamWhite,
                    TextAlignmentOptions.Center,
                    darkShadow: true
                );
                PixelUIStyle.ApplyBodyText(statsTmp, 17.5f, PixelUIStyle.CreamWhite, onDarkBackground: true, lineSpacing: 8f);
                statsTmp.rectTransform.offsetMin = new Vector2(18f, 12f);
                statsTmp.rectTransform.offsetMax = new Vector2(-18f, -12f);
            }

            // Action Buttons Row at Bottom
            string primaryLabel = isVictory
                ? (isFinalVictory ? "Selesai" : "Level Berikutnya")
                : "Coba Lagi";

            Button primaryBtn = CreateBottomCardButton(card.transform, "PrimaryActionBtn", primaryLabel, PixelButtonVariant.PrimaryMoss, new Vector2(-134f, 28f), new Vector2(248f, 52f));
            primaryBtn.onClick.AddListener(() =>
            {
                GameManager gm = GameManager.Instance != null ? GameManager.Instance : Object.FindFirstObjectByType<GameManager>();
                if (gm != null)
                {
                    if (isVictory) gm.LoadNextLevel();
                    else gm.RetryLevel();
                }
            });

            Button menuBtn = CreateBottomCardButton(card.transform, "SecondaryMenuBtn", "Menu Utama", PixelButtonVariant.SecondaryWood, new Vector2(134f, 28f), new Vector2(248f, 52f));
            menuBtn.onClick.AddListener(() =>
            {
                GameManager gm = GameManager.Instance != null ? GameManager.Instance : Object.FindFirstObjectByType<GameManager>();
                if (gm != null) gm.LoadMainMenu();
                else SceneManager.LoadScene("MainMenu");
            });
        }

        // Refresh Final Boss campaign stats text whenever WinGame shows the panel
        if (isVictory && SceneManager.GetActiveScene().name == "FinalBoss")
            RefreshCampaignReportText(root);
    }

    public static void RefreshCampaignReportText(Transform winPanelRoot)
    {
        if (winPanelRoot == null) return;
        Transform card = winPanelRoot.Find("PixelResultCard");
        if (card == null) return;
        Transform report = card.Find("CampaignReportCard/ReportText");
        if (report == null) return;

        TMP_Text tmp = report.GetComponent<TMP_Text>();
        if (tmp == null) return;

        int minutes = Mathf.FloorToInt(GameRunStats.TotalElapsedSeconds / 60f);
        int seconds = Mathf.FloorToInt(GameRunStats.TotalElapsedSeconds % 60f);
        string rank = PixelUIStyle.SanitizeAscii(GameRunStats.ComputeEcoRank());

        tmp.text =
            $"Sampah Dibersihkan: {GameRunStats.TrashCleaned}   |   Slime Dimurnikan: {GameRunStats.SlimesPurified}\n" +
            $"Dodge Roll: {GameRunStats.DodgesExecuted}   |   Luka Diterima: {GameRunStats.HitsTaken}   |   Waktu: {minutes:00}:{seconds:00}\n" +
            $"Peringkat Akhir: {rank}";
    }

    private static Button CreateActionButton(
        Transform parent,
        string name,
        string label,
        PixelButtonVariant variant,
        Vector2 topCenterPos,
        Vector2 size,
        UnityAction onClick)
    {
        GameObject btnObj = PixelUIStyle.CreateSlicedPanel(
            parent,
            name,
            "ui_btn_secondary",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            topCenterPos,
            size,
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button btn = btnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(btn, variant, label, 20f, PixelUIStyle.Scale2X);
        if (onClick != null)
            btn.onClick.AddListener(onClick);
        return btn;
    }

    private static Button CreateBottomCardButton(
        Transform cardParent,
        string name,
        string label,
        PixelButtonVariant variant,
        Vector2 bottomCenterPos,
        Vector2 size)
    {
        GameObject btnObj = PixelUIStyle.CreateSlicedPanel(
            cardParent,
            name,
            "ui_btn_secondary",
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            new Vector2(0.5f, 0f),
            bottomCenterPos,
            size,
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button btn = btnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(btn, variant, label, 19f, PixelUIStyle.Scale2X);
        return btn;
    }

    private static Button HideLegacyChildrenExceptClose(Transform panel)
    {
        Button closeBtn = null;
        for (int i = 0; i < panel.childCount; i++)
        {
            Transform ch = panel.GetChild(i);
            if (ch.name == RestyledMarkerName) continue;
            if (ch.name == "CloseDialogue")
            {
                closeBtn = ch.GetComponent<Button>();
                continue;
            }
            ch.gameObject.SetActive(false);
        }
        return closeBtn;
    }

    private static void AttachOrCreateCloseButton(Transform board, Button existingClose, UnityAction fallbackClose)
    {
        if (existingClose != null)
        {
            existingClose.transform.SetParent(board, false);
            existingClose.gameObject.SetActive(true);
            RectTransform crt = existingClose.GetComponent<RectTransform>();
            if (crt != null)
            {
                crt.anchorMin = new Vector2(1f, 1f);
                crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-16f, -16f);
                crt.sizeDelta = new Vector2(44f, 42f);
                crt.localScale = Vector3.one;
            }
            PixelUIStyle.StyleButton(existingClose, PixelButtonVariant.DangerCrimson, "X", 24f, PixelUIStyle.Scale2X);
            if (existingClose.onClick.GetPersistentEventCount() == 0 && fallbackClose != null)
                existingClose.onClick.AddListener(fallbackClose);
            return;
        }

        GameObject btnObj = PixelUIStyle.CreateSlicedPanel(
            board,
            "CloseBtn",
            "ui_btn_danger",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-16f, -16f),
            new Vector2(44f, 42f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button btn = btnObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(btn, PixelButtonVariant.DangerCrimson, "X", 24f, PixelUIStyle.Scale2X);
        if (fallbackClose != null)
            btn.onClick.AddListener(fallbackClose);
    }

    private static void StretchAsDimBackdrop(Transform panelTransform)
    {
        RectTransform rt = panelTransform.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        Image dimImg = panelTransform.gameObject.GetOrAddComponent<Image>();
        dimImg.sprite = null;
        dimImg.type = Image.Type.Simple;
        dimImg.color = PixelUIStyle.BackdropDim;
        dimImg.raycastTarget = true;
    }

    private static void NormalizeCanvasScaler(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
    }
}
