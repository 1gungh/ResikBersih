using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Data-driven collectible eco pickup handling Hearts, Armor Shields, Eco-Wave charges, and Ammo refills.
/// Eliminates duplicate pickup classes via a uniform lookup/dispatch table.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CollectiblePickup : MonoBehaviour
{
    private struct PickupStyle
    {
        public string SpritePath;
        public Color SparkleColor;
        public string Label;
    }

    private static readonly Dictionary<PickupKind, PickupStyle> Styles = new Dictionary<PickupKind, PickupStyle>
    {
        { PickupKind.HealHeart, new PickupStyle { SpritePath = "Sprites/UI_FX/spr_heal_heart", SparkleColor = new Color(1f, 0.45f, 0.6f, 1f), Label = "+{0} Nyawa" } },
        { PickupKind.ArmorShield, new PickupStyle { SpritePath = "Sprites/UI_FX/spr_hud_armor", SparkleColor = new Color(0.65f, 0.9f, 1f, 1f), Label = "+{0} Armor" } },
        { PickupKind.EcoWaveCharge, new PickupStyle { SpritePath = "Sprites/UI_FX/spr_hud_blank", SparkleColor = new Color(0.45f, 0.92f, 1f, 1f), Label = "+{0} Eco-Wave" } },
        { PickupKind.AmmoRefill, new PickupStyle { SpritePath = "Sprites/UI_FX/spr_water_orb", SparkleColor = new Color(0.55f, 0.98f, 1f, 1f), Label = "Isi Tank Penuh!" } },
    };

    [SerializeField] private PickupKind kind = PickupKind.HealHeart;

    [FormerlySerializedAs("healAmount")]
    public int amount = 2;

    public static void Spawn(Vector3 position, PickupKind pickupKind, int value = 1)
    {
        if (!Styles.TryGetValue(pickupKind, out PickupStyle style))
            return;

        Sprite sprite = ResourceSpriteCache.LoadSprite(style.SpritePath, 16f);
        if (sprite == null) return;

        GameObject go = new GameObject($"Pickup_{pickupKind}");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 1.15f;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = "Player";
        sr.sortingOrder = 10;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.55f;

        CollectiblePickup pickup = go.AddComponent<CollectiblePickup>();
        pickup.kind = pickupKind;
        pickup.amount = value;

        FloatingBob bob = go.AddComponent<FloatingBob>();
        bob.amplitude = 0.1f;
        bob.frequency = 2.8f;
    }

    /// <summary>
    /// Algorithmic loot drop selection based on current player state and probability weights.
    /// </summary>
    public static void SpawnSmartLootDrop(Vector3 position)
    {
        float roll = Random.value;
        if (roll > 0.38f) return;

        Transform playerTr = SceneLookup.FindPlayerTransform();
        PlayerHealth health = playerTr != null ? playerTr.GetComponent<PlayerHealth>() : null;

        if (health != null && health.GetHealth() <= health.GetMaxHealth() - 2 && roll < 0.18f)
        {
            Spawn(position, PickupKind.HealHeart, 1);
            return;
        }

        if (roll < 0.25f)
            Spawn(position, PickupKind.ArmorShield, 1);
        else if (roll < 0.32f)
            Spawn(position, PickupKind.EcoWaveCharge, 1);
        else
            Spawn(position, PickupKind.AmmoRefill, 1);
    }

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (!TryApplyPickup(other.gameObject, out string popupText)) return;

        if (Styles.TryGetValue(kind, out PickupStyle style))
        {
            SparkleBurst.Spawn(transform.position, style.SparkleColor, 10, 2.8f);
            FloatingTextPopup.Spawn(transform.position, popupText, style.SparkleColor, 4.2f);
            GameHUD.Instance?.ShowToast(popupText, 2f);
        }

        Destroy(gameObject);
    }

    private bool TryApplyPickup(GameObject player, out string message)
    {
        message = string.Empty;
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        EcoBlaster blaster = player.GetComponent<EcoBlaster>();

        switch (kind)
        {
            case PickupKind.HealHeart:
                if (health == null || health.GetHealth() >= health.GetMaxHealth()) return false;
                health.Heal(Mathf.Max(1, amount));
                message = $"+{Mathf.Max(1, amount)} Nyawa Dipulihkan!";
                return true;

            case PickupKind.ArmorShield:
                if (health == null) return false;
                health.AddArmor(Mathf.Max(1, amount));
                GameAudioManager.Instance?.PlayHeal();
                message = $"+{Mathf.Max(1, amount)} Armor Daur Ulang!";
                return true;

            case PickupKind.EcoWaveCharge:
                if (blaster == null) return false;
                blaster.AddBlankCharge(Mathf.Max(1, amount));
                GameAudioManager.Instance?.PlayQuestStart();
                message = $"+{Mathf.Max(1, amount)} Eco-Wave [Q]!";
                return true;

            case PickupKind.AmmoRefill:
                if (blaster == null || (!blaster.IsReloading && blaster.CurrentAmmo >= blaster.MaxAmmo)) return false;
                blaster.RefillAmmoInstant();
                GameAudioManager.Instance?.PlayBlasterReload();
                message = "Eco-Blaster Terisi Penuh!";
                return true;

            default:
                return false;
        }
    }
}
