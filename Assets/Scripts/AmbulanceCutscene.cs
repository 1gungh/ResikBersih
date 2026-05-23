using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

public class AmbulanceCutscene : MonoBehaviour
{
    public Transform ambulance;
    public Transform stopPoint;
    public float speed = 2f;

    public DialogueManager dialogue;

    public CinemachineCamera vcam;
    public Transform cameraLookUp;
    public Transform character;

    [Header("Player Control")]
    public MonoBehaviour playerMovementScript;

    IEnumerator Start()
    {
        // matikan kontrol player dari awal cutscene
        playerMovementScript.enabled = false;

        while (Vector2.Distance(ambulance.position, stopPoint.position) > 0.1f)
        {
            ambulance.position = Vector2.MoveTowards(
                ambulance.position,
                stopPoint.position,
                speed * Time.deltaTime
            );

            yield return null;
        }

        dialogue.ShowDialogue("Waduh ini jalan masuknya gimana mpruy?");

        while (!Input.GetKeyDown(KeyCode.Return))
            yield return null;

        dialogue.HideDialogue();

        vcam.Target.TrackingTarget = cameraLookUp;

        yield return new WaitForSeconds(2f);

        dialogue.ShowDialogue("Tolongg mpruyy");

        while (!Input.GetKeyDown(KeyCode.Return))
            yield return null;

        dialogue.HideDialogue();

        vcam.Target.TrackingTarget = character;

        yield return new WaitForSeconds(1.5f);

        dialogue.ShowDialogue("Wadidaw siapa tuh minta tolong, harus kesana nih gue sang Mpruy!");

        while (!Input.GetKeyDown(KeyCode.Return))
            yield return null;

        dialogue.HideDialogue();

        // setelah dialog terakhir diskip, player baru bisa jalan
        playerMovementScript.enabled = true;
    }
}