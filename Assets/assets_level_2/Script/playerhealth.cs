using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 6;
    private int currentHealth;

    [Header("Invincibility")]
    public float invincibleDuration = 0.3f;
    private bool isInvincible = false;

    [Header("UI - Heart Images")]
    [Tooltip("Drag semua Image hati dari HealthBar ke sini (urut dari kiri)")]
    public Image[] heartImages;

    [Tooltip("Sprite hati penuh")]
    public Sprite heartFull;

    [Tooltip("Sprite hati kosong")]
    public Sprite heartEmpty;

    [Header("Lose Panel")]
    public GameObject losePanel;

    private void Start()
    {
        currentHealth = maxHealth;

        UpdateHeartUI();

        // panel disembunyikan saat awal game
        if (losePanel != null)
            losePanel.SetActive(false);
    }

    public void TakeDamage(int amount)
    {
        if (isInvincible) return;

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        Debug.Log($"[PlayerHealth] Nyawa: {currentHealth}/{maxHealth}");

        UpdateHeartUI();

        if (currentHealth <= 0)
            Die();
        else
            StartCoroutine(InvincibleCooldown());
    }

    private void UpdateHeartUI()
    {
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;

            heartImages[i].sprite =
                (i < currentHealth) ? heartFull : heartEmpty;
        }
    }

    private System.Collections.IEnumerator InvincibleCooldown()
    {
        isInvincible = true;

        yield return new WaitForSeconds(invincibleDuration);

        isInvincible = false;
    }

  private void Die()
{
    Debug.Log("[PlayerHealth] Player mati!");

    // tampilkan panel kalah
    if (losePanel != null)
        losePanel.SetActive(true);

    // matikan movement player saja
    GetComponent<PlayerMovement>().enabled = false;

    // kembali ke menu setelah 3 detik
    Invoke(nameof(BackToMenu), 3f);
}

   private void BackToMenu()
{
    SceneManager.LoadScene("MainMenu");
}

    public int GetHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
}