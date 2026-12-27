using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quest-gated level exit portal displaying locked/unlocked vortex visuals and sound feedback.
/// Automatically unlocks when QuestManager fires OnQuestCompleted.
/// </summary>
public class LevelPortal : MonoBehaviour
{
    public string sceneName;
    public bool requireQuestComplete = true;

    private bool isUnlocked;
    private float lockedToastCooldown;
    private SpriteRenderer portalRenderer;
    private Sprite lockedSprite;
    private Sprite unlockedSprite;
    private FloatingBob bobEffect;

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
        isUnlocked = !requireQuestComplete;
        SetupPortalVisuals();
        RefreshPortalVisual();
    }

    private void Update()
    {
        if (lockedToastCooldown > 0f)
            lockedToastCooldown -= Time.deltaTime;
    }

    private void SetupPortalVisuals()
    {
        portalRenderer = gameObject.GetOrAddComponent<SpriteRenderer>();
        portalRenderer.sortingLayerName = "decoration";
        portalRenderer.sortingOrder = 10;

        lockedSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_portal_locked", 16f);
        unlockedSprite = ResourceSpriteCache.LoadSprite("Sprites/UI_FX/spr_portal_vortex", 16f);

        if (transform.localScale == Vector3.one)
            transform.localScale = Vector3.one * 1.35f;

        bobEffect = gameObject.GetOrAddComponent<FloatingBob>();
        bobEffect.amplitude = 0.08f;
        bobEffect.frequency = 2.5f;
    }

    private void HandleQuestCompleted()
    {
        UnlockPortal();
    }

    public void UnlockPortal()
    {
        if (isUnlocked) return;
        isUnlocked = true;
        RefreshPortalVisual();
        SparkleBurst.Spawn(transform.position, new Color(0.3f, 1f, 0.7f, 1f), 16, 3.4f);
    }

    private void RefreshPortalVisual()
    {
        if (portalRenderer == null) return;
        portalRenderer.sprite = isUnlocked ? unlockedSprite : lockedSprite;
        portalRenderer.color = isUnlocked ? Color.white : new Color(1f, 0.7f, 0.7f, 0.7f);
        if (bobEffect != null)
            bobEffect.rotateSpeed = isUnlocked ? 75f : 0f;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (requireQuestComplete && !isUnlocked)
        {
            QuestManager qm = FindFirstObjectByType<QuestManager>();
            if (qm != null && qm.IsQuestCompleted())
            {
                UnlockPortal();
            }
            else
            {
                ShowLockedWarning(qm);
                return;
            }
        }

        if (string.IsNullOrEmpty(sceneName)) return;

        GameRunStats.CommitLevelElapsedTime();
        GameAudioManager.Instance?.PlayPortal();
        PauseController.ResetAll();
        SceneManager.LoadScene(sceneName);
    }

    private void ShowLockedWarning(QuestManager qm)
    {
        if (lockedToastCooldown > 0f) return;

        string message = qm != null && qm.IsQuestActive()
            ? $"Portal Terkunci! Bersihkan semua sampah dulu ({qm.GetCollectedTrash()}/{qm.GetTotalTrash()})"
            : "Portal Terkunci! Temui Warga [E] untuk memulai misi terlebih dahulu.";

        GameHUD.Instance?.ShowToast(message, 2.4f);
        lockedToastCooldown = 1.6f;
    }
}
