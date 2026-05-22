using UnityEngine;
using TMPro;

public class QuestManager : MonoBehaviour
{
    [Header("Trash UI")]
    public TMP_Text trashCountText;
    public GameObject questPanel;
    public GameObject EnemyPrefab;

    [Header("Enemy Settings")]
    [Tooltip("Drag 5 enemy dari Hierarchy ke sini")]
    public GameObject[] enemies;
    [Tooltip("Setiap berapa sampah = 1 enemy destroy")]
    public int trashPerEnemy = 3;

    private int totalTrash;
    private int collectedTrash;
    private int enemiesKilled = 0;
    private bool questActive = false;

    private void Start()
    {
        if (questPanel != null && EnemyPrefab != null )
            questPanel.SetActive(false);
            EnemyPrefab.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!questActive) return;

        if (other.CompareTag("trash"))
        {
            collectedTrash++;
            UpdateUI();
            Destroy(other.gameObject);
            Debug.Log($"[QuestManager] Sampah diambil! {collectedTrash}/{totalTrash}");

            int shouldKill = collectedTrash / trashPerEnemy;
            while (enemiesKilled < shouldKill && enemiesKilled < enemies.Length)
            {
                if (enemies[enemiesKilled] != null)
                {
                    Debug.Log($"[QuestManager] Enemy {enemiesKilled + 1} destroyed!");
                    Destroy(enemies[enemiesKilled]);
                }
                enemiesKilled++;
            }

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
            EnemyPrefab.SetActive(true);
            questPanel.SetActive(true);

        UpdateUI();
        Debug.Log($"[QuestManager] Quest dimulai! Kumpulkan {totalTrash} sampah.");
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