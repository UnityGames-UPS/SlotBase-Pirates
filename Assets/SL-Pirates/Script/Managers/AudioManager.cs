using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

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

        EnsureExtraSources();
        ApplyMusicVolume();
        ApplySfxVolume();
    }

    private const string PrefKeyMusic    = "audio_music_enabled";
    private const string PrefKeysfx      = "audio_sfx_enabled";
    private const string PrefKeyMusicVol = "audio_music_volume";
    private const string PrefKeySfxVol   = "audio_sfx_volume";
    private const float MinClipRetriggerInterval = 0.05f;
    private const float BonusBaseDuckFactor = 0.15f;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgMusicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource wheelSegmentSource;
    [SerializeField] private AudioSource reserveSource;

    [Header("Pirates Audio Clips")]
    [SerializeField] private AudioClip clipGameMainBg;          // bg .mp3
    [SerializeField] private AudioClip clipBonusMusic;          // optional dedicated bonus music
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

    private AudioSource bonusMusicSource;
    private AudioSource sfxLoopSource;
    private AudioSource teaserLoopSource;
    private AudioSource dedicatedOneShotSource;
    private AudioSource winCountUpSource;

    private readonly Dictionary<AudioClip, float> _lastClipTimes = new Dictionary<AudioClip, float>();

    private bool _musicEnabled = true;
    private bool _sfxEnabled   = true;
    private float _musicVolume = 0.5f;
    private float _sfxVolume   = 1.0f;
    private bool _inBonusMusic = false;
    private bool _wantsBgMusic = false;
    private bool _userGestureReceived = false;
    private bool _isForceMuted = false;

    private Tween _bgFadeTween;
    private Tween _bonusFadeTween;

    internal bool MusicEnabled => _musicEnabled;
    internal bool SfxEnabled   => _sfxEnabled;
    internal float MusicVolume => _musicVolume;
    internal float SfxVolume   => _sfxVolume;

    private void Update()
    {
        if (!_userGestureReceived &&
            (Input.GetMouseButtonDown(0) || Input.touchCount > 0 || Input.anyKeyDown))
        {
            NotifyUserGesture();
        }
    }

    internal void NotifyUserGesture()
    {
        if (_userGestureReceived) return;
        _userGestureReceived = true;

        if (_wantsBgMusic && !_inBonusMusic && bgMusicSource != null && clipGameMainBg != null)
        {
            if (bgMusicSource.clip != clipGameMainBg) bgMusicSource.clip = clipGameMainBg;
            bgMusicSource.loop = true;
            ApplyMusicVolume();
#if UNITY_WEBGL && !UNITY_EDITOR
            bgMusicSource.Stop();
            bgMusicSource.Play();
#else
            if (!bgMusicSource.isPlaying) bgMusicSource.Play();
#endif
        }
    }

    private void EnsureExtraSources()
    {
        if (bonusMusicSource == null) bonusMusicSource = CreateChildAudioSource("BonusMusic");
        if (sfxLoopSource == null) sfxLoopSource = CreateChildAudioSource("SfxLoop");
        if (teaserLoopSource == null) teaserLoopSource = CreateChildAudioSource("TeaserLoop");
        if (dedicatedOneShotSource == null) dedicatedOneShotSource = CreateChildAudioSource("DedicatedOneShot");
        if (winCountUpSource == null) winCountUpSource = CreateChildAudioSource("WinCountUp");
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

    internal void SetAllAudioEnabled(bool on)
    {
        SetMusicEnabled(on);
        SetSfxEnabled(on);
    }

    internal void SetMusicEnabled(bool on)
    {
        _musicEnabled = on;
        PlayerPrefs.SetInt(PrefKeyMusic, on ? 1 : 0);
        PlayerPrefs.Save();
        KillMusicFadeTweens();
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
        KillMusicFadeTweens();
        ApplyMusicVolume();
    }

    internal void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeySfxVol, _sfxVolume);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    private void KillMusicFadeTweens()
    {
        _bgFadeTween?.Kill();
        _bgFadeTween = null;
        _bonusFadeTween?.Kill();
        _bonusFadeTween = null;
    }

    private float GetTargetMusicVolume()
    {
        return (_musicEnabled && !_isForceMuted) ? _musicVolume : 0f;
    }

    private void ApplyMusicVolume()
    {
        float target = GetTargetMusicVolume();
        if (_inBonusMusic)
        {
            if (clipBonusMusic != null)
            {
                if (bgMusicSource != null) bgMusicSource.volume = 0f;
                if (bonusMusicSource != null) bonusMusicSource.volume = target;
            }
            else
            {
                if (bgMusicSource != null) bgMusicSource.volume = target * BonusBaseDuckFactor;
                if (bonusMusicSource != null) bonusMusicSource.volume = 0f;
            }
        }
        else
        {
            if (bgMusicSource != null) bgMusicSource.volume = target;
            if (bonusMusicSource != null) bonusMusicSource.volume = 0f;
        }
    }

    private void ApplySfxVolume()
    {
        float v = (_sfxEnabled && !_isForceMuted) ? _sfxVolume : 0f;
        if (uiSource               != null) uiSource.volume               = v;
        if (wheelSegmentSource     != null) wheelSegmentSource.volume     = v;
        if (reserveSource          != null) reserveSource.volume          = v;
        if (sfxLoopSource          != null) sfxLoopSource.volume          = v;
        if (teaserLoopSource       != null) teaserLoopSource.volume       = v;
        if (dedicatedOneShotSource != null) dedicatedOneShotSource.volume = v;
        if (winCountUpSource       != null) winCountUpSource.volume       = v;
    }

    private bool CanTriggerClip(AudioClip clip, float minInterval = MinClipRetriggerInterval)
    {
        if (clip == null) return false;
        float now = Time.unscaledTime;
        if (_lastClipTimes.TryGetValue(clip, out float prev) && (now - prev) < minInterval)
        {
            return false;
        }
        _lastClipTimes[clip] = now;
        return true;
    }

    private void PlayUISound(AudioClip clip)
    {
        if (!_sfxEnabled || _isForceMuted || !CanTriggerClip(clip)) return;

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

    private void PlayNoStackClip(AudioSource source, AudioClip clip)
    {
        if (!_sfxEnabled || _isForceMuted || source == null || clip == null) return;
        source.Stop();
        source.clip = clip;
        source.loop = false;
        source.volume = _sfxVolume;
        source.Play();
    }

    private void PlaySfxClip(AudioSource source, AudioClip clip, bool loop)
    {
        if (source == null || clip == null) return;
        source.clip   = clip;
        source.loop   = loop;
        source.volume = (_sfxEnabled && !_isForceMuted) ? _sfxVolume : 0f;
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

    // Base & Bonus Music
    internal void PlayBgMusic()
    {
        _wantsBgMusic = true;
        if (bgMusicSource == null || clipGameMainBg == null) return;
        if (bgMusicSource.isPlaying && bgMusicSource.clip == clipGameMainBg) return;

        bgMusicSource.clip   = clipGameMainBg;
        bgMusicSource.loop   = true;
        ApplyMusicVolume();
        bgMusicSource.Play();
    }

    internal void PlayMainBg() => PlayBgMusic();

    internal void StopBgMusic()
    {
        _wantsBgMusic = false;
        KillMusicFadeTweens();
        StopSource(bgMusicSource);
        StopSource(bonusMusicSource);
    }

    internal void EnterBonusMusic(float fadeDuration = 0.4f)
    {
        _inBonusMusic = true;
        EnsureExtraSources();
        KillMusicFadeTweens();

        float target = GetTargetMusicVolume();
        if (clipBonusMusic != null && bonusMusicSource != null)
        {
            if (bgMusicSource != null)
            {
                _bgFadeTween = bgMusicSource.DOFade(0f, fadeDuration).SetUpdate(true);
            }
            if (bonusMusicSource.clip != clipBonusMusic || !bonusMusicSource.isPlaying)
            {
                bonusMusicSource.clip = clipBonusMusic;
                bonusMusicSource.loop = true;
                bonusMusicSource.volume = 0f;
                bonusMusicSource.Play();
            }
            _bonusFadeTween = bonusMusicSource.DOFade(target, fadeDuration).SetUpdate(true);
        }
        else if (bgMusicSource != null && bgMusicSource.isPlaying)
        {
            _bgFadeTween = bgMusicSource.DOFade(target * BonusBaseDuckFactor, fadeDuration).SetUpdate(true);
        }
    }

    internal void ExitBonusMusic(float fadeDuration = 0.5f)
    {
        if (!_inBonusMusic) return;
        _inBonusMusic = false;
        KillMusicFadeTweens();

        float target = GetTargetMusicVolume();
        if (bonusMusicSource != null && bonusMusicSource.isPlaying)
        {
            _bonusFadeTween = bonusMusicSource.DOFade(0f, fadeDuration).SetUpdate(true).OnComplete(() =>
            {
                StopSource(bonusMusicSource);
            });
        }
        if (bgMusicSource != null && clipGameMainBg != null)
        {
            if (!bgMusicSource.isPlaying)
            {
                bgMusicSource.clip = clipGameMainBg;
                bgMusicSource.loop = true;
                bgMusicSource.volume = 0f;
                bgMusicSource.Play();
            }
            _bgFadeTween = bgMusicSource.DOFade(target, fadeDuration).SetUpdate(true);
        }
    }

    // Buttons & UI Popups
    internal void PlayButton()              { NotifyUserGesture(); PlayUISound(clipButtonPressed); }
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
        NotifyUserGesture();
        EnsureExtraSources();
        PlayNoStackClip(dedicatedOneShotSource, clipSpinStart);
    }

    internal void PlayReelSpinLoop()
    {
        if (!_sfxEnabled || _isForceMuted || clipReelSpinLoop == null) return;
        EnsureExtraSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipReelSpinLoop) return;
        PlaySfxClip(sfxLoopSource, clipReelSpinLoop, loop: true);
    }

    internal void StopReelSpinLoop()
    {
        StopSfxLoopIfClip(clipReelSpinLoop);
    }

    internal void PlayReelStop()
    {
        if (!_sfxEnabled || _isForceMuted || !CanTriggerClip(clipReelStop)) return;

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
        if (!_sfxEnabled || _isForceMuted || clipUltraLand == null || !CanTriggerClip(clipUltraLand, 0.1f)) return;
        EnsureExtraSources();
        PlayNoStackClip(dedicatedOneShotSource, clipUltraLand);
    }

    // Teaser Waterfall
    internal void PlayReelTeaser()
    {
        if (!_sfxEnabled || _isForceMuted || clipReelTeaser == null) return;
        EnsureExtraSources();
        if (teaserLoopSource.isPlaying && teaserLoopSource.clip == clipReelTeaser) return;
        PlaySfxClip(teaserLoopSource, clipReelTeaser, loop: true);
    }

    internal void StopReelTeaser()
    {
        StopSource(teaserLoopSource);
    }

    // Base Line Win & Count-Up
    internal void PlayWinLinePhase1Start()
    {
        if (!_sfxEnabled || _isForceMuted || !CanTriggerClip(clipLineWin)) return;
        EnsureExtraSources();
        PlayNoStackClip(winCountUpSource, clipLineWin);
    }

    internal void PlayWinCountUp(bool wheelWin = true)
    {
        if (!_sfxEnabled || _isForceMuted) return;
        EnsureExtraSources();
        AudioClip clip = wheelWin ? clipWheelStopWin : clipLineWin;
        if (clip == null) return;
        PlayNoStackClip(winCountUpSource, clip);
    }

    internal void StopWinCountUp()
    {
        StopSource(winCountUpSource);
        StopSfxLoopIfClip(clipWheelStopWin);
    }

    // Ultra Bonus Flow
    internal void PlayUltraTransition()
    {
        if (!_sfxEnabled || _isForceMuted || clipUltraTransition == null) return;
        EnsureExtraSources();
        PlaySfxClip(sfxLoopSource, clipUltraTransition, loop: false);
    }

    internal void StopUltraTransition()
    {
        StopSfxLoopIfClip(clipUltraTransition);
    }

    internal void PlayPressButtonPopup()
    {
        if (!_sfxEnabled || _isForceMuted || clipPressButtonPopup == null) return;
        EnsureExtraSources();
        if (sfxLoopSource.isPlaying && sfxLoopSource.clip == clipPressButtonPopup) return;
        PlaySfxClip(sfxLoopSource, clipPressButtonPopup, loop: true);
    }

    internal void StopPressButtonPopup()
    {
        StopSfxLoopIfClip(clipPressButtonPopup);
    }

    internal void PlayUltraBonusReelsSpin()
    {
        if (!_sfxEnabled || _isForceMuted || clipUltraBonusReelsSpin == null) return;
        EnsureExtraSources();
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
        if (!_sfxEnabled || _isForceMuted || clipWheelRotating == null) return;
        EnsureExtraSources();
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
        if (!_sfxEnabled || _isForceMuted || !CanTriggerClip(clipWheelStop)) return;

        if (wheelSegmentSource != null)
            wheelSegmentSource.PlayOneShot(clipWheelStop);
        else
            PlayUISound(clipWheelStop);
    }

    internal void PlayWheelStopWin() => PlayWinCountUp(wheelWin: true);
    internal void StopWheelStopWin() => StopWinCountUp();

    internal void PlayWinObjectBg() => PlayWinCountUp(wheelWin: true);
    internal void StopWinObjectBg() => StopWinCountUp();

    internal void PlayWheelAppear() => PlayScatterLand();

    internal void StopAllSfxLoops()
    {
        StopSource(sfxLoopSource);
        StopSource(teaserLoopSource);
        StopSource(winCountUpSource);
    }

    internal void SetMuteAll(bool forceMute)
    {
        if (forceMute == _isForceMuted) return;
        _isForceMuted = forceMute;

        AudioListener.volume = forceMute ? 0f : 1f;
        ApplyMusicVolume();
        ApplySfxVolume();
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
