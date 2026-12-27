using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Original terrifying co-boss / Phase-2 horror abomination ("Malapetaka Limbah - Wujud Kutukan TPA").
/// Features 64x64 multi-eyed eldritch pixel art, pulsing dark aura, Predatory Shadow Lunge,
/// Double-Helix Bullet Hell, 5-Eye Crimson Needle Fan, and Acid Pit Eruptions.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class EldritchHorrorBoss : MonoBehaviour, IDamageable
{
    private enum HorrorPattern
    {
        PredatoryShadowLunge,
        DoubleHelixSpiral,
        FiveEyeCrimsonFan,
        AcidPitEruption
    }

    public static EldritchHorrorBoss ActiveInstance { get; private set; }

    public string horrorTitle = "Malapetaka Limbah";
    public int maxHealth = 26;
    public float baseMoveSpeed = 2.05f;
    public int contactDamage = 1;
    public Vector2 arenaMin = new Vector2(-12.5f, -8.5f);
    public Vector2 arenaMax = new Vector2(13.5f, 5.8f);

    public CombatFaction Faction => CombatFaction.Enemy;
    public bool IsAlive => !isDefeated && currentHealth > 0;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public event Action OnHorrorDefeated;

    private int currentHealth;
    private bool isDefeated;
    private bool isLunging;
    private Vector2 lungeVelocity;

    private Rigidbody2D rb;
    private CircleCollider2D bodyCol;
    private SpriteRenderer visualSr;
    private Transform darkAura;
    private MonsterWorldHealthBar worldBar;
    private Transform player;

    private Sprite[] idleFrames;
    private Sprite[] attackFrames;
    private Sprite[] hurtFrames;
    private Sprite[] deathFrames;

    private float animTimer;
    private int animIdx;
    private float hurtFlashTimer;
    private float attackVisualTimer;

    private float attackCooldown = 2.1f;
    private int patternCursor;
    private float helixAngle;

    public static EldritchHorrorBoss SpawnInArena(Vector3 spawnPos, Vector2 minBounds, Vector2 maxBounds)
    {
        if (ActiveInstance != null && ActiveInstance.IsAlive)
            return ActiveInstance;

        GameObject go = new GameObject("Boss_MalapetakaLimbah");
        go.tag = "Boss";
        go.transform.position = spawnPos;

        EldritchHorrorBoss boss = go.AddComponent<EldritchHorrorBoss>();
        boss.arenaMin = minBounds;
        boss.arenaMax = maxBounds;
        boss.InitializeHorror();
        return boss;
    }

    private void Awake()
    {
        ActiveInstance = this;
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.freezeRotation = true;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        bodyCol = GetComponent<CircleCollider2D>();
        bodyCol.isTrigger = true;
        bodyCol.radius = 0.95f;
    }

    private void OnDestroy()
    {
        if (ActiveInstance == this)
            ActiveInstance = null;
    }

    private void InitializeHorror()
    {
        currentHealth = maxHealth;

        // Pulsing dark crimson-abyss aura under the horror boss
        Sprite glowSpr = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_vignette_light", 16f);
        if (glowSpr != null)
        {
            GameObject auraGo = new GameObject("HorrorAbyssAura");
            auraGo.transform.SetParent(transform, false);
            auraGo.transform.localScale = Vector3.one * 1.45f;
            SpriteRenderer asr = auraGo.AddComponent<SpriteRenderer>();
            asr.sprite = glowSpr;
            asr.color = new Color(0.75f, 0.08f, 0.22f, 0.42f);
            asr.sortingLayerName = "ground_detail";
            asr.sortingOrder = 6;
            darkAura = auraGo.transform;
        }

        GameObject visGo = new GameObject("Visual");
        visGo.transform.SetParent(transform, false);
        visGo.transform.localScale = Vector3.one * 1.15f;
        visualSr = visGo.AddComponent<SpriteRenderer>();
        visualSr.sortingLayerName = "Player";
        visualSr.sortingOrder = 11;

        idleFrames = LoadFrames("idle", 3);
        attackFrames = LoadFrames("attack", 2);
        hurtFrames = LoadFrames("hurt", 1);
        deathFrames = LoadFrames("death", 2);

        if (idleFrames[0] != null)
            visualSr.sprite = idleFrames[0];

        worldBar = gameObject.GetOrAddComponent<MonsterWorldHealthBar>();
        worldBar.Configure(2.15f, 1.85f, showWhenFull: true);
        worldBar.SetHealth(currentHealth, maxHealth);

        player = SceneLookup.FindPlayerTransform();

        // Dramatic Eruption FX
        CameraEffects.Shake(0.36f, 0.45f);
        EcoWaveRing.Spawn(transform.position, 5.5f);
        SparkleBurst.Spawn(transform.position, new Color(0.95f, 0.2f, 0.35f, 1f), 20, 4.2f);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossRoar();

        StoryOverlayUI.ShowBossIntroBanner(
            "MALAPETAKA LIMBAH",
            "Kutukan Inti Polusi TPA Bangkit! Gunakan Dodge Roll [Spasi] & Eco-Wave [Q]!"
        );
    }

    private Sprite[] LoadFrames(string state, int count)
    {
        Sprite[] list = new Sprite[count];
        for (int i = 0; i < count; i++)
            list[i] = ResourceSpriteCache.LoadSprite($"Sprites/Boss/malapetaka_{state}_{i}", 16f);
        return list;
    }

    private void Update()
    {
        if (currentHealth <= 0 && !isDefeated)
        {
            ExecuteImmediateDeath();
            return;
        }

        if (isDefeated || PauseController.IsGamePaused || GameManager.IsGameEnded)
            return;

        if (player == null)
            player = SceneLookup.FindPlayerTransform();

        if (hurtFlashTimer > 0f)
            hurtFlashTimer -= Time.deltaTime;
        if (attackVisualTimer > 0f)
            attackVisualTimer -= Time.deltaTime;

        if (darkAura != null)
        {
            float pulse = 1.45f + 0.18f * Mathf.Sin(Time.time * 5.2f);
            darkAura.localScale = Vector3.one * pulse;
        }

        TickSpriteFrames();

        if (!isLunging)
        {
            attackCooldown -= Time.deltaTime;
            if (attackCooldown <= 0f)
            {
                bool enragedSolo = currentHealth <= maxHealth / 2;
                attackCooldown = enragedSolo ? 1.65f : 2.15f;
                TriggerNextHorrorAttack();
            }
        }
    }

    private void FixedUpdate()
    {
        if (isDefeated || PauseController.IsGamePaused || rb == null)
            return;

        Vector2 pos = rb.position;
        if (isLunging)
        {
            Vector2 next = pos + lungeVelocity * Time.fixedDeltaTime;
            next.x = Mathf.Clamp(next.x, arenaMin.x, arenaMax.x);
            next.y = Mathf.Clamp(next.y, arenaMin.y, arenaMax.y);
            rb.MovePosition(next);
            return;
        }

        if (player == null) return;

        // Predatory weaving stalk movement (orbits slightly while closing distance)
        Vector2 toPlayer = (Vector2)player.position - pos;
        float dist = toPlayer.magnitude;
        if (dist > 0.4f)
        {
            Vector2 dir = toPlayer.normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x) * (Mathf.Sin(Time.time * 2.4f) * 0.55f);
            Vector2 moveDir = (dir + perp).normalized;
            Vector2 next = pos + moveDir * (baseMoveSpeed * Time.fixedDeltaTime);
            next.x = Mathf.Clamp(next.x, arenaMin.x, arenaMax.x);
            next.y = Mathf.Clamp(next.y, arenaMin.y, arenaMax.y);
            rb.MovePosition(next);
        }
    }

    private void TriggerNextHorrorAttack()
    {
        HorrorPattern[] sequence =
        {
            HorrorPattern.FiveEyeCrimsonFan,
            HorrorPattern.PredatoryShadowLunge,
            HorrorPattern.DoubleHelixSpiral,
            HorrorPattern.AcidPitEruption
        };

        HorrorPattern chosen = sequence[patternCursor % sequence.Length];
        patternCursor++;
        attackVisualTimer = 0.65f;

        switch (chosen)
        {
            case HorrorPattern.PredatoryShadowLunge:
                StartCoroutine(ShadowLungeRoutine());
                break;
            case HorrorPattern.DoubleHelixSpiral:
                StartCoroutine(DoubleHelixRoutine());
                break;
            case HorrorPattern.FiveEyeCrimsonFan:
                FireFiveEyeCrimsonFan();
                break;
            case HorrorPattern.AcidPitEruption:
                SpawnAcidPitTriplet();
                break;
        }
    }

    private IEnumerator ShadowLungeRoutine()
    {
        if (player == null) yield break;

        isLunging = true;
        lungeVelocity = Vector2.zero;
        FloatingTextPopup.Spawn(transform.position, "SERGAP!", PixelUIStyle.CrimsonBright, 5.0f);

        // 0.42s Windup telegraph before dash
        float windup = 0f;
        while (windup < 0.42f)
        {
            if (isDefeated) yield break;
            if (!PauseController.IsGamePaused)
                windup += Time.deltaTime;
            yield return null;
        }

        Vector2 dashDir = player != null
            ? ((Vector2)(player.position - transform.position)).normalized
            : Vector2.down;
        if (dashDir.sqrMagnitude < 0.01f) dashDir = Vector2.down;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossRoar();

        lungeVelocity = dashDir * 10.5f;
        float dashTime = 0f;
        float trailTick = 0f;
        while (dashTime < 0.42f)
        {
            if (isDefeated) yield break;
            if (!PauseController.IsGamePaused)
            {
                dashTime += Time.deltaTime;
                trailTick += Time.deltaTime;
                if (trailTick >= 0.11f)
                {
                    trailTick = 0f;
                    Vector2 side = new Vector2(-dashDir.y, dashDir.x);
                    Projectile.Spawn(transform.position, side, 3.6f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(0.85f, 1f, 0.45f, 1f), 0.90f, 1.45f);
                    Projectile.Spawn(transform.position, -side, 3.6f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(0.85f, 1f, 0.45f, 1f), 0.90f, 1.45f);
                }
            }
            yield return null;
        }

        lungeVelocity = Vector2.zero;
        isLunging = false;

        // Slam arrival 10-bullet shockwave ring
        CameraEffects.Shake(0.20f, 0.22f);
        for (int i = 0; i < 10; i++)
        {
            float ang = i * (Mathf.PI * 2f / 10f);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Projectile.Spawn(transform.position, dir, 4.8f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(1f, 0.35f, 0.45f, 1f), 0.95f, 1.50f);
        }
    }

    private IEnumerator DoubleHelixRoutine()
    {
        for (int wave = 0; wave < 5; wave++)
        {
            if (isDefeated) yield break;
            while (PauseController.IsGamePaused) yield return null;

            if (GameAudioManager.Instance != null)
                GameAudioManager.Instance.PlayEnemyShoot();

            for (int arm = 0; arm < 3; arm++)
            {
                float a1 = helixAngle + arm * (Mathf.PI * 2f / 3f);
                float a2 = -helixAngle + arm * (Mathf.PI * 2f / 3f) + 0.35f;

                Projectile.Spawn(transform.position, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)), 4.7f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(1f, 0.32f, 0.42f, 1f), 0.95f, 1.60f);
                Projectile.Spawn(transform.position, new Vector2(Mathf.Cos(a2), Mathf.Sin(a2)), 4.2f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(0.75f, 1f, 0.45f, 1f), 0.90f, 1.60f);
            }

            helixAngle += 0.36f;
            yield return new WaitForSeconds(0.18f);
        }
    }

    private void FireFiveEyeCrimsonFan()
    {
        if (player == null) return;
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayEnemyShoot();

        Vector2 toPlayer = ((Vector2)(player.position - transform.position)).normalized;
        float center = Mathf.Atan2(toPlayer.y, toPlayer.x);
        const int count = 5;
        float halfSpan = 34f * Mathf.Deg2Rad;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            float ang = center + Mathf.Lerp(-halfSpan, halfSpan, t);
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Projectile.Spawn(transform.position, dir, 5.8f, 1, CombatFaction.Enemy, "Sprites/UI_FX/spr_toxic_bullet", new Color(1f, 0.25f, 0.36f, 1f), 0.95f, 1.50f);
        }
    }

    private void SpawnAcidPitTriplet()
    {
        if (player == null) return;
        Sprite toxicSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_toxic_hazard", 16f);
        if (toxicSprite == null) return;

        for (int i = 0; i < 2; i++)
        {
            // Cap acid eruption range to <= 4.2 units around the boss (never hits a player who kept safe distance!)
            Vector2 towardPlayer = (Vector2)(player.position - transform.position);
            if (towardPlayer.magnitude > 4.2f)
                towardPlayer = towardPlayer.normalized * 4.2f;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.2f;
            Vector3 pos = new Vector3(
                Mathf.Clamp(transform.position.x + towardPlayer.x + offset.x, arenaMin.x + 0.6f, arenaMax.x - 0.6f),
                Mathf.Clamp(transform.position.y + towardPlayer.y + offset.y, arenaMin.y + 0.6f, arenaMax.y - 0.6f),
                0f
            );

            GameObject puddle = new GameObject("EldritchAcidPool");
            puddle.transform.position = pos;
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
            hazard.lifetime = 4.2f;
            hazard.damage = 1;
        }
    }

    private void TickSpriteFrames()
    {
        if (visualSr == null) return;

        if (hurtFlashTimer > 0f && hurtFrames != null && hurtFrames.Length > 0 && hurtFrames[0] != null)
        {
            visualSr.sprite = hurtFrames[0];
            return;
        }

        Sprite[] set = (attackVisualTimer > 0f || isLunging) ? attackFrames : idleFrames;
        if (set == null || set.Length == 0) return;

        animTimer += Time.deltaTime * (isLunging ? 10f : 5.5f);
        if (animTimer >= 1f)
        {
            animTimer -= 1f;
            animIdx = (animIdx + 1) % set.Length;
        }

        Sprite s = set[animIdx % set.Length];
        if (s != null)
            visualSr.sprite = s;
    }

    public void TakeDamage(int amount, Vector2 hitOrigin)
    {
        if (isDefeated || currentHealth <= 0) return;

        int dmg = Mathf.Max(1, amount);
        int prevHp = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - dmg);

        if (worldBar != null)
            worldBar.SetHealth(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            ExecuteImmediateDeath();
            return;
        }

        hurtFlashTimer = 0.09f;

        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossHit();

        FloatingTextPopup.Spawn(transform.position, $"-{dmg}", PixelUIStyle.CrimsonBright, 4.6f);
        SparkleBurst.Spawn(transform.position, new Color(1f, 0.4f, 0.55f, 1f), 6, 2.8f);

        // Drop a tactical emergency supply when crossing 50% HP
        if (prevHp > maxHealth / 2 && currentHealth <= maxHealth / 2)
        {
            CollectiblePickup.Spawn(transform.position + new Vector3(1.5f, -0.8f, 0f), PickupKind.HealHeart, 2);
            CollectiblePickup.Spawn(transform.position + new Vector3(-1.5f, -0.8f, 0f), PickupKind.AmmoRefill, 1);
        }

        BossController.RefreshCombinedBossHud();
    }

    private void ExecuteImmediateDeath()
    {
        if (isDefeated) return;
        isDefeated = true;
        isLunging = false;
        currentHealth = 0;

        StopAllCoroutines();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (bodyCol != null) bodyCol.enabled = false;
        if (worldBar != null) worldBar.SetHealth(0, maxHealth);
        if (visualSr != null) visualSr.enabled = false;
        if (darkAura != null) darkAura.gameObject.SetActive(false);

        Projectile.ClearAllEnemyProjectiles(transform.position, 999f);
        CameraEffects.Shake(0.35f, 0.45f);
        FloatingTextPopup.Spawn(transform.position, "MALAPETAKA MUSNAH!", PixelUIStyle.BrassGold, 4.9f);
        SparkleBurst.Spawn(transform.position, PixelUIStyle.BrassGold, 22, 4.2f);
        if (GameAudioManager.Instance != null)
            GameAudioManager.Instance.PlayBossDefeat();

        try
        {
            BossController.RefreshCombinedBossHud();
            OnHorrorDefeated?.Invoke();
        }
        finally
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (isDefeated || PauseController.IsGamePaused) return;
        if (other.CompareTag("Player"))
        {
            if (Vector2.Distance(transform.position, other.transform.position) > 0.85f)
                return;
            other.gameObject.DamagePlayerIfPresent(contactDamage, transform.position);
        }
    }
}
