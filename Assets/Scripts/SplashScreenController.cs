using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controls the animated splash screen before transitioning cleanly to MainMenu.
/// </summary>
public class SplashScreenController : MonoBehaviour
{
    public CanvasGroup logoGroup;
    public string nextSceneName = "MainMenu";
    public float fadeInDuration = 0.7f;
    public float holdDuration = 1.4f;
    public float fadeOutDuration = 0.5f;

    private bool skipped = false;

    private IEnumerator Start()
    {
        PauseController.ResetAll();
        GameAudioManager.EnsureInstance().PlaySplashChime();

        if (logoGroup != null)
        {
            logoGroup.alpha = 0f;
            float t = 0f;
            while (t < fadeInDuration && !skipped)
            {
                t += Time.unscaledDeltaTime;
                logoGroup.alpha = Mathf.Clamp01(t / fadeInDuration);
                yield return null;
            }
            logoGroup.alpha = 1f;
        }

        float hold = 0f;
        while (hold < holdDuration && !skipped)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        if (logoGroup != null && !skipped)
        {
            float t = 0f;
            while (t < fadeOutDuration && !skipped)
            {
                t += Time.unscaledDeltaTime;
                logoGroup.alpha = 1f - Mathf.Clamp01(t / fadeOutDuration);
                yield return null;
            }
            logoGroup.alpha = 0f;
        }

        LoadNext();
    }

    private void Update()
    {
        if (skipped) return;
        bool mouseClick = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool keySkip = Keyboard.current != null &&
            (Keyboard.current.spaceKey.wasPressedThisFrame ||
             Keyboard.current.enterKey.wasPressedThisFrame ||
             Keyboard.current.escapeKey.wasPressedThisFrame);

        if (mouseClick || keySkip)
        {
            skipped = true;
            LoadNext();
        }
    }

    private void LoadNext()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
