using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Enter-the-Gungeon style Dodge Roll ability (Spacebar or Right Mouse Button).
/// Grants crisp directional burst mobility and temporary invincibility frames (i-frames)
/// to evade slime lunges, toxic bullets, and hazards.
/// </summary>
public class DodgeRollController : MonoBehaviour
{
    [Header("Dodge Roll Tuning")]
    [SerializeField] private float rollDuration = 0.28f;
    [SerializeField] private float rollSpeed = 12.5f;
    [SerializeField] private float rollCooldown = 0.65f;

    public bool IsRolling { get; private set; }
    public float CooldownRemaining { get; private set; }
    public float CooldownNormalized => rollCooldown > 0f ? 1f - Mathf.Clamp01(CooldownRemaining / rollCooldown) : 1f;
    public Vector2 RollVelocity { get; private set; }

    public event Action OnRollStarted;

    private SpriteRenderer spriteRenderer;
    private PlayerMovement playerMovement;
    private float rollTimer;
    private float ghostSpawnTimer;
    private Vector3 originalScale;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        spriteRenderer = this.GetComponentInSelfOrChildren<SpriteRenderer>();
        originalScale = transform.localScale;
    }

    private void Update()
    {
        if (PauseController.IsGamePaused || GameManager.IsGameEnded)
            return;

        if (CooldownRemaining > 0f)
        {
            CooldownRemaining = Mathf.Max(0f, CooldownRemaining - Time.deltaTime);
            GameHUD.Instance?.UpdateDodgeCooldown(CooldownNormalized);
        }

        if (IsRolling)
        {
            UpdateActiveRoll();
            return;
        }

        if (CooldownRemaining <= 0f && IsDodgeInputTriggered())
        {
            StartRoll();
        }
    }

    private bool IsDodgeInputTriggered()
    {
        bool spacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        bool rightClick = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        return spacePressed || rightClick;
    }

    private void StartRoll()
    {
        Vector2 dir = playerMovement != null ? playerMovement.GetFacingOrMoveDirection() : Vector2.right;
        if (dir.sqrMagnitude < 0.01f)
            dir = Vector2.down;
        dir.Normalize();

        IsRolling = true;
        rollTimer = rollDuration;
        CooldownRemaining = rollCooldown;
        ghostSpawnTimer = 0f;
        RollVelocity = dir * rollSpeed;

        GameRunStats.RecordDodge();
        GameAudioManager.Instance?.PlayDodgeRoll();
        SparkleBurst.Spawn(transform.position, new Color(0.85f, 0.95f, 1f, 0.8f), 6, 1.8f);
        OnRollStarted?.Invoke();
        GameHUD.Instance?.UpdateDodgeCooldown(CooldownNormalized);
    }

    private void UpdateActiveRoll()
    {
        rollTimer -= Time.deltaTime;
        float progress = 1f - Mathf.Clamp01(rollTimer / rollDuration);

        // Decelerate cleanly at the end of the roll like Enter the Gungeon
        float speedCurve = Mathf.Lerp(1.1f, 0.65f, progress);
        RollVelocity = RollVelocity.normalized * (rollSpeed * speedCurve);

        // Subtle squash-stretch hop during roll
        float hop = Mathf.Sin(progress * Mathf.PI);
        transform.localScale = new Vector3(
            originalScale.x * (1f + 0.14f * hop),
            originalScale.y * (1f - 0.14f * hop),
            originalScale.z
        );

        ghostSpawnTimer -= Time.deltaTime;
        if (ghostSpawnTimer <= 0f)
        {
            ghostSpawnTimer = 0.055f;
            SpawnAfterimage();
        }

        if (rollTimer <= 0f)
        {
            IsRolling = false;
            RollVelocity = Vector2.zero;
            transform.localScale = originalScale;
        }
    }

    private void SpawnAfterimage()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        GameObject ghost = new GameObject("DodgeGhost");
        ghost.transform.position = transform.position;
        ghost.transform.localScale = transform.localScale;

        SpriteRenderer gsr = ghost.AddComponent<SpriteRenderer>();
        gsr.sprite = spriteRenderer.sprite;
        gsr.flipX = spriteRenderer.flipX;
        gsr.sortingLayerID = spriteRenderer.sortingLayerID;
        gsr.sortingOrder = spriteRenderer.sortingOrder - 1;
        gsr.color = new Color(0.45f, 0.92f, 1f, 0.55f);

        StartCoroutine(FadeGhostRoutine(ghost, gsr));
    }

    private IEnumerator FadeGhostRoutine(GameObject ghost, SpriteRenderer gsr)
    {
        const float fadeTime = 0.18f;
        float elapsed = 0f;
        while (elapsed < fadeTime && ghost != null)
        {
            elapsed += Time.deltaTime;
            float a = Mathf.Lerp(0.55f, 0f, elapsed / fadeTime);
            gsr.color = new Color(0.45f, 0.92f, 1f, a);
            yield return null;
        }
        if (ghost != null) Destroy(ghost);
    }
}
