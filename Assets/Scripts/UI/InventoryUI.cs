using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Tactical Eco-Equipment & Run Inventory screen toggleable in-game via [I] / [Tab] or HUD/Pause buttons.
/// Displays 9-slice item slots with live counts, TooltipTrigger hover support, and an Item Detail Inspector.
/// </summary>
public class InventoryUI : MonoBehaviour
{
    private class SlotView
    {
        public string Title;
        public string Description;
        public Image Icon;
        public TMP_Text Badge;
        public Button Button;
        public TooltipTrigger Tooltip;
    }

    private static InventoryUI instance;
    public static InventoryUI Instance => instance == null ? null : instance;
    public static bool IsOpen => Instance != null && Instance.modalRoot != null && Instance.modalRoot.activeSelf;

    private GameObject modalRoot;
    private readonly List<SlotView> slots = new List<SlotView>();
    private TMP_Text detailTitleText;
    private TMP_Text detailBodyText;
    private TMP_Text statsSummaryText;
    private bool pausedByInventory;

    public static InventoryUI EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        GameObject host = new GameObject("InventoryUI");
        host.transform.SetParent(canvas.transform, false);
        RectTransform rt = host.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance = host.AddComponent<InventoryUI>();
        instance.BuildUI(host.transform);
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        string sc = SceneManager.GetActiveScene().name;
        if (sc == "MainMenu" || sc == "splash_screen" || GameManager.IsGameEnded)
            return;

        bool togglePressed =
            (Keyboard.current != null &&
             (Keyboard.current.iKey.wasPressedThisFrame || Keyboard.current.tabKey.wasPressedThisFrame)) ||
            Input.GetKeyDown(KeyCode.I) ||
            Input.GetKeyDown(KeyCode.Tab);

        if (togglePressed)
            ToggleInventory();
    }

    public static void ToggleInventory()
    {
        InventoryUI ui = EnsureExists();
        if (ui.modalRoot != null && ui.modalRoot.activeSelf)
            ui.Close();
        else
            ui.Open();
    }

    public void Open()
    {
        if (modalRoot == null || GameManager.IsGameEnded) return;
        transform.SetAsLastSibling();
        RefreshLiveSlotData();

        if (!PauseController.IsMenuPaused)
        {
            pausedByInventory = true;
            PauseController.SetMenuPause(true);
        }
        else
        {
            pausedByInventory = false;
        }

        modalRoot.SetActive(true);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    public void Close()
    {
        if (modalRoot != null)
            modalRoot.SetActive(false);

        TooltipUI.Hide();
        if (pausedByInventory && !PauseMenuController.isGamePaused)
            PauseController.SetMenuPause(false);
        pausedByInventory = false;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    private void BuildUI(Transform parent)
    {
        modalRoot = new GameObject("InventoryBackdrop");
        modalRoot.transform.SetParent(parent, false);
        RectTransform brt = modalRoot.AddComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        modalRoot.AddComponent<Image>().color = PixelUIStyle.BackdropDim;

        GameObject board = PixelUIStyle.CreateSlicedPanel(
            modalRoot.transform,
            "InventoryBoard",
            "ui_panel_parchment",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(780f, 470f),
            PixelUIStyle.Scale3X,
            raycastTarget: true
        );

        UIPanelAnimator anim = modalRoot.AddComponent<UIPanelAnimator>();
        anim.animatedCard = board.GetComponent<RectTransform>();

        GameObject ribbon = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "HeaderRibbon",
            "ui_nameplate",
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -4f),
            new Vector2(360f, 46f),
            PixelUIStyle.Scale2X
        );
        PixelUIStyle.CreatePixelLabel(ribbon.transform, "Title", "Inventaris & Perlengkapan [I]", 19f, PixelUIStyle.BrassGold);

        GameObject closeObj = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "CloseInvBtn",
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

        // Left 3x2 Grid of 9-Slice Equipment Slots
        GameObject gridObj = new GameObject("SlotsGrid");
        gridObj.transform.SetParent(board.transform, false);
        RectTransform grt = gridObj.AddComponent<RectTransform>();
        grt.anchorMin = new Vector2(0f, 0.5f);
        grt.anchorMax = new Vector2(0f, 0.5f);
        grt.pivot = new Vector2(0f, 0.5f);
        grt.anchoredPosition = new Vector2(42f, 8f);
        grt.sizeDelta = new Vector2(340f, 240f);

        GridLayoutGroup glg = gridObj.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(102f, 102f);
        glg.spacing = new Vector2(14f, 16f);
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        glg.constraintCount = 3;

        (string title, string spr, string desc)[] definitions =
        {
            ("Eco-Blaster Mk.II", "Sprites/UI_FX/spr_eco_blaster", "Senjata pemurni bertekanan tinggi. Menembakkan proyektil air murni untuk membersihkan monster limbah. Tekan [R] untuk isi ulang."),
            ("Kristal Eco-Wave", "Sprites/UI_FX/spr_hud_blank", "Gelombang pemurni darurat [Q]. Menghapus seluruh peluru musuh & genangan racun di sekitar Bima seketika."),
            ("Rompi Pelindung", "Sprites/UI_FX/spr_hud_armor", "Perisai taktis relawan. Menahan 1 serangan penuh dan meledakkan gelombang kejut pelindung saat pecah."),
            ("Bekal Kesehatan", "UI/Kit/ui_heart_full", "Vitalitas Bima selama bertugas di lapangan. Kumpulkan drop hati dari pemurnian monster untuk memulihkan diri."),
            ("Kantong Daur Ulang", "UI/Kit/ui_icon_trash", "Menyimpan seluruh sampah anorganik & limbah berbahaya yang telah dikumpulkan Bima sepanjang operasi."),
            ("Lencana Pemurni", "UI/Kit/ui_icon_slime", "Catatan jumlah monster limbah yang berhasil dimurnikan kembali menjadi energi bersih.")
        };

        slots.Clear();
        for (int i = 0; i < definitions.Length; i++)
        {
            int idx = i;
            GameObject slotGo = PixelUIStyle.CreateSlicedPanel(
                gridObj.transform,
                $"InvSlot_{i}",
                "ui_slot",
                Vector2.zero,
                Vector2.zero,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(102f, 102f),
                PixelUIStyle.Scale3X,
                raycastTarget: true
            );

            Button btn = slotGo.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(1f, 0.95f, 0.80f, 1f);
            cb.selectedColor = new Color(1f, 0.92f, 0.72f, 1f);
            btn.colors = cb;

            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(slotGo.transform, false);
            RectTransform irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = new Vector2(0.5f, 0.5f);
            irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(0f, 6f);
            irt.sizeDelta = new Vector2(54f, 54f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = definitions[i].spr.StartsWith("UI/")
                ? ResourceSpriteCache.LoadUISprite(definitions[i].spr)
                : ResourceSpriteCache.LoadSprite(definitions[i].spr, 16f);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TMP_Text badge = PixelUIStyle.CreatePixelLabel(slotGo.transform, "CountBadge", "", 15f, PixelUIStyle.BrassGold, TextAlignmentOptions.BottomRight);
            badge.rectTransform.offsetMin = new Vector2(6f, 6f);
            badge.rectTransform.offsetMax = new Vector2(-10f, -6f);

            TooltipTrigger tip = slotGo.AddComponent<TooltipTrigger>();
            tip.Configure(definitions[i].title, definitions[i].desc);

            SlotView sv = new SlotView
            {
                Title = definitions[i].title,
                Description = definitions[i].desc,
                Icon = iconImg,
                Badge = badge,
                Button = btn,
                Tooltip = tip
            };
            slots.Add(sv);
            btn.onClick.AddListener(() => InspectSlot(idx));
        }

        // Right Detail Inspector Plaque
        GameObject detailBox = PixelUIStyle.CreateSlicedPanel(
            board.transform,
            "DetailInspector",
            "ui_panel_dark",
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-42f, 8f),
            new Vector2(332f, 244f),
            PixelUIStyle.Scale2X
        );

        detailTitleText = PixelUIStyle.CreatePixelLabel(detailBox.transform, "DetailTitle", "", 20f, PixelUIStyle.BrassGold, TextAlignmentOptions.TopLeft);
        detailTitleText.rectTransform.offsetMin = new Vector2(18f, 182f);
        detailTitleText.rectTransform.offsetMax = new Vector2(-18f, -16f);

        detailBodyText = PixelUIStyle.CreatePixelLabel(detailBox.transform, "DetailBody", "", 16f, PixelUIStyle.CreamWhite, TextAlignmentOptions.TopLeft);
        PixelUIStyle.ApplyBodyText(detailBodyText, 16f, PixelUIStyle.CreamWhite, onDarkBackground: true, lineSpacing: 5f);
        detailBodyText.rectTransform.offsetMin = new Vector2(18f, 18f);
        detailBodyText.rectTransform.offsetMax = new Vector2(-18f, -56f);

        // Bottom Run Statistics Footer
        statsSummaryText = PixelUIStyle.CreatePixelLabel(
            board.transform,
            "RunStatsFooter",
            "",
            16f,
            PixelUIStyle.ParchmentSubInk,
            TextAlignmentOptions.Center,
            darkShadow: false
        );
        statsSummaryText.rectTransform.anchorMin = new Vector2(0f, 0f);
        statsSummaryText.rectTransform.anchorMax = new Vector2(1f, 0f);
        statsSummaryText.rectTransform.pivot = new Vector2(0.5f, 0f);
        statsSummaryText.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        statsSummaryText.rectTransform.sizeDelta = new Vector2(-64f, 44f);

        InspectSlot(0);
        modalRoot.SetActive(false);
    }

    private void InspectSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        SlotView sv = slots[index];
        if (detailTitleText != null) detailTitleText.text = sv.Title;
        if (detailBodyText != null) detailBodyText.text = sv.Description;
    }

    private void RefreshLiveSlotData()
    {
        PlayerHealth ph = FindFirstObjectByType<PlayerHealth>();
        EcoBlaster gun = FindFirstObjectByType<EcoBlaster>();

        int hp = ph != null ? ph.GetHealth() : 6;
        int maxHp = ph != null ? ph.GetMaxHealth() : 6;
        int ammo = gun != null ? gun.CurrentAmmo : 12;
        int maxAmmo = gun != null ? gun.MaxAmmo : 12;
        int blanks = gun != null ? gun.BlankCharges : 2;

        if (slots.Count >= 6)
        {
            slots[0].Badge.text = $"{ammo}/{maxAmmo}";
            slots[1].Badge.text = $"x{blanks}";
            slots[2].Badge.text = "Aktif";
            slots[3].Badge.text = $"{hp}/{maxHp}";
            slots[4].Badge.text = $"{GameRunStats.TrashCleaned}";
            slots[5].Badge.text = $"{GameRunStats.SlimesPurified}";
        }

        if (statsSummaryText != null)
        {
            statsSummaryText.text =
                $"Statistik Operasi: Sampah {GameRunStats.TrashCleaned}  |  Monster Murni {GameRunStats.SlimesPurified}  |  " +
                $"Dodge Roll {GameRunStats.DodgesExecuted}  |  Peringkat Saat Ini: {GameRunStats.ComputeEcoRank()}";
        }
    }
}
