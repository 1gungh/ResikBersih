using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Automatically equips all scenes with handcrafted pixel-art UI restyling, and gameplay scenes with
/// Gungeon combat abilities (DodgeRoll, EcoBlaster), CameraEffects, AtmosphereController, GameHUD, and StoryOverlayUI.
/// </summary>
public static class PlayerCombatBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InitializeAfterSceneLoad()
    {
        ApplyToActiveScene();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyToActiveScene();
    }

    public static void ApplyToActiveScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName == "MainMenu" || sceneName == "splash_screen")
        {
            SceneUIRestyler.ApplyToActiveScene();
            return;
        }

        CameraEffects.EnsureOnMainCamera();
        Level2MapBuilder.EnsureBuiltForActiveScene();
        MapBoundaryLock.EnsureForActiveScene();
        Chapter1MonsterSpawner.EnsureForActiveScene();
        GameHUD.EnsureExists();
        SceneUIRestyler.ApplyToActiveScene();
        AtmosphereController.EnsureExists();

        Transform playerTransform = SceneLookup.FindPlayerTransform();
        if (playerTransform != null)
        {
            GameObject player = playerTransform.gameObject;
            if (player.GetComponent<DodgeRollController>() == null)
                player.AddComponent<DodgeRollController>();
            if (player.GetComponent<EcoBlaster>() == null)
                player.AddComponent<EcoBlaster>();
        }

        StoryOverlayUI.ShowChapterBriefingForScene(sceneName);
    }
}
