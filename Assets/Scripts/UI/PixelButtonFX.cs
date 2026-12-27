using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tactile pixel-art button press, hover, and keyboard/gamepad focus micro-interaction.
/// Smoothly scales to 1.035x on hover/focus and shifts inner content down by 3px while pressed.
/// </summary>
public class PixelButtonFX : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler,
    IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    public float pressedOffsetY = -3f;
    public float hoverScale = 1.035f;

    private RectTransform selfRect;
    private RectTransform contentRect;
    private Vector2 restingOffsetMin;
    private Vector2 restingOffsetMax;
    private bool capturedRest;
    private bool isPressed;
    private bool isHoveredOrSelected;
    private Button cachedButton;

    private void Awake()
    {
        selfRect = transform as RectTransform;
        cachedButton = GetComponent<Button>();
        RefreshTargetLabel();
    }

    public void RefreshTargetLabel()
    {
        TMP_Text txt = GetComponentInChildren<TMP_Text>(true);
        if (txt != null)
            contentRect = txt.rectTransform;
        else if (transform.childCount > 0)
            contentRect = transform.GetChild(0) as RectTransform;

        if (contentRect != null)
        {
            restingOffsetMin = contentRect.offsetMin;
            restingOffsetMax = contentRect.offsetMax;
            capturedRest = true;
        }
    }

    private void Update()
    {
        if (selfRect == null) return;
        float target = (isHoveredOrSelected && (cachedButton == null || cachedButton.interactable)) ? hoverScale : 1f;
        Vector3 desired = new Vector3(target, target, 1f);
        if ((selfRect.localScale - desired).sqrMagnitude > 0.00001f)
            selfRect.localScale = Vector3.Lerp(selfRect.localScale, desired, Time.unscaledDeltaTime * 16f);
    }

    private void OnDisable()
    {
        isHoveredOrSelected = false;
        if (selfRect != null) selfRect.localScale = Vector3.one;
        RestoreRestingPosition();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHoveredOrSelected = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHoveredOrSelected = false;
        RestoreRestingPosition();
    }

    public void OnSelect(BaseEventData eventData)
    {
        isHoveredOrSelected = true;
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isHoveredOrSelected = false;
        RestoreRestingPosition();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (cachedButton != null && !cachedButton.interactable) return;
        if (!capturedRest) RefreshTargetLabel();
        if (contentRect == null || isPressed) return;

        isPressed = true;
        contentRect.offsetMin = restingOffsetMin + new Vector2(0f, pressedOffsetY);
        contentRect.offsetMax = restingOffsetMax + new Vector2(0f, pressedOffsetY);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        RestoreRestingPosition();
    }

    private void RestoreRestingPosition()
    {
        if (!isPressed) return;
        isPressed = false;
        if (contentRect != null && capturedRest)
        {
            contentRect.offsetMin = restingOffsetMin;
            contentRect.offsetMax = restingOffsetMax;
        }
    }
}
