using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Enter-the-Gungeon style Slime Monster driven by an explicit Finite State Machine:
/// Patrol -> Chase -> TelegraphShot -> Recover -> Purified.
/// Can be defeated actively via Eco-Blaster projectiles or purified by QuestManager progression.
/// </summary>
public class SlimeMonster : MonoBehaviour, IDamageable
{
    private enum SlimeState
    {
        Patrol,
        Chase,
        TelegraphShot,
        Recover,
        Purified
    }

    [Header("Movement & Detection")]
    public float moveSpeed = 1.55f;
    public float aggroRange = 6.0f;
    public float shootRange = 4.6f;
    public float patrolRadius = 2.0f;
    public Transform target;

    [Header("Combat & Shooting")]
    public int maxHealth = 3;
    public int damage = 1;
    public float shootCooldown = 3.4f;
    public float bulletSpeed = 4.5f;
    public float contactRadius = 0.72f;

    public CombatFaction Faction => CombatFaction.Enemy;
    public bool IsAlive => state != SlimeState.Purified && currentHealth > 0;

    public static event Action<SlimeMonster> OnAnySlimePurified;

    private int currentHealth;
    private SlimeState state = SlimeState.Patrol;
    private float stateTimer;
    private float shootTimer;
    private float patrolTimer;

    private Vector2 spawnOrigin;
    private Vector2 patrolTarget;
    private Vector2 moveDirection;
    private Vector2 knockbackVelocity;
    private float knockbackTimer;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private MonsterWorldHealthBar healthBar;
    private Color baseColor = Color.white;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;

        spawnOrigin = transform.position;
        patrolTarget = spawnOrigin;
        currentHealth = Mathf.Max(1, maxHealth);
        shootTimer = UnityEngine.Random.Range(1.2f, shootCooldown);

        healthBar = gameObject.GetOrAddComponent<MonsterWorldHealthBar>();
        healthBar.Configure(0.85f, 0.90f, showWhenFull: false);
        healthBar.SetHealth(currentHealth, currentHealth);

        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }
    }

    private void Start()
    {
        if (target == null)
            target = SceneLookup.FindPlayerTransform();
    }

    private void Update()
    {
        if (currentHealth <= 0 && state != SlimeState.Purified)
        {
            Purify(dropLoot: true);
            return;
        }

        if (state == SlimeState.Purified || PauseController.IsGamePaused || GameManager.IsGameEnded)
        {
            moveDirection = Vector2.zero;
            return;
        }

        if (target == null)
            target = SceneLookup.FindPlayerTransform();

        TickKnockback();
        EvaluateStateMachine();
        UpdateFacing();
    }

    private void EvaluateStateMachine()
    {
        float distToPlayer = target != null ? Vector2.Distance(transform.position, target.position) : float.MaxValue;

        switch (state)
        {
            case SlimeState.Patrol:
                RunPatrolStep();
                if (distToPlayer <= aggroRange)
                    state = SlimeState.Chase;
                break;

            case SlimeState.Chase:
                if (distToPlayer > aggroRange * 1.25f)
                {
                    state = SlimeState.Patrol;
                    break;
                }

                moveDirection = target != null
                    ? ((Vector2)(target.position - transform.position)).normalized
                    : Vector2.zero;

                shootTimer -= Time.deltaTime;
                if (shootTimer <= 0f && distToPlayer <= shootRange)
                {
                    EnterTelegraphShot();
                }
                break;

            case SlimeState.TelegraphShot:
                moveDirection = Vector2.zero;
                stateTimer -= Time.deltaTime;
                if (sr != null)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
                    sr.color = Color.Lerp(baseColor, new Color(1f, 0.38f, 0.25f, 1f), flash);
                }
                if (stateTimer <= 0f)
                {
                    FireToxicOrb();
                    if (sr != null) sr.color = baseColor;
                    state = SlimeState.Recover;
                    stateTimer = 0.45f;
                }
                break;

            case SlimeState.Recover:
                moveDirection = Vector2.zero;
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                {
                    shootTimer = UnityEngine.Random.Range(shootCooldown * 0.85f, shootCooldown * 1.25f);
                    state = SlimeState.Chase;
                }
                break;
        }
    }

    private void RunPatrolStep()
    {
        patrolTimer -= Time.deltaTime;
        if (patrolTimer <= 0f || Vector2.Distance(transform.position, patrolTarget) < 0.25f)
        {
            patrolTarget = spawnOrigin + UnityEngine.Random.insideUnitCircle * patrolRadius;
            patrolTimer = UnityEngine.Random.Range(2.0f, 3.8f);
        }

        Vector2 delta = patrolTarget - (Vector2)transform.position;
        moveDirection = delta.magnitude > 0.2f ? delta.normalized * 0.45f : Vector2.zero;
    }

    private void EnterTelegraphShot()
    {
        state = SlimeState.TelegraphShot;
        stateTimer = 0.42f;
        FloatingTextPopup.Spawn(transform.position, "!", new Color(1f, 0.8f, 0.25f, 1f), 4.8f);
    }

    private void FireToxicOrb()
    {
        if (target == null) return;
        Vector2 dir = ((Vector2)(target.position - transform.position)).normalized;
        Projectile.Spawn(
            transform.position + (Vector3)(dir * 0.35f),
            dir,
            bulletSpeed,
            damage,
            CombatFaction.Enemy,
            "Sprites/UI_FX/spr_toxic_bullet",
            Color.white,
            scale: 0.85f,
            lifetime: 1.25f
        );
        GameAudioManager.Instance?.PlayEnemyShoot();
    }

    private void UpdateFacing()
    {
        if (sr != null && Mathf.Abs(moveDirection.x) > 0.05f)
            sr.flipX = moveDirection.x < 0f;
    }

    private void TickKnockback()
    {
        if (knockbackTimer <= 0f) return;
        knockbackTimer -= Time.deltaTime;
        if (knockbackTimer <= 0f) knockbackVelocity = Vector2.zero;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (state == SlimeState.Purified || PauseController.IsGamePaused)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = moveDirection * moveSpeed + knockbackVelocity;
    }

    public void ApplyKnockbackPush(Vector2 impulse, float duration = 0.18f)
    {
        knockbackVelocity = impulse;
        knockbackTimer = duration;
    }

    public void RelocateSpawnOrigin(Vector2 newWorldPos)
    {
        transform.position = new Vector3(newWorldPos.x, newWorldPos.y, 0f);
        spawnOrigin = newWorldPos;
        patrolTarget = newWorldPos;
    }

    public void TakeDamage(int amount, Vector2 hitOrigin)
    {
        if (state == SlimeState.Purified || currentHealth <= 0) return;

        int dmg = Mathf.Max(1, amount);
        currentHealth = Mathf.Max(0, currentHealth - dmg);
        if (healthBar != null)
            healthBar.SetHealth(currentHealth, Mathf.Max(1, maxHealth));

        if (currentHealth <= 0)
        {
            Purify(dropLoot: true);
            return;
        }

        Vector2 away = ((Vector2)transform.position - hitOrigin).normalized;
        ApplyKnockbackPush(away * 4.5f, 0.14f);
        FloatingTextPopup.Spawn(transform.position, $"-{dmg}", new Color(0.55f, 0.96f, 1f, 1f), 4.2f);
        StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        if (sr != null) sr.color = Color.white * 2f;
        yield return new WaitForSeconds(0.08f);
        if (sr != null && state != SlimeState.TelegraphShot)
            sr.color = baseColor;
    }

    public void Purify(bool dropLoot = true)
    {
        if (state == SlimeState.Purified) return;
        state = SlimeState.Purified;
        currentHealth = 0;

        StopAllCoroutines();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (sr != null) sr.enabled = false;
        if (healthBar != null) healthBar.SetHealth(0, Mathf.Max(1, maxHealth));

        Collider2D[] allCols = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < allCols.Length; i++)
            if (allCols[i] != null) allCols[i].enabled = false;

        try
        {
            GameRunStats.RecordSlimePurified();
            SparkleBurst.Spawn(transform.position, new Color(0.55f, 1f, 0.7f, 1f), 11, 2.9f);
            FloatingTextPopup.Spawn(transform.position, "MURNI!", new Color(0.55f, 1f, 0.65f, 1f), 4.4f);
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayEnemyPurify();

            if (dropLoot)
                CollectiblePickup.SpawnSmartLootDrop(transform.position);

            OnAnySlimePurified?.Invoke(this);
        }
        finally
        {
            Destroy(gameObject);
        }
    }

    private void DamagePlayer(GameObject player)
    {
        if (state == SlimeState.Purified || currentHealth <= 0 || PauseController.IsGamePaused) return;
        if (player == null) return;
        // Require actual physical body contact (prevents any oversized trigger from hurting Bima at range)
        if (Vector2.Distance(transform.position, player.transform.position) > contactRadius)
            return;
        player.DamagePlayerIfPresent(damage, transform.position);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) DamagePlayer(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (other.CompareTag("Player")) DamagePlayer(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player")) DamagePlayer(other.gameObject);
    }

    private void OnCollisionStay2D(Collision2D other)
    {
        if (other.gameObject.CompareTag("Player")) DamagePlayer(other.gameObject);
    }
}
