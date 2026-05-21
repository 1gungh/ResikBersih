using UnityEngine;
using TMPro;

public class QuestManager : MonoBehaviour
{
    [Header("UI")]
    public TMP_Text questProgressText;
    public GameObject questPanel;

    private int totalTrash;
    private int collectedTrash;
    private bool questActive = false;

    private void Start()
    {
        if (questPanel != null)
            questPanel.SetActive(false);

        StartQuest(15); // TEMP untuk testing
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"Trigger hit: {other.gameObject.name} | Tag: {other.tag} | questActive: {questActive}");

        if (!questActive) return;

        if (other.CompareTag("trash"))
        {
            collectedTrash++;
            UpdateUI();
            Debug.Log($"[QuestManager] Sampah diambil! {collectedTrash}/{totalTrash}");
            Destroy(other.gameObject);

            if (collectedTrash >= totalTrash)
                CompleteQuest();
        }
    }

    public void StartQuest(int trashTotal)
    {
        totalTrash = trashTotal;
        collectedTrash = 0;
        questActive = true;

        if (questPanel != null)
            questPanel.SetActive(true);

        UpdateUI();
        Debug.Log($"[QuestManager] Quest dimulai! Kumpulkan {totalTrash} sampah.");
    }

    public void OnTrashCollected()
    {
        if (!questActive) return;
        collectedTrash++;
        UpdateUI();
        if (collectedTrash >= totalTrash)
            CompleteQuest();
    }

    private void UpdateUI()
    {
        if (questProgressText != null)
            questProgressText.SetText($"Sampah: {collectedTrash}/{totalTrash}");
    }

    private void CompleteQuest()
    {
        questActive = false;
        Debug.Log("[QuestManager] Quest selesai!");
        if (questProgressText != null)
            questProgressText.SetText("Quest Selesai! ✓");
    }

    public bool IsQuestActive() => questActive;
}