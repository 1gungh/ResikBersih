using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// Interactive NPC quest giver with portrait dialogue, typing blip SFX, floating [!] indicator,
/// progress-aware reminder dialogues, and safe pause control.
/// </summary>
public class QuestNpc : MonoBehaviour, IInteractable
{
    public NPCDialogue dialogueData;
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public TMP_Text nameText;
    public Image portraitImage;

    [Header("Systems")]
    [FormerlySerializedAs("trashSpawner")]
    public TrashSpawner trashSpawner;

    private int dialogueIndex;
    private bool isTyping;
    private bool isDialogueActive;
    private bool playerNearby;
    private bool hasStartedQuest;
    private bool isReminderDialogue;
    private string[] activeLines;

    private GameObject markerObj;
    private QuestManager questManager;

    private void Start()
    {
        questManager = FindFirstObjectByType<QuestManager>();
        if (trashSpawner == null) trashSpawner = FindFirstObjectByType<TrashSpawner>();

        if (dialoguePanel == null)
            dialoguePanel = SceneLookup.FindObjectByName("DialoguePanel");

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        CreateQuestMarker();
    }

    private void CreateQuestMarker()
    {
        Sprite markerSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_quest_marker", 16f);
        if (markerSprite == null) return;

        markerObj = new GameObject("QuestMarker");
        markerObj.transform.SetParent(transform, false);
        markerObj.transform.localPosition = new Vector3(0f, 1.05f, 0f);
        markerObj.transform.localScale = Vector3.one * 0.85f;

        SpriteRenderer sr = markerObj.AddComponent<SpriteRenderer>();
        sr.sprite = markerSprite;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 20;

        FloatingBob bob = markerObj.AddComponent<FloatingBob>();
        bob.amplitude = 0.1f;
        bob.frequency = 3.2f;
    }

    public bool CanInteract() => !isDialogueActive && !PauseMenuController.isGamePaused;

    public void Interact()
    {
        if (PauseMenuController.isGamePaused || GameManager.IsGameEnded) return;

        if (isDialogueActive)
            NextLine();
        else
            StartDialogue();
    }

    private void StartDialogue()
    {
        if (dialoguePanel == null || dialogueText == null) return;

        isDialogueActive = true;
        dialogueIndex = 0;

        string npcTitle = dialogueData != null && !string.IsNullOrEmpty(dialogueData.npcName)
            ? dialogueData.npcName
            : "Warga Sekitar";
        if (nameText != null) nameText.SetText(PixelUIStyle.SanitizeAscii(npcTitle));

        if (portraitImage != null && dialogueData != null && dialogueData.npcPortrait != null)
            portraitImage.sprite = dialogueData.npcPortrait;

        activeLines = SelectDialogueLines(out isReminderDialogue);

        dialoguePanel.transform.SetAsLastSibling();
        dialoguePanel.SetActive(true);
        PauseController.SetDialoguePause(true);
        GameAudioManager.Instance?.PlayUIClick();

        StartCoroutine(TypeLineRoutine());
    }

    private string[] SelectDialogueLines(out bool reminder)
    {
        if (!hasStartedQuest && dialogueData != null && dialogueData.dialogueLines != null && dialogueData.dialogueLines.Length > 0)
        {
            reminder = false;
            return dialogueData.dialogueLines;
        }

        reminder = true;
        if (questManager != null && questManager.IsQuestCompleted())
            return new[] { "Kerja bagus, Bima! Area ini sudah bersih. Segera masuk ke Portal hijau untuk melanjutkan misi!" };

        if (questManager != null)
        {
            int remaining = Mathf.Max(0, questManager.GetTotalTrash() - questManager.GetCollectedTrash());
            return new[] { $"Ayo semangat, Bima! Masih tersisa {remaining} sampah lagi. Tembak monster [Klik Kiri] & gunakan Dodge Roll [Spasi]!" };
        }

        return new[] { "Tolong bantu bersihkan seluruh sampah di area ini ya!" };
    }

    private void NextLine()
    {
        if (activeLines == null || activeLines.Length == 0)
        {
            EndDialogue();
            return;
        }

        if (isTyping)
        {
            StopAllCoroutines();
            dialogueText.SetText(PixelUIStyle.SanitizeAscii(activeLines[Mathf.Clamp(dialogueIndex, 0, activeLines.Length - 1)]));
            isTyping = false;
        }
        else if (++dialogueIndex < activeLines.Length)
        {
            StartCoroutine(TypeLineRoutine());
        }
        else
        {
            EndDialogue();
        }
    }

    private IEnumerator TypeLineRoutine()
    {
        isTyping = true;
        dialogueText.SetText("");

        string line = PixelUIStyle.SanitizeAscii(activeLines[dialogueIndex]);
        float speed = dialogueData != null ? Mathf.Max(0.008f, dialogueData.typingSpeed) : 0.02f;
        int charCounter = 0;

        foreach (char letter in line)
        {
            dialogueText.text += letter;
            if (charCounter % 3 == 0 && !char.IsWhiteSpace(letter))
            {
                if (dialogueData != null && dialogueData.voiceSound != null && GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlaySFX(dialogueData.voiceSound, 0.32f, dialogueData.voicePitch);
                else
                    GameAudioManager.Instance?.PlayDialogueBlip();
            }
            charCounter++;
            yield return new WaitForSecondsRealtime(speed);
        }

        isTyping = false;

        if (!isReminderDialogue &&
            dialogueData != null &&
            dialogueData.autoProgressLines != null &&
            dialogueData.autoProgressLines.Length > dialogueIndex &&
            dialogueData.autoProgressLines[dialogueIndex])
        {
            yield return new WaitForSecondsRealtime(dialogueData.autoProgressDelay);
            NextLine();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNearby = true;
        if (!isDialogueActive)
            GameHUD.Instance?.ShowToast("Tekan [E] untuk berbicara dengan warga", 2.2f);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerNearby = false;
    }

    private void Update()
    {
        if (PauseMenuController.isGamePaused || GameManager.IsGameEnded || (PauseController.IsDialoguePaused && !isDialogueActive))
            return;

        bool interactPressed =
            (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame ||
             (isDialogueActive && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))))
            || Input.GetKeyDown(KeyCode.E);

        if ((playerNearby || isDialogueActive) && interactPressed)
            Interact();
    }

    public void EndDialogue()
    {
        StopAllCoroutines();
        isTyping = false;
        isDialogueActive = false;

        if (dialogueText != null) dialogueText.SetText("");
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        PauseController.SetDialoguePause(false);

        if (!hasStartedQuest)
        {
            hasStartedQuest = true;
            if (markerObj != null) markerObj.SetActive(false);

            if (trashSpawner != null)
                trashSpawner.SpawnObjects();
            else if (questManager != null)
                questManager.StartQuestFromSceneScan();
        }
    }
}
