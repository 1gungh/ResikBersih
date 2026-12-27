using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Persistent audio manager handling SFX playback, scene BGM volume/mute, Boss Phase 2 music shift,
/// and cached Resources SFX resolution.
/// </summary>
public class GameAudioManager : MonoBehaviour
{
    private static GameAudioManager instance;
    public static GameAudioManager Instance => instance == null ? null : instance;

    private const string MutePrefKey = "ResikBersih_Muted";
    private const string BgmVolPrefKey = "ResikBersih_BgmVol";
    private const string SfxVolPrefKey = "ResikBersih_SfxVol";

    private AudioSource sfxSource;
    private AudioSource overrideBgmSource;
    private readonly Dictionary<string, AudioClip> sfxCache = new Dictionary<string, AudioClip>();
    private readonly List<(AudioSource source, float baseVolume)> sceneBgmSources = new List<(AudioSource, float)>();

    public bool IsMuted { get; private set; }
    public float BgmVolume { get; private set; } = 0.65f;
    public float SfxVolume { get; private set; } = 0.85f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureInstance();
    }

    public static GameAudioManager EnsureInstance()
    {
        if (Instance != null) return Instance;

        GameObject go = new GameObject("GameAudioManager");
        instance = go.AddComponent<GameAudioManager>();
        DontDestroyOnLoad(go);
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        BgmVolume = PlayerPrefs.GetFloat(BgmVolPrefKey, 0.65f);
        SfxVolume = PlayerPrefs.GetFloat(SfxVolPrefKey, 0.85f);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        overrideBgmSource = gameObject.AddComponent<AudioSource>();
        overrideBgmSource.playOnAwake = false;
        overrideBgmSource.loop = true;
        overrideBgmSource.spatialBlend = 0f;

        SceneManager.sceneLoaded += OnSceneLoaded;
        RegisterSceneBgmSources();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            ToggleMute();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (overrideBgmSource != null && overrideBgmSource.isPlaying)
            overrideBgmSource.Stop();

        RegisterSceneBgmSources();
    }

    private void RegisterSceneBgmSources()
    {
        sceneBgmSources.Clear();
        GameObject bgmObj = GameObject.Find("BgMusic");
        if (bgmObj != null)
        {
            AudioSource src = bgmObj.GetComponent<AudioSource>();
            if (src != null)
            {
                float baseVol = src.volume > 0.01f ? src.volume : 1f;
                sceneBgmSources.Add((src, baseVol));
                if (src.clip != null && !src.isPlaying && src.playOnAwake)
                    src.Play();
            }
        }
        ApplyVolumeSettings();
    }

    /// <summary>
    /// Transitions smoothly to an intense override track (such as Raja Sampah Phase 2 music).
    /// </summary>
    public void SwitchToOverrideBgm(AudioClip clip, float pitch = 1.0f)
    {
        if (clip == null || overrideBgmSource == null) return;

        foreach (var entry in sceneBgmSources)
        {
            if (entry.source != null && entry.source.isPlaying)
                entry.source.Stop();
        }

        overrideBgmSource.clip = clip;
        overrideBgmSource.pitch = pitch;
        overrideBgmSource.volume = IsMuted ? 0f : BgmVolume;
        overrideBgmSource.Play();
    }

    public void ToggleMute()
    {
        SetMuted(!IsMuted);
        GameHUD.Instance?.ShowToast(IsMuted ? "Audio: Senyap [Tekan M untuk aktifkan]" : "Audio: Aktif", 1.8f);
    }

    public void SetMuted(bool muted)
    {
        IsMuted = muted;
        PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyVolumeSettings();
    }

    public void SetBgmVolume(float volume)
    {
        BgmVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(BgmVolPrefKey, BgmVolume);
        PlayerPrefs.Save();
        ApplyVolumeSettings();
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SfxVolPrefKey, SfxVolume);
        PlayerPrefs.Save();
    }

    private void ApplyVolumeSettings()
    {
        float effectiveBgm = IsMuted ? 0f : BgmVolume;
        if (overrideBgmSource != null)
        {
            overrideBgmSource.volume = effectiveBgm;
            overrideBgmSource.mute = IsMuted;
        }
        foreach (var entry in sceneBgmSources)
        {
            if (entry.source != null)
            {
                entry.source.volume = entry.baseVolume * effectiveBgm;
                entry.source.mute = IsMuted;
            }
        }
    }

    private AudioClip LoadSfx(string clipName)
    {
        if (sfxCache.TryGetValue(clipName, out AudioClip cached))
            return cached;

        AudioClip loaded = Resources.Load<AudioClip>($"Audio/SFX/{clipName}");
        if (loaded != null)
            sfxCache[clipName] = loaded;
        return loaded;
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (IsMuted || clip == null || sfxSource == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * SfxVolume));
    }

    public void PlaySFX(string clipName, float volumeScale = 1f, float pitch = 1f)
    {
        AudioClip clip = LoadSfx(clipName);
        if (clip != null)
            PlaySFX(clip, volumeScale, pitch);
    }

    public void PlayTrashPickup() => PlaySFX("sfx_trash_pickup", 0.85f, Random.Range(0.95f, 1.12f));
    public void PlayEnemyPurify() => PlaySFX("sfx_enemy_purify", 0.85f, Random.Range(0.95f, 1.05f));
    public void PlayPlayerHurt() => PlaySFX("sfx_player_hurt", 0.9f, Random.Range(0.95f, 1.05f));
    public void PlayHeal() => PlaySFX("sfx_heal", 0.85f, 1f);
    public void PlayQuestStart() => PlaySFX("sfx_quest_start", 0.85f, 1f);
    public void PlayQuestComplete() => PlaySFX("sfx_quest_complete", 0.9f, 1f);
    public void PlayPortal() => PlaySFX("sfx_portal", 0.85f, 1f);
    public void PlayUIClick() => PlaySFX("sfx_ui_click", 0.7f, Random.Range(0.97f, 1.03f));
    public void PlayDialogueBlip() => PlaySFX("sfx_dialogue_blip", 0.30f, Random.Range(0.92f, 1.14f));
    public void PlayVictory() => PlaySFX("sfx_victory", 0.95f, 1f);
    public void PlayLose() => PlaySFX("sfx_lose", 0.9f, 1f);
    public void PlayBossHit() => PlaySFX("sfx_boss_hit", 0.85f, Random.Range(0.95f, 1.08f));
    public void PlayBossDefeat() => PlaySFX("sfx_boss_defeat", 0.95f, 1f);
    public void PlaySplashChime() => PlaySFX("sfx_splash_chime", 0.8f, 1f);
    public void PlayAmbulanceSiren() => PlaySFX("sfx_ambulance_siren", 0.7f, 1f);

    // Enter the Gungeon combat SFX
    public void PlayBlasterShot() => PlaySFX("sfx_blaster_shot", 0.65f, Random.Range(0.93f, 1.08f));
    public void PlayBlasterReload() => PlaySFX("sfx_blaster_reload", 0.75f, 1f);
    public void PlayDodgeRoll() => PlaySFX("sfx_dodge_roll", 0.72f, Random.Range(0.95f, 1.08f));
    public void PlayEcoWave() => PlaySFX("sfx_eco_wave", 0.90f, 1f);
    public void PlayEnemyShoot() => PlaySFX("sfx_enemy_shoot", 0.55f, Random.Range(0.92f, 1.12f));
    public void PlayBossRoar() => PlaySFX("sfx_boss_roar", 0.90f, 1f);
    public void PlayChapterBanner() => PlaySFX("sfx_chapter_banner", 0.75f, 1f);
}
