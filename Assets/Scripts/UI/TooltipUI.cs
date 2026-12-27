using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Responsive 9-slice floating Tooltip overlay using VerticalLayoutGroup + ContentSizeFitter
/// with automatic screen-edge clamping so tooltip text never overflows any resolution.
/// </summary>
public class TooltipUI : MonoBehaviour
{
    private static TooltipUI instance;
    public static TooltipUI Instance => instance == null ? null : instance;

    private RectTransform tooltipRect;
    private CanvasGroup group;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private bool isVisible;

    public static TooltipUI EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        GameObject host = new GameObject("TooltipOverlay");
        host.transform.SetParent(canvas.transform, false);
        RectTransform hrt = host.AddComponent<RectTransform>();
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = Vector2.zero;
        hrt.offsetMax = Vector2.zero;

        instance = host.AddComponent<TooltipUI>();
        instance.BuildTooltipCard(host.transform);
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildTooltipCard(Transform parent)
    {
        GameObject card = PixelUIStyle.CreateSlicedPanel(
            parent,
            "TooltipCard",
            "ui_panel_dark",
            Vector2.zero,
            Vector2.zero,
            new Vector2(0f, 1f),
            Vector2.zero,
            new Vector2(320f, 100f),
            PixelUIStyle.Scale2X,
            raycastTarget: false
        );
        tooltipRect = card.GetComponent<RectTransform>();
        group = card.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 14, 14);
        vlg.spacing = 4f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = card.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        titleText = PixelUIStyle.CreatePixelLabel(card.transform, "Title", "", 17f, PixelUIStyle.BrassGold, TextAlignmentOptions.TopLeft);
        bodyText = PixelUIStyle.CreatePixelLabel(card.transform, "Body", "", 14.5f, PixelUIStyle.SoftBone, TextAlignmentOptions.TopLeft);
        PixelUIStyle.ApplyBodyText(bodyText, 14.5f, PixelUIStyle.SoftBone, onDarkBackground: true, lineSpacing: 3f);

        card.SetActive(false);
    }

    public static void Show(string title, string description)
    {
        EnsureExists().Present(title, description);
    }

    public static void Hide()
    {
        if (Instance != null)
            Instance.HideInternal();
    }

    private void Present(string title, string description)
    {
        if (tooltipRect == null) return;
        transform.SetAsLastSibling();
        titleText.text = PixelUIStyle.SanitizeAscii(title);
        bodyText.text = PixelUIStyle.SanitizeAscii(description);

        tooltipRect.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
        isVisible = true;
        UpdateTooltipPosition();
    }

    private void HideInternal()
    {
        isVisible = false;
        if (tooltipRect != null)
            tooltipRect.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (isVisible)
            UpdateTooltipPosition();
    }

    private void UpdateTooltipPosition()
    {
        if (tooltipRect == null) return;
        Vector2 mousePos = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        Vector2 offset = new Vector2(18f, -18f);
        Vector2 pos = mousePos + offset;

        float scale = tooltipRect.lossyScale.x > 0.01f ? tooltipRect.lossyScale.x : 1f;
        Vector2 pixelSize = tooltipRect.sizeDelta * scale;

        if (pos.x + pixelSize.x > Screen.width - 12f)
            pos.x = mousePos.x - pixelSize.x - 14f;
        if (pos.y - pixelSize.y < 12f)
            pos.y = mousePos.y + pixelSize.y + 14f;

        tooltipRect.position = pos;
    }
}

/// <summary>
/// Attachable hover/selection tooltip trigger for HUD widgets and Inventory slots.
/// </summary>
public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public string title;
    public string description;

    public void Configure(string tipTitle, string tipDesc)
    {
        title = tipTitle;
        description = tipDesc;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!string.IsNullOrEmpty(title))
            TooltipUI.Show(title, description);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        TooltipUI.Hide();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (!string.IsNullOrEmpty(title))
            TooltipUI.Show(title, description);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        TooltipUI.Hide();
    }

    private void OnDisable()
    {
        TooltipUI.Hide();
    }
}
