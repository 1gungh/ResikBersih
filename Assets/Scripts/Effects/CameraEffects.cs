using System.Collections;
using UnityEngine;

/// <summary>
/// Provides Enter-the-Gungeon style camera punch (screen shake and subtle hitstop)
/// without fighting CinemachineBrain updates.
/// </summary>
public class CameraEffects : MonoBehaviour
{
    public static CameraEffects Instance { get; private set; }

    private const string ShakePrefKey = "ResikBersih_ShakeMode";
    private static int shakeMode = -1; // 0 = Penuh (100%), 1 = Lembut (50%), 2 = Mati (0%)

    private float shakeIntensity;
    private float shakeTimer;
    private Vector3 appliedOffset;
    private bool hitstopActive;

    public static CameraEffects EnsureOnMainCamera()
    {
        if (Instance != null) return Instance;
        Camera cam = Camera.main;
        if (cam == null) return null;

        Instance = cam.GetComponent<CameraEffects>();
        if (Instance == null)
            Instance = cam.gameObject.AddComponent<CameraEffects>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static float GetShakeMultiplier()
    {
        if (shakeMode < 0)
            shakeMode = PlayerPrefs.GetInt(ShakePrefKey, 0);
        if (shakeMode == 1) return 0.5f;
        if (shakeMode == 2) return 0f;
        return 1f;
    }

    public static void CycleShakeIntensity()
    {
        if (shakeMode < 0)
            shakeMode = PlayerPrefs.GetInt(ShakePrefKey, 0);
        shakeMode = (shakeMode + 1) % 3;
        PlayerPrefs.SetInt(ShakePrefKey, shakeMode);
        PlayerPrefs.Save();
    }

    public static string GetShakeModeLabel()
    {
        if (shakeMode < 0)
            shakeMode = PlayerPrefs.GetInt(ShakePrefKey, 0);
        if (shakeMode == 1) return "Lembut (50%)";
        if (shakeMode == 2) return "Mati (0%)";
        return "Penuh (100%)";
    }

    public static void Shake(float intensity, float duration)
    {
        float mult = GetShakeMultiplier();
        if (mult <= 0.001f) return;
        CameraEffects fx = EnsureOnMainCamera();
        if (fx == null) return;
        fx.shakeIntensity = Mathf.Max(fx.shakeIntensity, intensity * mult);
        fx.shakeTimer = Mathf.Max(fx.shakeTimer, duration);
    }

    public static void Hitstop(float duration)
    {
        CameraEffects fx = EnsureOnMainCamera();
        if (fx == null || fx.hitstopActive || PauseController.IsGamePaused) return;
        fx.StartCoroutine(fx.HitstopRoutine(Mathf.Clamp(duration, 0.015f, 0.08f)));
    }

    private IEnumerator HitstopRoutine(float duration)
    {
        hitstopActive = true;
        Time.timeScale = 0.08f;
        yield return new WaitForSecondsRealtime(duration);
        hitstopActive = false;
        if (!PauseController.IsGamePaused)
            Time.timeScale = 1f;
    }

    private void OnPreCull()
    {
        // Apply shake offset cleanly right before rendering, after CinemachineBrain updates
        if (shakeTimer > 0f && !PauseController.IsGamePaused)
        {
            appliedOffset = (Vector3)(Random.insideUnitCircle * shakeIntensity);
            transform.position += appliedOffset;
        }
        else
        {
            appliedOffset = Vector3.zero;
        }
    }

    private void OnPostRender()
    {
        // Restore camera transform after render so Cinemachine tracks clean world coordinates
        if (appliedOffset != Vector3.zero)
        {
            transform.position -= appliedOffset;
            appliedOffset = Vector3.zero;
        }
    }

    private void Update()
    {
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            shakeIntensity = Mathf.Lerp(shakeIntensity, 0f, Time.unscaledDeltaTime * 10f);
            if (shakeTimer <= 0f)
            {
                shakeTimer = 0f;
                shakeIntensity = 0f;
            }
        }
    }
}
