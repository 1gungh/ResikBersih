using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central per-level game state manager handling win/lose panels, next-level flow,
/// runtime pixel-art plaque construction, and Final Boss campaign performance summary.
/// </summary>
public class GameManager : MonoBehaviour
{
    private static GameManager instance;
    public static GameManager Instance => instance == null ? null : instance;
    public static bool IsGameEnded { get; private set; }

    [Header("Panels")]
    public GameObject losePanel;
    public GameObject winPanel;

    [Header("Scene Flow")]
    public string nextSceneName = "";

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        IsGameEnded = false;
    }

    private void Start()
    {
        GameHUD.EnsureExists();
        GameAudioManager.EnsureInstance();

        if (losePanel == null)
            losePanel = SceneLookup.FindObjectByName("LosePanel");

        if (winPanel == null)
        {
            winPanel = SceneLookup.FindObjectByName("WiningPanel");
            if (winPanel == null)
                winPanel = SceneLookup.FindObjectByName("WinPanel");
        }

        if (losePanel != null)
        {
            SceneUIRestyler.RestyleResultPanel(losePanel, isVictory: false);
            losePanel.SetActive(false);
        }

        if (winPanel != null)
        {
            SceneUIRestyler.RestyleResultPanel(winPanel, isVictory: true);
            winPanel.SetActive(false);
        }

        if (string.IsNullOrEmpty(nextSceneName))
        {
            string active = SceneManager.GetActiveScene().name;
            if (active == "Village (Level1)") nextSceneName = "Level2";
            else if (active == "Level2") nextSceneName = "FinalBoss";
            else nextSceneName = "MainMenu";
        }
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            IsGameEnded = false;
        }
    }

    public void LoseGame()
    {
        if (IsGameEnded) return;
        IsGameEnded = true;
        GameRunStats.CommitLevelElapsedTime();
        PauseController.SetDialoguePause(false);
        PauseController.SetMenuPause(true);

        if (losePanel == null)
            losePanel = SceneLookup.FindObjectByName("LosePanel");
        if (losePanel == null)
            losePanel = CreateRuntimeResultContainer("LosePanel");

        if (losePanel != null)
        {
            SceneUIRestyler.RestyleResultPanel(losePanel, isVictory: false);
            losePanel.transform.SetAsLastSibling();
            losePanel.SetActive(true);
        }

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayLose();
    }

    public void WinGame()
    {
        if (IsGameEnded) return;
        IsGameEnded = true;
        GameRunStats.CommitLevelElapsedTime();
        PauseController.SetDialoguePause(false);
        PauseController.SetMenuPause(true);

        if (winPanel == null)
        {
            winPanel = SceneLookup.FindObjectByName("WiningPanel");
            if (winPanel == null)
                winPanel = SceneLookup.FindObjectByName("WinPanel");
        }
        if (winPanel == null)
            winPanel = CreateRuntimeResultContainer("WiningPanel");

        if (winPanel != null)
        {
            SceneUIRestyler.RestyleResultPanel(winPanel, isVictory: true);
            winPanel.transform.SetAsLastSibling();
            winPanel.SetActive(true);
        }

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayVictory();
    }

    private GameObject CreateRuntimeResultContainer(string objName)
    {
        Canvas canvas = GameHUD.FindOrCreateOverlayCanvas();
        GameObject panel = new GameObject(objName, typeof(RectTransform));
        panel.transform.SetParent(canvas.transform, false);
        panel.SetActive(false);
        return panel;
    }

    public void RetryLevel()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        PauseController.ResetAll();
        IsGameEnded = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadNextLevel()
    {
        GameRunStats.CommitLevelElapsedTime();
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        PauseController.ResetAll();
        IsGameEnded = false;
        string target = string.IsNullOrEmpty(nextSceneName) ? "MainMenu" : nextSceneName;
        SceneManager.LoadScene(target);
    }

    public void LoadMainMenu()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        PauseController.ResetAll();
        IsGameEnded = false;
        SceneManager.LoadScene("MainMenu");
    }
}
