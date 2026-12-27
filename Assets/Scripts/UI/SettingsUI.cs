using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Unified Settings Modal (Audio, Graphics, Controls) accessible from both Main Menu and Pause Menu.
/// Persists Audio & Screen Shake preferences and updates Quality/Display settings live.
/// </summary>
public class SettingsUI : MonoBehaviour
{
    private static SettingsUI instance;
    public static SettingsUI Instance => instance == null ? null : instance;

    private GameObject modalRoot;
    private TMP_Text bgmValueText;
    private TMP_Text sfxValueText;
    private TMP_Text muteBtnText;
    private TMP_Text fullscreenBtnText;
    private TMP_Text vsyncBtnText;
    private TMP_Text shakeBtnText;

    public static void Toggle()
    {
        SettingsUI ui = EnsureExists();
        if (ui.modalRoot != null && ui.modalRoot.activeSelf)
            ui.Close();
        else
            ui.Open();
    }

    public static SettingsUI EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        GameObject host = new GameObject("SettingsUI");
        host.transform.SetParent(canvas.transform, false);
        RectTransform rt = host.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance = host.AddComponent<SettingsUI>();
        instance.BuildUI(host.transform);
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void Open()
    {
        if (modalRoot == null) return;
        transform.SetAsLastSibling();
        RefreshLabels();
        modalRoot.SetActive(true);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    public void Close()
    {
        if (modalRoot != null)
            modalRoot.SetActive(false);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    private void BuildUI(Transform parent)
    {
        modalRoot = new GameObject("SettingsBackdrop");
        modalRoot.transform.SetParent(parent, false);
        RectTransform brt = modalRoot.AddComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        Image dim = modalRoot.AddComponent<Image>();
        dim.color = PixelUIStyle.BackdropDim;

        GameObject board = PixelUIStyle.CreateSlicedPanel(
            modalRoot.transform,
            "SettingsBoard",
            "ui_panel_parchment",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(760f, 520f),
            PixelUIStyle.Scale3X,
            raycastTarget: true
        );

        UIPanelAnimator anim = modalRoot.AddComponent<UIPanelAnimator>();
        anim.animatedCard = board.GetComponent<RectTransform>();

        // Header Ribbon
        GameObject ribbon = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "HeaderRibbon",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -4f),
            new Vector2(340f, 46f),
            PixelUIStyle.Scale2X
        );
        PixelUIStyle.CreatePixelLabel(ribbon.transform, "Title", "Pengaturan Permainan", 20f, PixelUIStyle.BrassGold);

        // Close [X] Button
        GameObject closeObj = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "CloseSettingsBtn",
            "ui_btn_danger",
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(1f, 1f),
            new Vector2(-16f, -16f),
            new Vector2(42f, 40f),
            PixelUIStyle.Scale2X,
            raycastTarget: true
        );
        Button closeBtn = closeObj.AddComponent<Button>();
        PixelUIStyle.StyleButton(closeBtn, PixelButtonVariant.DangerCrimson, "X", 20f, PixelUIStyle.Scale2X);
        closeBtn.onClick.AddListener(Close);

        // --- SECTION 1: AUDIO ---
        CreateSectionHeader(board.transform, "Audio & Musik", -42f);
        bgmValueText = CreateStepperRow(board.transform, "Volume Musik (BGM)", -80f, () => AdjustBgm(-0.1f), () => AdjustBgm(0.1f));
        sfxValueText = CreateStepperRow(board.transform, "Volume Efek Suara (SFX)", -132f, () => AdjustSfx(-0.1f), () => AdjustSfx(0.1f));
        muteBtnText = CreateToggleRow(board.transform, "Status Suara Utama", -184f, () =>
        {
            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.ToggleMute();
                GameAudioManager.Instance.PlayUIClick();
            }
            RefreshLabels();
        });

        // --- SECTION 2: GRAPHICS & CAMERA ---
        CreateSectionHeader(board.transform, "Grafis & Tampilan", -240f);
        fullscreenBtnText = CreateToggleRow(board.transform, "Mode Tampilan Layar", -278f, () =>
        {
            Screen.fullScreen = !Screen.fullScreen;
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUIClick();
            RefreshLabels();
        });
        vsyncBtnText = CreateToggleRow(board.transform, "Sinkronisasi VSync", -330f, () =>
        {
            QualitySettings.vSyncCount = QualitySettings.vSyncCount > 0 ? 0 : 1;
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUIClick();
            RefreshLabels();
        });
        shakeBtnText = CreateToggleRow(board.transform, "Getaran Kamera (Shake)", -382f, () =>
        {
            CameraEffects.CycleShakeIntensity();
            if (GameAudioManager.Instance != null) GameAudioManager.Instance.PlayUIClick();
            RefreshLabels();
        });

        // --- SECTION 3: CONTROLS SUMMARY FOOTER ---
        TMP_Text ctrlFooter = PixelUIStyle.CreatePixelLabel(
            board.transform,
            "ControlsSummary",
            "Kontrol Cepat: [WASD] Gerak  |  [Klik Kiri] Tembak  |  [Spasi] Roll  |  [Q] Eco-Wave  |  [I/Tab] Inventaris  |  [Esc] Jeda",
            14.5f,
            PixelUIStyle.ParchmentSubInk,
            TextAlignmentOptions.Center,
            darkShadow: false
        );
        ctrlFooter.rectTransform.anchorMin = new Vector2(0f, 0f);
        ctrlFooter.rectTransform.anchorMax = new Vector2(1f, 0f);
        ctrlFooter.rectTransform.pivot = new Vector2(0.5f, 0f);
        ctrlFooter.rectTransform.anchoredPosition = new Vector2(0f, 22f);
        ctrlFooter.rectTransform.sizeDelta = new Vector2(-56f, 36f);

        modalRoot.SetActive(false);
    }

    private void CreateSectionHeader(Transform parent, string title, float topY)
    {
        TMP_Text hdr = PixelUIStyle.CreatePixelLabel(parent, $"Hdr_{title}", title, 18f, PixelUIStyle.ParchmentSubInk, TextAlignmentOptions.MidlineLeft, darkShadow: false);
        hdr.rectTransform.anchorMin = new Vector2(0f, 1f);
        hdr.rectTransform.anchorMax = new Vector2(1f, 1f);
        hdr.rectTransform.pivot = new Vector2(0.5f, 1f);
        hdr.rectTransform.anchoredPosition = new Vector2(0f, topY);
        hdr.rectTransform.sizeDelta = new Vector2(-92f, 28f);
    }

    private TMP_Text CreateStepperRow(Transform parent, string labelText, float topY, UnityEngine.Events.UnityAction onMinus, UnityEngine.Events.UnityAction onPlus)
    {
        GameObject row = new GameObject($"Row_{labelText}");
        row.transform.SetParent(parent, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topY);
        rt.sizeDelta = new Vector2(668f, 44f);

        TMP_Text lbl = PixelUIStyle.CreatePixelLabel(row.transform, "Label", labelText, 18f, PixelUIStyle.ParchmentInk, TextAlignmentOptions.MidlineLeft, darkShadow: false);
        lbl.rectTransform.offsetMax = new Vector2(-260f, 0f);

        CreateSmallButton(row.transform, "MinusBtn", "-", new Vector2(190f, 0f), new Vector2(46f, 40f), onMinus);

        GameObject valPlaque = PixelUIStyle.CreateSlicedPanel(row.transform, "ValBox", "ui_panel_dark", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(256f, 0f), new Vector2(74f, 38f), PixelUIStyle.Scale2X);
        TMP_Text valTxt = PixelUIStyle.CreatePixelLabel(valPlaque.transform, "ValText", "80%", 17f, PixelUIStyle.BrassGold);

        CreateSmallButton(row.transform, "PlusBtn", "+", new Vector2(316f, 0f), new Vector2(46f, 40f), onPlus);
        return valTxt;
    }

    private TMP_Text CreateToggleRow(Transform parent, string labelText, float topY, UnityEngine.Events.UnityAction onToggle)
    {
        GameObject row = new GameObject($"Toggle_{labelText}");
        row.transform.SetParent(parent, false);
        RectTransform rt = row.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, topY);
        rt.sizeDelta = new Vector2(668f, 44f);

        TMP_Text lbl = PixelUIStyle.CreatePixelLabel(row.transform, "Label", labelText, 18f, PixelUIStyle.ParchmentInk, TextAlignmentOptions.MidlineLeft, darkShadow: false);
        lbl.rectTransform.offsetMax = new Vector2(-240f, 0f);

        Button btn = CreateSmallButton(row.transform, "ToggleBtn", "Aktif", new Vector2(253f, 0f), new Vector2(174f, 40f), onToggle);
        return btn.GetComponentInChildren<TMP_Text>(true);
    }

    private Button CreateSmallButton(Transform parent, string name, string text, Vector2 centerPos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = PixelUIStyle.CreateSlicedPanel(parent, name, "ui_btn_secondary", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, size, PixelUIStyle.Scale2X, raycastTarget: true);
        Button btn = go.AddComponent<Button>();
        PixelUIStyle.StyleButton(btn, PixelButtonVariant.SecondaryWood, text, 17f, PixelUIStyle.Scale2X);
        if (onClick != null)
            btn.onClick.AddListener(onClick);
        return btn;
    }

    private void AdjustBgm(float delta)
    {
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.SetBgmVolume(GameAudioManager.Instance.BgmVolume + delta);
            GameAudioManager.Instance.PlayUIClick();
        }
        RefreshLabels();
    }

    private void AdjustSfx(float delta)
    {
        if (GameAudioManager.Instance != null)
        {
            GameAudioManager.Instance.SetSfxVolume(GameAudioManager.Instance.SfxVolume + delta);
            GameAudioManager.Instance.PlayUIClick();
        }
        RefreshLabels();
    }

    private void RefreshLabels()
    {
        float bgm = GameAudioManager.Instance != null ? GameAudioManager.Instance.BgmVolume : 0.65f;
        float sfx = GameAudioManager.Instance != null ? GameAudioManager.Instance.SfxVolume : 0.85f;
        bool muted = GameAudioManager.Instance != null && GameAudioManager.Instance.IsMuted;

        if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";
        if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
        if (muteBtnText != null) muteBtnText.text = muted ? "Senyap" : "Aktif";
        if (fullscreenBtnText != null) fullscreenBtnText.text = Screen.fullScreen ? "Layar Penuh" : "Jendela";
        if (vsyncBtnText != null) vsyncBtnText.text = QualitySettings.vSyncCount > 0 ? "Aktif (Halus)" : "Mati (Cepat)";
        if (shakeBtnText != null) shakeBtnText.text = CameraEffects.GetShakeModeLabel();
    }
}
