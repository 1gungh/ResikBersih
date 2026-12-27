using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Unified pause state manager so Dialogue and Pause Menu never clobber each other's Time.timeScale.
/// </summary>
public class PauseController : MonoBehaviour
{
    public static bool IsDialoguePaused { get; private set; }
    public static bool IsMenuPaused { get; private set; }
    public static bool IsGamePaused => IsDialoguePaused || IsMenuPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResetAll();
    }

    public static void SetDialoguePause(bool pause)
    {
        IsDialoguePaused = pause;
        ApplyTimeScale();
    }

    public static void SetMenuPause(bool pause)
    {
        IsMenuPaused = pause;
        ApplyTimeScale();
    }

    public static void SetPause(bool pause)
    {
        SetDialoguePause(pause);
    }

    public static void ResetAll()
    {
        IsDialoguePaused = false;
        IsMenuPaused = false;
        Time.timeScale = 1f;
    }

    private static void ApplyTimeScale()
    {
        Time.timeScale = IsGamePaused ? 0f : 1f;
    }
}
