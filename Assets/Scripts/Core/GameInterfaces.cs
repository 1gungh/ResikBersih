using UnityEngine;

/// <summary>
/// Faction identifier used by projectiles and damageable entities.
/// </summary>
public enum CombatFaction
{
    Player,
    Enemy
}

/// <summary>
/// Uniform classification for collectible eco pickups.
/// </summary>
public enum PickupKind
{
    HealHeart,
    ArmorShield,
    EcoWaveCharge,
    AmmoRefill
}

/// <summary>
/// Contract for any combat entity capable of receiving damage from enemies, hazards, or projectiles.
/// Enables polymorphic damage handling without type-switching boilerplate.
/// </summary>
public interface IDamageable
{
    CombatFaction Faction { get; }
    bool IsAlive { get; }
    void TakeDamage(int amount, Vector2 hitOrigin);
}
