using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public GameObject losePanel;

    public void LoseGame()
    {
        losePanel.SetActive(true);

        StartCoroutine(BackToMenu());
    }

    IEnumerator BackToMenu()
    {
        yield return new WaitForSeconds(3f);

        SceneManager.LoadScene("Menu");
    }
}