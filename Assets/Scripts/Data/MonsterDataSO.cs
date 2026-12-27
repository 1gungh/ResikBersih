using UnityEngine;

public enum MonsterArchetype
{
    HeavyMelee,
    FastChaser,
    RangedShooter
}

/// <summary>
/// Data-driven ScriptableObject defining monster stats, AI ranges, cooldowns, loot drop rate, and sprite prefix.
/// Decouples balancing data completely from WasteMonsterController AI logic.
/// </summary>
[CreateAssetMenu(fileName = "MonsterData_New", menuName = "ResikBersih/Monster Data")]
public class MonsterDataSO : ScriptableObject
{
    [Header("Identity")]
    public string monsterId = "golem_rongsokan";
    public string monsterName = "Golem Rongsokan";
    public MonsterArchetype archetype = MonsterArchetype.HeavyMelee;
    public string spritePrefix = "Sprites/Monsters/golem";

    [Header("Core Combat Stats")]
    public int maxHealth = 5;
    public int attackDamage = 1;
    public float moveSpeed = 1.15f;
    public float chaseSpeedMultiplier = 1.15f;
    [Range(0f, 0.9f)] public float knockbackResistance = 0.55f;

    [Header("AI Detection & Attack Timing")]
    public float detectionRange = 6.2f;
    public float attackRange = 1.05f;
    public float patrolRadius = 2.0f;
    public float attackWindup = 0.52f;
    public float attackCooldown = 2.6f;
    public float projectileSpeed = 4.6f;

    [Header("Visuals, Physics & Drops")]
    public float visualScale = 1.25f;
    public float colliderRadius = 0.46f;
    [Range(0f, 1f)] public float dropRate = 0.65f;

    public static MonsterDataSO LoadOrCreatePreset(MonsterArchetype role)
    {
        string assetName;
        switch (role)
        {
            case MonsterArchetype.HeavyMelee:
                assetName = "MonsterData_GolemRongsokan";
                break;
            case MonsterArchetype.FastChaser:
                assetName = "MonsterData_TikusLimbah";
                break;
            default:
                assetName = "MonsterData_JamurPenyembur";
                break;
        }

        MonsterDataSO loaded = Resources.Load<MonsterDataSO>("Data/Monsters/" + assetName);
        if (loaded != null)
            return loaded;

        MonsterDataSO runtime = CreateInstance<MonsterDataSO>();
        runtime.ApplyDefaultPreset(role);
        return runtime;
    }

    public void ApplyDefaultPreset(MonsterArchetype role)
    {
        archetype = role;
        switch (role)
        {
            case MonsterArchetype.HeavyMelee:
                monsterId = "golem_rongsokan";
                monsterName = "Golem Rongsokan";
                spritePrefix = "Sprites/Monsters/golem";
                maxHealth = 5;
                attackDamage = 1;
                moveSpeed = 1.10f;
                chaseSpeedMultiplier = 1.12f;
                knockbackResistance = 0.60f;
                detectionRange = 6.0f;
                attackRange = 1.08f;
                patrolRadius = 1.8f;
                attackWindup = 0.55f;
                attackCooldown = 2.6f;
                projectileSpeed = 0f;
                visualScale = 1.35f;
                colliderRadius = 0.48f;
                dropRate = 0.75f;
                break;

            case MonsterArchetype.FastChaser:
                monsterId = "tikus_limbah";
                monsterName = "Tikus Limbah";
                spritePrefix = "Sprites/Monsters/tikus";
                maxHealth = 2;
                attackDamage = 1;
                moveSpeed = 2.45f;
                chaseSpeedMultiplier = 1.22f;
                knockbackResistance = 0.10f;
                detectionRange = 6.2f;
                attackRange = 0.88f;
                patrolRadius = 2.4f;
                attackWindup = 0.30f;
                attackCooldown = 1.55f;
                projectileSpeed = 0f;
                visualScale = 1.22f;
                colliderRadius = 0.35f;
                dropRate = 0.38f;
                break;

            case MonsterArchetype.RangedShooter:
                monsterId = "jamur_penyembur";
                monsterName = "Jamur Penyembur";
                spritePrefix = "Sprites/Monsters/jamur";
                maxHealth = 3;
                attackDamage = 1;
                moveSpeed = 1.25f;
                chaseSpeedMultiplier = 1.08f;
                knockbackResistance = 0.25f;
                detectionRange = 6.5f;
                attackRange = 4.6f;
                patrolRadius = 2.0f;
                attackWindup = 0.48f;
                attackCooldown = 2.85f;
                projectileSpeed = 4.5f;
                visualScale = 1.25f;
                colliderRadius = 0.40f;
                dropRate = 0.50f;
                break;
        }
    }
}
