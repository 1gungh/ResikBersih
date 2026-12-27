using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Authentic indie pixel-art cinematic letterbox chapter reveal & Enter-the-Gungeon Boss Title Splash.
/// Non-blocking so gameplay flows naturally without web-style modal popups; fades out automatically or on key press.
/// </summary>
public class StoryOverlayUI : MonoBehaviour
{
    private static StoryOverlayUI instance;
    public static StoryOverlayUI Instance => instance == null ? null : instance;

    private GameObject panelRoot;
    private RectTransform topBarRect;
    private RectTransform bottomBarRect;
    private CanvasGroup centerGroup;
    private TMP_Text tagText;
    private TMP_Text titleText;
    private TMP_Text subtitleText;

    private bool isShowing;
    private Coroutine activeRoutine;

    public static void ShowChapterBriefingForScene(string sceneName)
    {
        if (!StoryDatabase.TryGetChapterIntro(sceneName, out StoryChapterData data))
            return;

        EnsureExists().PresentBanner(data, holdSeconds: 2.5f);
    }

    public static void ShowBossIntroBanner(string bossName, string subtitle)
    {
        StoryChapterData data = new StoryChapterData(
            "ANCAMAN UTAMA TPA",
            bossName.ToUpperInvariant(),
            subtitle,
            PixelUIStyle.CrimsonBright
        );
        EnsureExists().PresentBanner(data, holdSeconds: 2.7f);
    }

    public static StoryOverlayUI EnsureExists()
    {
        if (Instance != null) return Instance;

        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        GameObject obj = new GameObject("StoryOverlayUI");
        obj.transform.SetParent(canvas.transform, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance = obj.AddComponent<StoryOverlayUI>();
        instance.BuildUI(obj.transform);
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void BuildUI(Transform parent)
    {
        panelRoot = new GameObject("CinematicBannerRoot");
        panelRoot.transform.SetParent(parent, false);
        RectTransform rootRt = panelRoot.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Top & Bottom Cinema Letterbox Bars (non-raycast so player can already move freely)
        topBarRect = CreateLetterboxBar(panelRoot.transform, "TopCinemaBar", isTop: true);
        bottomBarRect = CreateLetterboxBar(panelRoot.transform, "BottomCinemaBar", isTop: false);

        // Center Title Composition (upper-center so player character in center remains clearly visible)
        GameObject centerBanner = new GameObject("TitlePlaqueGroup");
        centerBanner.transform.SetParent(panelRoot.transform, false);
        RectTransform crt = centerBanner.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.72f);
        crt.anchorMax = new Vector2(0.5f, 0.72f);
        crt.pivot = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(920f, 210f);
        centerGroup = centerBanner.AddComponent<CanvasGroup>();
        centerGroup.blocksRaycasts = false;
        centerGroup.interactable = false;

        // Soft dark backdrop plaque behind title text for high contrast over bright tilemaps
        GameObject backdrop = PixelUIStyle.CreateSlicedPanel(
            centerBanner.transform,
            "BannerBackdrop",
            "ui_panel_dark",
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(820f, 186f),
            PixelUIStyle.Scale3X,
            raycastTarget: false
        );
        Image backdropImg = backdrop.GetComponent<Image>();
        if (backdropImg != null)
            backdropImg.color = new Color(1f, 1f, 1f, 0.94f);

        tagText = PixelUIStyle.CreatePixelLabel(backdrop.transform, "ChapterTag", "", 18f, PixelUIStyle.BrassGold);
        tagText.rectTransform.anchorMin = new Vector2(0f, 1f);
        tagText.rectTransform.anchorMax = new Vector2(1f, 1f);
        tagText.rectTransform.pivot = new Vector2(0.5f, 1f);
        tagText.rectTransform.anchoredPosition = new Vector2(0f, -18f);
        tagText.rectTransform.sizeDelta = new Vector2(-40f, 28f);

        titleText = PixelUIStyle.CreatePixelLabel(backdrop.transform, "ChapterTitle", "", 48f, PixelUIStyle.CreamWhite);
        PixelUIStyle.ApplyDisplayTitle(titleText, 48f, PixelUIStyle.CreamWhite, darkShadow: true);
        titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
        titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
        titleText.rectTransform.anchoredPosition = new Vector2(0f, -46f);
        titleText.rectTransform.sizeDelta = new Vector2(-40f, 54f);

        GameObject divider = PixelUIStyle.CreateDivider(backdrop.transform, "TitleDivider", 256f, 20f);
        RectTransform drt = divider.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.5f, 1f);
        drt.anchorMax = new Vector2(0.5f, 1f);
        drt.pivot = new Vector2(0.5f, 1f);
        drt.anchoredPosition = new Vector2(0f, -104f);

        subtitleText = PixelUIStyle.CreatePixelLabel(backdrop.transform, "ChapterSubtitle", "", 18f, PixelUIStyle.SoftBone);
        PixelUIStyle.ApplyBodyText(subtitleText, 18f, PixelUIStyle.SoftBone, onDarkBackground: true);
        subtitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
        subtitleText.rectTransform.anchorMax = new Vector2(1f, 0f);
        subtitleText.rectTransform.pivot = new Vector2(0.5f, 0f);
        subtitleText.rectTransform.anchoredPosition = new Vector2(0f, 16f);
        subtitleText.rectTransform.sizeDelta = new Vector2(-56f, 44f);

        panelRoot.SetActive(false);
    }

    private RectTransform CreateLetterboxBar(Transform parent, string name, bool isTop)
    {
        GameObject bar = new GameObject(name);
        bar.transform.SetParent(parent, false);
        RectTransform rt = bar.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, 64f);

        Image img = bar.AddComponent<Image>();
        img.color = new Color32(14, 10, 10, 242);
        img.raycastTarget = false;

        // Brass trim rule along inner edge
        GameObject trim = new GameObject("BrassRule");
        trim.transform.SetParent(bar.transform, false);
        RectTransform trt = trim.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, isTop ? 0f : 1f);
        trt.anchorMax = new Vector2(1f, isTop ? 0f : 1f);
        trt.pivot = new Vector2(0.5f, isTop ? 0f : 1f);
        trt.sizeDelta = new Vector2(0f, 3f);
        Image trimImg = trim.AddComponent<Image>();
        trimImg.color = new Color32(158, 118, 56, 220);
        trimImg.raycastTarget = false;

        return rt;
    }

    private void PresentBanner(StoryChapterData data, float holdSeconds)
    {
        if (activeRoutine != null) StopCoroutine(activeRoutine);

        tagText.text = PixelUIStyle.SanitizeAscii(data.ChapterTag);
        tagText.color = data.AccentColor;
        titleText.text = PixelUIStyle.SanitizeAscii(data.Title);
        subtitleText.text = PixelUIStyle.SanitizeAscii(data.Synopsis);

        panelRoot.transform.SetAsLastSibling();
        panelRoot.SetActive(true);
        isShowing = true;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayChapterBanner();

        activeRoutine = StartCoroutine(AnimateBannerRoutine(holdSeconds));
    }

    private IEnumerator AnimateBannerRoutine(float holdSeconds)
    {
        const float barHeight = 64f;
        const float enterDuration = 0.28f;
        const float exitDuration = 0.35f;

        float t = 0f;
        while (t < enterDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / enterDuration));
            centerGroup.alpha = k;
            topBarRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(barHeight, 0f, k));
            bottomBarRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-barHeight, 0f, k));
            yield return null;
        }

        centerGroup.alpha = 1f;
        topBarRect.anchoredPosition = Vector2.zero;
        bottomBarRect.anchoredPosition = Vector2.zero;

        float elapsed = 0f;
        while (elapsed < holdSeconds && isShowing)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        t = 0f;
        while (t < exitDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / exitDuration));
            centerGroup.alpha = 1f - k;
            topBarRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, barHeight, k));
            bottomBarRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(0f, -barHeight, k));
            yield return null;
        }

        isShowing = false;
        if (panelRoot != null) panelRoot.SetActive(false);
        activeRoutine = null;
    }

    private void Update()
    {
        if (!isShowing) return;

        // Immediately hide if player opens dialogue or presses Space/Enter/Escape
        if (PauseController.IsGamePaused)
        {
            DismissImmediate();
            return;
        }

        bool skip =
            (Keyboard.current != null &&
             (Keyboard.current.spaceKey.wasPressedThisFrame ||
              Keyboard.current.enterKey.wasPressedThisFrame)) ||
            Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return);

        if (skip)
            DismissImmediate();
    }

    public void DismissImmediate()
    {
        if (!isShowing) return;
        isShowing = false;
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }
        if (panelRoot != null) panelRoot.SetActive(false);
    }
}
