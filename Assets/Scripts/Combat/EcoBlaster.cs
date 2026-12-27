using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player's Enter-the-Gungeon style Eco-Blaster weapon and Eco-Wave (Blank) tactical system.
/// Aims at the mouse cursor (or movement vector), fires Hydro Orbs, manages clip/reload, and triggers [Q] Eco-Waves.
/// </summary>
public class EcoBlaster : MonoBehaviour
{
    [Header("Weapon Tuning")]
    [SerializeField] private int magazineSize = 12;
    [SerializeField] private float fireCooldown = 0.18f;
    [SerializeField] private float reloadDuration = 0.85f;
    [SerializeField] private float projectileSpeed = 14.5f;
    [SerializeField] private int projectileDamage = 1;

    [Header("Eco-Wave (Blank)")]
    [SerializeField] private int startingBlanks = 2;
    [SerializeField] private int maxBlanks = 4;
    [SerializeField] private float blankRadius = 11f;

    public int CurrentAmmo { get; private set; }
    public int MaxAmmo => magazineSize;
    public int BlankCharges { get; private set; }
    public bool IsReloading { get; private set; }

    private Transform gunPivot;
    private SpriteRenderer gunRenderer;
    private Transform muzzlePoint;
    private DodgeRollController dodgeRoll;
    private PlayerMovement playerMovement;

    private float nextFireTime;
    private Vector2 aimDirection = Vector2.right;

    private void Awake()
    {
        dodgeRoll = GetComponent<DodgeRollController>();
        playerMovement = GetComponent<PlayerMovement>();
        CurrentAmmo = magazineSize;
        BlankCharges = startingBlanks;
        BuildGunVisualRig();
    }

    private void Start()
    {
        SyncHud();
    }

    private void BuildGunVisualRig()
    {
        Sprite gunSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_eco_blaster", 22f);
        if (gunSprite == null) return;

        GameObject pivot = new GameObject("EcoBlasterPivot");
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        gunPivot = pivot.transform;

        GameObject visual = new GameObject("EcoBlasterSprite");
        visual.transform.SetParent(gunPivot, false);
        visual.transform.localPosition = new Vector3(0.45f, 0f, 0f);
        visual.transform.localScale = Vector3.one * 0.78f;

        gunRenderer = visual.AddComponent<SpriteRenderer>();
        gunRenderer.sprite = gunSprite;
        gunRenderer.sortingLayerName = "Player";
        gunRenderer.sortingOrder = 12;

        GameObject muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(gunPivot, false);
        muzzle.transform.localPosition = new Vector3(0.88f, 0.04f, 0f);
        muzzlePoint = muzzle.transform;
    }

    private void Update()
    {
        if (PauseController.IsGamePaused || GameManager.IsGameEnded)
        {
            if (gunPivot != null) gunPivot.gameObject.SetActive(false);
            return;
        }

        if (gunPivot != null)
        {
            bool hideWhileRolling = dodgeRoll != null && dodgeRoll.IsRolling;
            gunPivot.gameObject.SetActive(!hideWhileRolling);
        }

        UpdateAimDirection();
        HandleCombatInput();
    }

    private void UpdateAimDirection()
    {
        Camera cam = Camera.main;
        if (Mouse.current != null && cam != null)
        {
            Vector2 screenPos = Mouse.current.position.ReadValue();
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
            world.z = transform.position.z;
            Vector2 delta = (Vector2)(world - transform.position);
            if (delta.sqrMagnitude > 0.02f)
                aimDirection = delta.normalized;
        }
        else if (playerMovement != null)
        {
            Vector2 fallback = playerMovement.GetFacingOrMoveDirection();
            if (fallback.sqrMagnitude > 0.01f)
                aimDirection = fallback.normalized;
        }

        if (gunPivot != null)
        {
            float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            gunPivot.rotation = Quaternion.Euler(0f, 0f, angle);
            if (gunRenderer != null)
            {
                gunRenderer.flipY = aimDirection.x < 0f;
                bool tuckBehindBack =
                    (playerMovement != null && playerMovement.FacingDirection == PlayerMovement.CardinalDirection.North) ||
                    aimDirection.y > 0.45f;
                gunRenderer.sortingOrder = tuckBehindBack ? -1 : 12;
            }
        }
    }

    private void HandleCombatInput()
    {
        if (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame)
            TryTriggerEcoWave();

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame && !IsReloading && CurrentAmmo < magazineSize)
            StartCoroutine(ReloadRoutine());

        bool fireHeld = (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                        (Keyboard.current != null && Keyboard.current.fKey.isPressed);

        bool rolling = dodgeRoll != null && dodgeRoll.IsRolling;
        if (fireHeld && !rolling && !IsReloading && Time.time >= nextFireTime)
            FireHydroShot();
    }

    private void FireHydroShot()
    {
        if (CurrentAmmo <= 0)
        {
            StartCoroutine(ReloadRoutine());
            return;
        }

        CurrentAmmo--;
        nextFireTime = Time.time + fireCooldown;

        Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position + (Vector3)(aimDirection * 0.6f);
        // Slight crisp EtG accuracy spread for tactile feel
        float spread = Random.Range(-3.5f, 3.5f) * Mathf.Deg2Rad;
        float baseAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) + spread;
        Vector2 shotDir = new Vector2(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle));

        Projectile.Spawn(
            spawnPos,
            shotDir,
            projectileSpeed,
            projectileDamage,
            CombatFaction.Player,
            "Sprites/UI_FX/spr_water_orb",
            new Color(0.65f, 0.96f, 1f, 1f),
            scale: 0.95f,
            lifetime: 1.5f
        );

        SparkleBurst.Spawn(spawnPos, new Color(0.65f, 0.95f, 1f, 0.9f), 3, 1.8f);
        CameraEffects.Shake(0.055f, 0.07f);
        GameAudioManager.Instance?.PlayBlasterShot();
        SyncHud();

        if (CurrentAmmo == 0)
            StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        if (IsReloading) yield break;
        IsReloading = true;
        GameAudioManager.Instance?.PlayBlasterReload();

        float elapsed = 0f;
        while (elapsed < reloadDuration)
        {
            if (!PauseController.IsGamePaused)
                elapsed += Time.deltaTime;
            GameHUD.Instance?.UpdateReloadProgress(Mathf.Clamp01(elapsed / reloadDuration));
            yield return null;
        }

        CurrentAmmo = magazineSize;
        IsReloading = false;
        GameHUD.Instance?.UpdateReloadProgress(0f);
        SyncHud();
    }

    public void TryTriggerEcoWave()
    {
        if (BlankCharges <= 0)
        {
            GameHUD.Instance?.ShowToast("Eco-Wave habis!", 1.5f);
            return;
        }

        BlankCharges--;
        GameAudioManager.Instance?.PlayEcoWave();
        CameraEffects.Shake(0.22f, 0.25f);
        EcoWaveRing.Spawn(transform.position, blankRadius);

        int clearedBullets = Projectile.ClearAllEnemyProjectiles(transform.position, blankRadius);

        // Clear nearby toxic puddles & knock back/stagger nearby slime monsters
        foreach (ToxicSludgeHazard puddle in FindObjectsByType<ToxicSludgeHazard>(FindObjectsSortMode.None))
        {
            if (puddle != null && Vector2.Distance(puddle.transform.position, transform.position) <= blankRadius)
            {
                SparkleBurst.Spawn(puddle.transform.position, new Color(0.55f, 1f, 0.85f, 1f), 5, 2f);
                Destroy(puddle.gameObject);
            }
        }

        foreach (SlimeMonster monster in FindObjectsByType<SlimeMonster>(FindObjectsSortMode.None))
        {
            if (monster == null) continue;
            Vector2 delta = (Vector2)(monster.transform.position - transform.position);
            if (delta.magnitude <= blankRadius)
                monster.ApplyKnockbackPush(delta.normalized * 6.5f);
        }

        FloatingTextPopup.Spawn(transform.position, clearedBullets > 0 ? $"ECO-WAVE! ({clearedBullets} Peluru)" : "ECO-WAVE!", new Color(0.5f, 0.96f, 1f, 1f), 4.6f);
        SyncHud();
    }

    public void AddBlankCharge(int amount = 1)
    {
        BlankCharges = Mathf.Clamp(BlankCharges + amount, 0, maxBlanks);
        SyncHud();
    }

    public void RefillAmmoInstant()
    {
        IsReloading = false;
        StopAllCoroutines();
        CurrentAmmo = magazineSize;
        GameHUD.Instance?.UpdateReloadProgress(0f);
        SyncHud();
    }

    private void SyncHud()
    {
        GameHUD.Instance?.UpdateWeaponHud(CurrentAmmo, MaxAmmo, BlankCharges, IsReloading);
    }
}
