using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal SocketIOManager socketManager;
    [SerializeField] internal UIManager uiManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private SlotView slotView;
    [SerializeField] private ScatterBonusController scatterBonusController;
    [SerializeField] private UltraBonusController ultraBonusController;

    [Header("Spin Settings")]
    [SerializeField] private float normalSpinDuration = 3.5f;
    [SerializeField] private float turboSpinDuration = 2.0f;
    [SerializeField] private float quickSpinCycleDuration = 0.8f;
    [Tooltip("Seconds to wait for the server's spin result after the reels' spin time. No result by then (server refused the spin or the connection dropped): the bet is refunded and the game goes back to idle.")]
    [SerializeField] private float spinResultTimeout = 15f;

    internal GameConfig gameConfig;
    internal PlayerData playerData;
    internal SpinResult lastResult;

    internal GameState currentState;
    internal SpinSpeed currentSpinSpeed;

    internal int currentBetIndex;
    internal double currentBetAmount;

    internal bool isAutoPlaying;
    internal int autoPlayTotalRounds;
    internal int autoPlayRemainingRounds;

    internal bool isInitialized;
    internal bool initializationFailed;

    private Coroutine spinCoroutine;
    private Coroutine bonusWatchdogCoroutine;
    private Coroutine activeBonusCoroutine;
    private bool isBonusFlowRunning;
    private bool bonusPending;      // reels stopped on a bonus that hasn't started yet (button is off on purpose)
    private float spinOffIdleTime;  // how long the spin button has been off while the game is idle
    private bool stopRequested;

    internal bool IsBonusActive =>
        isBonusFlowRunning ||
        (scatterBonusController != null && scatterBonusController.IsActive) ||
        (ultraBonusController != null && ultraBonusController.IsActive) ||
        (uiManager != null && uiManager.IsSpecialWinActive);
#if UNITY_EDITOR
    private double? debugPreserveBalance;
#endif

    #region Initialization

    private void Start()
    {
        currentState = GameState.Initializing;
        currentSpinSpeed = SpinSpeed.Normal;
        isInitialized = false;
        initializationFailed = false;
    }

    internal void OnInitDataReceived(GameConfig config, PlayerData player, List<List<int>> initialMatrix)
    {
#if UNITY_EDITOR
        //Debug.Log($"[FLOW] Step 1 - GameManager.OnInitDataReceived (balance={player?.balance:0.00}, bets={config?.betAmounts?.Count ?? 0})");
#endif
        gameConfig = config;
        playerData = player;
        currentBetIndex = playerData.currentBetIndex;
        UpdateBetAmount();

        if (initialMatrix != null && slotView != null)
        {
            slotView.SetInitialMatrix(initialMatrix);
        }

        isInitialized = true;
        currentState = GameState.Idle;

        uiManager.OnGameInitialized();
    }

    #endregion

    #region Bet Management

    internal void IncreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || IsBonusActive) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex + 1;
        if (nextIndex > maxIndex)
        {
            nextIndex = 0;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayButton();
        }
        else
        {
            AudioManager.Instance?.PlayButton();
        }

        SetBetIndex(nextIndex);
    }

    internal void DecreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying || IsBonusActive) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex - 1;
        if (nextIndex < 0)
        {
            nextIndex = maxIndex;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayButton();
        }
        else
        {
            AudioManager.Instance?.PlayButton();
        }

        SetBetIndex(nextIndex);
    }

    internal void SetBetIndex(int index)
    {
        currentBetIndex = index;
        UpdateBetAmount();
        uiManager.UpdateBetDisplay();
        if (slotView != null) slotView.OnBetChanged();
    }

    private void UpdateBetAmount()
    {
        currentBetAmount = gameConfig.availableBets[currentBetIndex];
    }

    #endregion

    #region Spin Control
    
    internal void RequestSpin()
    {
        if (currentState != GameState.Idle || IsBonusActive) return;
        if (!socketManager.isConnected) return;

        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null)
            {
                popupManager.ShowInsufficientFundsError();
            }
            return;
        }

#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 2 - GameManager.RequestSpin (bet={currentBetAmount}, totalPay={totalPay:0.00}, balance={playerData.balance:0.00})");
#endif
        StartSpin();
    }

    internal void RequestStop()
    {
        if (currentState == GameState.Spinning)
        {
            if (isAutoPlaying)
            {
                StopAutoPlay();
            }
            else
            {
                stopRequested = true;
                uiManager.DisableSpinButtonDuringStop();
            }
        }
    }

    private void StartSpin()
    {
        if (lastResult != null)
        {
            ProcessSpinResult();
        }

        lastResult = null;
        currentState = GameState.Spinning;
        stopRequested = false;

        // Deduct total pay from balance on spin start
        playerData.balance -= GetTotalPay();
        if (playerData.balance < 0) playerData.balance = 0;

        uiManager.OnSpinStarted();

        if (slotView != null)
        {
            slotView.StartSpin();
        }
        scatterBonusController?.BeginExitWithReels();

        socketManager.SendSpinRequest(currentBetIndex);

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());
    }

    private IEnumerator SpinRoutine()
    {
        float spinDuration = GetSpinDuration();
        float elapsed = 0f;

        while (elapsed < spinDuration && !stopRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Player pressed Stop manually — hold for 0.5s so the reels keep
        // spinning briefly before snapping, giving clear visual feedback.
        if (stopRequested)
        {
            yield return new WaitForSeconds(0.5f);
        }

        float waitedForResult = 0f;
        while (lastResult == null)
        {
            waitedForResult += Time.unscaledDeltaTime;
            if (waitedForResult >= spinResultTimeout)
            {
                HandleSpinResultTimeout();
                yield break;
            }
            yield return null;
        }

        currentState = GameState.Stopping;
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 4 - GameManager.SpinRoutine -> {(currentSpinSpeed == SpinSpeed.QuickSpin || stopRequested ? "QuickStop" : "StopSpin")}");
#endif

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (currentSpinSpeed == SpinSpeed.QuickSpin || stopRequested)
            {
                scatterBonusController?.ClearScatterWheels();
                slotView.QuickStop(lastResult.resultMatrix);

                // Wait for the snap animation to settle before processing result
                float quickStopWaitTime = 0.5f;
                yield return new WaitForSeconds(quickStopWaitTime);

                OnReelsStoppedComplete();
            }
            else
            {
                scatterBonusController?.ClearScatterWheels();
                slotView.StopSpin(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
        }
        else
        {
            OnReelsStoppedComplete();
        }
    }

    private void OnReelsStoppedComplete()
    {
        scatterBonusController?.ClearScatterWheels();
        if (lastResult != null)
        {
            double featureDeferredWin = lastResult.GetTotalFeatureDeferredWins();
            double reelStopBalance = lastResult.playerData != null ? (lastResult.playerData.balance - featureDeferredWin) : 0;

            playerData = new PlayerData
            {
                balance = reelStopBalance,
                currentBetIndex = lastResult.playerData != null ? lastResult.playerData.currentBetIndex : currentBetIndex
            };
        }

        bool triggersBonus = WillResultTriggerBonus(lastResult);
        bonusPending = triggersBonus;
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 4 Done - GameManager.OnReelsStoppedComplete (win={lastResult?.winAmount ?? 0:0.00}, lines={lastResult?.winLines?.Count ?? 0}, triggersBonus={triggersBonus})");
#endif
        if (lastResult != null && lastResult.winAmount > 0 && lastResult.winLines != null && lastResult.winLines.Count > 0)
        {
            uiManager.OnSpinStopping(lastResult);
            uiManager.OnSpinCompleted(lastResult, includeDeferredFeatures: false);
            if (triggersBonus)
            {
                uiManager.DisableControlsDuringWinAnimation();
            }
            else
            {
                uiManager.EnableControlsAfterWinAnimation();
            }
            currentState = GameState.Idle;
            slotView.ShowWinLineAnimation(lastResult.winLines, OnWinAnimationComplete);
        }
        else
        {
            uiManager.OnSpinStopping(lastResult);
            currentState = GameState.Idle;
            OnWinAnimationComplete();
        }
    }

    // Safety net: if the game is fully idle but the spin button was left off, switch it back on once.
    // Doesn't replace any existing on/off call; it only catches a missed "enable".
    private void Update()
    {
        bool idle = isInitialized && !initializationFailed && currentState == GameState.Idle
                    && !isAutoPlaying && !bonusPending && !IsBonusActive && uiManager != null;
        if (!idle || uiManager.IsSpinButtonInteractable)
        {
            spinOffIdleTime = 0f;
            return;
        }
        spinOffIdleTime += Time.unscaledDeltaTime;
        if (spinOffIdleTime < 1f) return;
        spinOffIdleTime = 0f;
        Debug.LogWarning("[GameManager] Spin button was left off while idle - turning it back on.");
        uiManager.EnableControlsAfterWinAnimation();
    }

    private static bool WillResultTriggerBonus(SpinResult res)
    {
        if (res == null) return false;
        bool hasScatter = res.scatterBonus != null && res.scatterBonus.isTriggered;
        bool hasUltra = res.ultraWheel != null && res.ultraWheel.isTriggered;
        return hasScatter || hasUltra;
    }

    private void OnWinAnimationComplete()
    {
        bool hasScatter = lastResult != null && lastResult.scatterBonus != null && lastResult.scatterBonus.isTriggered && scatterBonusController != null;
        bool hasUltra = lastResult != null && lastResult.ultraWheel != null && lastResult.ultraWheel.isTriggered && ultraBonusController != null;
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 6 - GameManager.OnWinAnimationComplete (hasScatter={hasScatter}, hasUltra={hasUltra})");
#endif

        if (hasScatter || hasUltra)
        {
            isBonusFlowRunning = true;
            bonusPending = false;
            uiManager?.DisableControlsDuringWinAnimation();
            StartBonusWatchdog();
        }

        if (hasScatter && hasUltra)
        {
            var ultraData = lastResult.ultraWheel;
            activeBonusCoroutine = StartCoroutine(scatterBonusController.PlayScatterBonus(lastResult.scatterBonus, () =>
            {
                StartBonusWatchdog(); // Ultra gets its own 30s; Scatter + Ultra together can run longer than one 30s window
                activeBonusCoroutine = StartCoroutine(ultraBonusController.PlayUltraBonus(ultraData, () =>
                {
                    FinishBonusAndProceed();
                }));
            }));
            return;
        }
        if (hasScatter)
        {
            activeBonusCoroutine = StartCoroutine(scatterBonusController.PlayScatterBonus(lastResult.scatterBonus, () =>
            {
                FinishBonusAndProceed();
            }));
            return;
        }
        if (hasUltra)
        {
            activeBonusCoroutine = StartCoroutine(ultraBonusController.PlayUltraBonus(lastResult.ultraWheel, () =>
            {
                FinishBonusAndProceed();
            }));
            return;
        }

        StartCoroutine(ProcessSpecialFeaturesAfterWin());
    }

    private void FinishBonusAndProceed()
    {
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 6 Done - GameManager.FinishBonusAndProceed -> ProcessSpecialFeaturesAfterWin");
#endif
        StopBonusWatchdog();
        isBonusFlowRunning = false;
        bonusPending = false;
        activeBonusCoroutine = null;
        StartCoroutine(ProcessSpecialFeaturesAfterWin());
    }

    private void StartBonusWatchdog()
    {
        StopBonusWatchdog();
        bonusWatchdogCoroutine = StartCoroutine(BonusWatchdogRoutine(30f));
    }

    private void StopBonusWatchdog()
    {
        if (bonusWatchdogCoroutine != null)
        {
            StopCoroutine(bonusWatchdogCoroutine);
            bonusWatchdogCoroutine = null;
        }
    }

    private IEnumerator BonusWatchdogRoutine(float timeoutSeconds)
    {
        float elapsed = 0f;
        while (elapsed < timeoutSeconds)
        {
            bool waitingForPlayer = ultraBonusController != null && ultraBonusController.IsWaitingForPlayerInput;
            if (!waitingForPlayer)
            {
                elapsed += Time.deltaTime;
            }
            yield return null;
        }

        Debug.LogError("[BonusWatchdog] Bonus sequence did not finish within 30s — closing bonus UI and crediting round.");
        bonusWatchdogCoroutine = null;
        ForceRecoverFromBonus();
    }

    private void ForceRecoverFromBonus()
    {
        if (activeBonusCoroutine != null)
        {
            StopCoroutine(activeBonusCoroutine);
            activeBonusCoroutine = null;
        }

        scatterBonusController?.ForceStop();
        ultraBonusController?.ForceStop();
        uiManager?.ForceCloseBonusPopupsImmediate();
        slotView?.RestoreAllSymbolColors(killTweens: true);
        AudioManager.Instance?.StopAllSfxLoops();
        AudioManager.Instance?.ExitBonusMusic();
        isBonusFlowRunning = false;
        bonusPending = false;

        if (lastResult != null)
        {
            ProcessSpinResult();
        }
        else
        {
            currentState = GameState.Idle;
            uiManager?.EnableControlsAfterWinAnimation();
        }
    }

    private IEnumerator ProcessSpecialFeaturesAfterWin()
    {
        while (uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        if (lastResult != null && isAutoPlaying)
        {
            StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    private IEnumerator DelayBeforeNextRound()
    {
        float delayTime = currentSpinSpeed == SpinSpeed.QuickSpin ? 0.3f : 0.5f;
        yield return new WaitForSeconds(delayTime);

        while (uiManager.IsSpecialWinActive)
        {
            yield return null;
        }

        ProcessSpinResult();
    }

    private float GetSpinDuration()
    {
        return currentSpinSpeed switch
        {
            SpinSpeed.Normal => normalSpinDuration,
            SpinSpeed.Turbo => turboSpinDuration,
            SpinSpeed.QuickSpin => quickSpinCycleDuration,
            _ => normalSpinDuration
        };
    }

    // No result from the server (it refused the spin, e.g. low balance on its side, or the connection dropped):
    // refund the bet, stop the reels on what they showed before and go back to idle.
    private void HandleSpinResultTimeout()
    {
        Debug.LogWarning("[GameManager] No spin result from the server - spin cancelled, bet refunded.");
        spinCoroutine = null;
        playerData.balance += GetTotalPay();
        if (isAutoPlaying) StopAutoPlay();
        currentState = GameState.Idle;
        if (slotView != null) slotView.QuickStop(slotView.currentDisplayMatrix);
        uiManager.UpdateBalanceDisplay();
        uiManager.EnableControlsAfterWinAnimation();
        if (popupManager != null) popupManager.ShowServerError("No response from the server. Your bet has been returned. Please try again.");
    }

    internal void OnSpinResultReceived(SpinResult result)
    {
        // A result that arrives after the spin was cancelled (timeout) is ignored, so it can't be applied to the next spin.
        if (currentState != GameState.Spinning)
        {
            Debug.LogWarning("[GameManager] Spin result arrived when no spin was waiting - ignored.");
            return;
        }
        lastResult = result;

        if (result.winLines != null)
        {
            for (int i = 0; i < result.winLines.Count; i++)
            {
                var line = result.winLines[i];

            }
        }
    }

    private void ProcessSpinResult()
    {
        playerData = lastResult.playerData;
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 7 - GameManager.ProcessSpinResult (win={lastResult.winAmount:0.00}, balance={playerData?.balance ?? 0:0.00}, autoPlay={isAutoPlaying})");
#endif

        uiManager.OnSpinCompleted(lastResult);

#if UNITY_EDITOR
        if (debugPreserveBalance.HasValue)
        {
            playerData.balance = debugPreserveBalance.Value;
            debugPreserveBalance = null;
            uiManager.UpdateBalanceDisplay();
        }
#endif

        lastResult = null;

        if (isAutoPlaying)
        {
            if (autoPlayTotalRounds != -1)
            {
                autoPlayRemainingRounds--;
            }

            uiManager.UpdateAutoPlayCount();

            if (autoPlayTotalRounds != -1 && autoPlayRemainingRounds <= 0)
            {
                currentState = GameState.Idle;
                StopAutoPlay();
            }
            else
            {
                // Before requesting the next spin, verify the player can still afford it.
                // If not, stop autoplay (restores all UI) then show the popup.
                double totalPay = GetTotalPay();
                if (playerData.balance < totalPay)
                {
                    currentState = GameState.Idle;
                    StopAutoPlay();
                    if (popupManager != null) popupManager.ShowInsufficientFundsError();
                }
                else
                {
#if UNITY_EDITOR
                    Debug.Log($"[FLOW] Recycle -> Next AutoPlay Spin (remaining={autoPlayRemainingRounds})");
#endif
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else
        {
#if UNITY_EDITOR
            Debug.Log("[FLOW] Recycle -> Idle (Ready for next Spin)");
#endif
            currentState = GameState.Idle;
        }
    }

    #endregion

    #region Spin Speed Control

    internal void SetSpinSpeed(SpinSpeed speed)
    {
        currentSpinSpeed = speed;
    }

    #endregion



    #region Auto Play

    internal void StartAutoPlay(int rounds)
    {
        if (currentState != GameState.Idle || IsBonusActive) return;

        // Check balance BEFORE locking any UI — if insufficient, show popup and bail.
        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = rounds;
        autoPlayRemainingRounds = rounds;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    internal void StopAutoPlay()
    {
        isAutoPlaying = false;
        autoPlayRemainingRounds = 0;

        uiManager.OnAutoPlayStopped();
    }

    #endregion

    #region Connection Events

    internal void OnDisconnected()
    {
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        StopBonusWatchdog();
        if (activeBonusCoroutine != null)
        {
            StopCoroutine(activeBonusCoroutine);
            activeBonusCoroutine = null;
        }
        isBonusFlowRunning = false;
        bonusPending = false;
        scatterBonusController?.ForceStop();
        ultraBonusController?.ForceStop();
        uiManager?.ForceCloseBonusPopupsImmediate();
        AudioManager.Instance?.StopAllSfxLoops();
        AudioManager.Instance?.ExitBonusMusic();

        if (isAutoPlaying)
        {
            StopAutoPlay();
        }

        currentState = GameState.Idle;
        // Note: The disconnection popup is shown by SocketIOManager.OnSocketDisconnected()
        // to avoid duplicates. GameManager only cleans up state here.
    }

    internal void ExitGame()
    {
        socketManager.CloseSocket();

    }

    #endregion

    #region Helper Methods

    internal double GetTotalPay()
    {
        double lines = (gameConfig != null && gameConfig.paylineCount > 0) ? gameConfig.paylineCount : 30;
        return currentBetAmount * lines;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    #endregion

#if UNITY_EDITOR
    private void RunDebugSpinResult(string resultJson)
    {
        if (!Application.isPlaying || socketManager == null || slotView == null) return;
        if (currentState != GameState.Idle) return;

        if (playerData == null) playerData = new PlayerData { balance = 1000.0 };
        debugPreserveBalance = playerData.balance;

        lastResult = null;
        currentState = GameState.Spinning;
        stopRequested = false;

        uiManager.OnSpinStarted();
        slotView.StartSpin();
        scatterBonusController?.BeginExitWithReels();

        if (spinCoroutine != null) StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());

        socketManager.DebugInjectResult(resultJson);
    }

    [ContextMenu("Debug: Live Ultra Sample")]
    private void DebugLiveUltraSample() { RunLiveSample("live_ultra_1.json"); }

    [ContextMenu("Debug: Live Scatter Sample (6+ scatters)")]
    private void DebugLiveScatterSample() { RunLiveSample("live_scatter_2.json"); }

    private void RunLiveSample(string fileName)
    {
        string path = System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Downloads", "Pirates Reff", "_check", fileName);
        if (!System.IO.File.Exists(path)) { Debug.LogWarning("[Debug] Live sample not found: " + path); return; }
        RunDebugSpinResult(System.IO.File.ReadAllText(path));
    }
#endif
}