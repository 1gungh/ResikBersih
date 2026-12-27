using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Upgraded Final Boss Encounter:
/// - Raja Sampah with fierce multi-pattern bullet hell, minion summons, and overhead bar
/// - At <= 60% HP, awakens the terrifying original Horror Co-Boss "Malapetaka Limbah" (EldritchHorrorBoss)!
/// - Tracks combined Dual-Boss HUD health and only triggers the Ambulance Victory Cutscene once BOTH bosses fall.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class BossController : MonoBehaviour, IDamageable
{
    private enum AttackPattern
    {
        RadialToxicBurst,
        AimedSpreadFan,
        SludgeThrow,
        SpiralBarrage,
        SummonSewerPack
    }

    public static BossController ActiveRaja { get; private set; }

    [Header("Boss Identity & Stats")]
    public string bossName = "Raja Sampah";
    public int maxHealth = 28;
    public float moveSpeed = 2.05f;
    public float enragedSpeedMultiplier = 1.38f;
    public int contactDamage = 1;

    [Header("Arena Bounds")]
    public Vector2 arenaMin = new Vector2(-12f, -7.5f);
    public Vector2 arenaMax = new Vector2(13f, 5.4f);

    [Header("Attack Timing & Audio")]
    [FormerlySerializedAs("attackInterval")]
    public float attackInterval = 2.35f;
    public float sludgeLifetime = 4.6f;
    public AudioClip phase2BgmClip;

    public CombatFaction Faction => CombatFaction.Enemy;
    public bool IsAlive => !isDefeated && currentHealth > 0;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public static event Action OnBossDefeated;

    private int currentHealth;
    private bool isActiveBattle;
    private bool isEnraged;
    private bool horrorAwakened;
    private bool isDefeated;
    private bool victoryTriggered;
    private float attackTimer = 1.5f;
    private int patternIndex;
    private float spiralAngleOffset;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator animator;
    private MonsterWorldHealthBar worldBar;
    private Transform player;
    private Vector3 baseScale;

    private void Awake()
    {
        ActiveRaja = this;
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        baseScale = transform.localScale;
        if (rb != null)
        {
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        worldBar = gameObject.GetOrAddComponent<MonsterWorldHealthBar>();
        worldBar.Configure(1.25f, 1.85f, showWhenFull: false);
    }

    private void OnDestroy()
    {
        if (ActiveRaja == this)
            ActiveRaja = null;
    }

    private void Start()
    {
        player = SceneLookup.FindPlayerTransform();
        currentHealth = maxHealth;
        if (GameHUD.Instance != null)
            GameHUD.Instance.HideBossHealth();
    }

    public void BeginBattle(int totalTrashInArena)
    {
        // Never reset boss HP if the player already engaged Raja Sampah before talking to the NPC!
        if (isDefeated || isActiveBattle)
        {
            RefreshCombinedBossHud();
            return;
        }

        maxHealth = Mathf.Clamp(totalTrashInArena + 14, 24, 32);
        currentHealth = maxHealth;
        isActiveBattle = true;
        isEnraged = false;
        horrorAwakened = false;
        patternIndex = 0;
        attackTimer = 1.6f;

        if (worldBar != null)
            worldBar.SetHealth(currentHealth, maxHealth);

        RefreshCombinedBossHud();
        StoryOverlayUI.ShowBossIntroBanner(
            bossName,
            "Penguasa Limbah Kampung Melati - Bersihkan Arena & Tembak dengan Eco-Blaster!"
        );
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossRoar();
    }

    public static void RefreshCombinedBossHud()
    {
        if (GameHUD.Instance == null) return;

        bool rajaAlive = ActiveRaja != null && !ActiveRaja.isDefeated && ActiveRaja.currentHealth > 0;
        bool horrorAlive = EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive;

        if (!rajaAlive && !horrorAlive)
        {
            GameHUD.Instance.HideBossHealth();
            return;
        }

        if (rajaAlive && horrorAlive)
        {
            int cur = ActiveRaja.currentHealth + EldritchHorrorBoss.ActiveInstance.CurrentHealth;
            int max = ActiveRaja.maxHealth + EldritchHorrorBoss.ActiveInstance.MaxHealth;
            GameHUD.Instance.UpdateBossHealth("Raja Sampah & Malapetaka Limbah", cur, max);
        }
        else if (rajaAlive)
        {
            GameHUD.Instance.UpdateBossHealth(ActiveRaja.bossName, ActiveRaja.currentHealth, ActiveRaja.maxHealth);
        }
        else
        {
            EldritchHorrorBoss h = EldritchHorrorBoss.ActiveInstance;
            GameHUD.Instance.UpdateBossHealth(h.horrorTitle, h.CurrentHealth, h.MaxHealth);
        }
    }

    public void TakeDamage(int amount, Vector2 hitOrigin)
    {
        TakePurifyDamage(Mathf.Max(1, amount), fromTrash: false);
    }

    public void TakePurifyDamage(int amount = 2, bool fromTrash = true)
    {
        if (isDefeated)
        {
            // Redirect arena trash purification damage onto Malapetaka Limbah if Raja Sampah already fell!
            if (fromTrash && EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive)
                EldritchHorrorBoss.ActiveInstance.TakeDamage(amount, transform.position);
            return;
        }

        if (!isActiveBattle)
            BeginBattle(14);

        currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, amount));
        if (worldBar != null)
            worldBar.SetHealth(currentHealth, maxHealth);

        // Immediately execute death the instant Raja Sampah reaches 0 HP!
        if (currentHealth <= 0)
        {
            HandleRajaFallen();
            return;
        }

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossHit();

        SparkleBurst.Spawn(transform.position, fromTrash ? PixelUIStyle.MossBright : PixelUIStyle.WaterClean, fromTrash ? 12 : 5, 3.2f);
        FloatingTextPopup.Spawn(transform.position, $"-{amount}", fromTrash ? PixelUIStyle.MossBright : PixelUIStyle.WaterClean, fromTrash ? 5.0f : 4.2f);
        StartCoroutine(HitFlashRoutine());

        // Enrage Raja Sampah at <= 50% HP (Malapetaka Limbah now erupts cleanly as Phase 2 right when Raja Sampah dies!)
        if (!isEnraged && currentHealth <= maxHealth / 2)
        {
            isEnraged = true;
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowToast("Raja Sampah mengamuk! Waspadai rentetan spiral racun!", 2.8f);
        }

        RefreshCombinedBossHud();
    }

    private void Update()
    {
        if (currentHealth <= 0 && !isDefeated)
        {
            HandleRajaFallen();
            return;
        }

        if (!isActiveBattle || isDefeated || PauseController.IsGamePaused)
            return;

        if (player == null)
            player = SceneLookup.FindPlayerTransform();

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            attackTimer = isEnraged ? attackInterval * 0.72f : attackInterval;
            ExecuteNextAttackPattern();
        }
    }

    private void ExecuteNextAttackPattern()
    {
        AttackPattern[] cycle = isEnraged
            ? new[]
            {
                AttackPattern.SpiralBarrage,
                AttackPattern.AimedSpreadFan,
                AttackPattern.RadialToxicBurst,
                AttackPattern.SludgeThrow,
                AttackPattern.SummonSewerPack
            }
            : new[]
            {
                AttackPattern.RadialToxicBurst,
                AttackPattern.AimedSpreadFan,
                AttackPattern.SludgeThrow,
                AttackPattern.SummonSewerPack
            };

        AttackPattern chosen = cycle[patternIndex % cycle.Length];
        patternIndex++;

        switch (chosen)
        {
            case AttackPattern.RadialToxicBurst:
                EmitRadialBurst(isEnraged ? 12 : 9, 5.5f);
                break;

            case AttackPattern.AimedSpreadFan:
                EmitAimedSpread(isEnraged ? 5 : 4, 48f, 6.7f);
                break;

            case AttackPattern.SpiralBarrage:
                StartCoroutine(SpiralBarrageRoutine());
                break;

            case AttackPattern.SludgeThrow:
                SpawnToxicSludge();
                break;

            case AttackPattern.SummonSewerPack:
                SummonCorruptedMinions();
                break;
        }
    }

    private void SummonCorruptedMinions()
    {
        // Cap active arena minions so combat stays intense yet fair
        WasteMonsterController[] active = FindObjectsByType<WasteMonsterController>(FindObjectsSortMode.None);
        if (active != null && active.Length >= 3)
        {
            EmitRadialBurst(8, 5.4f);
            return;
        }

        MonsterDataSO ratData = MonsterDataSO.LoadOrCreatePreset(MonsterArchetype.FastChaser);
        Vector2 p1 = new Vector2(Mathf.Clamp(transform.position.x - 2.2f, arenaMin.x + 1f, arenaMax.x - 1f), Mathf.Clamp(transform.position.y - 1.2f, arenaMin.y + 1f, arenaMax.y - 1f));
        Chapter1MonsterSpawner.SpawnSingleMonster(ratData, p1);
        SparkleBurst.Spawn(p1, PixelUIStyle.CrimsonBright, 8, 2.5f);
    }

    private void EmitRadialBurst(int bulletCount, float speed)
    {
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayEnemyShoot();
        float step = (Mathf.PI * 2f) / bulletCount;
        float offset = patternIndex * 0.25f;

        for (int i = 0; i < bulletCount; i++)
        {
            float angle = i * step + offset;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Projectile.Spawn(transform.position, dir, speed, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", Color.white, 0.95f, 1.55f);
        }
    }

    private void EmitAimedSpread(int count, float totalAngleDeg, float speed)
    {
        if (player == null) return;
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayEnemyShoot();
        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        float centerAngle = Mathf.Atan2(toPlayer.y, toPlayer.x);
        float halfSpan = totalAngleDeg * 0.5f * Mathf.Deg2Rad;

        for (int i = 0; i < count; i++)
        {
            float t = count > 1 ? (float)i / (count - 1) : 0.5f;
            float angle = centerAngle + Mathf.Lerp(-halfSpan, halfSpan, t);
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Projectile.Spawn(transform.position, dir, speed, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", Color.white, 0.95f, 1.55f);
        }
    }

    private IEnumerator SpiralBarrageRoutine()
    {
        for (int wave = 0; wave < 4; wave++)
        {
            if (isDefeated) yield break;
            while (PauseController.IsGamePaused) yield return null;

            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayEnemyShoot();
            for (int arm = 0; arm < 4; arm++)
            {
                float angle = spiralAngleOffset + (arm * Mathf.PI * 0.5f);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                Projectile.Spawn(transform.position, dir, 4.9f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(1f, 0.85f, 0.9f, 1f), 0.95f, 1.60f);
            }
            spiralAngleOffset += 0.42f;
            yield return new WaitForSeconds(0.18f);
        }
    }

    private void FixedUpdate()
    {
        if (!isActiveBattle || isDefeated || PauseController.IsGamePaused || rb == null)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        if (player == null) return;

        Vector2 currentPos = rb.position;
        Vector2 clampedPlayer = new Vector2(
            Mathf.Clamp(player.position.x, arenaMin.x, arenaMax.x),
            Mathf.Clamp(player.position.y, arenaMin.y, arenaMax.y)
        );

        Vector2 toTarget = clampedPlayer - currentPos;
        float dist = toTarget.magnitude;
        float speed = isEnraged ? moveSpeed * enragedSpeedMultiplier : moveSpeed;

        if (dist > 0.25f)
        {
            Vector2 nextPos = currentPos + toTarget.normalized * (speed * Time.fixedDeltaTime);
            nextPos.x = Mathf.Clamp(nextPos.x, arenaMin.x, arenaMax.x);
            nextPos.y = Mathf.Clamp(nextPos.y, arenaMin.y, arenaMax.y);
            rb.MovePosition(nextPos);

            if (sr != null && Mathf.Abs(toTarget.x) > 0.05f)
                sr.flipX = toTarget.x < 0f;
        }

        if (animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash("Run")) && dist > 0.3f)
        {
            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            if (!st.IsName("Run")) animator.Play("Run");
        }
    }

    private void EnterEnragedHorrorPhase()
    {
        if (horrorAwakened) return;
        isEnraged = true;
        horrorAwakened = true;

        if (phase2BgmClip != null && GameAudioManager.Instance != null)
            GameAudioManager.Instance.SwitchToOverrideBgm(phase2BgmClip, 1.05f);

        // Spawn tactical supplies & awaken the terrifying Phase 2 Eldritch Horror Boss from Raja Sampah's remains!
        CollectiblePickup.Spawn(new Vector3(-3.2f, -2.2f, 0f), PickupKind.HealHeart, 2);
        CollectiblePickup.Spawn(new Vector3(3.2f, -2.2f, 0f), PickupKind.ArmorShield, 1);
        CollectiblePickup.Spawn(new Vector3(0f, -3.6f, 0f), PickupKind.EcoWaveCharge, 1);
        CollectiblePickup.Spawn(new Vector3(0f, -1.6f, 0f), PickupKind.AmmoRefill, 1);

        Vector3 horrorSpawn = new Vector3(
            Mathf.Clamp(transform.position.x, -4.5f, 4.5f),
            Mathf.Clamp(transform.position.y, -1.5f, 3.2f),
            0f
        );
        EldritchHorrorBoss horror = EldritchHorrorBoss.SpawnInArena(horrorSpawn, arenaMin, arenaMax);
        horror.OnHorrorDefeated -= CheckAllBossesVanquished;
        horror.OnHorrorDefeated += CheckAllBossesVanquished;

        if (GameHUD.Instance != null)
            GameHUD.Instance.ShowToast("FASE 2: Dari bangkai Raja Sampah bangkit 'Malapetaka Limbah'!", 4.0f);

        RefreshCombinedBossHud();
    }

    private void SpawnToxicSludge()
    {
        Sprite toxicSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_toxic_hazard", 16f);
        if (player == null || toxicSprite == null) return;

        int count = isEnraged ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            // Cap throw distance to <= 4.2 units from Raja Sampah (never snipes under player's feet across the arena!)
            Vector2 towardPlayer = (Vector2)(player.position - transform.position);
            if (towardPlayer.magnitude > 4.2f)
                towardPlayer = towardPlayer.normalized * 4.2f;
            Vector2 jitter = UnityEngine.Random.insideUnitCircle * 1.1f;

            Vector3 spawnPos = new Vector3(
                Mathf.Clamp(transform.position.x + towardPlayer.x + jitter.x, arenaMin.x + 0.5f, arenaMax.x - 0.5f),
                Mathf.Clamp(transform.position.y + towardPlayer.y + jitter.y, arenaMin.y + 0.5f, arenaMax.y - 0.5f),
                0f
            );

            GameObject puddle = new GameObject("ToxicSludge");
            puddle.transform.position = spawnPos;
            puddle.transform.localScale = Vector3.one * 0.95f;

            SpriteRenderer psr = puddle.AddComponent<SpriteRenderer>();
            psr.sprite = toxicSprite;
            psr.sortingLayerName = "ground_detail";
            psr.sortingOrder = 5;

            CircleCollider2D col = puddle.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.40f;

            ToxicSludgeHazard hazard = puddle.AddComponent<ToxicSludgeHazard>();
            hazard.warmupTime = 0.95f;
            hazard.lifetime = sludgeLifetime;
            hazard.damage = 1;
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        if (sr != null) sr.color = new Color(0.55f, 1f, 0.6f, 1f);
        transform.localScale = baseScale * 1.07f;
        yield return new WaitForSeconds(0.10f);
        if (sr != null) sr.color = isEnraged ? new Color(1f, 0.72f, 0.72f, 1f) : Color.white;
        transform.localScale = baseScale;
    }

    private void HandleRajaFallen()
    {
        if (isDefeated) return;

        isDefeated = true;
        isActiveBattle = false;
        currentHealth = 0;

        StopAllCoroutines();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (animator != null) animator.enabled = false;

        SpriteRenderer[] allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
            if (allRenderers[i] != null) allRenderers[i].enabled = false;

        Collider2D[] allCols = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < allCols.Length; i++)
            if (allCols[i] != null) allCols[i].enabled = false;

        if (worldBar != null) worldBar.SetHealth(0, maxHealth);
        Projectile.ClearAllEnemyProjectiles(transform.position, 999f);

        CameraEffects.Shake(0.28f, 0.35f);
        SparkleBurst.Spawn(transform.position, PixelUIStyle.BrassGold, 18, 3.8f);
        FloatingTextPopup.Spawn(transform.position, "RAJA SAMPAH TUMBANG!", PixelUIStyle.BrassGold, 4.8f);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossDefeat();

        // Erupt Phase 2 Boss (Malapetaka Limbah) cleanly right as Raja Sampah dies!
        if (!horrorAwakened)
            EnterEnragedHorrorPhase();

        RefreshCombinedBossHud();
        CheckAllBossesVanquished();
    }

    private void CheckAllBossesVanquished()
    {
        if (victoryTriggered) return;
        if (!isDefeated) return;
        if (EldritchHorrorBoss.ActiveInstance != null && EldritchHorrorBoss.ActiveInstance.IsAlive)
        {
            if (GameHUD.Instance != null)
                GameHUD.Instance.ShowToast("Raja Sampah kalah! Tuntaskan Malapetaka Limbah untuk menyelamatkan desa!", 3.5f);
            return;
        }

        victoryTriggered = true;
        Projectile.ClearAllEnemyProjectiles(transform.position, 999f);
        if (GameHUD.Instance != null)
            GameHUD.Instance.HideBossHealth();

        foreach (ToxicSludgeHazard h in FindObjectsByType<ToxicSludgeHazard>(FindObjectsSortMode.None))
            if (h != null) Destroy(h.gameObject);

        foreach (SlimeMonster slime in FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None))
            if (slime != null && slime.IsAlive) slime.Purify(dropLoot: false);

        foreach (WasteMonsterController wm in FindObjectsByType<WasteMonsterController>(FindObjectsSortMode.None))
            if (wm != null && wm.IsAlive) wm.DieAndPurify(allowLootDrop: false);

        OnBossDefeated?.Invoke();
        StartCoroutine(FinalVictorySequenceRoutine());
    }

    private IEnumerator FinalVictorySequenceRoutine()
    {
        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(UnityEngine.Random.Range(-1.4f, 1.4f), UnityEngine.Random.Range(-1.2f, 1.2f), 0f);
            SparkleBurst.Spawn(transform.position + offset, PixelUIStyle.BrassGold, 15, 3.8f);
            yield return new WaitForSecondsRealtime(0.16f);
        }

        yield return new WaitForSecondsRealtime(0.35f);

        GameManager gm = FindFirstObjectByType<GameManager>();
        WinManager wm = gm == null ? FindFirstObjectByType<WinManager>() : null;

        AmbulanceVictoryCutscene.Play(() =>
        {
            if (gm != null)
                gm.WinGame();
            else if (wm != null)
                wm.ShowWinPanel();
        });

        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other) => TryDamagePlayer(other.gameObject);
    private void OnCollisionStay2D(Collision2D other) => TryDamagePlayer(other.gameObject);

    private void TryDamagePlayer(GameObject go)
    {
        if (!isActiveBattle || isDefeated || PauseController.IsGamePaused) return;
        if (go == null || !go.CompareTag("Player")) return;
        if (Vector2.Distance(transform.position, go.transform.position) > 0.92f) return;
        go.DamagePlayerIfPresent(contactDamage, transform.position);
    }
}

/// <summary>
/// Telegraphed toxic sludge puddle spawned by Raja Sampah & Malapetaka Limbah; warns briefly before dealing damage.
/// </summary>
public class ToxicSludgeHazard : MonoBehaviour
{
    public float warmupTime = 0.65f;
    public float lifetime = 4.5f;
    public int damage = 1;

    private float elapsed;
    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (PauseController.IsGamePaused) return;
        elapsed += Time.deltaTime;

        if (sr != null)
        {
            if (elapsed < warmupTime)
            {
                float pulse = 0.35f + 0.25f * Mathf.Sin(elapsed * 20f);
                sr.color = new Color(0.8f, 1f, 0.3f, pulse);
            }
            else if (elapsed > lifetime - 0.8f)
            {
                float fade = Mathf.Clamp01((lifetime - elapsed) / 0.8f);
                sr.color = new Color(1f, 1f, 1f, fade);
            }
            else
            {
                sr.color = Color.white;
            }
        }

        if (elapsed >= lifetime)
            Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (elapsed < warmupTime || PauseController.IsGamePaused) return;
        if (!other.CompareTag("Player")) return;
        other.gameObject.DamagePlayerIfPresent(damage, transform.position);
    }
}
