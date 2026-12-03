using System;
using System.Collections.Generic;
using UnityEngine;

public enum SfxId
{
    Throw, Hit, Recall, EnemyDie, PlayerHurt, Explosion, Coin, Purchase, UIClick, EmptyAmmo, RecallBlocked, BladePickup,
    BossLaserCharge, BossLaserPulse, BossDash, BossVolley, BossTargetLock, UltLeap, UltRelease
}

[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    [Serializable]
    private struct SfxClip
    {
        public SfxId id;
        public AudioClip clip;
    }

    private const string VolumePreference = "NightShift.MasterVolume";

    [Header("Clips")]
    [SerializeField] private SfxClip[] soundEffects = new SfxClip[0];
    [SerializeField] private AudioClip musicClip;

    [Header("Playback")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField, Range(1, 32)] private int sfxVoiceCount = 12;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    [Header("Explosion")]
    [SerializeField, Range(0f, 1f)] private float explosionVolume = 0.72f;
    [SerializeField, Range(0.65f, 1.4f)] private float explosionPitch = 1f;
    [Tooltip("Lower values soften the crack and leave more of the low boom.")]
    [SerializeField, Range(350f, 8000f)] private float explosionCutoffHz = 2600f;

    [Header("Boss Attacks")]
    [SerializeField, Range(0f, 1f)] private float bossAttackVolume = 0.85f;

    private readonly AudioClip[] clips = new AudioClip[Enum.GetValues(typeof(SfxId)).Length];
    private AudioClip generatedEmptyAmmo, generatedRecallBlocked, generatedBladePickup;
    private readonly List<AudioClip> generatedCombatCues = new List<AudioClip>();
    private readonly AudioSource[] explosionVoices = new AudioSource[2];
    private readonly AudioLowPassFilter[] explosionFilters = new AudioLowPassFilter[2];
    private float lastExplosionAt = float.NegativeInfinity;
    private AudioSource[] sfxSources;
    private int nextVoice;
    private float masterVolume = 1f;

    public static AudioManager Instance { get; private set; }

    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = float.IsNaN(value) ? 1f : Mathf.Clamp01(value);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(VolumePreference, masterVolume);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        // A persistent audio root must not remain under a scene-owned manager hierarchy.
        transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
        MasterVolume = PlayerPrefs.GetFloat(VolumePreference, 1f);
        if (soundEffects != null)
        {
            foreach (SfxClip entry in soundEffects)
            {
                int index = (int)entry.id;
                if (index >= 0 && index < clips.Length)
                    clips[index] = entry.clip;
            }
        }

        // Supply original retro feedback even in scenes built before these IDs existed.
        if (clips[(int)SfxId.EmptyAmmo] == null)
            clips[(int)SfxId.EmptyAmmo] = generatedEmptyAmmo = CreateFailureClip(false);
        if (clips[(int)SfxId.RecallBlocked] == null)
            clips[(int)SfxId.RecallBlocked] = generatedRecallBlocked = CreateFailureClip(true);

        if (clips[(int)SfxId.BladePickup] == null)
            clips[(int)SfxId.BladePickup] = generatedBladePickup = CreateBladePickupClip();

        foreach (SfxId id in new[] { SfxId.BossLaserCharge, SfxId.BossLaserPulse, SfxId.BossDash,
            SfxId.BossVolley, SfxId.BossTargetLock, SfxId.UltLeap, SfxId.UltRelease })
        {
            if (clips[(int)id] != null) continue;
            float[] data = id == SfxId.UltLeap || id == SfxId.UltRelease
                ? CombatSfx.HoverCue(id == SfxId.UltRelease) : CombatSfx.BossCue(id);
            AudioClip clip = AudioClip.Create(id.ToString(), data.Length, 1, CombatSfx.Rate, false);
            clip.SetData(data, 0);
            clips[(int)id] = clip;
            generatedCombatCues.Add(clip);
        }

        // Isolate the low-pass from other sounds and let both explosion tails finish naturally.
        for (int i = 0; i < explosionVoices.Length; i++)
        {
            var voice = new GameObject("Explosion Voice");
            voice.transform.SetParent(transform, false);
            explosionVoices[i] = voice.AddComponent<AudioSource>();
            explosionVoices[i].playOnAwake = false;
            explosionFilters[i] = voice.AddComponent<AudioLowPassFilter>();
            explosionFilters[i].lowpassResonanceQ = 1f;
        }

        sfxSources = new AudioSource[Mathf.Clamp(sfxVoiceCount, 1, 32)];
        for (int i = 0; i < sfxSources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = sfxVolume;
            sfxSources[i] = source;
        }
        PrepareMusicSource();
    }

    private static AudioClip CreateBladePickupClip()
    {
        const int rate = 44100;
        int count = Mathf.CeilToInt(rate * 0.14f);
        float[] samples = new float[count];
        var rng = new System.Random(121);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float fade = Mathf.Clamp01(Mathf.Min(i, count - 1 - i) / 90f);
            phase += Mathf.Lerp(880f, 1560f, Mathf.Clamp01(t / 0.055f)) / rate;
            float angle = phase * 2f * Mathf.PI;
            float noise = (float)rng.NextDouble() * 2f - 1f;
            float click = noise * 0.20f * Mathf.Exp(-150f * t);
            float chime = (Mathf.Sin(angle) * 0.22f + Mathf.Sin(angle * 2.71f) * 0.09f)
                * Mathf.Exp(-29f * t);
            samples[i] = (click + chime) * fade;
        }
        AudioClip clip = AudioClip.Create("Blade Pickup", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateFailureClip(bool recallBlocked)
    {
        const int rate = 44100;
        float duration = recallBlocked ? 0.17f : 0.075f;
        int count = Mathf.CeilToInt(duration * rate);
        float[] samples = new float[count];
        var rng = new System.Random(73);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float fade = Mathf.Clamp01(Mathf.Min(i, count - 1 - i) / 100f);
            if (recallBlocked)
            {
                // Two descending, muted electronic rejection beeps.
                float local = t < 0.085f ? t : t - 0.085f;
                float frequency = t < 0.085f ? 490f : 290f;
                phase += frequency / rate;
                float envelope = Mathf.Clamp01(local / 0.004f) *
                    Mathf.Clamp01((0.062f - local) / 0.012f);
                samples[i] = Mathf.Sin(phase * 2f * Mathf.PI) * 0.28f * envelope * fade;
            }
            else
            {
                // Short metallic dry click with a falling mechanical tick.
                phase += Mathf.Lerp(1350f, 280f, t / duration) / rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                samples[i] = (noise * 0.24f + Mathf.Sin(phase * 2f * Mathf.PI) * 0.16f)
                    * Mathf.Exp(-65f * t) * fade;
            }
        }
        AudioClip clip = AudioClip.Create(recallBlocked ? "Recall Blocked" : "Empty Ammo", count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnEnable()
    {
        if (Instance != this)
            return;

        GameEvents.BladeThrown += OnBladeThrown;
        GameEvents.EnemyHit += OnEnemyHit;
        GameEvents.RecallStarted += OnRecallStarted;
        GameEvents.UltStateChanged += OnHoverState;
        GameEvents.UltReleased += OnHoverRelease;
        GameEvents.EnemyKilled += OnEnemyKilled;
        GameEvents.PlayerHit += OnPlayerHit;
        GameEvents.BarrelExploded += OnBarrelExploded;
        GameEvents.CoinCollected += OnCoinCollected;
        GameEvents.UpgradePurchased += OnUpgradePurchased;
        GameEvents.GameStateChanged += OnGameStateChanged;
        SyncMusicToState();
    }

    private void OnDisable()
    {
        GameEvents.BladeThrown -= OnBladeThrown;
        GameEvents.EnemyHit -= OnEnemyHit;
        GameEvents.RecallStarted -= OnRecallStarted;
        GameEvents.UltStateChanged -= OnHoverState;
        GameEvents.UltReleased -= OnHoverRelease;
        GameEvents.EnemyKilled -= OnEnemyKilled;
        GameEvents.PlayerHit -= OnPlayerHit;
        GameEvents.BarrelExploded -= OnBarrelExploded;
        GameEvents.CoinCollected -= OnCoinCollected;
        GameEvents.UpgradePurchased -= OnUpgradePurchased;
        GameEvents.GameStateChanged -= OnGameStateChanged;
        if (Instance == this)
        {
            StopMusic();
            foreach (AudioSource source in explosionVoices)
                if (source != null) source.Stop();
            lastExplosionAt = float.NegativeInfinity;
            if (sfxSources != null)
            {
                foreach (AudioSource source in sfxSources)
                    if (source != null) source.Stop();
            }
        }
    }

    private void Start()
    {
        if (Instance == this)
            SyncMusicToState();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (generatedEmptyAmmo != null) Destroy(generatedEmptyAmmo);
        if (generatedRecallBlocked != null) Destroy(generatedRecallBlocked);
        if (generatedBladePickup != null) Destroy(generatedBladePickup);
        foreach (AudioClip clip in generatedCombatCues) Destroy(clip);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && Instance == this)
            PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        if (Instance == this)
            PlayerPrefs.Save();
    }

    public void PlaySfx(SfxId id, float pitchJitter = 0.1f)
    {
        int index = (int)id;
        if (Instance != this || !isActiveAndEnabled || index < 0 || index >= clips.Length
            || clips[index] == null || sfxSources == null || sfxSources.Length == 0)
            return;

        if (id == SfxId.Explosion)
        {
            PlayExplosion(clips[index]);
            return;
        }

        AudioSource source = null;
        for (int i = 0; i < sfxSources.Length; i++)
        {
            int voice = (nextVoice + i) % sfxSources.Length;
            if (sfxSources[voice] != null && !sfxSources[voice].isPlaying)
            {
                source = sfxSources[voice];
                nextVoice = (voice + 1) % sfxSources.Length;
                break;
            }
        }
        if (source == null)
        {
            source = sfxSources[nextVoice];
            nextVoice = (nextVoice + 1) % sfxSources.Length;
        }
        if (source == null)
            return;

        source.Stop();
        source.clip = clips[index];
        source.volume = sfxVolume * (id >= SfxId.BossLaserCharge && id <= SfxId.BossTargetLock ? bossAttackVolume : 1f);
        float jitter = float.IsNaN(pitchJitter) ? 0f : Mathf.Clamp(pitchJitter, 0f, 0.9f);
        source.pitch = jitter > 0f ? UnityEngine.Random.Range(1f - jitter, 1f + jitter) : 1f;
        source.Play();
    }

    private void PlayExplosion(AudioClip clip)
    {
        float now = Time.unscaledTime;
        if (now - lastExplosionAt < 0.09f) return;
        for (int i = 0; i < explosionVoices.Length; i++)
        {
            AudioSource source = explosionVoices[i];
            if (source.isPlaying) continue;
            lastExplosionAt = now;
            explosionFilters[i].cutoffFrequency = explosionCutoffHz;
            source.clip = clip;
            source.volume = sfxVolume * explosionVolume;
            source.pitch = explosionPitch;
            source.Play();
            return;
        }
    }

    public void PlayMusic()
    {
        if (Instance != this || !isActiveAndEnabled || musicClip == null)
            return;

        PrepareMusicSource();
        if (musicSource.clip == musicClip && musicSource.isPlaying)
            return;
        musicSource.clip = musicClip;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    private void PrepareMusicSource()
    {
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;
        musicSource.pitch = 1f;
    }

    private void OnGameStateChanged(GameState state)
    {
        if (state == GameState.Playing)
            PlayMusic();
        else if (state == GameState.MainMenu || state == GameState.GameOver || state == GameState.Victory)
            StopMusic();
    }

    private void SyncMusicToState()
    {
        if (GameManager.Instance == null)
            return;
        GameState state = GameManager.Instance.State;
        if (state == GameState.Playing || state == GameState.Paused || state == GameState.Shop)
            PlayMusic();
        else
            StopMusic();
    }

    private void OnBladeThrown(Vector2 position) => PlaySfx(SfxId.Throw);
    private void OnEnemyHit(Vector2 position, bool fromRecall) => PlaySfx(SfxId.Hit);
    private void OnHoverState(bool active)
    {
        if (active) PlaySfx(SfxId.UltLeap, 0f);
    }
    private void OnHoverRelease() => PlaySfx(SfxId.UltRelease, 0f);
    private void OnRecallStarted() => PlaySfx(SfxId.Recall);
    private void OnEnemyKilled(Vector2 position, EnemyType type) => PlaySfx(SfxId.EnemyDie);
    private void OnPlayerHit(Vector2 position) => PlaySfx(SfxId.PlayerHurt);
    private void OnBarrelExploded(Vector2 position) => PlaySfx(SfxId.Explosion);
    private void OnCoinCollected(Vector2 position, int amount) => PlaySfx(SfxId.Coin);
    private void OnUpgradePurchased(UpgradeType type, int newLevel) => PlaySfx(SfxId.Purchase);

    private void OnValidate()
    {
        sfxVoiceCount = Mathf.Clamp(sfxVoiceCount, 1, 32);
        sfxVolume = Mathf.Clamp01(sfxVolume);
        musicVolume = Mathf.Clamp01(musicVolume);
    }
}
