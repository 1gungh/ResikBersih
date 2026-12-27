using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Central mission coordinator using C# events to sync Trash progress, HUD, SlimeMonster purification,
/// Boss damage, and Portal unlocking without tight circular dependencies.
/// </summary>
public class QuestManager : MonoBehaviour
{
    public static event Action<int, int> OnTrashProgressChanged;
    public static event Action OnQuestCompleted;

    [Header("Trash UI")]
    public TMP_Text trashCountText;
    public GameObject questPanel;
    public GameObject EnemyPrefab;

    [Header("Enemy Settings")]
    public GameObject[] enemies;
    public int trashPerEnemy = 3;

    private int totalTrash;
    private int collectedTrash;
    private int enemiesKilled;
    private bool questActive;
    private bool questCompleted;
    private bool halfwayAnnounced;
    private BossController bossController;

    private void Start()
    {
        GameHUD.EnsureExists();
        GameAudioManager.EnsureInstance();

        if (questPanel != null && !questPanel.scene.IsValid())
            questPanel = null;

        if (questPanel == null)
            questPanel = SceneLookup.FindObjectByName("TrashBar");

        // Keep legacy TrashBar hidden so it never overlaps the unified pixel GameHUD
        if (questPanel != null)
            questPanel.SetActive(false);

        if (EnemyPrefab != null && EnemyPrefab.scene.IsValid())
            EnemyPrefab.SetActive(false);

        bossController = FindFirstObjectByType<BossController>();

        string sc = SceneManager.GetActiveScene().name;
        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.SetObjective(
                sc == "FinalBoss"
                    ? "Temui Penjaga Desa [E] untuk hadapi Raja Sampah"
                    : "Temui Warga [E] untuk memulai misi pembersihan"
            );
        }
    }

    private void OnEnable()
    {
        SlimeMonster.OnAnySlimePurified += HandleSlimePurified;
        WasteMonsterController.OnAnyWasteMonsterDefeated += HandleWasteMonsterDefeated;
    }

    private void OnDisable()
    {
        SlimeMonster.OnAnySlimePurified -= HandleSlimePurified;
        WasteMonsterController.OnAnyWasteMonsterDefeated -= HandleWasteMonsterDefeated;
    }

    private void HandleSlimePurified(SlimeMonster slime)
    {
        if (GameHUD.Instance != null)
            GameHUD.Instance.UpdateTrashProgress(collectedTrash, totalTrash);
    }

    private void HandleWasteMonsterDefeated(WasteMonsterController monster)
    {
        if (GameHUD.Instance != null)
            GameHUD.Instance.UpdateTrashProgress(collectedTrash, totalTrash);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!questActive || questCompleted) return;
        if (!other.CompareTag("trash") && !other.CompareTag("Trash")) return;
        if (other.GetComponent<TrashSpawner>() != null) return;

        CollectTrashItem(other.gameObject);
    }

    private void CollectTrashItem(GameObject trashObject)
    {
        collectedTrash++;
        GameRunStats.RecordTrashCleaned();

        SparkleBurst.Spawn(trashObject.transform.position, PixelUIStyle.MossBright, 9, 2.5f);
        FloatingTextPopup.Spawn(trashObject.transform.position, "+1 BERSIH", PixelUIStyle.MossBright, 3.8f);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayTrashPickup();

        Destroy(trashObject);
        UpdateHUD();

        if (!halfwayAnnounced && collectedTrash >= Mathf.Max(1, totalTrash / 2) && totalTrash >= 4)
        {
            halfwayAnnounced = true;
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowToast("Setengah area sudah bersih! Pertahankan semangatmu, Bima!", 2.4f);
        }

        if (bossController != null && bossController.IsAlive)
            bossController.TakePurifyDamage(2, fromTrash: true);
        else if (EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive)
            EldritchHorrorBoss.ActiveInstance.TakeDamage(2, trashObject.transform.position);

        PurifyQuotaSlimes();

        if (collectedTrash >= totalTrash)
            CompleteQuest();
    }

    private void PurifyQuotaSlimes()
    {
        if (enemies == null || enemies.Length == 0 || trashPerEnemy <= 0) return;

        int quota = collectedTrash / trashPerEnemy;
        while (enemiesKilled < quota && enemiesKilled < enemies.Length)
        {
            GameObject targetEnemy = enemies[enemiesKilled];
            if (targetEnemy != null)
            {
                SlimeMonster slime = targetEnemy.GetComponent<SlimeMonster>();
                if (slime != null && slime.IsAlive) slime.Purify(dropLoot: true);
                else Destroy(targetEnemy);
            }
            enemiesKilled++;
        }
    }

    public void StartQuestFromSceneScan()
    {
        int found = TrashSpawner.CountAndNormalizeAllSceneTrash();
        StartQuest(Mathf.Max(1, found));
    }

    public void StartQuest(int trashTotal)
    {
        totalTrash = Mathf.Max(1, trashTotal);
        collectedTrash = 0;
        enemiesKilled = 0;
        halfwayAnnounced = false;
        questActive = true;
        questCompleted = false;

        if (EnemyPrefab != null && EnemyPrefab.scene.IsValid())
            EnemyPrefab.SetActive(true);

        // Only activate legacy questPanel if GameHUD is somehow absent
        if (questPanel != null && GameHUD.Instance == null)
            questPanel.SetActive(true);

        DiscoverSceneSlimesIfNeeded();
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayQuestStart();

        if (bossController == null)
            bossController = FindFirstObjectByType<BossController>();

        if (bossController != null)
            bossController.BeginBattle(totalTrash);

        UpdateHUD();
    }

    private void DiscoverSceneSlimesIfNeeded()
    {
        if (!HasNoValidEnemies()) return;

        SlimeMonster[] foundSlimes = FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None);
        List<GameObject> list = new List<GameObject>(foundSlimes.Length);
        foreach (SlimeMonster slime in foundSlimes)
            list.Add(slime.gameObject);

        enemies = list.ToArray();
        if (enemies.Length > 0)
            trashPerEnemy = Mathf.Max(1, totalTrash / enemies.Length);
    }

    private bool HasNoValidEnemies()
    {
        if (enemies == null || enemies.Length == 0) return true;
        foreach (GameObject go in enemies)
        {
            if (go != null) return false;
        }
        return true;
    }

    private void UpdateHUD()
    {
        if (trashCountText != null)
            trashCountText.SetText($"{collectedTrash} / {totalTrash}");

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateTrashProgress(collectedTrash, totalTrash);
            GameHUD.Instance.SetObjective(
                bossController != null
                    ? $"Bersihkan Arena & Kalahkan Raja Sampah: {collectedTrash}/{totalTrash}"
                    : $"Bersihkan Sampah Area: {collectedTrash}/{totalTrash}"
            );
        }

        OnTrashProgressChanged?.Invoke(collectedTrash, totalTrash);
    }

    private void CompleteQuest()
    {
        if (questCompleted) return;
        questCompleted = true;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayQuestComplete();
        OnQuestCompleted?.Invoke();

        if (bossController != null || (EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive))
        {
            bool anyBossAlive =
                (bossController != null && bossController.IsAlive) ||
                (EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive);
            if (anyBossAlive && GameHUD.Instance != null)
                GameHUD.Instance.ShowToast("Sampah bersih! Tuntaskan Bos dengan Eco-Blaster!", 3.5f);
            return;
        }

        PurifyRemainingSceneSlimes();

        string activeScene = SceneManager.GetActiveScene().name;
        if (GameHUD.Instance != null)
        {
            if (activeScene == "Village (Level1)")
            {
                GameHUD.Instance.SetObjective("Area Bersih! Masuki Portal hijau menuju Jembatan Kali Melati");
                GameHUD.Instance.ShowToast("Misi Selesai! Portal menuju Level 2 telah terbuka!", 4f);
            }
            else if (activeScene == "Level2")
            {
                GameHUD.Instance.SetObjective("Jalur Aman! Masuki Portal Timur menuju Sarang Raja Sampah");
                GameHUD.Instance.ShowToast("Jembatan Kali Melati Bersih! Portal Boss terbuka!", 4f);
            }
            else
            {
                GameHUD.Instance.ShowToast("Area berhasil dibersihkan!", 3f);
            }
        }
    }

    private void PurifyRemainingSceneSlimes()
    {
        foreach (SlimeMonster slime in FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None))
        {
            if (slime != null && slime.IsAlive)
                slime.Purify(dropLoot: false);
        }
    }

    public bool IsQuestActive() => questActive;
    public bool IsQuestCompleted() => questCompleted;
    public int GetCollectedTrash() => collectedTrash;
    public int GetTotalTrash() => totalTrash;
}
