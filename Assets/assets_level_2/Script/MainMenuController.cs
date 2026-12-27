using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main menu navigation controller with UI click SFX and audio toggle support.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("UI Panels")]
    [Tooltip("Masukkan GameObject Panel Petunjuk (Help) di sini")]
    public GameObject helpPanel;

    [Tooltip("Masukkan GameObject Panel Tentang Kami (About Us) di sini")]
    public GameObject aboutPanel;

    private void Start()
    {
        PauseController.ResetAll();
        GameAudioManager.EnsureInstance();

        if (helpPanel != null) helpPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(false);
    }

    public void PlayGame()
    {
        PlayClick();
        SceneManager.LoadScene("Village (Level1)");
    }

    public void PlayScene(string sceneName)
    {
        PlayClick();
        if (!string.IsNullOrEmpty(sceneName))
            SceneManager.LoadScene(sceneName);
    }

    public void ToggleHelp()
    {
        PlayClick();
        if (helpPanel != null)
        {
            if (aboutPanel != null && aboutPanel.activeSelf)
                aboutPanel.SetActive(false);

            helpPanel.SetActive(!helpPanel.activeSelf);
        }
    }

    public void ToggleAbout()
    {
        PlayClick();
        if (aboutPanel != null)
        {
            if (helpPanel != null && helpPanel.activeSelf)
                helpPanel.SetActive(false);

            aboutPanel.SetActive(!aboutPanel.activeSelf);
        }
    }

    public void CloseAllPanels()
    {
        PlayClick();
        if (helpPanel != null) helpPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(false);
    }

    public void ToggleMute()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.ToggleMute();
    }

    public void QuitGame()
    {
        PlayClick();
        Debug.Log("Game ditutup!");
        Application.Quit();
    }

    private void PlayClick()
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayUIClick();
    }
}
