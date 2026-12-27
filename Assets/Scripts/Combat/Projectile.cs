using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Object-pooled projectile entity for both Player Eco-Blaster shots and Enemy/Boss Toxic Orbs.
/// Eliminates runtime Instantiate/Destroy GC spikes during intense bullet-hell fights,
/// and maintains an O(k) active enemy-projectile registry for Eco-Wave (Blank) clearing.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class Projectile : MonoBehaviour
{
    private static readonly HashSet<Projectile> ActiveEnemyProjectiles = new HashSet<Projectile>();
    private static readonly Queue<Projectile> Pool = new Queue<Projectile>();
    private static bool sceneHookRegistered;

    private CombatFaction ownerFaction;
    private Vector2 velocity;
    private int damage;
    private float lifetime;
    private Color impactColor;
    private bool isPooled;

    private SpriteRenderer cachedRenderer;
    private CircleCollider2D cachedCollider;

    private static void EnsureSceneHook()
    {
        if (sceneHookRegistered) return;
        sceneHookRegistered = true;
        SceneManager.sceneUnloaded += _ =>
        {
            ActiveEnemyProjectiles.Clear();
            Pool.Clear();
        };
    }

    public static void Spawn(
        Vector3 worldPos,
        Vector2 direction,
        float speed,
        int damage,
        CombatFaction faction,
        string spriteResource,
        Color tint,
        float scale = 1f,
        float lifetime = 2.6f)
    {
        EnsureSceneHook();

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;
        direction.Normalize();

        Projectile proj = AcquireFromPool(worldPos);
        Transform tr = proj.transform;
        tr.localScale = Vector3.one * scale;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        tr.rotation = Quaternion.Euler(0f, 0f, angle);

        proj.cachedRenderer.sprite = ResourceSpriteCache.LoadSprite(spriteResource, 16f);
        proj.cachedRenderer.color = tint;
        proj.cachedCollider.radius = faction == CombatFaction.Player ? 0.30f : 0.24f;

        proj.Activate(faction, direction * speed, damage, lifetime, tint);
    }

    private static Projectile AcquireFromPool(Vector3 spawnPos)
    {
        while (Pool.Count > 0)
        {
            Projectile candidate = Pool.Dequeue();
            if (candidate != null)
            {
                candidate.transform.position = spawnPos;
                return candidate;
            }
        }

        GameObject go = new GameObject("PooledProjectile");
        go.transform.position = spawnPos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 18;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;

        Projectile created = go.AddComponent<Projectile>();
        created.cachedRenderer = sr;
        created.cachedCollider = col;
        return created;
    }

    public static int ClearAllEnemyProjectiles(Vector3 waveCenter, float radius)
    {
        List<Projectile> toClear = new List<Projectile>(ActiveEnemyProjectiles);
        int cleared = 0;

        for (int i = 0; i < toClear.Count; i++)
        {
            Projectile proj = toClear[i];
            if (proj == null || proj.isPooled) continue;
            if (Vector2.Distance(proj.transform.position, waveCenter) <= radius)
            {
                SparkleBurst.Spawn(proj.transform.position, new Color(0.6f, 0.95f, 1f, 1f), 5, 2.0f);
                proj.DespawnToPool();
                cleared++;
            }
        }
        return cleared;
    }

    private void Activate(CombatFaction faction, Vector2 vel, int dmg, float life, Color impact)
    {
        isPooled = false;
        ownerFaction = faction;
        velocity = vel;
        damage = dmg;
        lifetime = life;
        impactColor = impact;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (ownerFaction == CombatFaction.Enemy)
            ActiveEnemyProjectiles.Add(this);
    }

    public void DespawnToPool()
    {
        if (isPooled) return;
        isPooled = true;
        ActiveEnemyProjectiles.Remove(this);
        gameObject.SetActive(false);
        Pool.Enqueue(this);
    }

    private void OnDestroy()
    {
        ActiveEnemyProjectiles.Remove(this);
    }

    private void Update()
    {
        if (isPooled || PauseController.IsGamePaused) return;

        transform.position += (Vector3)(velocity * Time.deltaTime);
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
            DespawnToPool();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isPooled || PauseController.IsGamePaused) return;

        IDamageable target = other.FindDamageable();
        if (target != null)
        {
            if (target.Faction == ownerFaction || !target.IsAlive)
                return;

            target.TakeDamage(damage, transform.position);
            SparkleBurst.Spawn(transform.position, impactColor, 6, 2.4f);
            DespawnToPool();
            return;
        }

        // Stop against solid walls/obstacles only (ignore triggers, Layer 4 Water, pickups, trash)
        if (!other.isTrigger &&
            other.gameObject.layer != 4 &&
            !other.CompareTag("Player") &&
            !other.CompareTag("trash") &&
            !other.CompareTag("Trash"))
        {
            SparkleBurst.Spawn(transform.position, impactColor, 4, 1.6f);
            DespawnToPool();
        }
    }
}
