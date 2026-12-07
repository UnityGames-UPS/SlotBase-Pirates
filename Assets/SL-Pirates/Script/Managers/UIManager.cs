using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public enum SpinButtonState
{
    Spin,
    Stop,
    Start,
    Take
}

public class UIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private JSFunctCalls jsFunctCalls;

    [Header("Loading & Intro")]
    [SerializeField] private GameObject gameScreen;



    [Header("Bet Controls")]
    [SerializeField] private TMP_Text betAmountText;
    [SerializeField] private Button betPlusButton;
    [SerializeField] private Button betMinusButton;
    [Header("Bet Controls - Portrait")]
    [SerializeField] private TMP_Text betAmountTextPortrait;
    [SerializeField] private Button betPlusButtonPortrait;
    [SerializeField] private Button betMinusButtonPortrait;

    [Header("Balance & Win")]
    [SerializeField] private TMP_Text balanceText;
    [SerializeField] private TMP_Text winAmountText;
    [SerializeField] private GameObject winTextObject;
    [SerializeField] private GameObject goodLuckObject;
    [Header("Balance & Win - Portrait")]
    [SerializeField] private TMP_Text balanceTextPortrait;
    [SerializeField] private TMP_Text winAmountTextPortrait;
    [SerializeField] private GameObject winTextObjectPortrait;
    [SerializeField] private GameObject goodLuckObjectPortrait;

    [Header("Universal Win Popup")]
    [SerializeField] private GameObject universalWinPopup;
    [SerializeField] private RectTransform universalWinPopupRect;
    [SerializeField] private GameObject uwpCongratulationsTitle;
    [SerializeField] private GameObject uwpYouWonSubtitle;
    [SerializeField] private TMP_Text uwpWinAmountText;
    [SerializeField] private Button uwpTakeButton;
    [Header("Universal Win Popup - Portrait")]
    [SerializeField] private Button uwpTakeButtonPortrait;
    [Header("Universal Win Popup - Scatter Variant")]
    [SerializeField] private GameObject uwpScatterRoot;
    [SerializeField] private Image uwpScatterBackdrop;
    [SerializeField] private CanvasGroup uwpScatterCanvasGroup;
    [SerializeField] private RectTransform uwpScatterTitleRect;
    [SerializeField] private ImageAnimation uwpScatterFrameAnim;
    [SerializeField] private SpriteNumberText uwpScatterAmountText;
    [SerializeField] private List<Sprite> uwpScatterFrameSprites = new List<Sprite>();
    [SerializeField] private GameObject[] uwpOldCnyObjects;
    private float uwpScatterTitleRestY = 380f;
    private bool uwpScatterTitleRestCached = false;

    [Header("Universal Win Popup - Ultra Variant")]
    [SerializeField] private GameObject uwpUltraRoot;
    [SerializeField] private CanvasGroup uwpUltraCanvasGroup;
    [SerializeField] private RectTransform uwpUltraTitleRect;
    [SerializeField] private ImageAnimation uwpUltraFrameAnim;
    [SerializeField] private SpriteNumberText uwpUltraAmountText;
    [SerializeField] private TMP_Text[] uwpUltraWheelPlateTexts = new TMP_Text[3];
    private float uwpUltraTitleRestY = 380f;
    private bool uwpUltraTitleRestCached = false;
    private bool uwpRequireTakeOnly = false;

    [Header("Universal Win Popup - Press A Button Variant")]
    [SerializeField] private GameObject uwpPressRoot;
    [SerializeField] private CanvasGroup uwpPressCanvasGroup;
    [SerializeField] private RectTransform uwpPressImageRect;
    [SerializeField] private ImageAnimation uwpPressFrameAnim;
    private Tween uwpPressPulseTween;

    [Header("Spin Button")]
    [SerializeField] private Button spinButton;
    [SerializeField] private Button stopButton;
    [SerializeField] private TMP_Text spinOverlayText;
    [SerializeField] private Sprite blankButtonSprite;
    [Header("Spin Button State Sprites")]
    [SerializeField] private Sprite spinPressedSprite;
    [SerializeField] private Sprite spinDisabledSprite;
    [SerializeField] private Sprite stopNormalSprite;
    [SerializeField] private Sprite stopPressedSprite;
    [SerializeField] private Sprite stopDisabledSprite;
    [SerializeField] private Sprite startNormalSprite;
    [SerializeField] private Sprite startPressedSprite;
    [SerializeField] private Sprite startDisabledSprite;
    [SerializeField] private Sprite takeNormalSprite;
    [SerializeField] private Sprite takePressedSprite;
    [SerializeField] private Sprite takeDisabledSprite;
    [Header("Spin Button - Portrait")]
    [SerializeField] private Button spinButtonPortrait;
    [SerializeField] private Button stopButtonPortrait;
    [SerializeField] private TMP_Text spinOverlayTextPortrait;

    private Sprite spinButtonDefaultSprite;
    private Sprite spinButtonPortraitDefaultSprite;
    private SpinButtonState currentSpinButtonState = SpinButtonState.Spin;
    private JackpotValues cachedJackpotValues;

    [Header("Auto Play Stop Control")]
    [SerializeField] private Button autoSpinStopButton;
    [SerializeField] private TMP_Text autoSpinRemainingText;
    [Header("Auto Play Stop Control - Portrait")]
    [SerializeField] private Button autoSpinStopButtonPortrait;
    [SerializeField] private TMP_Text autoSpinRemainingTextPortrait;

    [Header("Auto Play Panel")]
    [SerializeField] private GameObject autoPlayPanel;
    [SerializeField] private RectTransform autoPlayPanelRect;
    [SerializeField] private Button autoPlayCloseButton;
    [Header("Auto Play Selection Buttons")]
    [SerializeField] private Button autoPlay10Button;
    [SerializeField] private Button autoPlay50Button;
    [SerializeField] private Button autoPlay100Button;
    [SerializeField] private Button autoPlay200Button;
    [SerializeField] private Button autoPlay500Button;
    [SerializeField] private Button autoPlayInfiniteButton;

    [Header("Auto Play Panel - Portrait")]
    [SerializeField] private GameObject autoPlayPanelPortrait;
    [SerializeField] private RectTransform autoPlayPanelRectPortrait;
    [SerializeField] private Button autoPlayCloseButtonPortrait;
    [SerializeField] private Button autoPlay10ButtonPortrait;
    [SerializeField] private Button autoPlay50ButtonPortrait;
    [SerializeField] private Button autoPlay100ButtonPortrait;
    [SerializeField] private Button autoPlay200ButtonPortrait;
    [SerializeField] private Button autoPlay500ButtonPortrait;
    [SerializeField] private Button autoPlayInfiniteButtonPortrait;

    [Header("Settings Panel")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private RectTransform settingsPanelRect;
    [SerializeField] private Button settingsOpenButton;
    [SerializeField] private Button settingsCloseButton;
    [SerializeField] private Button settingsBgCloseButton;
    [SerializeField] private Button gameQuitButton;
    [Header("Settings Panel - Portrait")]
    [SerializeField] private GameObject settingsPanelPortrait;
    [SerializeField] private RectTransform settingsPanelRectPortrait;
    [SerializeField] private Button settingsOpenButtonPortrait;
    [SerializeField] private Button settingsCloseButtonPortrait;
    [SerializeField] private Button settingsBgCloseButtonPortrait;
    [SerializeField] private Button gameQuitButtonPortrait;

    [Header("Speed Buttons (Three-Layer Toggle)")]
    [SerializeField] private Button normalSpeedButton;
    [SerializeField] private Button turboSpeedButton;
    [SerializeField] private Button quickSpeedButton;
    [Header("Speed Buttons - Portrait")]
    [SerializeField] private Button normalSpeedButtonPortrait;
    [SerializeField] private Button turboSpeedButtonPortrait;
    [SerializeField] private Button quickSpeedButtonPortrait;

    [Header("Sound Panel")]
    [SerializeField] private GameObject soundPanel;
    [SerializeField] private RectTransform soundPanelRect;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button soundPanelCloseButton;
    [SerializeField] private Button soundPanelOpenButton;
    [SerializeField] private Button soundPanelOpenButtonPortrait;

    [Header("Game Rules Panel")]
    [SerializeField] private GameObject gameRulesPanel;
    [SerializeField] private RectTransform gameRulesPanelRect;
    [SerializeField] private Button gameRulesOpenButton;
    [SerializeField] private Button gameRulesBackButton;
    [Header("Game Rules Panel - Portrait")]
    [SerializeField] private Button gameRulesOpenButtonPortrait;

    [Header("Guide Panel")]
    [SerializeField] private GameObject guidePanel;
    [SerializeField] private RectTransform guidePanelRect;
    [SerializeField] private Button guideOpenButton;
    [SerializeField] private Button guideBackButton;
    [Header("Guide Panel - Portrait")]
    [SerializeField] private Button guideOpenButtonPortrait;

    [Header("Game Rules Dynamic Texts")]
    [SerializeField] private TMP_Text totalLineCountText;
    [SerializeField] private TMP_Text ruleSymbol0Text;
    [SerializeField] private TMP_Text ruleSymbol1Text;
    [SerializeField] private TMP_Text ruleSymbol2Text;
    [SerializeField] private TMP_Text ruleSymbol3Text;
    [SerializeField] private TMP_Text ruleSymbol4Text;
    [SerializeField] private TMP_Text ruleSymbol5Text;
    [SerializeField] private TMP_Text ruleSymbol6Text;
    [SerializeField] private TMP_Text ruleSymbol7Text;
    [SerializeField] private TMP_Text ruleSymbol8Text;
    [SerializeField] private TMP_Text ruleSymbol9Text;

    [Header("Ping Display")]
    [SerializeField] private TMP_Text pingText;
    [SerializeField] private TMP_Text pingTextPortrait;

    [Header("Platform Jackpot")]
    [SerializeField] private TMP_Text grandJackpotText;
    [SerializeField] private TMP_Text majorJackpotText;
    [SerializeField] private TMP_Text minorJackpotText;
    [SerializeField] private TMP_Text miniJackpotText;

    [Header("Platform Jackpot - Portrait")]
    [SerializeField] private TMP_Text grandJackpotTextPortrait;
    [SerializeField] private TMP_Text majorJackpotTextPortrait;
    [SerializeField] private TMP_Text minorJackpotTextPortrait;
    [SerializeField] private TMP_Text miniJackpotTextPortrait;

    [Header("Expand-Shrink Controls")]
    [SerializeField] private Button expandButton;
    [SerializeField] private Button shrinkButton;
    [Header("Expand-Shrink Controls - Portrait")]
    [SerializeField] private Button expandButtonPortrait;
    [SerializeField] private Button shrinkButtonPortrait;

    private bool isExpanded = false;
    private bool isSettingsPanelOpen = false;

    private Tween balanceTween;
    private Tween winTween;

    // Optimistic balance: the locally-deducted balance shown while the spin is in flight
    private double optimisticBalance = 0;
    private bool hasOptimisticBalance = false;

    [Header("Rapid Stop Cooldown")]
    [Tooltip("Seconds the player must wait before pressing Stop again after an immediate stop.")]
    [SerializeField] private float rapidStopCooldown = 1f;
    private float lastRapidStopTime = -99f;

    private int currentRulesPage = 0;
    private bool isPageAnimating;
    [Header("UI State")]
    private double currentWinDisplayValue = 0;
    private bool isSpecialWinActive = false;
    public bool IsSpecialWinActive => isSpecialWinActive;
    public System.Action OnSpecialWinComplete;
    public System.Action OnUltraStartPressed;
    public System.Action OnUltraTakeClosingStarted;

    // Universal Win Popup state
    private System.Action universalWinPopupCallback;
    private Coroutine uwpAutoCloseCoroutine;
    private Tween uwpWinTween;
    private bool isClosingUniversalWinPopup = false;
    [SerializeField] private float uwpAutoCloseDelay = 5f;
    private readonly System.Collections.Generic.HashSet<string> warnedMissingPortraitFields = new System.Collections.Generic.HashSet<string>();

    private void Awake()
    {
        if (spinButton != null && spinButton.image != null)
            spinButtonDefaultSprite = spinButton.image.sprite;
        if (spinButtonPortrait != null && spinButtonPortrait.image != null)
            spinButtonPortraitDefaultSprite = spinButtonPortrait.image.sprite;

        UpdateJackpotDisplay(null);

        if (jsFunctCalls != null)
        {
            jsFunctCalls.RegisterVisibilityListener(gameObject.name);
        }
    }

    private void OnEnable()
    {
        OrientationChange.OnOrientationChanged += OnOrientationChangedRefresh;
    }

    private void OnDisable()
    {
        OrientationChange.OnOrientationChanged -= OnOrientationChangedRefresh;
    }

    private void OnOrientationChangedRefresh(OrientationChange.OrientationMode mode, int w, int h)
    {
        UpdateJackpotDisplay(null);
        if (gameManager != null)
        {
            if (balanceText != null && !string.IsNullOrEmpty(balanceText.text))
            {
                SetTMPText(balanceText, balanceTextPortrait, balanceText.text);
            }
            else if (gameManager.playerData != null)
            {
                UpdateBalanceDisplay();
            }

            UpdateBetDisplay();
            UpdateWinDisplay(currentWinDisplayValue);

            bool wasSpinInteractable = spinButton != null && spinButton.interactable;
            SetSpinButtonState(currentSpinButtonState);
            SetButtonInteractable(spinButton, spinButtonPortrait, wasSpinInteractable);
        }

        if (normalSpeedButton != null || turboSpeedButton != null || quickSpeedButton != null)
        {
            SpinSpeed activeSpeed = SpinSpeed.Normal;
            if (turboSpeedButton != null && turboSpeedButton.gameObject.activeSelf) activeSpeed = SpinSpeed.Turbo;
            else if (quickSpeedButton != null && quickSpeedButton.gameObject.activeSelf) activeSpeed = SpinSpeed.QuickSpin;
            UpdateSpeedButtonsVisibility(activeSpeed);
        }

        SetExpandShrinkButtons(isExpanded);
        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, !isSettingsPanelOpen);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, isSettingsPanelOpen);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, isSettingsPanelOpen);

        if (universalWinPopup != null && universalWinPopup.activeSelf && universalWinPopupRect != null)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.localScale = Vector3.one * GetWinPopupBaseScale();
        }
    }

    private float GetWinPopupBaseScale()
    {
        return Screen.height > Screen.width ? 1.18f : 1f;
    }

    private void WarnMissingPortraitFieldOnce(Object portraitField, string fieldName)
    {
        if (portraitField != null) return;
        if (warnedMissingPortraitFields.Add(fieldName))
        {
            Debug.LogWarning($"[UI] Portrait field not assigned: {fieldName}");
        }
    }



    public void OnFocusChanged(string value)
    {
        bool focused = value == "1";
        Debug.Log("UNITY FOCUS CHANGED: " + value + " (focused: " + focused + ")");
        AudioManager.Instance?.SetMuteAll(!focused);
        if (gameManager != null && gameManager.socketManager != null)
        {
            gameManager.socketManager.HandleFocusChange(focused);
        }
    }

    private void Start()
    {
        SetupButtons();
        SetupAutoPlayPanel();
        SetupSettingsPanel();
        SetupGameRulesPanel();
        SetupGuidePanel();

        InitializeExpandShrink();

        if (gameScreen) gameScreen.SetActive(true);
        InitializeUI();
        StartCoroutine(WaitForInitialization());
        RegisterFullscreenListener();
    }

    private void InitializeUI()
    {
        if (soundPanel) soundPanel.SetActive(false);
        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, false);
        if (autoPlayPanelRect) autoPlayPanelRect.anchoredPosition = new Vector2(autoPlayPanelRect.anchoredPosition.x, -600f);
        if (autoPlayPanelRectPortrait) autoPlayPanelRectPortrait.anchoredPosition = new Vector2(autoPlayPanelRectPortrait.anchoredPosition.x, -600f);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);

        SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        UpdateSpeedButtonsVisibility(gameManager.currentSpinSpeed);

        isSettingsPanelOpen = false;
        SetGameObjectActive(settingsPanel, settingsPanelPortrait, false);
        if (gameRulesPanel) gameRulesPanel.SetActive(false);
        if (guidePanel) guidePanel.SetActive(false);
        if (uwpWinTween != null) { uwpWinTween.Kill(); uwpWinTween = null; }
        if (universalWinPopup) universalWinPopup.SetActive(false);

        UpdatePingDisplay("-- ms");
        UpdateWinDisplay(0);
        UpdateJackpotDisplay(cachedJackpotValues);
    }

    #region Loading & Intro Sequence

    private IEnumerator WaitForInitialization()
    {
        float initializationTimeout = 20f;
        float timer = 0f;
        while (!gameManager.isInitialized && !gameManager.initializationFailed && timer < initializationTimeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (gameManager.initializationFailed || !gameManager.isInitialized)
        {
            if (gameManager.socketManager != null)
            {
                gameManager.socketManager.SetRaycastBlocker(false);
            }

            if (popupManager != null)
            {
                string errorMsg = gameManager.initializationFailed ? "Game failed to initialize." : "Initialization timed out. Please check your connection.";
                popupManager.ShowErrorPopup("Connection Error", errorMsg, true);
            }
        }
        else
        {
            AudioManager.Instance?.PlayBgMusic();
        }
    }

    #endregion

    #region UI Synchronization Helpers

    private void SetTMPText(TMP_Text text1, TMP_Text text2, string content)
    {
        if (text1) text1.text = content;
        if (text2) text2.text = content;
    }

    private void SetGameObjectActive(GameObject obj1, GameObject obj2, bool active)
    {
        if (obj1) obj1.SetActive(active);
        if (obj2) obj2.SetActive(active);
    }

    private void SetButtonInteractable(Button btn1, Button btn2, bool interactable)
    {
        if (btn1) btn1.interactable = interactable;
        if (btn2) btn2.interactable = interactable;
    }

    private void SetButtonActive(Button btn1, Button btn2, bool active)
    {
        if (btn1) btn1.gameObject.SetActive(active);
        if (btn2) btn2.gameObject.SetActive(active);
    }

    #endregion

    #region Button Setup

    private void SetupButtons()
    {
        // Bet buttons
        if (betPlusButton)  betPlusButton.onClick.AddListener(() => gameManager.IncreaseBet());
        if (betMinusButton) betMinusButton.onClick.AddListener(() => gameManager.DecreaseBet());
        if (betPlusButtonPortrait)  betPlusButtonPortrait.onClick.AddListener(() => gameManager.IncreaseBet());
        if (betMinusButtonPortrait) betMinusButtonPortrait.onClick.AddListener(() => gameManager.DecreaseBet());

        // Spin button
        if (spinButton)
        {
            var holdHandler = spinButton.GetComponent<SpinButtonHoldHandler>();
            if (holdHandler != null)
            {
                holdHandler.OnClick.AddListener(OnSpinButtonPressed);
                holdHandler.OnHoldThreeSeconds.AddListener(OnSpinButtonHeld);
            }
            else
            {
                spinButton.onClick.AddListener(OnSpinButtonPressed);
            }
        }
        if (spinButtonPortrait)
        {
            var holdHandler = spinButtonPortrait.GetComponent<SpinButtonHoldHandler>();
            if (holdHandler != null)
            {
                holdHandler.OnClick.AddListener(OnSpinButtonPressed);
                holdHandler.OnHoldThreeSeconds.AddListener(OnSpinButtonHeld);
            }
            else
            {
                spinButtonPortrait.onClick.AddListener(OnSpinButtonPressed);
            }
        }

        // Stop button
        if (stopButton) stopButton.onClick.AddListener(OnStopButtonPressed);
        if (stopButtonPortrait) stopButtonPortrait.onClick.AddListener(OnStopButtonPressed);

        // Auto spin stop button
        if (autoSpinStopButton)
        {
            autoSpinStopButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayAutoplayStop();
                gameManager.StopAutoPlay();
            });
        }
        if (autoSpinStopButtonPortrait)
        {
            autoSpinStopButtonPortrait.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayAutoplayStop();
                gameManager.StopAutoPlay();
            });
        }

        if (autoPlayCloseButton) autoPlayCloseButton.onClick.AddListener(CloseAutoPlayPanel);
        if (autoPlayCloseButtonPortrait) autoPlayCloseButtonPortrait.onClick.AddListener(CloseAutoPlayPanel);

        if (gameQuitButton) gameQuitButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExitButtonPressed(); });
        if (gameQuitButtonPortrait) gameQuitButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExitButtonPressed(); });

        if (expandButton) expandButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExpand(); });
        if (shrinkButton) shrinkButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnShrink(); });
        if (expandButtonPortrait) expandButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnExpand(); });
        if (shrinkButtonPortrait) shrinkButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); OnShrink(); });

        // Take button for universal win popup
        if (uwpTakeButton) uwpTakeButton.onClick.AddListener(OnUniversalWinTakeButtonClicked);
        if (uwpTakeButtonPortrait) uwpTakeButtonPortrait.onClick.AddListener(OnUniversalWinTakeButtonClicked);

        // Speed buttons setup (Three-layer Toggle)
        if (normalSpeedButton) normalSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Turbo); });
        if (turboSpeedButton)  turboSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.QuickSpin); });
        if (quickSpeedButton)  quickSpeedButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Normal); });
        if (normalSpeedButtonPortrait) normalSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Turbo); });
        if (turboSpeedButtonPortrait)  turboSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.QuickSpin); });
        if (quickSpeedButtonPortrait)  quickSpeedButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); SetSpeedMode(SpinSpeed.Normal); });
    }

    private void SetupAutoPlayPanel()
    {
        if (autoPlay10Button)       autoPlay10Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(10); });
        if (autoPlay50Button)       autoPlay50Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(50); });
        if (autoPlay100Button)      autoPlay100Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(100); });
        if (autoPlay200Button)      autoPlay200Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(200); });
        if (autoPlay500Button)      autoPlay500Button.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(500); });
        if (autoPlayInfiniteButton) autoPlayInfiniteButton.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(-1); });

        if (autoPlay10ButtonPortrait)       autoPlay10ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(10); });
        if (autoPlay50ButtonPortrait)       autoPlay50ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(50); });
        if (autoPlay100ButtonPortrait)      autoPlay100ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(100); });
        if (autoPlay200ButtonPortrait)      autoPlay200ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(200); });
        if (autoPlay500ButtonPortrait)      autoPlay500ButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(500); });
        if (autoPlayInfiniteButtonPortrait) autoPlayInfiniteButtonPortrait.onClick.AddListener(() => { AudioManager.Instance?.PlayButton(); StartAutoplayWithRounds(-1); });
    }

    private void SetupSettingsPanel()
    {
        if (settingsOpenButton) settingsOpenButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            if (isSettingsPanelOpen)
                CloseSettingsPanel();
            else
                OpenSettingsPanel();
        });
        if (settingsOpenButtonPortrait) settingsOpenButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            if (isSettingsPanelOpen)
                CloseSettingsPanel();
            else
                OpenSettingsPanel();
        });

        if (settingsCloseButton) settingsCloseButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsCloseButtonPortrait) settingsCloseButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsBgCloseButton) settingsBgCloseButton.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });
        if (settingsBgCloseButtonPortrait) settingsBgCloseButtonPortrait.onClick.AddListener(() => { 
            AudioManager.Instance?.PlayButton(); 
            CloseSettingsPanel(); 
        });

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        // Sound panel buttons & sliders
        if (soundPanelOpenButton) soundPanelOpenButton.onClick.AddListener(OpenSoundPanel);
        if (soundPanelOpenButtonPortrait) soundPanelOpenButtonPortrait.onClick.AddListener(OpenSoundPanel);
        if (soundPanelCloseButton) soundPanelCloseButton.onClick.AddListener(CloseSoundPanel);

        if (musicSlider)
        {
            if (AudioManager.Instance != null) musicSlider.value = AudioManager.Instance.MusicVolume;
            musicSlider.onValueChanged.AddListener(OnMusicSliderChanged);
        }
        if (sfxSlider)
        {
            if (AudioManager.Instance != null) sfxSlider.value = AudioManager.Instance.SfxVolume;
            sfxSlider.onValueChanged.AddListener(OnSfxSliderChanged);
        }
    }

    private void SetupGameRulesPanel()
    {
        if (gameRulesOpenButton) gameRulesOpenButton.onClick.AddListener(OpenGameRulesPanel);
        if (gameRulesOpenButtonPortrait) gameRulesOpenButtonPortrait.onClick.AddListener(OpenGameRulesPanel);

        if (gameRulesBackButton) gameRulesBackButton.onClick.AddListener(() => { AudioManager.Instance?.PlayPopupClose(); CloseGameRulesPanel(); });
    }

    private void SetupGuidePanel()
    {
        if (guideOpenButton) guideOpenButton.onClick.AddListener(OpenGuidePanel);
        if (guideOpenButtonPortrait) guideOpenButtonPortrait.onClick.AddListener(OpenGuidePanel);

        if (guideBackButton) guideBackButton.onClick.AddListener(() => { AudioManager.Instance?.PlayPopupClose(); CloseGuidePanel(); });
    }

    #endregion

    #region Game Events

    internal void OnGameInitialized()
    {
        currentWinDisplayValue = 0;
        UpdateBetDisplay();
        UpdateBalanceDisplay();
        UpdateWinDisplay(0);
    }

    internal void OnSpinStarted()
    {
        AudioManager.Instance?.PlaySpinStart();

        SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        SetBetControlsEnabled(false);
        SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        UpdateWinDisplay(0);

        UpdateBalanceDisplay();

        CloseAutoPlayPanelImmediate();
    }

    internal void OnSpinResultReceived()
    {
        SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
    }

    internal void OnSpinStopping(SpinResult result = null)
    {
        UpdateBalanceDisplay();
        if (result != null)
        {
            UpdateWinDisplay(System.Math.Max(0, result.winAmount - result.GetTotalFeatureDeferredWins()));
        }
    }

    internal void OnSpinCompleted(SpinResult result = null, bool includeDeferredFeatures = true)
    {
        if (result != null)
        {
            double winToShow = includeDeferredFeatures
                ? result.winAmount
                : System.Math.Max(0, result.winAmount - result.GetTotalFeatureDeferredWins());
            UpdateWinDisplay(winToShow);
        }
        UpdateBalanceDisplay();

        if (gameManager.isAutoPlaying)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
        else
        {
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);

            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        }
    }

    internal void DisableControlsDuringWinAnimation()
    {
        SetBetControlsEnabled(false);
        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);
    }

    internal void EnableControlsAfterWinAnimation()
    {
        if (isSpecialWinActive || (gameManager != null && gameManager.IsBonusActive)) return;

        if (gameManager.isAutoPlaying)
        {
            SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        }
        else
        {
            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
            SetSpinStopButtonStates(isSpinningState: false, isInteractable: true);
        }
    }

    #endregion

    #region Spin Button

    public void OnSpinButtonPressed()
    {
        AudioManager.Instance?.NotifyUserGesture();
        if (isSpecialWinActive)
        {
            if (isClosingUniversalWinPopup) return;
            if (currentSpinButtonState == SpinButtonState.Take || (uwpUltraRoot != null && uwpUltraRoot.activeSelf))
            {
                OnUniversalWinTakeButtonClicked();
            }
            else if (currentSpinButtonState == SpinButtonState.Start)
            {
                OnUltraStartPressed?.Invoke();
            }
            return;
        }

        if (currentSpinButtonState == SpinButtonState.Start)
        {
            OnUltraStartPressed?.Invoke();
            return;
        }

        if (currentSpinButtonState == SpinButtonState.Stop)
        {
            OnStopButtonPressed();
            return;
        }

        if (currentSpinButtonState != SpinButtonState.Spin) return;
        if (gameManager != null && gameManager.IsBonusActive) return;

        if (gameManager.isAutoPlaying)
        {
            AudioManager.Instance?.PlayAutoplayStop();
            gameManager.StopAutoPlay();
            return;
        }

        if (!gameManager.IsSpinning())
        {
            gameManager.RequestSpin();
        }
    }

    private void OnStopButtonPressed()
    {
        if (gameManager.isAutoPlaying)
        {
            AudioManager.Instance?.PlayAutoplayStop();
            gameManager.StopAutoPlay();
            return;
        }

        if (gameManager.IsSpinning())
        {
            // Rapid-stop cooldown: prevent the player from spamming the stop button
            if (Time.unscaledTime - lastRapidStopTime < rapidStopCooldown)
                return;

            lastRapidStopTime = Time.unscaledTime;
            AudioManager.Instance?.PlaySpinStop();
            gameManager.RequestStop();
        }
    }

    internal void DisableSpinButtonDuringStop()
    {
        SetSpinButtonState(SpinButtonState.Stop);
        SetButtonInteractable(spinButton, spinButtonPortrait, false);
    }

    internal void SetSpinButtonState(SpinButtonState state)
    {
        currentSpinButtonState = state;

        SetButtonActive(stopButton, stopButtonPortrait, false);
        SetButtonActive(autoSpinStopButton, autoSpinStopButtonPortrait, false);
        SetButtonActive(spinButton, spinButtonPortrait, true);

        Sprite normal = spinButtonDefaultSprite;
        Sprite pressed = spinPressedSprite;
        Sprite disabled = spinDisabledSprite;
        switch (state)
        {
            case SpinButtonState.Stop:
                if (stopNormalSprite != null) normal = stopNormalSprite;
                pressed = stopPressedSprite != null ? stopPressedSprite : normal;
                disabled = stopDisabledSprite != null ? stopDisabledSprite : normal;
                break;
            case SpinButtonState.Start:
                if (startNormalSprite != null) normal = startNormalSprite;
                pressed = startPressedSprite != null ? startPressedSprite : normal;
                disabled = startNormalSprite != null ? startNormalSprite : normal;
                break;
            case SpinButtonState.Take:
                if (takeNormalSprite != null) normal = takeNormalSprite;
                pressed = takePressedSprite != null ? takePressedSprite : normal;
                disabled = takeDisabledSprite != null ? takeDisabledSprite : normal;
                break;
        }

        ApplySpinButtonSprites(spinButton, normal != null ? normal : spinButtonDefaultSprite, pressed, disabled);
        ApplySpinButtonSprites(spinButtonPortrait, normal != null ? normal : spinButtonPortraitDefaultSprite, pressed, disabled);

        if (spinOverlayText != null) spinOverlayText.gameObject.SetActive(false);
        if (spinOverlayTextPortrait != null) spinOverlayTextPortrait.gameObject.SetActive(false);

        bool showAutoCount = (state == SpinButtonState.Stop && gameManager != null && gameManager.isAutoPlaying);
        if (autoSpinRemainingText != null) autoSpinRemainingText.gameObject.SetActive(showAutoCount);
        if (autoSpinRemainingTextPortrait != null) autoSpinRemainingTextPortrait.gameObject.SetActive(showAutoCount);
        if (showAutoCount) UpdateAutoPlayCount();
    }

    private void ApplySpinButtonSprites(Button btn, Sprite normal, Sprite pressed, Sprite disabled)
    {
        if (btn == null) return;
        if (btn.image != null)
        {
            btn.image.enabled = true;
            if (normal != null) btn.image.sprite = normal;
        }
        SpriteState ss = btn.spriteState;
        if (normal != null) ss.highlightedSprite = normal;
        if (pressed != null) ss.pressedSprite = pressed;
        if (disabled != null) ss.disabledSprite = disabled;
        btn.spriteState = ss;
    }

    internal void SetSpinButtonInteractable(bool interactable)
    {
        SetButtonInteractable(spinButton, spinButtonPortrait, interactable);
    }

    internal void SetSpinStopButtonStates(bool isSpinningState, bool isInteractable)
    {
        SpinButtonState targetState = (isSpinningState || (gameManager != null && gameManager.isAutoPlaying))
            ? SpinButtonState.Stop
            : SpinButtonState.Spin;
        SetSpinButtonState(targetState);
        SetButtonInteractable(spinButton, spinButtonPortrait, isInteractable);
    }

    #endregion

    #region Bet Controls

    internal void UpdateBetDisplay()
    {
        if (gameManager.gameConfig == null) return;

        double totalPay = gameManager.GetTotalPay();
        string formatted = totalPay.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        if (betAmountText) betAmountText.text = formatted;
        if (betAmountTextPortrait) betAmountTextPortrait.text = "TOTAL PAY : " + formatted;

        UpdateBetButtonStates();
        UpdateGameRulesDynamicTexts();
    }

    private void UpdateBetButtonStates()
    {
        bool canAdjustBet = gameManager != null &&
                            gameManager.currentState == GameState.Idle &&
                            !gameManager.isAutoPlaying &&
                            !gameManager.IsBonusActive &&
                            !isSpecialWinActive;
        SetButtonInteractable(betMinusButton, betMinusButtonPortrait, canAdjustBet);
        SetButtonInteractable(betPlusButton, betPlusButtonPortrait, canAdjustBet);
    }

    #endregion

    #region Auto Play Panel

    public void OnSpinButtonHeld()
    {
        AudioManager.Instance?.NotifyUserGesture();
        if (currentSpinButtonState == SpinButtonState.Spin &&
            gameManager != null &&
            gameManager.currentState == GameState.Idle &&
            !gameManager.isAutoPlaying &&
            !gameManager.IsBonusActive &&
            !isSpecialWinActive)
        {
            AudioManager.Instance?.PlayButton();
            OpenAutoPlayPanel();
        }
    }

    private void OpenAutoPlayPanel()
    {
        if (isSpecialWinActive || (gameManager != null && gameManager.IsBonusActive)) return;
        AudioManager.Instance?.PlayAutoplayPanelOpen();
        if (isSettingsPanelOpen)
            CloseSettingsPanelImmediate();

        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, true);
        if (autoPlayPanelRect)
        {
            autoPlayPanelRect.anchoredPosition = new Vector2(autoPlayPanelRect.anchoredPosition.x, -600f);
            autoPlayPanelRect.DOAnchorPosY(0f, 0.35f).SetEase(Ease.OutCubic);
        }
        if (autoPlayPanelRectPortrait)
        {
            autoPlayPanelRectPortrait.anchoredPosition = new Vector2(autoPlayPanelRectPortrait.anchoredPosition.x, -600f);
            autoPlayPanelRectPortrait.DOAnchorPosY(0f, 0.35f).SetEase(Ease.OutCubic);
        }
    }

    private void CloseAutoPlayPanel()
    {
        AudioManager.Instance?.PlayPopupClose();

        if (autoPlayPanelRect)
        {
            autoPlayPanelRect.DOAnchorPosY(-600f, 0.35f).SetEase(Ease.InCubic).OnComplete(() =>
            {
                if (autoPlayPanel) autoPlayPanel.SetActive(false);
            });
        }
        else
        {
            if (autoPlayPanel) autoPlayPanel.SetActive(false);
        }

        if (autoPlayPanelRectPortrait)
        {
            autoPlayPanelRectPortrait.DOAnchorPosY(-600f, 0.35f).SetEase(Ease.InCubic).OnComplete(() =>
            {
                if (autoPlayPanelPortrait) autoPlayPanelPortrait.SetActive(false);
            });
        }
        else
        {
            if (autoPlayPanelPortrait) autoPlayPanelPortrait.SetActive(false);
        }
    }

    private void StartAutoplayWithRounds(int rounds)
    {
        CloseAutoPlayPanel();
        if (isSpecialWinActive || (gameManager != null && gameManager.IsBonusActive)) return;
        gameManager.StartAutoPlay(rounds);
    }

    internal void OnAutoPlayStarted()
    {
        UpdateAutoPlayCount();
        SetSpinStopButtonStates(isSpinningState: true, isInteractable: true);
        SetBetControlsEnabled(false);
    }

    internal void OnAutoPlayStopped()
    {
        bool isRoundActive = gameManager.IsSpinning() || gameManager.lastResult != null;

        if (!isRoundActive)
        {
            SetSpinButtonState(SpinButtonState.Spin);
            SetButtonInteractable(spinButton, spinButtonPortrait, true);
            SetBetControlsEnabled(true);
            SetButtonInteractable(settingsOpenButton, settingsOpenButtonPortrait, true);
        }
        else
        {
            SetSpinButtonState(SpinButtonState.Stop);
            SetButtonInteractable(spinButton, spinButtonPortrait, false);
        }
    }

    internal void UpdateAutoPlayCount()
    {
        string displayStr = "";
        if (gameManager.autoPlayTotalRounds == -1 || gameManager.autoPlayRemainingRounds < 0)
        {
            displayStr = "∞";
        }
        else
        {
            displayStr = $"{gameManager.autoPlayRemainingRounds}";
        }

        SetTMPText(autoSpinRemainingText, autoSpinRemainingTextPortrait, displayStr);
    }

    #endregion

    #region Spin Speed Universal Toggle Logic

    public void SetSpeedMode(SpinSpeed speed)
    {
        gameManager.SetSpinSpeed(speed);
        UpdateSpeedButtonsVisibility(speed);
    }

    private void UpdateSpeedButtonsVisibility(SpinSpeed speed)
    {
        SetButtonActive(normalSpeedButton, normalSpeedButtonPortrait, speed == SpinSpeed.Normal);
        SetButtonActive(turboSpeedButton, turboSpeedButtonPortrait, speed == SpinSpeed.Turbo);
        SetButtonActive(quickSpeedButton, quickSpeedButtonPortrait, speed == SpinSpeed.QuickSpin);
    }

    #endregion

    #region Sound Panel

    private void OpenSoundPanel()
    {
        AudioManager.Instance?.PlayButton();
        if (soundPanel == null) return;
        soundPanel.SetActive(true);
        if (soundPanelRect != null)
        {
            AnimatePopupOpen(soundPanelRect);
        }
        if (musicSlider && AudioManager.Instance != null)
        {
            musicSlider.value = AudioManager.Instance.MusicVolume;
        }
        if (sfxSlider && AudioManager.Instance != null)
        {
            sfxSlider.value = AudioManager.Instance.SfxVolume;
        }
    }

    private void CloseSoundPanel()
    {
        if (soundPanel == null || !soundPanel.activeSelf) return;
        if (soundPanelRect != null)
        {
            AnimatePopupClose(soundPanelRect, () =>
            {
                soundPanel.SetActive(false);
            });
        }
        else
        {
            soundPanel.SetActive(false);
        }
    }

    private void OnMusicSliderChanged(float val)
    {
        AudioManager.Instance?.SetMusicVolume(val);
    }

    private void OnSfxSliderChanged(float val)
    {
        AudioManager.Instance?.SetSfxVolume(val);
    }

    #endregion

    #region Settings Panel

    private void OpenSettingsPanel()
    {
        if ((autoPlayPanel && autoPlayPanel.activeSelf) || (autoPlayPanelPortrait && autoPlayPanelPortrait.activeSelf))
            CloseAutoPlayPanelImmediate();

        isSettingsPanelOpen = true;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, false);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, true);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, true);

        if (settingsPanel)
        {
            settingsPanel.SetActive(true);
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanel.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(1f, 0.35f);
        }

        if (settingsPanelPortrait)
        {
            settingsPanelPortrait.SetActive(true);
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanelPortrait.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(1f, 0.35f);
        }
    }

    private void CloseSettingsPanel()
    {
        isSettingsPanelOpen = false;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        if (settingsPanel)
        {
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanel.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(0f, 0.35f).OnComplete(() =>
            {
                settingsPanel.SetActive(false);
            });
        }

        if (settingsPanelPortrait)
        {
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg == null) cg = settingsPanelPortrait.AddComponent<CanvasGroup>();
            cg.DOKill();
            cg.DOFade(0f, 0.35f).OnComplete(() =>
            {
                settingsPanelPortrait.SetActive(false);
            });
        }
    }

    private void CloseSettingsPanelImmediate()
    {
        isSettingsPanelOpen = false;

        SetButtonActive(settingsOpenButton, settingsOpenButtonPortrait, true);
        SetButtonActive(settingsCloseButton, settingsCloseButtonPortrait, false);
        SetButtonActive(settingsBgCloseButton, settingsBgCloseButtonPortrait, false);

        if (settingsPanel)
        {
            CanvasGroup cg = settingsPanel.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOKill();
                cg.alpha = 0f;
            }
            settingsPanel.SetActive(false);
        }

        if (settingsPanelPortrait)
        {
            CanvasGroup cg = settingsPanelPortrait.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.DOKill();
                cg.alpha = 0f;
            }
            settingsPanelPortrait.SetActive(false);
        }
    }

    private void CloseAutoPlayPanelImmediate()
    {
        if (autoPlayPanelRect) autoPlayPanelRect.localScale = Vector3.one;
        if (autoPlayPanelRectPortrait) autoPlayPanelRectPortrait.localScale = Vector3.one;
        SetGameObjectActive(autoPlayPanel, autoPlayPanelPortrait, false);
    }

    #endregion

    #region Game Rules Panel

    private void OpenGameRulesPanel()
    {
        AudioManager.Instance?.PlayButton();
        if (isSettingsPanelOpen)
        {
            CloseSettingsPanelImmediate();
        }
        ShowGameRulesPanel();
    }

    private void ShowGameRulesPanel()
    {
        if (gameRulesPanel == null) return;
        gameRulesPanel.SetActive(true);
    }

    private void CloseGameRulesPanel()
    {
        if (gameRulesPanel == null) return;
        gameRulesPanel.SetActive(false);
    }

    #endregion

    #region Guide Panel

    private void OpenGuidePanel()
    {
        AudioManager.Instance?.PlayButton();
        if (isSettingsPanelOpen)
        {
            CloseSettingsPanelImmediate();
        }
        ShowGuidePanel();
    }

    private void ShowGuidePanel()
    {
        if (guidePanel == null) return;
        guidePanel.SetActive(true);
    }

    private void CloseGuidePanel()
    {
        if (guidePanel == null) return;
        guidePanel.SetActive(false);
    }

    #endregion

    #region Expand / Shrink

    private void InitializeExpandShrink()
    {
        SetExpandShrinkButtons(isExpanded: false);
    }

    private void OnExpand()
    {
        isExpanded = true;
        jsFunctCalls?.RequestExpandGame();
        SetExpandShrinkButtons(isExpanded: true);
    }

    private void OnShrink()
    {
        isExpanded = false;
        jsFunctCalls?.RequestShrinkGame();
        SetExpandShrinkButtons(isExpanded: false);
    }

    private void SetExpandShrinkButtons(bool isExpanded)
    {
        SetButtonActive(expandButton, expandButtonPortrait, !isExpanded);
        SetButtonActive(shrinkButton, shrinkButtonPortrait, isExpanded);
    }

    private void RegisterFullscreenListener()
    {
        jsFunctCalls?.RegisterFullscreenListener(gameObject.name);
    }

    internal void OnFullscreenChanged(string isFullscreen)
    {
        bool newExpandedState = isFullscreen == "1";
        Debug.Log($"[UI] OnFullscreenChanged callback: isFullscreen={isFullscreen}, newState={newExpandedState}");

        if (isExpanded != newExpandedState)
        {
            isExpanded = newExpandedState;
            SetExpandShrinkButtons(isExpanded);
            Debug.Log($"[UI] Button states synced to fullscreen: {(isExpanded ? "EXPANDED" : "SHRINK")}");
        }
    }
    
    #endregion

    #region Popup Animations (Generic)

    private void AnimatePopupOpen(RectTransform popupRect)
    {
        if (!popupRect) return;
        popupRect.localScale = Vector3.zero;
        popupRect.DOScale(1.4f, 0.3f).SetEase(Ease.OutBack);
    }

    private void AnimatePopupClose(RectTransform popupRect, System.Action onComplete)
    {
        if (!popupRect) return;

        AudioManager.Instance?.PlayPopupClose();

        Sequence closeSeq = DOTween.Sequence();
        closeSeq.Append(popupRect.DOScale(1.1f, 0.1f));
        closeSeq.Append(popupRect.DOScale(0f, 0.2f).SetEase(Ease.InBack));
        closeSeq.OnComplete(() =>
        {
            popupRect.localScale = new Vector3(1.4f, 1.4f, 1.4f);
            onComplete?.Invoke();
        });
    }

    #endregion

    #region Display Updates

    internal void UpdatePingDisplay(int pingMs)
    {
        SetTMPText(pingText, pingTextPortrait, $"{pingMs} ms");
    }

    internal void UpdatePingDisplay(string content)
    {
        SetTMPText(pingText, pingTextPortrait, content);
    }

    internal void UpdateJackpotDisplay(JackpotValues values)
    {
        if (values != null)
        {
            cachedJackpotValues = values;
        }

        WarnMissingPortraitFieldOnce(grandJackpotTextPortrait, nameof(grandJackpotTextPortrait));
        WarnMissingPortraitFieldOnce(majorJackpotTextPortrait, nameof(majorJackpotTextPortrait));
        WarnMissingPortraitFieldOnce(minorJackpotTextPortrait, nameof(minorJackpotTextPortrait));
        WarnMissingPortraitFieldOnce(miniJackpotTextPortrait, nameof(miniJackpotTextPortrait));

        var source = values ?? cachedJackpotValues;
        if (source == null)
        {
            SetTMPText(grandJackpotText, grandJackpotTextPortrait, "---");
            SetTMPText(majorJackpotText, majorJackpotTextPortrait, "---");
            SetTMPText(minorJackpotText, minorJackpotTextPortrait, "---");
            SetTMPText(miniJackpotText, miniJackpotTextPortrait, "---");
            return;
        }

        SetTMPText(grandJackpotText, grandJackpotTextPortrait, FormatJackpotValue(source.grandJackpot));
        SetTMPText(majorJackpotText, majorJackpotTextPortrait, FormatJackpotValue(source.majorJackpot));
        SetTMPText(minorJackpotText, minorJackpotTextPortrait, FormatJackpotValue(source.minorJackpot));
        SetTMPText(miniJackpotText, miniJackpotTextPortrait, FormatJackpotValue(source.miniJackpot));
    }

    private string FormatJackpotValue(string val)
    {
        if (string.IsNullOrEmpty(val)) return "---";
        string cleaned = val.TrimStart('$').Replace(",", "");
        if (double.TryParse(cleaned, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double num))
        {
            return "$" + num.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);
        }
        return val.StartsWith("$") ? val : "$" + val;
    }

    internal void UpdateBalanceDisplay()
    {
        SetTMPText(balanceText, balanceTextPortrait, "BALANCE : " + FormatAmount(gameManager.playerData.balance));
    }

    internal void UpdateWinDisplay(double amount)
    {
        currentWinDisplayValue = amount;
        if (winAmountText) winAmountText.text = FormatAmount(amount);
        if (winAmountTextPortrait) winAmountTextPortrait.text = "WIN " + FormatAmount(amount);

        bool showWinText = amount > 0;

        if (showWinText)
        {
            SetGameObjectActive(goodLuckObject, goodLuckObjectPortrait, false);
            SetGameObjectActive(winTextObject, winTextObjectPortrait, true);
        }
        else
        {
            SetGameObjectActive(goodLuckObject, goodLuckObjectPortrait, true);
            SetGameObjectActive(winTextObject, winTextObjectPortrait, false);
        }
    }

    private void AnimateBalanceUpdate(double newBalance, double startBalance = -1f, float durationOverride = -1f)
    {
        if (balanceTween != null) balanceTween.Kill();
        hasOptimisticBalance = false;
        SetTMPText(balanceText, balanceTextPortrait, "BALANCE : " + FormatAmount(newBalance));
    }

    private void AnimateWinUpdate(double targetWin, float duration = 0.8f)
    {
        if (winTween != null) winTween.Kill();
        UpdateWinDisplay(targetWin);
    }

    #endregion

    #region Helper Methods

    private string FormatAmount(double amount)
    {
        return amount.ToString("0.###");
    }

    private void SetBetControlsEnabled(bool enabled)
    {
        SetButtonInteractable(betPlusButton, betPlusButtonPortrait, enabled);
        SetButtonInteractable(betMinusButton, betMinusButtonPortrait, enabled);
    }

    #endregion

    #region Dynamic Game Rules Updates

    private void UpdateGameRulesDynamicTexts()
    {
        if (gameManager.gameConfig == null) return;

        if (totalLineCountText != null)
        {
            totalLineCountText.text = gameManager.gameConfig.paylineCount.ToString();
        }

        TMP_Text[] symbolTexts = {
            ruleSymbol0Text, ruleSymbol1Text, ruleSymbol2Text, ruleSymbol3Text,
            ruleSymbol4Text, ruleSymbol5Text, ruleSymbol6Text, ruleSymbol7Text,
            ruleSymbol8Text, ruleSymbol9Text
        };

        if (gameManager.gameConfig.symbols != null)
        {
            for (int i = 0; i < symbolTexts.Length; i++)
            {
                if (symbolTexts[i] == null) continue;

                var symbol = gameManager.gameConfig.symbols.Find(s => s.id == i);
                if (symbol != null && symbol.multipliers != null && symbol.multipliers.Count > 0)
                {
                    double originalBetAmount = gameManager.currentBetAmount;
                    string fullText = "";
                    
                    int currentMatch = 5;
                    for (int m = 0; m < symbol.multipliers.Count; m++)
                    {
                        double win = symbol.multipliers[m];
                        string line = $"{currentMatch}     {win.ToString("0.###")}";
                        if (m == 0) fullText = line;
                        else fullText += $"\n{line}";
                        
                        currentMatch--;
                    }
                    
                    symbolTexts[i].text = fullText;
                }
            }
        }
    }

    #endregion

    #region Cleanup

    private void OnDestroy()
    {
        if (balanceTween != null) balanceTween.Kill();
        if (winTween != null) winTween.Kill();
        DOTween.KillAll();
    }

    #endregion

    #region Connection Popup Management

    private void OnExitButtonPressed()
    {
        if (popupManager != null)
        {
            popupManager.ShowExitGamePopup();
        }
        else if (gameManager != null)
        {
            gameManager.ExitGame();
        }
    }

    #endregion

    #region Universal Win Popup

    internal void ShowUniversalWinPopup(WinPopupType type, double winAmount, System.Action onTakePressed = null)
    {
        if (universalWinPopup == null) return;

        AudioManager.Instance?.PlayWinLinePhase1Start();
        isClosingUniversalWinPopup = false;
        isSpecialWinActive = true;
        universalWinPopupCallback = onTakePressed;
        if (universalWinPopupRect != null) universalWinPopupRect.anchoredPosition = Vector2.zero;

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(false);
        if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(false);
        if (uwpWinAmountText) uwpWinAmountText.gameObject.SetActive(false);

        switch (type)
        {
            case WinPopupType.RegularWin:
                if (uwpCongratulationsTitle) uwpCongratulationsTitle.SetActive(true);
                if (uwpYouWonSubtitle) uwpYouWonSubtitle.SetActive(true);
                if (uwpWinAmountText)
                {
                    uwpWinAmountText.gameObject.SetActive(true);
                    uwpWinAmountText.text = FormatAmount(winAmount);
                }
                break;
        }

        if (uwpWinAmountText)
        {
            RectTransform winAmountRect = uwpWinAmountText.GetComponent<RectTransform>();
            if (winAmountRect != null)
            {
                Vector2 pos = winAmountRect.anchoredPosition;
                pos.y = -90f;
                winAmountRect.anchoredPosition = pos;
            }
        }

        SetSpinStopButtonStates(isSpinningState: false, isInteractable: false);

        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, true);
        SetButtonInteractable(uwpTakeButton, uwpTakeButtonPortrait, true);

        universalWinPopup.SetActive(true);
        float baseScale = GetWinPopupBaseScale();
        if (universalWinPopupRect)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.localScale = Vector3.zero;
            Sequence openSeq = DOTween.Sequence();
            openSeq.Append(universalWinPopupRect.DOScale(1.2f * baseScale, 0.5f).SetEase(Ease.OutCubic));
            openSeq.Append(universalWinPopupRect.DOScale(baseScale, 0.3f).SetEase(Ease.InOutSine));
        }

        if (uwpWinAmountText != null && uwpWinAmountText.gameObject.activeSelf && winAmount > 0)
        {
            int decimals = GetDecimalPlaces(winAmount);
            string formatStr = decimals > 0 ? "0." + new string('0', decimals) : "0";

            uwpWinAmountText.text = (0.0).ToString(formatStr);

            float countUpDuration = 1.0f;
            AudioManager.Instance?.PlayWinCountUp(wheelWin: false);

            uwpWinTween = DOVirtual.Float(0f, (float)winAmount, countUpDuration, (val) =>
            {
                if (uwpWinAmountText != null)
                {
                    uwpWinAmountText.text = val.ToString(formatStr);
                }
            }).OnComplete(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
                if (uwpWinAmountText != null)
                {
                    uwpWinAmountText.text = FormatAmount(winAmount);
                }
                uwpWinTween = null;
            }).OnKill(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
            });
        }

        if (uwpAutoCloseCoroutine != null) StopCoroutine(uwpAutoCloseCoroutine);
        uwpAutoCloseCoroutine = StartCoroutine(AutoCloseUniversalWinPopup(uwpAutoCloseDelay));
    }

    internal void ShowScatterCongratulationsPopup(double totalAward, System.Action onTakePressed = null)
    {
        if (universalWinPopup == null)
        {
            onTakePressed?.Invoke();
            return;
        }

        AudioManager.Instance?.PlayWheelStopWin();
        isClosingUniversalWinPopup = false;
        isSpecialWinActive = true;
        universalWinPopupCallback = onTakePressed;
        if (universalWinPopupRect != null) universalWinPopupRect.anchoredPosition = Vector2.zero;

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (uwpOldCnyObjects != null)
        {
            foreach (var go in uwpOldCnyObjects)
            {
                if (go != null) go.SetActive(false);
            }
        }

        if (uwpUltraRoot != null) uwpUltraRoot.SetActive(false);
        if (uwpPressRoot != null) uwpPressRoot.SetActive(false);
        if (uwpScatterRoot != null) uwpScatterRoot.SetActive(true);
        if (uwpScatterBackdrop != null)
        {
            uwpScatterBackdrop.DOKill();
            uwpScatterBackdrop.gameObject.SetActive(true);
            uwpScatterBackdrop.color = new Color(0f, 0f, 0f, 0f);
            uwpScatterBackdrop.DOFade(0.35f, 0.25f);
        }
        if (uwpScatterCanvasGroup != null)
        {
            uwpScatterCanvasGroup.DOKill();
            uwpScatterCanvasGroup.alpha = 0f;
            uwpScatterCanvasGroup.DOFade(1f, 0.25f);
        }
        if (uwpScatterTitleRect != null)
        {
            if (!uwpScatterTitleRestCached)
            {
                uwpScatterTitleRestY = uwpScatterTitleRect.anchoredPosition.y;
                uwpScatterTitleRestCached = true;
            }
            uwpScatterTitleRect.DOKill();
            Vector2 p = uwpScatterTitleRect.anchoredPosition;
            p.y = uwpScatterTitleRestY + 40f;
            uwpScatterTitleRect.anchoredPosition = p;
            uwpScatterTitleRect.DOAnchorPosY(uwpScatterTitleRestY, 0.3f).SetDelay(0.1f).SetEase(Ease.OutCubic);
        }
        if (uwpScatterFrameAnim != null && uwpScatterFrameSprites != null && uwpScatterFrameSprites.Count > 0)
        {
            uwpScatterFrameAnim.textureArray = uwpScatterFrameSprites;
            uwpScatterFrameAnim.doLoopAnimation = true;
            uwpScatterFrameAnim.StartAnimation();
        }

        SetSpinButtonState(SpinButtonState.Spin);
        SetButtonInteractable(spinButton, spinButtonPortrait, false);
        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);

        universalWinPopup.SetActive(true);
        float baseScale = GetWinPopupBaseScale();
        if (universalWinPopupRect)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.localScale = Vector3.one * (0.6f * baseScale);
            Sequence openSeq = DOTween.Sequence();
            openSeq.Append(universalWinPopupRect.DOScale(1.05f * baseScale, 0.25f).SetEase(Ease.OutBack));
            openSeq.Append(universalWinPopupRect.DOScale(baseScale, 0.10f).SetEase(Ease.InOutSine));
        }

        if (uwpScatterAmountText != null)
        {
            uwpScatterAmountText.transform.DOKill();
            uwpScatterAmountText.transform.localScale = Vector3.one;
            uwpScatterAmountText.SetValue(0);
            if (totalAward > 0) AudioManager.Instance?.PlayWinCountUp(wheelWin: true);
            uwpWinTween = DOVirtual.Float(0f, (float)totalAward, 1.5f, (val) =>
            {
                if (uwpScatterAmountText != null) uwpScatterAmountText.SetValue(val);
            }).OnComplete(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
                if (uwpScatterAmountText != null)
                {
                    uwpScatterAmountText.SetValue(totalAward);
                    uwpScatterAmountText.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 5, 0.5f);
                }
                uwpWinTween = null;
            }).OnKill(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
            });
        }

        float delay = (gameManager != null && gameManager.isAutoPlaying) ? 2.0f : 4.0f;
        if (uwpAutoCloseCoroutine != null) StopCoroutine(uwpAutoCloseCoroutine);
        uwpAutoCloseCoroutine = StartCoroutine(AutoCloseUniversalWinPopup(delay));
    }

    internal void ShowUltraPressButtonPopup()
    {
        if (universalWinPopup == null) return;

        AudioManager.Instance?.PlayPressButtonPopup();
        isClosingUniversalWinPopup = false;
        isSpecialWinActive = true;
        uwpRequireTakeOnly = true;
        universalWinPopupCallback = null;
        if (universalWinPopupRect != null) universalWinPopupRect.anchoredPosition = Vector2.zero;

        if (uwpWinTween != null) { uwpWinTween.Kill(); uwpWinTween = null; }
        if (uwpAutoCloseCoroutine != null) { StopCoroutine(uwpAutoCloseCoroutine); uwpAutoCloseCoroutine = null; }
        uwpPressPulseTween?.Kill();
        uwpPressPulseTween = null;

        if (uwpOldCnyObjects != null)
        {
            foreach (var go in uwpOldCnyObjects)
            {
                if (go != null) go.SetActive(false);
            }
        }
        if (uwpScatterRoot != null) uwpScatterRoot.SetActive(false);
        if (uwpUltraRoot != null) uwpUltraRoot.SetActive(false);
        if (uwpPressRoot != null) uwpPressRoot.SetActive(true);

        if (uwpScatterBackdrop != null)
        {
            uwpScatterBackdrop.DOKill();
            uwpScatterBackdrop.gameObject.SetActive(true);
            uwpScatterBackdrop.color = new Color(0f, 0f, 0f, 0f);
            uwpScatterBackdrop.DOFade(0.35f, 0.25f);
        }
        if (uwpPressCanvasGroup != null)
        {
            uwpPressCanvasGroup.DOKill();
            uwpPressCanvasGroup.alpha = 0f;
            uwpPressCanvasGroup.DOFade(1f, 0.25f);
        }
        if (uwpPressImageRect != null)
        {
            uwpPressImageRect.DOKill();
            uwpPressImageRect.localScale = Vector3.one;
            uwpPressPulseTween = uwpPressImageRect
                .DOScale(1.05f, 0.4f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
        if (uwpPressFrameAnim != null && uwpScatterFrameSprites != null && uwpScatterFrameSprites.Count > 0)
        {
            uwpPressFrameAnim.textureArray = uwpScatterFrameSprites;
            uwpPressFrameAnim.doLoopAnimation = true;
            uwpPressFrameAnim.StartAnimation();
        }

        SetSpinButtonState(SpinButtonState.Start);
        SetButtonInteractable(spinButton, spinButtonPortrait, true);
        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);

        universalWinPopup.SetActive(true);
        float baseScale = GetWinPopupBaseScale();
        if (universalWinPopupRect)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.localScale = Vector3.one * (0.6f * baseScale);
            Sequence openSeq = DOTween.Sequence();
            openSeq.Append(universalWinPopupRect.DOScale(1.05f * baseScale, 0.25f).SetEase(Ease.OutBack));
            openSeq.Append(universalWinPopupRect.DOScale(baseScale, 0.10f).SetEase(Ease.InOutSine));
        }
    }

    internal void CloseUltraPressButtonPopup()
    {
        AudioManager.Instance?.StopPressButtonPopup();
        uwpPressPulseTween?.Kill();
        uwpPressPulseTween = null;
        if (uwpPressFrameAnim != null) uwpPressFrameAnim.StopAnimation();
        if (uwpPressRoot != null) uwpPressRoot.SetActive(false);
        if (uwpScatterBackdrop != null)
        {
            uwpScatterBackdrop.DOKill();
            uwpScatterBackdrop.gameObject.SetActive(false);
        }
        uwpRequireTakeOnly = false;
        isSpecialWinActive = false;
        if (universalWinPopup != null) universalWinPopup.SetActive(false);
    }

    internal void ShowUltraTotalWinPopup(double totalAward, System.Action onTakePressed = null, int[] wheelPlateValues = null)
    {
        if (universalWinPopup == null)
        {
            onTakePressed?.Invoke();
            return;
        }

        AudioManager.Instance?.PlayWheelStopWin();
        isClosingUniversalWinPopup = false;
        isSpecialWinActive = true;
        uwpRequireTakeOnly = true;
        universalWinPopupCallback = onTakePressed;
        if (universalWinPopupRect != null) universalWinPopupRect.anchoredPosition = Vector2.zero;

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }
        if (uwpAutoCloseCoroutine != null)
        {
            StopCoroutine(uwpAutoCloseCoroutine);
            uwpAutoCloseCoroutine = null;
        }

        if (uwpOldCnyObjects != null)
        {
            foreach (var go in uwpOldCnyObjects)
            {
                if (go != null) go.SetActive(false);
            }
        }
        if (uwpScatterRoot != null) uwpScatterRoot.SetActive(false);
        if (uwpPressRoot != null) uwpPressRoot.SetActive(false);
        if (uwpUltraRoot != null) uwpUltraRoot.SetActive(true);

        if (uwpUltraWheelPlateTexts != null)
        {
            for (int i = 0; i < uwpUltraWheelPlateTexts.Length; i++)
            {
                if (uwpUltraWheelPlateTexts[i] == null) continue;
                int val = (wheelPlateValues != null && i < wheelPlateValues.Length) ? wheelPlateValues[i] : 0;
                uwpUltraWheelPlateTexts[i].text = val > 0 ? val.ToString() : "0";
                // Only show the icon + plate of wheels that actually spun this round
                bool won = val > 0;
                Transform plate = uwpUltraWheelPlateTexts[i].transform.parent;
                if (plate != null)
                {
                    plate.gameObject.SetActive(won);
                    Transform icon = plate.parent != null ? plate.parent.Find("Icon_" + (i + 1)) : null;
                    if (icon != null) icon.gameObject.SetActive(won);
                }
            }
        }

        if (uwpScatterBackdrop != null)
        {
            uwpScatterBackdrop.DOKill();
            uwpScatterBackdrop.gameObject.SetActive(true);
            uwpScatterBackdrop.color = new Color(0f, 0f, 0f, 0f);
            uwpScatterBackdrop.DOFade(0.35f, 0.25f);
        }
        if (uwpUltraCanvasGroup != null)
        {
            uwpUltraCanvasGroup.DOKill();
            uwpUltraCanvasGroup.alpha = 0f;
            uwpUltraCanvasGroup.DOFade(1f, 0.25f);
        }
        if (uwpUltraFrameAnim != null && uwpScatterFrameSprites != null && uwpScatterFrameSprites.Count > 0)
        {
            uwpUltraFrameAnim.textureArray = uwpScatterFrameSprites;
            uwpUltraFrameAnim.doLoopAnimation = true;
            uwpUltraFrameAnim.StartAnimation();
        }

        SetSpinButtonState(SpinButtonState.Take);
        SetButtonInteractable(spinButton, spinButtonPortrait, true);
        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);

        universalWinPopup.SetActive(true);
        float baseScale = GetWinPopupBaseScale();
        if (universalWinPopupRect)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.localScale = Vector3.one * (0.6f * baseScale);
            Sequence openSeq = DOTween.Sequence();
            openSeq.Append(universalWinPopupRect.DOScale(1.05f * baseScale, 0.25f).SetEase(Ease.OutBack));
            openSeq.Append(universalWinPopupRect.DOScale(baseScale, 0.10f).SetEase(Ease.InOutSine));
        }

        if (uwpUltraAmountText != null)
        {
            uwpUltraAmountText.transform.DOKill();
            uwpUltraAmountText.transform.localScale = Vector3.one;
            uwpUltraAmountText.SetValue(0);
            UpdateWinDisplay(0);
            if (totalAward > 0) AudioManager.Instance?.PlayWinCountUp(wheelWin: true);
            uwpWinTween = DOVirtual.Float(0f, (float)totalAward, 1.5f, (val) =>
            {
                if (uwpUltraAmountText != null) uwpUltraAmountText.SetValue(val);
                UpdateWinDisplay(val);
            }).OnComplete(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
                if (uwpUltraAmountText != null)
                {
                    uwpUltraAmountText.SetValue(totalAward);
                    uwpUltraAmountText.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 5, 0.5f);
                }
                UpdateWinDisplay(totalAward);
                uwpWinTween = null;
            }).OnKill(() =>
            {
                AudioManager.Instance?.StopWinCountUp();
            });
        }
    }

    internal void OnScatterBackdropClicked()
    {
        if (uwpRequireTakeOnly) return;
        OnUniversalWinTakeButtonClicked();
    }

    private int GetDecimalPlaces(double amount)
    {
        double rounded = System.Math.Round(amount, 4);
        string str = rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
        int dotIndex = str.IndexOf('.');
        if (dotIndex < 0) return 0;
        return str.Length - dotIndex - 1;
    }

    private IEnumerator AutoCloseUniversalWinPopup(float delay)
    {
        yield return new WaitForSeconds(delay);
        uwpAutoCloseCoroutine = null;
        CloseUniversalWinPopup();
    }

    private void OnUniversalWinTakeButtonClicked()
    {
        AudioManager.Instance?.StopWheelStopWin();
        AudioManager.Instance?.PlayTakeButton();
        CloseUniversalWinPopup();
    }

    private void CloseUniversalWinPopup()
    {
        if (universalWinPopup == null || !universalWinPopup.activeSelf || isClosingUniversalWinPopup) return;
        isClosingUniversalWinPopup = true;

        AudioManager.Instance?.StopWheelStopWin();

        if (uwpWinTween != null)
        {
            uwpWinTween.Kill();
            uwpWinTween = null;
        }

        if (uwpAutoCloseCoroutine != null)
        {
            StopCoroutine(uwpAutoCloseCoroutine);
            uwpAutoCloseCoroutine = null;
        }

        System.Action callback = universalWinPopupCallback;
        universalWinPopupCallback = null;

        SetButtonInteractable(uwpTakeButton, uwpTakeButtonPortrait, false);
        SetButtonInteractable(spinButton, spinButtonPortrait, false);

        bool isUltraSummary = (uwpUltraRoot != null && uwpUltraRoot.activeSelf);
        if (isUltraSummary)
        {
            OnUltraTakeClosingStarted?.Invoke();
            OnUltraTakeClosingStarted = null;
        }

        if (universalWinPopupRect)
        {
            universalWinPopupRect.DOKill();
            float closeDur = isUltraSummary ? 0.35f : 0.2f;
            float endScale = isUltraSummary ? 0.15f : 0.8f;
            if (uwpScatterBackdrop != null)
            {
                uwpScatterBackdrop.DOKill();
                uwpScatterBackdrop.DOFade(0f, closeDur);
            }
            if (uwpScatterCanvasGroup != null)
            {
                uwpScatterCanvasGroup.DOKill();
                uwpScatterCanvasGroup.DOFade(0f, closeDur);
            }

            if (uwpUltraCanvasGroup != null)
            {
                uwpUltraCanvasGroup.DOKill();
                if (isUltraSummary)
                    uwpUltraCanvasGroup.DOFade(0f, 0.15f).SetDelay(0.20f);
                else
                    uwpUltraCanvasGroup.DOFade(0f, closeDur);
            }

            Sequence closeSeq = DOTween.Sequence();
            closeSeq.Append(universalWinPopupRect.DOScale(endScale, closeDur).SetEase(Ease.InCubic));
            if (isUltraSummary)
            {
                closeSeq.Join(universalWinPopupRect.DOAnchorPos(new Vector2(0f, 90f), closeDur).SetEase(Ease.InCubic));
            }
            closeSeq.OnComplete(() =>
            {
                isClosingUniversalWinPopup = false;
                universalWinPopupRect.anchoredPosition = Vector2.zero;
                universalWinPopupRect.localScale = Vector3.one * GetWinPopupBaseScale();
                AudioManager.Instance?.StopWinCountUp();
                if (uwpScatterBackdrop != null) uwpScatterBackdrop.gameObject.SetActive(false);
                if (uwpScatterCanvasGroup != null) uwpScatterCanvasGroup.alpha = 1f;
                if (uwpUltraCanvasGroup != null) uwpUltraCanvasGroup.alpha = 1f;
                if (uwpScatterFrameAnim != null) uwpScatterFrameAnim.StopAnimation();
                if (uwpUltraFrameAnim != null) uwpUltraFrameAnim.StopAnimation();
                uwpPressPulseTween?.Kill();
                uwpPressPulseTween = null;
                if (uwpPressFrameAnim != null) uwpPressFrameAnim.StopAnimation();
                if (uwpScatterRoot != null) uwpScatterRoot.SetActive(false);
                if (uwpUltraRoot != null) uwpUltraRoot.SetActive(false);
                if (uwpPressRoot != null) uwpPressRoot.SetActive(false);
                uwpRequireTakeOnly = false;
                if (uwpOldCnyObjects != null)
                {
                    foreach (var go in uwpOldCnyObjects)
                    {
                        if (go != null) go.SetActive(true);
                    }
                }
                universalWinPopup.SetActive(false);

                SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
                isSpecialWinActive = false;
                EnableControlsAfterWinAnimation();

                callback?.Invoke();
            });
        }
        else
        {
            isClosingUniversalWinPopup = false;
            if (uwpScatterFrameAnim != null) uwpScatterFrameAnim.StopAnimation();
            if (uwpScatterRoot != null) uwpScatterRoot.SetActive(false);
            if (uwpOldCnyObjects != null)
            {
                foreach (var go in uwpOldCnyObjects)
                {
                    if (go != null) go.SetActive(true);
                }
            }
            universalWinPopup.SetActive(false);
            SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
            isSpecialWinActive = false;
            EnableControlsAfterWinAnimation();

            callback?.Invoke();
        }
    }

    internal void ForceCloseBonusPopupsImmediate()
    {
        AudioManager.Instance?.StopPressButtonPopup();
        AudioManager.Instance?.StopWheelStopWin();
        AudioManager.Instance?.StopWinCountUp();
        uwpWinTween?.Kill();
        uwpWinTween = null;
        uwpPressPulseTween?.Kill();
        uwpPressPulseTween = null;
        if (uwpAutoCloseCoroutine != null)
        {
            StopCoroutine(uwpAutoCloseCoroutine);
            uwpAutoCloseCoroutine = null;
        }
        if (universalWinPopupRect != null)
        {
            universalWinPopupRect.DOKill();
            universalWinPopupRect.anchoredPosition = Vector2.zero;
            universalWinPopupRect.localScale = Vector3.one * GetWinPopupBaseScale();
        }
        if (uwpScatterBackdrop != null)
        {
            uwpScatterBackdrop.DOKill();
            uwpScatterBackdrop.gameObject.SetActive(false);
        }
        if (uwpScatterCanvasGroup != null) { uwpScatterCanvasGroup.DOKill(); uwpScatterCanvasGroup.alpha = 1f; }
        if (uwpUltraCanvasGroup != null) { uwpUltraCanvasGroup.DOKill(); uwpUltraCanvasGroup.alpha = 1f; }
        if (uwpPressCanvasGroup != null) { uwpPressCanvasGroup.DOKill(); uwpPressCanvasGroup.alpha = 1f; }
        if (uwpScatterFrameAnim != null) uwpScatterFrameAnim.StopAnimation();
        if (uwpUltraFrameAnim != null) uwpUltraFrameAnim.StopAnimation();
        if (uwpPressFrameAnim != null) uwpPressFrameAnim.StopAnimation();
        if (uwpScatterRoot != null) uwpScatterRoot.SetActive(false);
        if (uwpUltraRoot != null) uwpUltraRoot.SetActive(false);
        if (uwpPressRoot != null) uwpPressRoot.SetActive(false);
        if (uwpOldCnyObjects != null)
        {
            foreach (var go in uwpOldCnyObjects)
            {
                if (go != null) go.SetActive(true);
            }
        }
        if (universalWinPopup != null) universalWinPopup.SetActive(false);
        SetButtonActive(uwpTakeButton, uwpTakeButtonPortrait, false);
        OnUltraStartPressed = null;
        OnUltraTakeClosingStarted = null;
        universalWinPopupCallback = null;
        uwpRequireTakeOnly = false;
        isClosingUniversalWinPopup = false;
        isSpecialWinActive = false;
    }

    #endregion
}