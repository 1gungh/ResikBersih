using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("UI Panels")]
    [Tooltip("Masukkan GameObject Panel Petunjuk (Help) di sini")]
    public GameObject helpPanel;
    
    [Tooltip("Masukkan GameObject Panel Tentang Kami (About Us) di sini")]
    public GameObject aboutPanel;

    private void Start()
    {
        if (helpPanel != null) helpPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(false);
    }

    public void PlayGame()
    {
        SceneManager.LoadScene("Village (Level1)");
    }

    public void ToggleHelp()
    {
        if (helpPanel != null)
        {
            if (aboutPanel != null && aboutPanel.activeSelf)
            {
                aboutPanel.SetActive(false);
            }

            helpPanel.SetActive(!helpPanel.activeSelf);
        }
    }

    public void ToggleAbout()
    {
        if (aboutPanel != null)
        {
            if (helpPanel != null && helpPanel.activeSelf)
            {
                helpPanel.SetActive(false);
            }

            aboutPanel.SetActive(!aboutPanel.activeSelf);
        }
    }

    public void CloseAllPanels()
    {
        if (helpPanel != null) helpPanel.SetActive(false);
        if (aboutPanel != null) aboutPanel.SetActive(false);
    }

    public void QuitGame()
    {
        Debug.Log("Game ditutup!"); 
        Application.Quit(); 
    }
}