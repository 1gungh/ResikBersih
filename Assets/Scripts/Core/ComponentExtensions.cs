using UnityEngine;

/// <summary>
/// Null-safe component helpers. Unity overrides == for destroyed/missing objects, so the C#
/// ?? and ?. operators must never be used with UnityEngine.Object references.
/// </summary>
public static class ComponentExtensions
{
    public static T GetOrAddComponent<T>(this GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component == null)
            component = go.AddComponent<T>();
        return component;
    }

    public static T GetComponentInSelfOrChildren<T>(this Component owner) where T : Component
    {
        T component = owner.GetComponent<T>();
        if (component == null)
            component = owner.GetComponentInChildren<T>();
        return component;
    }

    /// <summary>
    /// Finds a damage receiver on the collider or its parents (interface lookups bypass Unity's fake-null).
    /// </summary>
    public static IDamageable FindDamageable(this Collider2D collider)
    {
        if (collider == null) return null;
        // Ignore ambient audio proximity triggers so SoundArea never acts as a giant hitbox
        if (collider.CompareTag("sound") || collider.GetComponent<ProximityAudioTrigger>() != null)
            return null;
        if (collider.TryGetComponent(out IDamageable direct))
            return direct;
        return collider.GetComponentInParent<IDamageable>();
    }

    public static void DamagePlayerIfPresent(this GameObject target, int amount, Vector2 hitOrigin)
    {
        if (target != null && target.TryGetComponent(out PlayerHealth health))
            health.TakeDamage(amount, hitOrigin);
    }
}
