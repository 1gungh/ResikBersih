using System.Collections;
using TMPro;
using UnityEngine;

public class DialogueManager : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text dialogueText;

    public bool isShowing;

    public float typingSpeed = 0.03f;

    Coroutine typingCoroutine;

    public void ShowDialogue(string text)
    {
        panel.SetActive(true);
        isShowing = true;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
        }

        typingCoroutine = StartCoroutine(TypeText(text));
    }

    IEnumerator TypeText(string text)
    {
        dialogueText.text = "";

        foreach (char letter in text.ToCharArray())
        {
            dialogueText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }
    }

    public void HideDialogue()
    {
        panel.SetActive(false);
        isShowing = false;
    }
}