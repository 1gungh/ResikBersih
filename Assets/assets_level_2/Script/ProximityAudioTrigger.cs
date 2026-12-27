using UnityEngine;

/// <summary>
/// Plays monster proximity ambient audio safely while respecting pause and mute state.
/// </summary>
public class ProximityAudioTrigger : MonoBehaviour
{
    private AudioSource audioSource;
    private bool playerInRange;

    private void Awake()
    {
        // Isolate SoundArea trigger from parent SlimeMonster Rigidbody2D so this audio zone
        // NEVER compounds into the monster's damage/contact hitbox!
        if (GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D isolationRb = gameObject.AddComponent<Rigidbody2D>();
            isolationRb.bodyType = RigidbodyType2D.Kinematic;
            isolationRb.gravityScale = 0f;
        }
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.volume = Mathf.Min(audioSource.volume, 0.35f);
            audioSource.spatialBlend = 0.65f;
        }
    }

    private void Update()
    {
        if (audioSource == null || audioSource.clip == null) return;

        bool muted = GameAudioManager.Instance != null && GameAudioManager.Instance.IsMuted;
        if (PauseController.IsGamePaused || muted)
        {
            if (audioSource.isPlaying) audioSource.Pause();
        }
        else if (playerInRange && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;

        bool muted = GameAudioManager.Instance != null && GameAudioManager.Instance.IsMuted;
        if (audioSource != null && audioSource.clip != null && !PauseController.IsGamePaused && !muted && !audioSource.isPlaying)
            audioSource.Play();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;
        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();
    }
}
