using UnityEngine;

public class AudioManager : MonoBehaviour
{
    internal static AudioManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _musicEnabled = PlayerPrefs.GetInt(PrefKeyMusic, 1) == 1;
        _sfxEnabled   = PlayerPrefs.GetInt(PrefKeysfx,   1) == 1;
        _musicVolume  = PlayerPrefs.GetFloat(PrefKeyMusicVol, 0.5f);
        _sfxVolume    = PlayerPrefs.GetFloat(PrefKeySfxVol,   1.0f);

        EnsureExtraSfxSources();
        ApplyMusicVolume();
        ApplySfxVolume();
    }

    private const string PrefKeyMusic    = "audio_music_enabled";
    private const string PrefKeysfx      = "audio_sfx_enabled";
    private const string PrefKeyMusicVol = "audio_music_volume";
    private const string PrefKeySfxVol   = "audio_sfx_volume";

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgMusicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource wheelSegmentSource;
    [SerializeField] private AudioSource reserveSource;

    [Header("Pirates Audio Clips")]
    [SerializeField] private AudioClip clipGameMainBg;          // bg .mp3
    [SerializeField] private AudioClip clipButtonPressed;       // button pressed.mp3
    [SerializeField] private AudioClip clipSpinStart;           // swoosh slot machine down.mp3
    [SerializeField] private AudioClip clipReelSpinLoop;        // reel spinibng.mp3
    [SerializeField] private AudioClip clipReelStop;            // reel stop.mp3
    [SerializeField] private AudioClip clipLineWin;             // normal winning.mp3
    [SerializeField] private AudioClip clipScatterLand;         // scatter wheel icon.mp3
    [SerializeField] private AudioClip clipUltraLand;           // ultra wheel hit.mp3
    [SerializeField] private AudioClip clipReelTeaser;          // waterfall.mp3
    [SerializeField] private AudioClip clipUltraTransition;     // ultra wheel waterfall.mp3
    [SerializeField] private AudioClip clipPressButtonPopup;    // press a button to spin wheel.mp3
    [SerializeField] private AudioClip clipUltraBonusReelsSpin; // wheels reel .mp3
    [SerializeField] private AudioClip clipWheelRotating;       // wheel rotating.mp3
    [SerializeField] private AudioClip clipWheelStop;           // wheel stop.mp3
    [SerializeField] private AudioClip clipWheelStopWin;        // wheel stop onany win.mp3

    private AudioSource sfxLoopSource;
    private AudioSource teaserLoopSource;

    private bool _musicEnabled = true;
    private bool _sfxEnabled   = true;
    private float _musicVolume = 0.5f;
    private float _sfxVolume   = 1.0f;

    internal bool MusicEnabled => _musicEnabled;
    internal bool SfxEnabled   => _sfxEnabled;
    internal float MusicVolume => _musicVolume;
    internal float SfxVolume   => _sfxVolume;

    private void EnsureExtraSfxSources()
    {
        if (sfxLoopSource == null) sfxLoopSource = CreateChildAudioSource("SfxLoop");
        if (teaserLoopSource == null) teaserLoopSource = CreateChildAudioSource("TeaserLoop");
    }

    private AudioSource CreateChildAudioSource(string childName)
    {
        Transform existing = transform.Find(childName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
        if (existing == null) go.transform.SetParent(transform, false);

        AudioSource src = go.GetComponent<AudioSource>();
        if (src == null) src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        return src;
    }

    internal void SetMusicEnabled(bool on)
    {
        _musicEnabled = on;
        PlayerPrefs.SetInt(PrefKeyMusic, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxEnabled(bool on)
    {
        _sfxEnabled = on;
        PlayerPrefs.SetInt(PrefKeysfx, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    internal void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeyMusicVol, _musicVolume);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeySfxVol, _sfxVolume);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    private void ApplyMusicVolume()
    {
        if (bgMusicSource == null) return;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
    }

    private void ApplySfxVolume()
    {
        float v = _sfxEnabled ? _sfxVolume : 0f;
        if (uiSource           != null) uiSource.volume           = v;
        if (wheelSegmentSource != null) wheelSegmentSource.volume = v;
        if (reserveSource      != null) reserveSource.volume      = v;
        if (sfxLoopSource      != null) sfxLoopSource.volume      = v;
        if (teaserLoopSource   != null) teaserLoopSource.volume   = v;
    }

    /// <summary>
    /// Uses UI source (AudioSource 2). If busy/playing, falls back to reserve source (AudioSource 4).
    /// </summary>
    private void PlayUISound(AudioClip clip)
    {
        if (!_sfxEnabled || clip == null) return;

        if (uiSource != null && !uiSource.isPlaying)
        {
            uiSource.PlayOneShot(clip);
        }
        else if (reserveSource != null)
        {
            reserveSource.PlayOneShot(clip);
        }
        else if (uiSource != null)
        {
            uiSource.PlayOneShot(clip);
        }
    }

    private void PlaySfxClip(AudioSource source, AudioClip clip, bool loop)
    {
        if (source == null || clip == null) return;
        source.clip   = clip;
        source.loop   = loop;
        source.volume = _sfxEnabled ? _sfxVolume : 0f;
        source.Play();
    }

    private void StopSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.loop = false;
        source.clip = null;
    }

    private void StopSfxLoopIfClip(AudioClip clip)
    {
        if (clip != null && sfxLoopSource != null && sfxLoopSource.clip == clip)
        {
            StopSource(sfxLoopSource);
        }
    }

    // Base Music
    internal void PlayBgMusic()
    {
        if (bgMusicSource == null || clipGameMainBg == null) return;
        if (bgMusicSource.isPlaying && bgMusicSource.clip == clipGameMainBg) return;

        bgMusicSource.clip   = clipGameMainBg;
        bgMusicSource.loop   = true;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
        bgMusicSource.Play();
    }

    internal void PlayMainBg() => PlayBgMusic();

    internal void StopBgMusic()
    {
        StopSource(bgMusicSource);
    }

    // Buttons & UI Popups
    internal void PlayButton()              => PlayUISound(clipButtonPressed);
    internal void PlayGeneralButtonClick()  => PlayButton();
    internal void PlayBetPlusMinus()        => PlayButton();
    internal void PlayBetPlus()             => PlayButton();
    internal void PlayBetMinus()            => PlayButton();
    internal void PlayMaxBetReached()       => PlayButton();
    internal void PlayPopupOpenClose()      => PlayButton();
    internal void PlayPopupClose()          => PlayButton();
    internal void PlayPopupOpen()           => PlayButton();
    internal void PlayAutoplayPanelOpen()   => PlayButton();
    internal void PlayPrimaryActionButton() => PlayButton();
    internal void PlaySpinStop()            => PlayButton();
    internal void PlayTakeButton()          => PlayButton();
    internal void PlayAutoplayStop()        => PlayButton();
    internal void PlayWheelStart()          => PlayButton();

    // Base Spin
    internal void PlaySpinStart()
    {
        PlayUISound(clipSpinStart);
    }

    internal void PlayReelSpinLoop()
    {
        if (!_sfxEnabled || clipReelSpinLoop == null) return;
        EnsureExtraSfxSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipReelSpinLoop) return;
        PlaySfxClip(sfxLoopSource, clipReelSpinLoop, loop: true);
    }

    internal void StopReelSpinLoop()
    {
        StopSfxLoopIfClip(clipReelSpinLoop);
    }

    internal void PlayReelStop()
    {
        if (!_sfxEnabled || clipReelStop == null) return;

        if (wheelSegmentSource != null)
            wheelSegmentSource.PlayOneShot(clipReelStop);
        else
            PlayUISound(clipReelStop);
    }

    internal void PlayScatterLand()
    {
        PlayUISound(clipScatterLand);
    }

    internal void PlayUltraLand()
    {
        PlayUISound(clipUltraLand);
    }

    // Teaser Waterfall
    internal void PlayReelTeaser()
    {
        if (!_sfxEnabled || clipReelTeaser == null) return;
        EnsureExtraSfxSources();
        if (teaserLoopSource.isPlaying && teaserLoopSource.clip == clipReelTeaser) return;
        PlaySfxClip(teaserLoopSource, clipReelTeaser, loop: true);
    }

    internal void StopReelTeaser()
    {
        StopSource(teaserLoopSource);
    }

    // Base Line Win
    internal void PlayWinLinePhase1Start()
    {
        PlayUISound(clipLineWin);
    }

    // Ultra Bonus Flow
    internal void PlayUltraTransition()
    {
        if (!_sfxEnabled || clipUltraTransition == null) return;
        EnsureExtraSfxSources();
        PlaySfxClip(sfxLoopSource, clipUltraTransition, loop: false);
    }

    internal void StopUltraTransition()
    {
        StopSfxLoopIfClip(clipUltraTransition);
    }

    internal void PlayPressButtonPopup()
    {
        if (!_sfxEnabled || clipPressButtonPopup == null) return;
        EnsureExtraSfxSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipPressButtonPopup) return;
        PlaySfxClip(sfxLoopSource, clipPressButtonPopup, loop: true);
    }

    internal void StopPressButtonPopup()
    {
        StopSfxLoopIfClip(clipPressButtonPopup);
    }

    internal void PlayUltraBonusReelsSpin()
    {
        if (!_sfxEnabled || clipUltraBonusReelsSpin == null) return;
        EnsureExtraSfxSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipUltraBonusReelsSpin) return;
        PlaySfxClip(sfxLoopSource, clipUltraBonusReelsSpin, loop: true);
    }

    internal void StopUltraBonusReelsSpin()
    {
        StopSfxLoopIfClip(clipUltraBonusReelsSpin);
    }

    // Wheel Spin + Stop + Win Popup (Scatter + Ultra)
    internal void PlayWheelRotating()
    {
        if (!_sfxEnabled || clipWheelRotating == null) return;
        EnsureExtraSfxSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipWheelRotating) return;
        PlaySfxClip(sfxLoopSource, clipWheelRotating, loop: true);
    }

    internal void StopWheelRotating()
    {
        StopSfxLoopIfClip(clipWheelRotating);
    }

    internal void PlayWheelSegmentTick() => PlayWheelRotating();

    internal void PlayWheelStop()
    {
        if (!_sfxEnabled || clipWheelStop == null) return;

        if (wheelSegmentSource != null)
            wheelSegmentSource.PlayOneShot(clipWheelStop);
        else
            PlayUISound(clipWheelStop);
    }

    internal void PlayWheelStopWin()
    {
        if (!_sfxEnabled || clipWheelStopWin == null) return;
        EnsureExtraSfxSources();
        PlaySfxClip(sfxLoopSource, clipWheelStopWin, loop: false);
    }

    internal void StopWheelStopWin()
    {
        StopSfxLoopIfClip(clipWheelStopWin);
    }

    internal void PlayWinObjectBg() => PlayWheelStopWin();
    internal void StopWinObjectBg() => StopWheelStopWin();

    internal void PlayWheelAppear() => PlayScatterLand();

    internal void StopAllSfxLoops()
    {
        StopSource(sfxLoopSource);
        StopSource(teaserLoopSource);
    }

    private bool isForceMuted = false;

    internal void SetMuteAll(bool forceMute)
    {
        if (forceMute == isForceMuted) return;
        isForceMuted = forceMute;

        AudioListener.volume = forceMute ? 0f : 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetMuteAll(!hasFocus);
    }

    private void OnApplicationPause(bool isPaused)
    {
        SetMuteAll(isPaused);
    }
}
