using UnityEngine;
using TMPro;

public class QuestManager : MonoBehaviour
{
    [Header("Trash UI")]
    public TMP_Text trashCountText;
    public GameObject questPanel;

    [Header("Enemy Settings")]
    [Tooltip("Drag semua enemy dari Hierarchy ke sini")]
    public GameObject[] enemies;
    [Tooltip("Sampah ke berapa enemy hilang")]
    public int trashToKillEnemy = 3;

    private int totalTrash;
    private int collectedTrash;
    private bool questActive = false;
    private bool enemiesKilled = false;

    private void Start()
    {
        if (questPanel != null)
            questPanel.SetActive(false);

        // Sembunyikan semua enemy di awal
        foreach (GameObject enemy in enemies)
        {
            if (enemy != null)
                enemy.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!questActive) return;

        if (other.CompareTag("trash"))
        {
            collectedTrash++;
            UpdateUI();
            Debug.Log($"[QuestManager] Sampah diambil! {collectedTrash}/{totalTrash}");
            Destroy(other.gameObject);

            if (!enemiesKilled && collectedTrash >= trashToKillEnemy)
                KillAllEnemies();

            if (collectedTrash >= totalTrash)
                CompleteQuest();
        }
    }

    private void KillAllEnemies()
    {
        enemiesKilled = true;
        foreach (GameObject enemy in enemies)
        {
            if (enemy != null)
                Destroy(enemy);
        }
        Debug.Log("[QuestManager] Semua enemy dihancurkan!");
    }

    public void StartQuest(int trashTotal)
    {
        totalTrash = trashTotal;
        collectedTrash = 0;
        questActive = true;

        if (questPanel != null)
            questPanel.SetActive(true);

        // Munculkan semua enemy saat quest mulai
        foreach (GameObject enemy in enemies)
        {
            if (enemy != null)
                enemy.SetActive(true);
        }

        UpdateUI();
        Debug.Log($"[QuestManager] Quest dimulai! Enemy muncul, kumpulkan {totalTrash} sampah.");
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
        if (trashCountText != null)
            trashCountText.SetText($"{collectedTrash} / {totalTrash}");
    }

    private void CompleteQuest()
    {
        questActive = false;
        Debug.Log("[QuestManager] Quest selesai!");
        if (trashCountText != null)
            trashCountText.SetText($"{totalTrash} / {totalTrash}");
    }

    public bool IsQuestActive() => questActive;
}