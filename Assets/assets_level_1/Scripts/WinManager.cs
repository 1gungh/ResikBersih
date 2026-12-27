using UnityEngine;

/// <summary>
/// Shows the victory panel cleanly and pauses gameplay safely via PauseController.
/// </summary>
public class WinManager : MonoBehaviour
{
    public GameObject winningPanel;

    private void Start()
    {
        if (winningPanel != null)
            winningPanel.SetActive(false);
    }

    public void ShowWinPanel()
    {
        if (winningPanel != null)
            winningPanel.SetActive(true);
        PauseController.SetMenuPause(true);
    }
}
