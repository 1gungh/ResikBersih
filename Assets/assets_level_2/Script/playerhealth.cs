using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages player health, Enter-the-Gungeon style Armor Shields, Dodge-Roll i-frames,
/// invincibility flash feedback, healing, and Game Over delegation.
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    private const float ShieldBlastRadius = 6f;

    [Header("Health & Armor")]
    public int maxHealth = 6;
    public int startingArmor = 1;

    [Header("Invincibility")]
    public float invincibleDuration = 0.85f;

    [Header("UI - Heart Images")]
    public Image[] heartImages;
    public Sprite heartFull;
    public Sprite heartEmpty;

    [Header("Lose Panel")]
    public GameObject losePanel;

    private int currentHealth;
    private int currentArmor;
    private bool isInvincible;
    private bool isDead;

    private SpriteRenderer spriteRenderer;
    private PlayerMovement playerMovement;
    private DodgeRollController dodgeRoll;
    private EcoBlaster ecoBlaster;

    public CombatFaction Faction => CombatFaction.Player;
    public bool IsAlive => !isDead && currentHealth > 0;

    private void Awake()
    {
        spriteRenderer = this.GetComponentInSelfOrChildren<SpriteRenderer>();
        playerMovement = GetComponent<PlayerMovement>();
        dodgeRoll = GetComponent<DodgeRollController>();
        ecoBlaster = GetComponent<EcoBlaster>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        currentArmor = startingArmor;
        isDead = false;
        isInvincible = false;

        if (losePanel == null)
            losePanel = SceneLookup.FindObjectByName("LosePanel");

        if (losePanel != null)
            losePanel.SetActive(false);

        SyncAllVitalsUI();
    }

    public void TakeDamage(int amount) => TakeDamage(amount, (Vector2)transform.position);

    public void TakeDamage(int amount, Vector3 damageSourcePosition) => TakeDamage(amount, (Vector2)damageSourcePosition);

    public void TakeDamage(int amount, Vector2 hitOrigin)
    {
        if (dodgeRoll == null) dodgeRoll = GetComponent<DodgeRollController>();
        if (ecoBlaster == null) ecoBlaster = GetComponent<EcoBlaster>();

        if (isDead || PauseController.IsGamePaused || GameManager.IsGameEnded)
            return;

        // Enter the Gungeon signature i-frame evade during Dodge Roll!
        if (dodgeRoll != null && dodgeRoll.IsRolling)
        {
            FloatingTextPopup.Spawn(transform.position, "DODGE!", PixelUIStyle.BrassGold, 4.0f);
            return;
        }

        if (isInvincible)
            return;

        GameRunStats.RecordHitTaken();
        ApplyHitFeedback(hitOrigin);

        // Armor absorbs the hit first and clears nearby enemy bullets (EtG Blank Shatter)
        if (currentArmor > 0)
        {
            currentArmor--;
            Projectile.ClearAllEnemyProjectiles(transform.position, ShieldBlastRadius);
            EcoWaveRing.Spawn(transform.position, ShieldBlastRadius);
            FloatingTextPopup.Spawn(transform.position, "PERISAI PECAH!", PixelUIStyle.WaterClean, 4.3f);
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayEcoWave();
            SyncAllVitalsUI();
            StartCoroutine(InvincibleCooldownRoutine());
            return;
        }

        currentHealth = Mathf.Clamp(currentHealth - amount, 0, maxHealth);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayPlayerHurt();
        FloatingTextPopup.Spawn(transform.position, $"-{amount}", PixelUIStyle.CrimsonBright, 4.5f);
        SyncAllVitalsUI();

        if (currentHealth <= 0)
            Die();
        else
            StartCoroutine(InvincibleCooldownRoutine());
    }

    private void ApplyHitFeedback(Vector2 hitOrigin)
    {
        CameraEffects.Shake(0.20f, 0.22f);
        CameraEffects.Hitstop(0.035f);

        if (playerMovement != null)
        {
            Vector2 away = ((Vector2)transform.position - hitOrigin).normalized;
            if (away.sqrMagnitude > 0.01f)
                playerMovement.ApplyKnockback(away * 5.2f, 0.16f);
        }
    }

    public void Heal(int amount)
    {
        if (isDead) return;
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayHeal();
        SyncAllVitalsUI();
    }

    public void AddArmor(int amount)
    {
        if (isDead) return;
        currentArmor = Mathf.Clamp(currentArmor + amount, 0, 6);
        SyncAllVitalsUI();
    }

    private void SyncAllVitalsUI()
    {
        if (heartImages != null)
        {
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;
                heartImages[i].sprite = (i < currentHealth) ? heartFull : heartEmpty;
            }
        }

        if (ecoBlaster == null) ecoBlaster = GetComponent<EcoBlaster>();
        int blanks = ecoBlaster != null ? ecoBlaster.BlankCharges : 2;

        if (GameHUD.Instance != null)
        {
            GameHUD.Instance.UpdateHealth(currentHealth, maxHealth);
            GameHUD.Instance.UpdateVitals(currentArmor, blanks);
        }
    }

    private IEnumerator InvincibleCooldownRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;
        bool tint = false;

        while (elapsed < invincibleDuration)
        {
            tint = !tint;
            if (spriteRenderer != null)
                spriteRenderer.color = tint ? new Color(1f, 0.35f, 0.35f, 0.75f) : Color.white;

            yield return new WaitForSeconds(0.1f);
            elapsed += 0.1f;
        }

        if (spriteRenderer != null)
            spriteRenderer.color = Color.white;

        isInvincible = false;
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        if (spriteRenderer != null)
            spriteRenderer.color = new Color(0.6f, 0.6f, 0.6f, 0.8f);

        if (playerMovement != null)
        {
            playerMovement.SetFrozen(true);
            playerMovement.enabled = false;
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            if (losePanel != null && gm.losePanel == null)
                gm.losePanel = losePanel;
            gm.LoseGame();
        }
        else
        {
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayLose();
            if (losePanel != null)
                losePanel.SetActive(true);
            else
                StartCoroutine(FallbackBackToMenuRoutine());
        }
    }

    private IEnumerator FallbackBackToMenuRoutine()
    {
        yield return new WaitForSecondsRealtime(2.5f);
        PauseController.ResetAll();
        SceneManager.LoadScene("MainMenu");
    }

    public int GetHealth() => currentHealth;
    public int GetMaxHealth() => maxHealth;
}
