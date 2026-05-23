using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TrashSpotDialogueTrigger : MonoBehaviour
{
    public DialogueManager dialogue;

    [TextArea]
    public string dialogText = "Waduh saya adalah Mpruy, harus menolong!";

    public MonoBehaviour playerMovementScript;

    private bool hasTriggered = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasTriggered) return;

        if (other.CompareTag("Player"))
        {
            hasTriggered = true;
            StartCoroutine(PlayDialog());
        }
    }

    IEnumerator PlayDialog()
    {
        // player gabisa gerak dulu
        playerMovementScript.enabled = false;

        // munculin dialog
        dialogue.ShowDialogue(dialogText);

        // tunggu enter
        while (!Input.GetKeyDown(KeyCode.Return))
        {
            yield return null;
        }

        // ilangin dialog
        dialogue.HideDialogue();

        // pindah ke scene Level1
        SceneManager.LoadScene("Level1");
    }
}