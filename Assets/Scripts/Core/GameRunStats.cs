using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tracks campaign run performance metrics (trash cleaned, slimes purified, dodges, hits taken, and rank).
/// Resets cleanly upon returning to MainMenu or Splash screen.
/// </summary>
public static class GameRunStats
{
    public static int TrashCleaned { get; private set; }
    public static int SlimesPurified { get; private set; }
    public static int DodgesExecuted { get; private set; }
    public static int HitsTaken { get; private set; }
    public static float TotalElapsedSeconds { get; private set; }

    private static float levelStartRealtime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string name = scene.name;
        if (name == "MainMenu" || name == "splash_screen")
        {
            ResetCampaign();
        }
        else
        {
            levelStartRealtime = Time.realtimeSinceStartup;
        }
    }

    public static void ResetCampaign()
    {
        TrashCleaned = 0;
        SlimesPurified = 0;
        DodgesExecuted = 0;
        HitsTaken = 0;
        TotalElapsedSeconds = 0f;
        levelStartRealtime = Time.realtimeSinceStartup;
    }

    public static void RecordTrashCleaned() => TrashCleaned++;
    public static void RecordSlimePurified() => SlimesPurified++;
    public static void RecordDodge() => DodgesExecuted++;
    public static void RecordHitTaken() => HitsTaken++;

    public static void CommitLevelElapsedTime()
    {
        if (levelStartRealtime > 0f)
        {
            TotalElapsedSeconds += Mathf.Max(0f, Time.realtimeSinceStartup - levelStartRealtime);
            levelStartRealtime = Time.realtimeSinceStartup;
        }
    }

    public static string ComputeEcoRank()
    {
        if (HitsTaken == 0 && DodgesExecuted >= 3) return "S+ (Legenda Resik)";
        if (HitsTaken <= 2) return "S (Pahlawan Eko)";
        if (HitsTaken <= 5) return "A (Pejuang Bersih)";
        if (HitsTaken <= 9) return "B (Relawan Tangguh)";
        return "C (Relawan Kampung)";
    }
}
