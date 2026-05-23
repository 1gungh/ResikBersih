using System.Collections;
using UnityEngine;

public class TrashSpotDialogueTrigger : MonoBehaviour
{
    public DialogueManager dialogue;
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
        playerMovementScript.enabled = false;

        dialogue.ShowDialogue(dialogText);

        while (!Input.GetKeyDown(KeyCode.Return))
        {
            yield return null;
        }

        dialogue.HideDialogue();

        playerMovementScript.enabled = true;

        // game dimulai di sini
        Debug.Log("Game dimulai!");
    }
}