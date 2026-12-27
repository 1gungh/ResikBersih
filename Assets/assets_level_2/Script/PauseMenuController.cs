using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the in-game pause menu panel, Esc toggle, restart level, and MainMenu navigation.
/// </summary>
public class PauseMenuController : MonoBehaviour
{
    [Header("UI Panels")]
    [Tooltip("Masukkan GameObject Panel Pause Menu di sini")]
    public GameObject pauseMenuPanel;

    public static bool isGamePaused = false;

    private void Start()
    {
        if (pauseMenuPanel == null)
        {
            GameObject found = GameObject.Find("PauseMenu");
            if (found != null) pauseMenuPanel = found;
        }

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        PauseController.SetMenuPause(false);
        isGamePaused = false;
    }

    private void Update()
    {
        bool escPressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                          || Input.GetKeyDown(KeyCode.Escape);

        if (escPressed)
        {
            if (GameManager.IsGameEnded) return;

            if (isGamePaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        if (GameManager.IsGameEnded) return;
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
            PauseController.SetMenuPause(true);
            isGamePaused = true;
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayUIClick();
        }
    }

    public void ResumeGame()
    {
        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);

        PauseController.SetMenuPause(false);
        isGamePaused = false;
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }

    public void RestartLevel()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        PauseController.ResetAll();
        isGamePaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        PauseController.ResetAll();
        isGamePaused = false;
        SceneManager.LoadScene("MainMenu");
    }

    public void ToggleMute()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ToggleMute();
    }

    public void QuitGame()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
        Debug.Log("Keluar dari game...");
        Application.Quit();
    }
}
