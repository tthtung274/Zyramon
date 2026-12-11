using UnityEngine;

// Singleton Pattern: one persistent sound service across all Scenes.
// SRP: music playback + sound preferences, not gameplay rules.
[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour, IAudioService
{
    public static AudioManager Instance { get; private set; }
    [Header("Default music / click")]
    [SerializeField] private AudioClip backgroundMusic;
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField, Range(0f, 1f)] private float musicVolume = .5f;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

    private AudioSource musicSource;
    private AudioSource soundSource;
    private AudioClip previousClip;
    private float previousTime;
    private bool hasOverride;
    public bool IsMusicEnabled { get; private set; }
    public bool IsSoundEnabled { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        soundSource = gameObject.AddComponent<AudioSource>();
        soundSource.playOnAwake = false;
        soundSource.volume = 1f; // PlayOneShot applies soundVolume once.
        musicSource.clip = backgroundMusic;
        IsMusicEnabled = AudioSettingsStore.LoadMusic();
        IsSoundEnabled = AudioSettingsStore.LoadSound();
        musicSource.mute = !IsMusicEnabled;
        PlayMusic();
    }

    public void PlayMusic() { if (musicSource.clip != null && !musicSource.isPlaying) musicSource.Play(); }
    public void PlayClickSound()
    {
        if (IsSoundEnabled && buttonClickSound != null)
            soundSource.PlayOneShot(buttonClickSound, soundVolume);
    }
    public void SetMusicEnabled(bool enabled)
    {
        IsMusicEnabled = enabled;
        musicSource.mute = !enabled;
        if (enabled) PlayMusic();
        AudioSettingsStore.SaveMusic(enabled);
    }
    public void SetSoundEnabled(bool enabled)
    {
        IsSoundEnabled = enabled;
        AudioSettingsStore.SaveSound(enabled);
    }

    // Temporary music override leaves PlayerPrefs untouched and preserves preference.
    public void BeginBattleMusic(AudioClip battleClip)
    {
        if (battleClip == null) return;
        if (!hasOverride)
        {
            previousClip = musicSource.clip;
            previousTime = musicSource.isPlaying ? musicSource.time : 0f;
            hasOverride = true;
        }
        musicSource.Stop();
        musicSource.clip = battleClip;
        musicSource.time = 0f;
        musicSource.mute = !IsMusicEnabled;
        PlayMusic();
    }
    public void EndBattleMusic()
    {
        if (!hasOverride) return;
        hasOverride = false;
        musicSource.Stop();
        musicSource.clip = previousClip;
        if (previousClip != null && previousClip.length > 0f)
            musicSource.time = Mathf.Clamp(previousTime, 0f, previousClip.length - .01f);
        musicSource.mute = !IsMusicEnabled;
        PlayMusic();
        previousClip = null;
    }
}
