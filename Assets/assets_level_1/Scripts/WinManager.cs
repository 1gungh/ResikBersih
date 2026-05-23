using UnityEngine;

public class WinManager : MonoBehaviour
{
    public GameObject winningPanel;

    void Start()
    {
        winningPanel.SetActive(false);
    }

    public void ShowWinPanel()
    {
        winningPanel.SetActive(true);
        Time.timeScale = 0f; // pause game
    }
}