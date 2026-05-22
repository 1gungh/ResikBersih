using UnityEngine;

public class PauseController : MonoBehaviour
{
    public static bool IsGamePaused;

    public static void SetPause(bool pause)
    {
        IsGamePaused = pause;

        if (pause)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }
}