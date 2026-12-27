using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Smooth unscaled fade + subtle scale-in transition for UI modal panels,
/// plus automatic first-button selection so Keyboard & Gamepad navigation works out of the box.
/// </summary>
public class UIPanelAnimator : MonoBehaviour
{
    public RectTransform animatedCard;
    public float duration = 0.16f;

    private CanvasGroup canvasGroup;
    private Coroutine animRoutine;

    private void Awake()
    {
        canvasGroup = gameObject.GetOrAddComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (canvasGroup == null)
            canvasGroup = gameObject.GetOrAddComponent<CanvasGroup>();

        if (animRoutine != null)
            StopCoroutine(animRoutine);
        animRoutine = StartCoroutine(AnimateOpenRoutine());

        SelectDefaultButton();
    }

    private void SelectDefaultButton()
    {
        if (EventSystem.current == null) return;

        Button[] buttons = GetComponentsInChildren<Button>(false);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].interactable)
            {
                EventSystem.current.SetSelectedGameObject(buttons[i].gameObject);
                break;
            }
        }
    }

    private IEnumerator AnimateOpenRoutine()
    {
        canvasGroup.alpha = 0f;
        Transform target = animatedCard != null ? animatedCard : transform;
        bool scaleTarget = animatedCard != null;
        if (scaleTarget)
            target.localScale = Vector3.one * 0.94f;

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            canvasGroup.alpha = k;
            if (scaleTarget)
                target.localScale = Vector3.Lerp(Vector3.one * 0.94f, Vector3.one, k);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        if (scaleTarget)
            target.localScale = Vector3.one;
        animRoutine = null;
    }
}
