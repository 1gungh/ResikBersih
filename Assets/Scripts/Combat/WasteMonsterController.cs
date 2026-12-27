using System;
using UnityEngine;

/// <summary>
/// Modular Chapter 1+ Monster AI powered by MonsterDataSO ScriptableObjects.
/// Implements explicit 6-state FSM: Idle -> Patrol -> Chase -> Attack -> Hurt -> Dead,
/// 5-state pixel sprite animation, overhead MonsterWorldHealthBar, and distinct archetype combat behaviors.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class WasteMonsterController : MonoBehaviour, IDamageable
{
    public enum AIState
    {
        Idle,
        Patrol,
        Chase,
        Attack,
        Hurt,
        Dead
    }

    [Header("Monster Configuration (ScriptableObject)")]
    public MonsterDataSO data;
    public MonsterArchetype fallbackArchetype = MonsterArchetype.FastChaser;

    public CombatFaction Faction => CombatFaction.Enemy;
    public bool IsAlive => currentState != AIState.Dead && currentHealth > 0;
    public AIState CurrentState => currentState;

    public static event Action<WasteMonsterController> OnAnyWasteMonsterDefeated;

    private Rigidbody2D rb;
    private CircleCollider2D bodyCollider;
    private SpriteRenderer visualRenderer;
    private Animator visualAnimator;
    private MonsterWorldHealthBar healthBar;
    private Transform playerTarget;

    private Sprite[] idleFrames;
    private Sprite[] walkFrames;
    private Sprite[] attackFrames;
    private Sprite[] hurtFrames;
    private Sprite[] deathFrames;

    private AIState currentState = AIState.Idle;
    private int currentHealth;
    private Vector2 spawnOrigin;
    private Vector2 patrolDestination;
    private Vector2 desiredVelocity;
    private Vector2 knockbackVelocity;
    private float knockbackTimer;

    private float stateTimer;
    private float attackCooldownTimer;
    private bool attackPayloadDelivered;
    private float animTimer;
    private int animFrameIndex;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<CircleCollider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        Transform visTr = transform.Find("Visual");
        if (visTr == null)
        {
            SpriteRenderer selfSr = GetComponent<SpriteRenderer>();
            if (selfSr != null)
            {
                visualRenderer = selfSr;
            }
            else
            {
                GameObject visGo = new GameObject("Visual");
                visGo.transform.SetParent(transform, false);
                visualRenderer = visGo.AddComponent<SpriteRenderer>();
            }
        }
        else
        {
            visualRenderer = visTr.gameObject.GetOrAddComponent<SpriteRenderer>();
        }

        visualRenderer.sortingLayerName = "Player";
        visualRenderer.sortingOrder = 6;
        visualAnimator = visualRenderer.GetComponent<Animator>();

        healthBar = gameObject.GetOrAddComponent<MonsterWorldHealthBar>();
        spawnOrigin = transform.position;
        patrolDestination = spawnOrigin;
    }

    private void OnEnable()
    {
        QuestManager.OnQuestCompleted += HandleQuestCompleted;
    }

    private void OnDisable()
    {
        QuestManager.OnQuestCompleted -= HandleQuestCompleted;
    }

    private void Start()
    {
        if (data == null)
            data = MonsterDataSO.LoadOrCreatePreset(fallbackArchetype);

        ApplyDataConfiguration();
        playerTarget = SceneLookup.FindPlayerTransform();
        EnterState(AIState.Idle, UnityEngine.Random.Range(0.4f, 1.2f));
    }

    public void InitializeWithData(MonsterDataSO assignedData, Vector2 worldPos)
    {
        data = assignedData;
        transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
        spawnOrigin = worldPos;
        patrolDestination = worldPos;
        if (rb != null)
            ApplyDataConfiguration();
    }

    private void ApplyDataConfiguration()
    {
        if (data == null) return;

        currentHealth = Mathf.Max(1, data.maxHealth);
        attackCooldownTimer = UnityEngine.Random.Range(0.5f, data.attackCooldown);

        transform.localScale = Vector3.one;
        if (visualRenderer != null)
            visualRenderer.transform.localScale = Vector3.one * data.visualScale;

        if (bodyCollider != null)
        {
            bodyCollider.isTrigger = false;
            bodyCollider.radius = data.colliderRadius;
        }

        string p = data.spritePrefix;
        idleFrames = LoadFrameSet(p, "idle", 2);
        walkFrames = LoadFrameSet(p, "walk", 4);
        attackFrames = LoadFrameSet(p, "attack", 2);
        hurtFrames = LoadFrameSet(p, "hurt", 1);
        deathFrames = LoadFrameSet(p, "death", 2);

        if (visualRenderer != null && idleFrames.Length > 0 && idleFrames[0] != null)
            visualRenderer.sprite = idleFrames[0];

        if (healthBar != null)
        {
            float barY = data.archetype == MonsterArchetype.HeavyMelee ? 1.15f : 0.85f;
            float barW = data.archetype == MonsterArchetype.HeavyMelee ? 1.15f : 0.86f;
            healthBar.Configure(barY, barW, showWhenFull: false);
            healthBar.SetHealth(currentHealth, data.maxHealth);
        }
    }

    private Sprite[] LoadFrameSet(string prefix, string stateName, int count)
    {
        Sprite[] arr = new Sprite[count];
        for (int i = 0; i < count; i++)
            arr[i] = ResourceSpriteCache.LoadSprite($"{prefix}_{stateName}_{i}", 16f);
        return arr;
    }

    private void Update()
    {
        if (currentHealth <= 0 && currentState != AIState.Dead)
        {
            DieAndPurify(allowLootDrop: true);
            return;
        }

        if (PauseController.IsGamePaused || GameManager.IsGameEnded)
        {
            desiredVelocity = Vector2.zero;
            return;
        }

        if (playerTarget == null)
            playerTarget = SceneLookup.FindPlayerTransform();

        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= Time.deltaTime;

        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.deltaTime;
            if (knockbackTimer <= 0f)
                knockbackVelocity = Vector2.zero;
        }

        TickStateMachine();
    }

    private void LateUpdate()
    {
        if (PauseController.IsGamePaused || GameManager.IsGameEnded)
            return;
        TickSpriteAnimation();
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        if (currentState == AIState.Dead || PauseController.IsGamePaused || GameManager.IsGameEnded)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = desiredVelocity + knockbackVelocity;
    }

    private void EnterState(AIState next, float duration = 0f)
    {
        currentState = next;
        stateTimer = duration;
        animFrameIndex = 0;
        animTimer = 0f;

        if (next == AIState.Attack)
            attackPayloadDelivered = false;

        if (visualAnimator != null && visualAnimator.runtimeAnimatorController != null)
        {
            string clipName = next == AIState.Patrol || next == AIState.Chase ? "Walk"
                : next == AIState.Attack ? "Attack"
                : next == AIState.Hurt ? "Hurt"
                : next == AIState.Dead ? "Death"
                : "Idle";
            visualAnimator.Play(clipName, 0, 0f);
        }
    }

    private void TickStateMachine()
    {
        if (data == null) return;

        if (currentState == AIState.Dead)
        {
            desiredVelocity = Vector2.zero;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
                Destroy(gameObject);
            return;
        }

        if (currentState == AIState.Hurt)
        {
            desiredVelocity = Vector2.zero;
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
                EnterState(AIState.Chase);
            return;
        }

        float distToPlayer = playerTarget != null
            ? Vector2.Distance(transform.position, playerTarget.position)
            : float.MaxValue;

        switch (currentState)
        {
            case AIState.Idle:
                desiredVelocity = Vector2.zero;
                stateTimer -= Time.deltaTime;
                if (distToPlayer <= data.detectionRange)
                {
                    EnterState(AIState.Chase);
                }
                else if (stateTimer <= 0f)
                {
                    patrolDestination = spawnOrigin + UnityEngine.Random.insideUnitCircle * data.patrolRadius;
                    EnterState(AIState.Patrol, UnityEngine.Random.Range(1.8f, 3.2f));
                }
                break;

            case AIState.Patrol:
                if (distToPlayer <= data.detectionRange)
                {
                    EnterState(AIState.Chase);
                    break;
                }

                stateTimer -= Time.deltaTime;
                Vector2 toPatrol = patrolDestination - (Vector2)transform.position;
                if (stateTimer <= 0f || toPatrol.magnitude < 0.25f)
                {
                    EnterState(AIState.Idle, UnityEngine.Random.Range(0.7f, 1.5f));
                }
                else
                {
                    desiredVelocity = toPatrol.normalized * (data.moveSpeed * 0.6f);
                    UpdateFacing(desiredVelocity.x);
                }
                break;

            case AIState.Chase:
                if (playerTarget == null || distToPlayer > data.detectionRange * 1.35f)
                {
                    EnterState(AIState.Patrol, 2.0f);
                    break;
                }

                Vector2 toPlayer = ((Vector2)(playerTarget.position - transform.position)).normalized;
                UpdateFacing(toPlayer.x);

                if (distToPlayer <= data.attackRange && attackCooldownTimer <= 0f)
                {
                    FloatingTextPopup.Spawn(transform.position, "!", PixelUIStyle.BrassGold, 4.4f);
                    EnterState(AIState.Attack, data.attackWindup + 0.30f);
                    break;
                }

                // Ranged shooters hold comfortable firing distance instead of hugging player
                if (data.archetype == MonsterArchetype.RangedShooter && distToPlayer < data.attackRange * 0.55f)
                    desiredVelocity = Vector2.zero;
                else
                    desiredVelocity = toPlayer * (data.moveSpeed * data.chaseSpeedMultiplier);
                break;

            case AIState.Attack:
                desiredVelocity = Vector2.zero;
                stateTimer -= Time.deltaTime;

                if (!attackPayloadDelivered && stateTimer <= 0.30f)
                {
                    attackPayloadDelivered = true;
                    ExecuteArchetypeAttack();
                }

                if (stateTimer <= 0f)
                {
                    attackCooldownTimer = data.attackCooldown;
                    EnterState(AIState.Chase);
                }
                break;
        }
    }

    private void ExecuteArchetypeAttack()
    {
        if (data == null || playerTarget == null) return;
        Vector2 toPlayer = ((Vector2)(playerTarget.position - transform.position)).normalized;
        UpdateFacing(toPlayer.x);

        switch (data.archetype)
        {
            case MonsterArchetype.HeavyMelee:
                // Golem Rongsokan: Close-quarters ground slam (strictly short melee radius!)
                CameraEffects.Shake(0.12f, 0.14f);
                SparkleBurst.Spawn(transform.position, new Color(1f, 0.72f, 0.32f, 1f), 9, 1.8f);
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayBossHit();

                if (Vector2.Distance(transform.position, playerTarget.position) <= data.attackRange + 0.08f)
                    playerTarget.gameObject.DamagePlayerIfPresent(data.attackDamage, transform.position);
                break;

            case MonsterArchetype.FastChaser:
                // Tikus Limbah: Short melee bite lunge (strictly close contact!)
                ApplyKnockback(toPlayer * 5.8f, 0.15f);
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayEnemyShoot();

                if (Vector2.Distance(transform.position, playerTarget.position) <= data.attackRange + 0.05f)
                    playerTarget.gameObject.DamagePlayerIfPresent(data.attackDamage, transform.position);
                break;

            case MonsterArchetype.RangedShooter:
                // Jamur Penyembur: Medium-range toxic spore projectile (dissolves cleanly after ~5.5 units)
                Projectile.Spawn(
                    transform.position + (Vector3)(toPlayer * 0.40f),
                    toPlayer,
                    data.projectileSpeed,
                    data.attackDamage,
                    CombatFaction.Enemy,
                    "Sprites/UI_FX/spr_toxic_bullet",
                    new Color(0.82f, 1f, 0.48f, 1f),
                    scale: 0.90f,
                    lifetime: 1.25f
                );
                if (GameAudioManager.Instance != null)
                    GameAudioManager.Instance.PlayEnemyShoot();
                break;
        }
    }

    private void TickSpriteAnimation()
    {
        if (visualRenderer == null) return;

        Sprite[] activeSet;
        float fps;
        bool loop = true;

        switch (currentState)
        {
            case AIState.Patrol:
            case AIState.Chase:
                activeSet = walkFrames;
                fps = data != null && data.archetype == MonsterArchetype.FastChaser ? 10f : 6.5f;
                break;
            case AIState.Attack:
                activeSet = attackFrames;
                fps = 6f;
                loop = false;
                break;
            case AIState.Hurt:
                activeSet = hurtFrames;
                fps = 8f;
                loop = false;
                break;
            case AIState.Dead:
                activeSet = deathFrames;
                fps = 5f;
                loop = false;
                break;
            default:
                activeSet = idleFrames;
                fps = 3.2f;
                break;
        }

        if (activeSet == null || activeSet.Length == 0) return;

        animTimer += Time.deltaTime * fps;
        if (animTimer >= 1f)
        {
            animTimer -= 1f;
            if (loop)
                animFrameIndex = (animFrameIndex + 1) % activeSet.Length;
            else
                animFrameIndex = Mathf.Min(activeSet.Length - 1, animFrameIndex + 1);
        }

        Sprite spr = activeSet[Mathf.Clamp(animFrameIndex, 0, activeSet.Length - 1)];
        if (spr != null)
            visualRenderer.sprite = spr;
    }

    private void UpdateFacing(float horizontalDir)
    {
        if (visualRenderer == null || Mathf.Abs(horizontalDir) < 0.05f) return;
        // Tikus sprites face right by default; Golem & Jamur are symmetric front-facing
        visualRenderer.flipX = horizontalDir < 0f;
    }

    public void ApplyKnockback(Vector2 impulse, float duration = 0.15f)
    {
        knockbackVelocity = impulse;
        knockbackTimer = duration;
    }

    public void TakeDamage(int amount, Vector2 hitOrigin)
    {
        if (currentState == AIState.Dead || currentHealth <= 0) return;

        int dmg = Mathf.Max(1, amount);
        currentHealth = Mathf.Max(0, currentHealth - dmg);

        if (healthBar != null && data != null)
            healthBar.SetHealth(currentHealth, data.maxHealth);

        if (currentHealth <= 0)
        {
            DieAndPurify(allowLootDrop: true);
            return;
        }

        float resist = data != null ? data.knockbackResistance : 0.2f;
        Vector2 away = ((Vector2)transform.position - hitOrigin).normalized;
        ApplyKnockback(away * (5.0f * (1f - resist)), 0.14f);

        FloatingTextPopup.Spawn(transform.position, $"-{dmg}", PixelUIStyle.WaterClean, 4.3f);
        SparkleBurst.Spawn(transform.position, PixelUIStyle.WaterClean, 5, 2.1f);

        if (currentState != AIState.Attack)
            EnterState(AIState.Hurt, 0.14f);
    }

    private void HandleQuestCompleted()
    {
        if (IsAlive && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "FinalBoss")
            DieAndPurify(allowLootDrop: false);
    }

    public void DieAndPurify(bool allowLootDrop)
    {
        if (currentState == AIState.Dead) return;

        currentHealth = 0;
        desiredVelocity = Vector2.zero;
        knockbackVelocity = Vector2.zero;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (bodyCollider != null) bodyCollider.enabled = false;
        if (healthBar != null && data != null) healthBar.SetHealth(0, data.maxHealth);

        EnterState(AIState.Dead, 0.16f);
        if (visualRenderer != null)
        {
            if (deathFrames != null && deathFrames.Length > 0 && deathFrames[0] != null)
                visualRenderer.sprite = deathFrames[0];
            visualRenderer.color = new Color(1f, 1f, 1f, 0.65f);
        }

        try
        {
            GameRunStats.RecordSlimePurified();
            SparkleBurst.Spawn(transform.position, PixelUIStyle.MossBright, 12, 3.0f);
            FloatingTextPopup.Spawn(transform.position, "MURNI!", PixelUIStyle.MossBright, 4.5f);
            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayEnemyPurify();

            if (allowLootDrop && data != null && UnityEngine.Random.value <= data.dropRate)
                CollectiblePickup.SpawnSmartLootDrop(transform.position);

            OnAnyWasteMonsterDefeated?.Invoke(this);
        }
        finally
        {
            // Native engine destroy guarantees removal even if game pauses immediately after kill
            Destroy(gameObject, 0.15f);
        }
    }

    private void OnCollisionStay2D(Collision2D other)
    {
        if (!IsAlive || PauseController.IsGamePaused) return;
        if (other.gameObject.CompareTag("Player"))
        {
            if (Vector2.Distance(transform.position, other.transform.position) > 0.85f)
                return;
            int dmg = data != null ? Mathf.Max(1, data.attackDamage) : 1;
            other.gameObject.DamagePlayerIfPresent(dmg, transform.position);
        }
    }
}
