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
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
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
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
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

        while (lastResult == null)
        {
            yield return null;
        }

        currentState = GameState.Stopping;

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (currentSpinSpeed == SpinSpeed.QuickSpin || stopRequested)
            {
                slotView.QuickStop(lastResult.resultMatrix);

                // Wait for the snap animation to settle before processing result
                float quickStopWaitTime = 0.5f;
                yield return new WaitForSeconds(quickStopWaitTime);

                OnReelsStoppedComplete();
            }
            else
            {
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

        if (hasScatter || hasUltra)
        {
            isBonusFlowRunning = true;
            uiManager?.DisableControlsDuringWinAnimation();
            StartBonusWatchdog();
        }

        if (hasScatter && hasUltra)
        {
            var ultraData = lastResult.ultraWheel;
            activeBonusCoroutine = StartCoroutine(scatterBonusController.PlayScatterBonus(lastResult.scatterBonus, () =>
            {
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
        StopBonusWatchdog();
        isBonusFlowRunning = false;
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

    internal void OnSpinResultReceived(SpinResult result)
    {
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
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else
        {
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

    internal bool CanAffordBet()
    {
        double totalPay = GetTotalPay();
        return playerData.balance >= totalPay;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    /// <summary>
    /// Returns true if at least one scatter symbol appears anywhere in the result matrix.
    /// Uses the server-configured scatterSymbolId (default 12) as the reference ID.
    /// </summary>
    private bool ResultMatrixHasScatter(List<List<int>> matrix)
    {
        if (matrix == null) return false;

        int scatterId = gameConfig != null ? gameConfig.scatterSymbolId : PiratesSymbols.ScatterWheel;

        foreach (var col in matrix)
        {
            if (col == null) continue;
            foreach (int sym in col)
            {
                if (sym == scatterId) return true;
            }
        }

        return false;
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

        if (spinCoroutine != null) StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());

        socketManager.DebugInjectResult(resultJson);
    }

    [ContextMenu("Debug: Scatter Bonus")]
    private void DebugScatterBonus()
    {
        string json = @"{
          ""success"": true,
          ""matrix"": [
            [""11"",""0"",""5"",""6"",""7""],
            [""0"",""8"",""11"",""5"",""6""],
            [""4"",""7"",""8"",""5"",""11""]
          ],
          ""payload"": {
            ""betAmountPerLine"": 0.01,
            ""totalBetAmount"": 0.3,
            ""winAmount"": 3.60,
            ""linesWinAmount"": 0.30,
            ""lineWins"": [
              {
                ""lineIndex"": 0,
                ""positions"": [{""position"":[1,0]},{""position"":[1,1]},{""position"":[1,2]},{""position"":[1,3]},{""position"":[1,4]}],
                ""payout"": 0.30,
                ""basePayout"": 0.30,
                ""winningSymbolId"": 0,
                ""symbolName"": ""Anchor"",
                ""matchCount"": 3,
                ""wildMultiplier"": 1,
                ""templeRichesMultiplier"": 1,
                ""wildsUsed"": 0,
                ""wildDetails"": []
              }
            ],
            ""scatterBonus"": {
              ""isTriggered"": true,
              ""triggerPositions"": [
                {""row"": 0, ""col"": 0},
                {""row"": 1, ""col"": 2},
                {""row"": 2, ""col"": 4}
              ],
              ""wheelSpins"": [
                {""wheelIndex"": 0, ""stopIndex"": 2, ""awardValue"": 0.30},
                {""wheelIndex"": 1, ""stopIndex"": 4, ""awardValue"": 1.50},
                {""wheelIndex"": 2, ""stopIndex"": 7, ""awardValue"": 1.50}
              ],
              ""totalAward"": 3.30
            },
            ""grandTotalWin"": 3.60,
            ""netReturnRatio"": 12.0,
            ""activeLines"": 30
          }
        }";
        RunDebugSpinResult(json);
    }

    [ContextMenu("Debug: Two Scatter Teaser")]
    private void DebugTwoScatterTeaser()
    {
        string json = @"{
          ""success"": true,
          ""matrix"": [
            [""11"",""5"",""6"",""7"",""8""],
            [""4"",""6"",""11"",""8"",""5""],
            [""7"",""8"",""5"",""6"",""7""]
          ],
          ""payload"": {
            ""betAmountPerLine"": 0.01,
            ""totalBetAmount"": 0.3,
            ""winAmount"": 0.0,
            ""linesWinAmount"": 0.0,
            ""lineWins"": [],
            ""scatterBonus"": null,
            ""grandTotalWin"": 0.0,
            ""netReturnRatio"": 0.0,
            ""activeLines"": 30
          }
        }";
        RunDebugSpinResult(json);
    }

    [ContextMenu("Debug: Ultra Bonus")]
    private void DebugUltraBonus()
    {
        string json = @"{
          ""success"": true,
          ""matrix"": [
            [""0"",""12"",""12"",""12"",""5""],
            [""4"",""6"",""7"",""8"",""1""],
            [""2"",""3"",""5"",""6"",""7""]
          ],
          ""payload"": {
            ""betAmountPerLine"": 0.01,
            ""totalBetAmount"": 0.3,
            ""winAmount"": 5.16,
            ""linesWinAmount"": 0.0,
            ""lineWins"": [],
            ""scatterBonus"": null,
            ""ultraWheel"": {
              ""isTriggered"": true,
              ""triggerPositions"": [
                {""row"": 0, ""col"": 1},
                {""row"": 0, ""col"": 2},
                {""row"": 0, ""col"": 3}
              ],
              ""bonusReels"": [1, 2, 3],
              ""wheelSpins"": [
                {""wheelId"": 1, ""stopIndex"": 3, ""awardValue"": 3.00},
                {""wheelId"": 2, ""stopIndex"": 5, ""awardValue"": 1.17},
                {""wheelId"": 2, ""stopIndex"": 0, ""awardValue"": 0.27},
                {""wheelId"": 3, ""stopIndex"": 7, ""awardValue"": 0.72}
              ],
              ""totalAward"": 5.16
            },
            ""grandTotalWin"": 5.16,
            ""netReturnRatio"": 17.2,
            ""activeLines"": 30
          }
        }";
        RunDebugSpinResult(json);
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

    [ContextMenu("Debug: Broken Ultra")]
    private void DebugBrokenUltra()
    {
        string json = @"{
          ""success"": true,
          ""matrix"": [
            [""0"",""0"",""0"",""12"",""5""],
            [""4"",""6"",""7"",""8"",""1""],
            [""2"",""3"",""5"",""6"",""7""]
          ],
          ""payload"": {
            ""betAmountPerLine"": 0.01,
            ""totalBetAmount"": 0.3,
            ""winAmount"": 0.30,
            ""linesWinAmount"": 0.30,
            ""lineWins"": [
              {
                ""lineIndex"": 0,
                ""positions"": [{""position"":[1,0]},{""position"":[1,1]},{""position"":[1,2]}],
                ""payout"": 0.30,
                ""basePayout"": 0.30,
                ""winningSymbolId"": 0,
                ""symbolName"": ""Anchor"",
                ""matchCount"": 3,
                ""wildMultiplier"": 1,
                ""templeRichesMultiplier"": 1,
                ""wildsUsed"": 0,
                ""wildDetails"": []
              }
            ],
            ""scatterBonus"": null,
            ""ultraWheel"": { ""foo"": 1 },
            ""grandTotalWin"": 0.30,
            ""netReturnRatio"": 1.0,
            ""activeLines"": 30
          }
        }";
        RunDebugSpinResult(json);
    }
#endif
}