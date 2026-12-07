using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Spine.Unity;

public class SlotView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Symbol Sprites - Assign by Name")]
    [SerializeField] private Sprite spriteLantern;           // ID: 0
    [SerializeField] private Sprite spriteHammer;            // ID: 1
    [SerializeField] private Sprite spriteMoneyPouch;         // ID: 2
    [SerializeField] private Sprite spriteCoin;              // ID: 3
    [SerializeField] private Sprite spriteA;                 // ID: 4
    [SerializeField] private Sprite spriteK;                 // ID: 5
    [SerializeField] private Sprite spriteQ;                 // ID: 6
    [SerializeField] private Sprite spriteJ;                 // ID: 7
    [SerializeField] private Sprite spriteTen;               // ID: 8
    [SerializeField] private Sprite spriteNine;              // ID: 9
    [SerializeField] private Sprite spriteWild;              // ID: 10
    [SerializeField] private Sprite spriteUSpin;             // ID: 11
    [SerializeField] private Sprite spriteMoneyBag;          // ID: 12

    // Internal array built from named sprites
    private Sprite[] symbolSprites;

    [Header("Win Animation Sprite Arrays")]
    [Tooltip("Animation sprite arrays for symbols by ID.")]
    [SerializeField] private List<Sprite> animSpritesAnchor;          // ID: 0 (Ship_Anchor)
    [SerializeField] private List<Sprite> animSpritesHat;             // ID: 2 (Snake)
    [SerializeField] private List<Sprite> animSpritesBomb;            // ID: 4 (Bomb)
    [SerializeField] private List<Sprite> animSpritesWild;            // ID: 9 (Wild)
    [SerializeField] private List<Sprite> animSpritesTemple;          // ID: 10 (Temple_Riches)
    [SerializeField] private List<Sprite> animSpritesUSpin;           // ID: 11 (Scatter_Wheel_Icon_Animation)
    [SerializeField] private List<Sprite> animSpritesUltra;           // ID: 12 (Ultra_Wheel_Icon_Animation)

    // Internal array of animation sprite lists
    private List<Sprite>[] animationSpriteArrays;

    [Header("Spine Win Animations")]
    [SerializeField] private SkeletonDataAsset[] spineWinAssets = new SkeletonDataAsset[13];
    private SkeletonGraphic[,] spineWinGraphics;

    [Header("Wild Multiplier Badges")]
    [SerializeField] private Sprite wildBadge2x;
    [SerializeField] private Sprite wildBadge3x;
    [SerializeField] private Sprite wildBadge4x;
    [SerializeField] private Sprite wildBadge5x;
    private Image[,] wildBadgeImages;

    [Header("Reel Teaser (Big Waterfall)")]
    [SerializeField] private List<Sprite> waterfallSprites;
    [SerializeField] private float teaserExtraDelay = 1.2f;
    private ImageAnimation[] reelWaterfalls;
    private bool quickStopRequested;

    [Header("Reel Containers")]
    [SerializeField] private Transform[] reelTransforms;

    [Header("Reel Images - 7 images per reel")]
    [SerializeField] private List<ReelImages> reelImagesList;

    [Header("Spin Settings")]
    [SerializeField] private float symbolHeight = 100f;
    [SerializeField] private float spinSpeed = 2000f;
    [SerializeField] private float reelStartStagger = 0.08f;
    [SerializeField] private float reelStopStagger = 0.12f;

    [Header("Animation Settings - Casino Style")]
    [SerializeField] private float anticipationUpDistance = 20f;
    [SerializeField] private float anticipationUpDuration = 0.12f;

    [Header("Win Animation Settings")]
    [SerializeField] private float winPopDuration = 0.4f;
    [SerializeField] private int winPopRepeat = 3;


    [Header("Stop Animation Settings")]
    [SerializeField] private float stopOvershootDistance = 50f;
    [SerializeField] private float stopOvershootDuration = 0.20f;
    [SerializeField] private float stopSettleDuration = 0.30f;

    [Header("Quick Spin Settings")]
    [SerializeField] private float quickStopStagger = 0.06f;
    [SerializeField] private float quickStopOvershoot = 20f;
    [SerializeField] private float quickStopDuration = 0.2f;
    [SerializeField] private int minSpinCyclesBeforeStop = 3;


    [Header("Win Animation Settings")]
    [SerializeField] private float winAnimationDuration = 3.0f; // Total duration each win symbol animation plays
    [SerializeField] private float winSymbolLoopDuration = 1.5f;
    [SerializeField] private int winSymbolLoopCount = 2;
    [Tooltip("Delay between enabling winBox overlay and starting the ImageAnimation - for sync timing")]
    [SerializeField] private float winLineBoxToAnimationDelay = 0.05f;

    [Header("Phase 1 Total Win Presentation")]
    [SerializeField] private TMPro.TMP_Text phase1TotalWinText;

    [Header("Win Box Overlays — Col 0..4  (each has 3 rows: 0=top .. 2=bottom)")]
    [SerializeField] private ColumnOverlays[] winBoxColumns = new ColumnOverlays[5];

    [Header("Win Animation Objects — Col 0..4  (each has 3 rows, contains ImageAnimation component)")]
    [Tooltip("GameObject references for win animations. Each should have an ImageAnimation component attached.")]
    [SerializeField] private ColumnOverlays[] winAnimationColumns = new ColumnOverlays[5];


    [Header("Symbol Info Card")]
    [SerializeField] private SymbolInfoCard symbolInfoCard;


    private float middlePosition = 0f;
    private float cycleDistance;


    private List<Tween> spinTweens = new List<Tween>();
    private List<Tween> winTweens = new List<Tween>();
    private List<int> reelCycleCount = new List<int>();
    private Coroutine winAnimationCoroutine;


    internal List<List<int>> currentDisplayMatrix;

    private bool isSpinning;

    #region Initialization

    private void Awake()
    {
        BuildSymbolSpriteArray();
        InitializeReels();
    }

    private void Start()
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }
        DisableAllOverlays();
        AudioManager.Instance?.PlayReelSpinLoop();
        SetupSymbolButtons();
    }

    private void DisableAllOverlays()
    {
        // Stop all Spine win animations and disable SpineWin GameObjects
        EnsureSpineWinGraphics();
        if (spineWinGraphics != null)
        {
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    var sg = spineWinGraphics[c, r];
                    if (sg != null)
                    {
                        sg.AnimationState?.ClearTracks();
                        sg.Skeleton?.SetToSetupPose();
                        if (sg.gameObject.activeSelf)
                        {
                            sg.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }

        StopAllWaterfalls();
        DisableColumns(winBoxColumns);
        DisableColumns(winAnimationColumns);
        HidePhase1TotalWinText();
        if (symbolInfoCard) symbolInfoCard.HideCard();
    }

    private void SetupSymbolButtons()
    {
        if (reelImagesList == null) return;
        for (int col = 0; col < reelImagesList.Count; col++)
        {
            var reel = reelImagesList[col];
            if (reel == null || reel.images == null) continue;
            int visibleStartIndex = 2;
            int rowCount = 3;
            for (int row = 0; row < rowCount; row++)
            {
                int imageIndex = visibleStartIndex + row;
                if (imageIndex < reel.images.Count && reel.images[imageIndex] != null)
                {
                    Image img = reel.images[imageIndex];
                    SymbolButtonHandler btnHandler = img.GetComponent<SymbolButtonHandler>();
                    if (btnHandler == null)
                    {
                        btnHandler = img.gameObject.AddComponent<SymbolButtonHandler>();
                    }
                    btnHandler.Init(col, row, this);
                }
            }
        }
    }

    internal void HideSymbolInfoCard()
    {
        if (symbolInfoCard != null) symbolInfoCard.HideCard();
    }

    internal void OnBetChanged()
    {
        if (symbolInfoCard != null && symbolInfoCard.gameObject.activeSelf)
        {
            symbolInfoCard.RefreshCard(gameManager);
        }
    }

    internal void OnSymbolClicked(int col, int row, RectTransform symbolRect)
    {
        if (isSpinning)
        {
            if (symbolInfoCard != null) symbolInfoCard.HideCard();
            return;
        }

        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count)
        {
            return;
        }

        int symbolId = currentDisplayMatrix[col][row];
        if (symbolInfoCard != null)
        {
            symbolInfoCard.ShowCard(symbolId, col, row, symbolRect, gameManager);
        }
    }

    private static void DisableColumns(ColumnOverlays[] cols)
    {
        if (cols == null) return;
        foreach (var col in cols)
            if (col?.rows != null)
                foreach (var go in col.rows)
                    if (go) go.SetActive(false);
    }

    private static GameObject WinBox(ColumnOverlays[] cols, int col, int row)
        => (col >= 0 && col < cols?.Length && cols[col]?.rows != null && row >= 0 && row < cols[col].rows.Length)
            ? cols[col].rows[row] : null;

    private void BuildSymbolSpriteArray()
    {
        // Build the symbol sprite array from named sprite fields
        symbolSprites = new Sprite[13];
        symbolSprites[0] = spriteLantern;
        symbolSprites[1] = spriteHammer;
        symbolSprites[2] = spriteMoneyPouch;
        symbolSprites[3] = spriteCoin;
        symbolSprites[4] = spriteA;
        symbolSprites[5] = spriteK;
        symbolSprites[6] = spriteQ;
        symbolSprites[7] = spriteJ;
        symbolSprites[8] = spriteTen;
        symbolSprites[9] = spriteNine;
        symbolSprites[10] = spriteWild;
        symbolSprites[11] = spriteUSpin;
        symbolSprites[12] = spriteMoneyBag;

        // Validate
        for (int i = 0; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] == null)
            {
                Debug.LogError($"[SlotView] Symbol sprite at index {i} is not assigned in inspector!");
            }
        }

        // Build the animation sprite arrays
        animationSpriteArrays = new List<Sprite>[13];
        animationSpriteArrays[0] = animSpritesAnchor;
        animationSpriteArrays[2] = animSpritesHat;
        animationSpriteArrays[4] = animSpritesBomb;
        animationSpriteArrays[9] = animSpritesWild;
        animationSpriteArrays[10] = animSpritesTemple;
        animationSpriteArrays[11] = animSpritesUSpin;
        animationSpriteArrays[12] = animSpritesUltra;
    }

    private void InitializeReels()
    {
        cycleDistance = symbolHeight;
        middlePosition = 0f;

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        currentDisplayMatrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var defaultCol = new List<int>();
            for (int r = 0; r < rowCount; r++)
            {
                defaultCol.Add(0);
            }
            currentDisplayMatrix.Add(defaultCol);
            reelCycleCount.Add(0);
        }
    }

    internal void SetInitialMatrix(List<List<int>> matrix)
    {
        if (matrix == null || matrix.Count != 5) return;

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        for (int col = 0; col < 5; col++)
        {
            if (matrix[col].Count != rowCount) return;
        }

        currentDisplayMatrix = matrix;

        for (int col = 0; col < 5; col++)
        {
            SetReelSymbols(col, matrix[col], true);
        }
    }

    #endregion

    #region Symbol Display

    private void SetReelSymbols(int columnIndex, List<int> visibleSymbolIds, bool isInitial = false)
    {
        if (columnIndex >= reelImagesList.Count)
        {
            Debug.LogError($"SetReelSymbols: Invalid column index {columnIndex}, max is {reelImagesList.Count - 1}");
            return;
        }

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        if (visibleSymbolIds == null || visibleSymbolIds.Count != rowCount)
        {
            Debug.LogError($"SetReelSymbols: Invalid visibleSymbolIds count {visibleSymbolIds?.Count}, expected {rowCount}");
            return;
        }

        var reel = reelImagesList[columnIndex];

        if (reel.images == null || reel.images.Count != 7)
        {
            Debug.LogError($"SetReelSymbols: Reel {columnIndex} has invalid image count {reel.images?.Count}, expected 7");
            return;
        }

        int visibleStartIndex = 2;
        for (int row = 0; row < rowCount; row++)
        {
            int imageIndex = visibleStartIndex + row;
            if (imageIndex < reel.images.Count)
            {
                int symbolId = visibleSymbolIds[row];
                reel.images[imageIndex].sprite = GetSymbolSprite(symbolId);
            }
        }

        for (int i = 0; i < visibleStartIndex; i++)
        {
            reel.images[i].sprite = GetSymbolSprite(Random.Range(0, 9));
        }

        for (int i = visibleStartIndex + rowCount; i < reel.images.Count; i++)
        {
            reel.images[i].sprite = GetSymbolSprite(Random.Range(0, 9));
        }

        if (isInitial && reelTransforms[columnIndex] != null)
        {
            reelTransforms[columnIndex].localPosition = new Vector3(
                reelTransforms[columnIndex].localPosition.x,
                middlePosition,
                0
            );
        }
    }

    private Sprite GetSymbolSprite(int symbolId)
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }

        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            Debug.LogError("[SlotView] symbolSprites array is null or empty after BuildSymbolSpriteArray!");
            return null;
        }

        // Validate symbolId range (0-12)
        if (symbolId < 0 || symbolId >= symbolSprites.Length)
        {
            Debug.LogWarning($"[SlotView] Invalid symbolId {symbolId}, using default sprite 0. Total sprites: {symbolSprites.Length}");
            return symbolSprites[0];
        }

        if (symbolSprites[symbolId] == null)
        {
            Debug.LogError($"[SlotView] Symbol sprite for ID {symbolId} is null!");
            return symbolSprites[0];
        }

        return symbolSprites[symbolId];
    }

    #endregion

    #region Spin Animation

    internal void StartSpin()
    {
        if (isSpinning) return;

        if (symbolInfoCard != null) symbolInfoCard.HideCard();

        isSpinning = true;
        quickStopRequested = false;
        KillAllTweens();
        RestoreAllSymbolColors();
        HideAllWildBadges();

        DisableAllOverlays();
        AudioManager.Instance?.PlayReelSpinLoop();

        for (int i = 0; i < reelCycleCount.Count; i++)
        {
            reelCycleCount[i] = 0;
        }

        for (int col = 0; col < 5; col++)
        {
            StartReelCycleWithDelay(col, col * reelStartStagger);
        }
    }

    private void StartReelCycleWithDelay(int columnIndex, float delay)
    {
        if (columnIndex >= reelTransforms.Length) return;

        Transform slotTransform = reelTransforms[columnIndex];

        Sequence startSequence = DOTween.Sequence();

        if (delay > 0)
        {
            startSequence.AppendInterval(delay);
        }

        startSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition + anticipationUpDistance, anticipationUpDuration)
                .SetEase(Ease.OutQuad)
        );

        startSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition, anticipationUpDuration * 0.5f)
                .SetEase(Ease.InQuad)
        );

        startSequence.OnComplete(() => {
            if (isSpinning)
            {
                StartReelCycle(columnIndex);
            }
        });

        startSequence.Play();

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(startSequence);
        else
            spinTweens[columnIndex] = startSequence;
    }

    private void StartReelCycle(int columnIndex)
    {
        if (columnIndex >= reelTransforms.Length) return;
        if (!isSpinning) return;

        Transform slotTransform = reelTransforms[columnIndex];

        slotTransform.localPosition = new Vector3(slotTransform.localPosition.x, middlePosition, 0);

        float currentSpeed = spinSpeed;

        float cycleDuration = symbolHeight / currentSpeed;

        Sequence cycleSequence = DOTween.Sequence();

        cycleSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition - symbolHeight, cycleDuration)
                .SetEase(Ease.Linear)
        );

        cycleSequence.OnComplete(() => {
            if (isSpinning)
            {
                CycleReelSymbols(columnIndex);

                if (columnIndex < reelCycleCount.Count)
                {
                    reelCycleCount[columnIndex]++;
                }

                StartReelCycle(columnIndex);
            }
        });

        cycleSequence.Play();

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(cycleSequence);
        else
            spinTweens[columnIndex] = cycleSequence;
    }

    private void CycleReelSymbols(int columnIndex)
    {
        var reel = reelImagesList[columnIndex];
        if (reel.images == null || reel.images.Count != 7) return;

        for (int i = 6; i > 0; i--)
        {
            reel.images[i].sprite = reel.images[i - 1].sprite;
        }

        reel.images[0].sprite = GetSymbolSprite(Random.Range(0, 9));
    }

    #endregion

    #region Stop Spin

    internal void StopSpin(List<List<int>> resultMatrix, System.Action onComplete)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < 5; col++)
            {
                SetReelSymbols(col, resultMatrix[col], false);
            }
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, false));
    }

    private IEnumerator StopSpinSequence(List<List<int>> resultMatrix, System.Action onComplete, bool isQuickStop)
    {
        currentDisplayMatrix = resultMatrix;

        while (true)
        {
            bool allReelsReady = true;
            for (int col = 0; col < 5; col++)
            {
                if (reelCycleCount[col] < minSpinCyclesBeforeStop)
                {
                    allReelsReady = false;
                    break;
                }
            }

            if (allReelsReady) break;
            yield return null;
        }

        float stagger = isQuickStop ? quickStopStagger : reelStopStagger;

        if (isQuickStop)
        {
            quickStopRequested = true;
            StopAllWaterfalls();
            for (int col = 0; col < 5; col++)
            {
                float delay = col * stagger;
                bool playSound = (col == 0);
                StartCoroutine(StopSingleReel(col, resultMatrix[col], delay, true, playSound));
            }
            float spinLoopWait = 4 * stagger;
            if (spinLoopWait > 0f) yield return new WaitForSeconds(spinLoopWait);
            AudioManager.Instance?.StopReelSpinLoop();
            yield return new WaitForSeconds(quickStopDuration);
        }
        else
        {
            int scatterCount = 0;
            int ultraCount = 0;
            bool quickStopSoundPlayed = false;
            for (int col = 0; col < 5; col++)
            {
                if (col > 0 && !quickStopRequested)
                {
                    bool scatterTeaser = (scatterCount >= 2);
                    bool ultraTeaser = (ultraCount >= 2 && col == 3);
                    float wait = stagger;
                    if (scatterTeaser || ultraTeaser)
                    {
                        PlayWaterfall(col);
                        wait += teaserExtraDelay;
                    }

                    float elapsed = 0f;
                    while (elapsed < wait && !quickStopRequested)
                    {
                        elapsed += Time.deltaTime;
                        yield return null;
                    }

                    StopWaterfall(col);
                }

                bool playSound = !quickStopRequested || !quickStopSoundPlayed;
                if (quickStopRequested) quickStopSoundPlayed = true;
                StartCoroutine(StopSingleReel(col, resultMatrix[col], 0f, quickStopRequested, playSound));
                if (col == 4)
                {
                    AudioManager.Instance?.StopReelSpinLoop();
                }

                if (col < resultMatrix.Count && resultMatrix[col] != null)
                {
                    foreach (int sym in resultMatrix[col])
                    {
                        if (sym == PiratesSymbols.ScatterWheel) scatterCount++;
                        else if (sym == PiratesSymbols.UltraWheel) ultraCount++;
                    }
                }
            }

            float settleWait = quickStopRequested ? quickStopDuration : (stopOvershootDuration + stopSettleDuration);
            yield return new WaitForSeconds(settleWait);
        }

        AudioManager.Instance?.StopReelSpinLoop();
        StopAllWaterfalls();
        isSpinning = false;

        onComplete?.Invoke();
    }

    private IEnumerator StopSingleReel(int columnIndex, List<int> targetSymbols, float delay, bool isQuickStop, bool playStopSound = true)
    {
        if (delay > 0)
        {
            yield return new WaitForSeconds(delay);
        }

        if (columnIndex < spinTweens.Count && spinTweens[columnIndex] != null)
        {
            spinTweens[columnIndex].Kill();
        }

        Transform slotTransform = reelTransforms[columnIndex];

        SetReelSymbols(columnIndex, targetSymbols, false);

        float currentY = slotTransform.localPosition.y;
        float targetY = middlePosition;
        float offset = (currentY - targetY) % cycleDistance;
        if (offset < 0) offset += cycleDistance;

        slotTransform.localPosition = new Vector3(
            slotTransform.localPosition.x,
            targetY + offset,
            0
        );

        // ── Play reel-stop sound immediately when symbols lock in ──────────
        if (playStopSound)
        {
            AudioManager.Instance?.PlayReelStop();
        }

        // Detect Scatter / Ultra symbols landing in this column
        if (playStopSound && currentDisplayMatrix != null && columnIndex < currentDisplayMatrix.Count)
        {
            int scatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : PiratesSymbols.ScatterWheel;
            bool hasScatter = false;
            bool hasUltra = false;
            foreach (int sym in currentDisplayMatrix[columnIndex])
            {
                if (sym == scatterId) hasScatter = true;
                else if (sym == PiratesSymbols.UltraWheel) hasUltra = true;
            }
            if (hasScatter) AudioManager.Instance?.PlayScatterLand();
            if (hasUltra) AudioManager.Instance?.PlayUltraLand();
        }
        // ──────────────────────────────────────────────────────────────────

        if (isQuickStop)
        {
            Sequence quickStopSequence = DOTween.Sequence();

            quickStopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition - quickStopOvershoot, quickStopDuration * 0.3f)
                    .SetEase(Ease.OutQuad)
            );

            quickStopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition, quickStopDuration * 0.7f)
                    .SetEase(Ease.InOutQuad)
            );

            quickStopSequence.OnComplete(() => PlayStopAnimationsForColumn(columnIndex));

            spinTweens[columnIndex] = quickStopSequence;
        }
        else
        {
            Sequence stopSequence = DOTween.Sequence();

            stopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition - stopOvershootDistance, stopOvershootDuration)
                    .SetEase(Ease.OutQuad)
            );

            stopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition, stopSettleDuration)
                    .SetEase(Ease.InOutQuad)
            );

            stopSequence.OnComplete(() => PlayStopAnimationsForColumn(columnIndex));

            spinTweens[columnIndex] = stopSequence;
        }
    }

    #endregion

    #region Quick Spin

    internal void QuickStop(List<List<int>> resultMatrix, System.Action onComplete = null)
    {
        quickStopRequested = true;
        StopAllWaterfalls();
        if (!isSpinning)
        {
            AudioManager.Instance?.StopReelSpinLoop();
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < 5; col++)
            {
                if (col < reelTransforms.Length)
                {
                    SetReelSymbols(col, resultMatrix[col], false);
                    reelTransforms[col].localPosition = new Vector3(
                        reelTransforms[col].localPosition.x,
                        middlePosition,
                        0
                    );
                    PlayStopAnimationsForColumn(col);
                }
            }
            
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, true));
    }

    #endregion

    #region Stop Symbol Animations

    private void PlayStopAnimationsForColumn(int col)
    {
        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count) return;
        
        for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
        {
            int symId = currentDisplayMatrix[col][row];
            int wildId = gameManager?.gameConfig != null ? gameManager.gameConfig.wildSymbolId : PiratesSymbols.Wild;
            bool isWild = (symId == wildId);
            
            if (isWild)
            {
                AnimateSymbolSingleLoop(col, row, 1);
            }
        }
    }

    internal void AnimateAllScatters(int loopCount)
    {
        if (currentDisplayMatrix == null) return;

        // Clear any individual hit animations before starting the collective one
        KillWinTweens();

        int actualScatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        if (actualScatterId < 0) return;
        
        for (int col = 0; col < 5; col++)
        {
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == actualScatterId)
                {
                    AnimateSymbolSingleLoop(col, row, loopCount);
                }
            }
        }
    }

    private void AnimateSymbolSingleLoop(int column, int row, int loopCount = 1)
    {
        if (column >= reelImagesList.Count) return;

        var reel = reelImagesList[column];
        if (reel.images == null || reel.images.Count != 7) return;

        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null) return;

        var animGO = WinBox(winAnimationColumns, column, row);
        if (animGO == null) return;

        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null) return;

        int symbolId = currentDisplayMatrix[column][row];
        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length) return;

        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0) return;

        imageAnim.textureArray = animSprites;

        Color originalColor = new Color(symbolImage.color.r, symbolImage.color.g, symbolImage.color.b, 1f);

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate;
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }
            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);
            
            imageAnim.StartAnimation();
        });

        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            Image animRenderer = imageAnim != null ? imageAnim.rendererDelegate : null;

            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            if (imageAnim != null) imageAnim.StopAnimation();
            if (animGO != null) animGO.SetActive(false);

            if (symbolImage != null)
            {
                symbolImage.DOKill();
                symbolImage.DOFade(originalColor.a, 0.2f);
            }
        });

        winTweens.Add(seq);
    }

    #endregion

    #region Win Line Animation

    internal void ShowWinLineAnimation(List<WinLine> winLines, System.Action onComplete)
    {
        if (winLines == null || winLines.Count == 0)
        {
            onComplete?.Invoke();
            return;
        }

        ShowWildBadges(gameManager != null && gameManager.lastResult != null ? gameManager.lastResult.wildDetails : null);

        KillWinTweens();
        winAnimationCoroutine = StartCoroutine(PlayTwoPhaseWinLines(winLines, onComplete));
    }

    private IEnumerator PlayTwoPhaseWinLines(List<WinLine> winLines, System.Action onComplete)
    {
        int rowLimit = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        // ==========================================
        // PHASE 1: Show all winning icons at once
        // ==========================================
        HashSet<int> allWinPositions = new HashSet<int>();
        foreach (var winLine in winLines)
        {
            if (winLine.positions != null)
            {
                foreach (int flatIndex in winLine.positions)
                {
                    allWinPositions.Add(flatIndex);
                }
            }
        }

        Debug.Log($"[PlayTwoPhaseWinLines] Phase 1: Showing all {allWinPositions.Count} winning icons at once for {winLines.Count} win lines");

        // Calculate Phase 1 Total Win Amount
        double totalWinAmount = 0;
        foreach (var winLine in winLines)
        {
            totalWinAmount += winLine.winAmount;
        }
        if (totalWinAmount <= 0 && gameManager != null && gameManager.lastResult != null)
        {
            totalWinAmount = gameManager.lastResult.winAmount;
        }

        // Show Phase 1 Total Win Text with final win value
        ShowPhase1TotalWin(totalWinAmount);

        AudioManager.Instance?.PlayWinLinePhase1Start();

        // Animate all winning symbols and wait for their ImageAnimation loops to complete
        yield return StartCoroutine(AnimateWinPositions(allWinPositions));

        KillWinTweens(false);
        HideAllWinLineTexts();
        HidePhase1TotalWinText();

        // Invoke onComplete immediately after Phase 1 so game logic (Autoplay / Win complete) can proceed
        onComplete?.Invoke();

        // Skip Phase 2 if in Autoplay or only 1 win line
        bool skipPhase2 = (gameManager != null && gameManager.isAutoPlaying) || winLines.Count <= 1;
        if (skipPhase2)
        {
            yield break;
        }

        // ==========================================
        // PHASE 2: Individual Win Line presentation (once per line)
        // ==========================================
        foreach (var winLine in winLines)
        {
            if (winLine.positions == null || winLine.positions.Count == 0) continue;

            KillWinTweens(false);
            HideAllWinLineTexts();

            int firstFlatIndex = winLine.positions[0];
            int firstRow = firstFlatIndex / 5;
            int firstCol = firstFlatIndex % 5;
            ShowWinLineTextOnIcon(firstCol, firstRow, winLine.winAmount, winLine.templeRichesMultiplier);

            yield return StartCoroutine(AnimateWinPositions(winLine.positions, 1));
        }

        KillWinTweens();
    }

    private IEnumerator AnimateWinPositions(IEnumerable<int> flatPositions, int loopCountOverride = -1)
    {
        if (flatPositions == null) yield break;

        int rowLimit = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;
        int loopCountTarget = loopCountOverride > 0
            ? loopCountOverride
            : ((gameManager != null && gameManager.isAutoPlaying) ? 1 : winSymbolLoopCount);

        DimNonWinningSymbols(flatPositions);

        List<ImageAnimation> activeAnims = new List<ImageAnimation>();
        int completedCount = 0;
        bool isCompleted = false;

        foreach (int flatIndex in flatPositions)
        {
            int row = flatIndex / 5;
            int col = flatIndex % 5;

            if (col < 0 || col >= 5 || row < 0 || row >= rowLimit) continue;

            EnableWinBox(col, row);

            if (col >= reelImagesList.Count) continue;
            var reel = reelImagesList[col];
            if (reel.images == null || reel.images.Count != 7) continue;

            int imageIndex = 2 + row;
            if (imageIndex >= reel.images.Count) continue;

            Image symbolImage = reel.images[imageIndex];
            if (symbolImage == null) continue;

            if (col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count) continue;
            int symbolId = currentDisplayMatrix[col][row];

            EnsureWildBadgeImages();
            if (wildBadgeImages != null && wildBadgeImages[col, row] != null && wildBadgeImages[col, row].gameObject.activeSelf)
            {
                PlayFallbackWinAnim(wildBadgeImages[col, row]);
            }

            List<Sprite> animSprites = (symbolId >= 0 && symbolId < animationSpriteArrays.Length)
                ? animationSpriteArrays[symbolId]
                : null;

            if (animSprites == null || animSprites.Count == 0)
            {
                if (spineWinAssets != null && symbolId >= 0 && symbolId < spineWinAssets.Length && spineWinAssets[symbolId] != null)
                {
                    PlaySpineWinAnim(col, row, symbolId, symbolImage);
                }
                else
                {
                    PlayFallbackWinAnim(symbolImage);
                }
                continue;
            }

            var animGO = WinBox(winAnimationColumns, col, row);
            if (animGO == null)
            {
                PlayFallbackWinAnim(symbolImage);
                continue;
            }

            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim == null)
            {
                PlayFallbackWinAnim(symbolImage);
                continue;
            }

            imageAnim.textureArray = animSprites;
            imageAnim.doLoopAnimation = true;

            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate != null ? imageAnim.rendererDelegate : animGO.GetComponent<Image>();
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);

            activeAnims.Add(imageAnim);

            imageAnim.onLoopComplete = (currentLoop) =>
            {
                if (currentLoop >= loopCountTarget)
                {
                    imageAnim.onLoopComplete = null;
                    imageAnim.StopAnimation();
                    if (animGO != null) animGO.SetActive(false);

                    if (symbolImage != null)
                    {
                        symbolImage.DOKill();
                        symbolImage.DOFade(1f, 0.2f);
                    }

                    completedCount++;
                    if (completedCount >= activeAnims.Count)
                    {
                        isCompleted = true;
                    }
                }
            };
        }

        if (winLineBoxToAnimationDelay > 0)
        {
            yield return new WaitForSeconds(winLineBoxToAnimationDelay);
        }

        foreach (var imageAnim in activeAnims)
        {
            imageAnim.StartAnimation();
        }

        if (activeAnims.Count > 0)
        {
            yield return new WaitUntil(() => isCompleted);
        }
        else
        {
            yield return new WaitForSeconds(winSymbolLoopDuration);
        }
    }

    private void ShowWinLineTextOnIcon(int col, int row, double winAmount, int templeRichesMultiplier = 1)
    {
        if (col < 0 || col >= reelImagesList.Count) return;
        var reel = reelImagesList[col];
        if (reel.images == null) return;
        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null) return;

        Transform textTransform = symbolImage.transform.Find("WinLineText");
        if (textTransform != null)
        {
            var tmpText = textTransform.GetComponent<TMPro.TMP_Text>();
            if (tmpText != null)
            {
                string amountStr = winAmount.ToString("0.###");
                tmpText.text = templeRichesMultiplier > 1 ? $"{amountStr} x{templeRichesMultiplier}" : amountStr;
            }
            AnimateTextScaleAppear(textTransform);
        }
    }

    private void HideAllWinLineTexts()
    {
        if (reelImagesList == null) return;
        foreach (var reel in reelImagesList)
        {
            if (reel.images != null)
            {
                foreach (var image in reel.images)
                {
                    if (image != null)
                    {
                        Transform textTransform = image.transform.Find("WinLineText");
                        if (textTransform != null)
                        {
                            textTransform.DOKill();
                            textTransform.localScale = Vector3.one;
                            textTransform.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }
    }

    private void ShowPhase1TotalWin(double totalWinAmount)
    {
        if (phase1TotalWinText != null)
        {
            phase1TotalWinText.text = totalWinAmount.ToString("0.###");
            AnimateTextScaleAppear(phase1TotalWinText.transform);
        }
    }

    private void HidePhase1TotalWinText()
    {
        if (phase1TotalWinText != null)
        {
            phase1TotalWinText.transform.DOKill();
            phase1TotalWinText.transform.localScale = Vector3.one;
            phase1TotalWinText.gameObject.SetActive(false);
        }
    }

    private void AnimateTextScaleAppear(Transform textTransform, float popScale = 1.2f, float durationUp = 0.15f, float durationDown = 0.10f)
    {
        if (textTransform == null) return;
        textTransform.DOKill();
        textTransform.localScale = Vector3.zero;
        textTransform.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence();
        seq.Append(textTransform.DOScale(popScale, durationUp).SetEase(Ease.OutQuad));
        seq.Append(textTransform.DOScale(1.0f, durationDown).SetEase(Ease.InQuad));
        winTweens.Add(seq);
    }
    private void EnableWinBox(int col, int row)
    {
        var go = WinBox(winBoxColumns, col, row);
        if (go)
        {
            go.SetActive(true);
        }
        else
        {
            Debug.LogError($"[EnableWinBox] WinBox GameObject is NULL at col: {col}, row: {row}");
        }
    }

    private void DisableWinBox(int col, int row)
    {
        var go = WinBox(winBoxColumns, col, row);
        if (go) go.SetActive(false);
    }

    private void ResetSymbolScale(int col, int row)
    {
        if (col >= reelImagesList.Count) return;
        var reel = reelImagesList[col];
        if (reel.images == null) return;
        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;
        if (reel.images[imageIndex] != null)
        {
            reel.images[imageIndex].DOKill();
            reel.images[imageIndex].transform.localScale = Vector3.one;
            // Restore alpha to full opacity
            Color c = reel.images[imageIndex].color;
            reel.images[imageIndex].color = new Color(c.r, c.g, c.b, 1f);
        }

        // Also ensure the corresponding animation object is disabled
        var animGO = WinBox(winAnimationColumns, col, row);
        if (animGO != null)
        {
            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim != null)
            {
                if (imageAnim.rendererDelegate != null) imageAnim.rendererDelegate.DOKill();
                imageAnim.StopAnimation();
            }
            animGO.SetActive(false);
        }
    }


    private void AnimateWinSymbol(int column, int row)
    {

        if (column >= reelImagesList.Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid column {column}, max is {reelImagesList.Count - 1}");
            return;
        }

        var reel = reelImagesList[column];
        if (reel.images == null || reel.images.Count != 7)
        {
            Debug.LogError($"[AnimateWinSymbol] Reel {column} has invalid images list");
            return;
        }

        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Image index {imageIndex} out of range for reel {column}");
            return;
        }

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Symbol image is NULL at col: {column}, row: {row}, imageIndex: {imageIndex}");
            return;
        }



        // Get the animation GameObject for this position
        var animGO = WinBox(winAnimationColumns, column, row);
        if (animGO == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Animation GameObject is NULL at col: {column}, row: {row}");
            return;
        }

        // Get the ImageAnimation component
        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null)
        {
            Debug.LogError($"[AnimateWinSymbol] ImageAnimation component not found on animation object at col: {column}, row: {row}");
            return;
        }

        // Get the current symbol ID at this position
        if (column >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[column].Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid matrix position col: {column}, row: {row}");
            return;
        }

        int symbolId = currentDisplayMatrix[column][row];
        
        // Validate symbolId
        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid symbolId {symbolId} at col: {column}, row: {row}");
            return;
        }

        // Get the animation sprite array for this symbol
        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0)
        {
            // Expected for most symbols now
            return;
        }

        // Set the sprite array on the ImageAnimation component
        imageAnim.textureArray = animSprites;

        Color originalColor = new Color(symbolImage.color.r, symbolImage.color.g, symbolImage.color.b, 1f);

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate;
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }
            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);
        });

        if (winLineBoxToAnimationDelay > 0)
        {
            seq.AppendInterval(winLineBoxToAnimationDelay);
        }

        seq.AppendCallback(() => {
            imageAnim.StartAnimation();
        });

        int loopCount = (gameManager != null && gameManager.isAutoPlaying) ? 1 : winSymbolLoopCount;
        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            Image animRenderer = imageAnim != null ? imageAnim.rendererDelegate : null;

            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            if (imageAnim != null) imageAnim.StopAnimation();
            if (animGO != null) animGO.SetActive(false);

            if (symbolImage != null)
            {
                symbolImage.DOKill();
                symbolImage.DOFade(originalColor.a, 0.2f);
            }
        });

        winTweens.Add(seq);
    }

    private void KillWinTweens(bool stopCoroutine = true)
    {
        foreach (var tween in winTweens)
        {
            tween?.Kill();
        }
        winTweens.Clear();

        if (stopCoroutine && winAnimationCoroutine != null)
        {
            StopCoroutine(winAnimationCoroutine);
            winAnimationCoroutine = null;
        }

        // Stop all win animations and disable animation GameObjects
        if (winAnimationColumns != null)
        {
            foreach (var col in winAnimationColumns)
            {
                if (col?.rows != null)
                {
                    foreach (var animGO in col.rows)
                    {
                        if (animGO != null)
                        {
                            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
                            if (imageAnim != null)
                            {
                                imageAnim.onLoopComplete = null;
                                if (imageAnim.rendererDelegate != null)
                                {
                                    imageAnim.rendererDelegate.DOKill();
                                    Color ac = imageAnim.rendererDelegate.color;
                                    imageAnim.rendererDelegate.color = new Color(ac.r, ac.g, ac.b, 1f);
                                }
                                imageAnim.StopAnimation();
                            }
                            if (animGO.activeSelf)
                            {
                                animGO.SetActive(false);
                            }
                        }
                    }
                }
            }
        }

        // Stop all Spine win animations and disable SpineWin GameObjects
        EnsureSpineWinGraphics();
        if (spineWinGraphics != null)
        {
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    var sg = spineWinGraphics[c, r];
                    if (sg != null)
                    {
                        sg.AnimationState?.ClearTracks();
                        sg.Skeleton?.SetToSetupPose();
                        if (sg.gameObject.activeSelf)
                        {
                            sg.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }

        StopAllWaterfalls();
        DisableColumns(winBoxColumns);
        HideAllWinLineTexts();
        HidePhase1TotalWinText();

        // Restore all symbol image colors, scales, and opacities
        RestoreAllSymbolColors(killTweens: true);
    }

    internal Transform GetCellOverlayParent(int col, int row)
    {
        if (winAnimationColumns == null || col < 0 || col >= winAnimationColumns.Length) return null;
        var rows = winAnimationColumns[col]?.rows;
        if (rows == null || row < 0 || row >= rows.Length) return null;
        return rows[row] != null ? rows[row].transform.parent : null;
    }

    internal void SetCellSymbolHidden(int col, int row, bool hidden)
    {
        if (reelImagesList == null || col < 0 || col >= reelImagesList.Count) return;
        var reel = reelImagesList[col];
        int imageIndex = 2 + row;
        if (reel.images == null || imageIndex >= reel.images.Count) return;
        Image symbolImage = reel.images[imageIndex];
        if (symbolImage != null)
        {
            symbolImage.DOKill();
            Color c = symbolImage.color;
            symbolImage.color = new Color(c.r, c.g, c.b, hidden ? 0f : 1f);
        }

        var animGO = WinBox(winAnimationColumns, col, row);
        if (animGO != null && hidden && animGO.activeSelf)
        {
            var ia = animGO.GetComponent<ImageAnimation>();
            ia?.StopAnimation();
            animGO.SetActive(false);
        }
    }

    internal void DimOnlyCells(IEnumerable<int> nonDimmedFlatPositions)
    {
        DimNonWinningSymbols(nonDimmedFlatPositions);
    }

    private void EnsureReelWaterfalls()
    {
        if (reelWaterfalls != null) return;
        reelWaterfalls = new ImageAnimation[5];
        if (reelTransforms == null) return;

        for (int col = 0; col < 5 && col < reelTransforms.Length; col++)
        {
            if (reelTransforms[col] == null) continue;
            var wf = reelTransforms[col].Find("ReelWaterfall");
            if (wf == null && reelTransforms[col].parent != null)
            {
                wf = reelTransforms[col].parent.Find($"ReelWaterfall_{col}");
            }
            if (wf != null)
            {
                reelWaterfalls[col] = wf.GetComponent<ImageAnimation>();
            }
        }
    }

    private void PlayWaterfall(int col)
    {
        EnsureReelWaterfalls();
        if (reelWaterfalls == null || col < 0 || col >= reelWaterfalls.Length) return;
        var ia = reelWaterfalls[col];
        if (ia == null || waterfallSprites == null || waterfallSprites.Count == 0) return;

        ia.textureArray = waterfallSprites;
        ia.doLoopAnimation = true;
        ia.gameObject.SetActive(true);
        ia.StartAnimation();
        AudioManager.Instance?.PlayReelTeaser();
    }

    private void StopWaterfall(int col)
    {
        if (reelWaterfalls == null || col < 0 || col >= reelWaterfalls.Length) return;
        var ia = reelWaterfalls[col];
        if (ia == null) return;
        ia.StopAnimation();
        if (ia.gameObject.activeSelf)
        {
            ia.gameObject.SetActive(false);
            AudioManager.Instance?.StopReelTeaser();
        }
    }

    private void StopAllWaterfalls()
    {
        AudioManager.Instance?.StopReelTeaser();
        if (reelWaterfalls == null) return;
        for (int c = 0; c < reelWaterfalls.Length; c++)
        {
            StopWaterfall(c);
        }
    }

    private void EnsureWildBadgeImages()
    {
        if (wildBadgeImages != null) return;
        wildBadgeImages = new Image[5, 3];
        if (winAnimationColumns == null) return;

        for (int col = 0; col < 5 && col < winAnimationColumns.Length; col++)
        {
            var colRows = winAnimationColumns[col]?.rows;
            if (colRows == null) continue;
            for (int row = 0; row < 3 && row < colRows.Length; row++)
            {
                var animGO = colRows[row];
                if (animGO == null || animGO.transform.parent == null) continue;
                var badgeTransform = animGO.transform.parent.Find("WildBadge");
                if (badgeTransform != null)
                {
                    wildBadgeImages[col, row] = badgeTransform.GetComponent<Image>();
                }
            }
        }
    }

    internal void ShowWildBadges(List<WildDetail> wildDetails)
    {
        HideAllWildBadges();
        if (wildDetails == null || wildDetails.Count == 0) return;

        EnsureWildBadgeImages();
        if (wildBadgeImages == null) return;

        foreach (var wd in wildDetails)
        {
            if (wd == null) continue;
            if (wd.col < 0 || wd.col >= 5 || wd.row < 0 || wd.row >= 3) continue;

            if (currentDisplayMatrix != null && wd.col < currentDisplayMatrix.Count && wd.row < currentDisplayMatrix[wd.col].Count)
            {
                if (currentDisplayMatrix[wd.col][wd.row] != 9) continue;
            }

            Sprite badgeSprite = wd.multiplier switch
            {
                2 => wildBadge2x,
                3 => wildBadge3x,
                4 => wildBadge4x,
                5 => wildBadge5x,
                _ => null
            };
            if (badgeSprite == null) continue;

            Image badge = wildBadgeImages[wd.col, wd.row];
            if (badge == null) continue;
            badge.sprite = badgeSprite;
            badge.gameObject.SetActive(true);
        }
    }

    internal void HideAllWildBadges()
    {
        EnsureWildBadgeImages();
        if (wildBadgeImages == null) return;

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var badge = wildBadgeImages[c, r];
                if (badge != null && badge.gameObject.activeSelf)
                {
                    badge.gameObject.SetActive(false);
                }
            }
        }
    }

    private void EnsureSpineWinGraphics()
    {
        if (spineWinGraphics != null) return;
        spineWinGraphics = new SkeletonGraphic[5, 3];
        if (winAnimationColumns == null) return;

        for (int col = 0; col < 5 && col < winAnimationColumns.Length; col++)
        {
            var colRows = winAnimationColumns[col]?.rows;
            if (colRows == null) continue;
            for (int row = 0; row < 3 && row < colRows.Length; row++)
            {
                var animGO = colRows[row];
                if (animGO == null || animGO.transform.parent == null) continue;
                var spineTransform = animGO.transform.parent.Find("SpineWin");
                if (spineTransform != null)
                {
                    spineWinGraphics[col, row] = spineTransform.GetComponent<SkeletonGraphic>();
                }
            }
        }
    }

    private void PlaySpineWinAnim(int col, int row, int symbolId, Image symbolImage)
    {
        EnsureSpineWinGraphics();
        if (spineWinGraphics == null || col < 0 || col >= 5 || row < 0 || row >= 3)
        {
            PlayFallbackWinAnim(symbolImage);
            return;
        }

        SkeletonGraphic sg = spineWinGraphics[col, row];
        if (sg == null)
        {
            PlayFallbackWinAnim(symbolImage);
            return;
        }

        sg.skeletonDataAsset = spineWinAssets[symbolId];
        sg.Initialize(true);

        var sd = sg.SkeletonData;
        if (sd != null && sd.Width > 0f && sd.Height > 0f)
        {
            float scale = Mathf.Min(250f / sd.Width, 225f / sd.Height);
            sg.rectTransform.localScale = new Vector3(scale, scale, 1f);
            float cx = sd.X + sd.Width * 0.5f;
            float cy = sd.Y + sd.Height * 0.5f;
            sg.rectTransform.anchoredPosition = new Vector2(-cx * scale, -cy * scale);
        }

        sg.AnimationState?.SetAnimation(0, "animation", true);
        sg.gameObject.SetActive(true);

        if (symbolImage != null)
        {
            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);
        }
    }

    private void PlayFallbackWinAnim(Image symbolImage)
    {
        if (symbolImage == null) return;
        symbolImage.DOKill();
        symbolImage.transform.localScale = Vector3.one;
        Tween pulse = symbolImage.transform
            .DOScale(1.12f, 0.25f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
        winTweens.Add(pulse);
    }

    private void DimNonWinningSymbols(IEnumerable<int> flatPositions)
    {
        if (reelImagesList == null) return;

        int rowLimit = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;
        HashSet<int> winningCells = new HashSet<int>();
        if (flatPositions != null)
        {
            foreach (int flatIndex in flatPositions)
            {
                winningCells.Add(flatIndex);
            }
        }

        // Scatter (ID 11) cells from a scatterBonus count as winning (don't dim them)
        if (gameManager != null && gameManager.lastResult != null &&
            gameManager.lastResult.scatterBonus != null &&
            gameManager.lastResult.scatterBonus.isTriggered &&
            gameManager.lastResult.scatterBonus.triggerPositions != null)
        {
            foreach (var pos in gameManager.lastResult.scatterBonus.triggerPositions)
            {
                if (pos != null)
                {
                    winningCells.Add(pos.row * 5 + pos.col);
                }
            }
        }

        EnsureWildBadgeImages();
        Color dimColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        for (int col = 0; col < 5 && col < reelImagesList.Count; col++)
        {
            var reel = reelImagesList[col];
            if (reel.images == null || reel.images.Count != 7) continue;

            for (int row = 0; row < rowLimit; row++)
            {
                int imageIndex = 2 + row;
                if (imageIndex >= reel.images.Count) continue;

                Image symbolImage = reel.images[imageIndex];
                if (symbolImage == null) continue;

                bool isWinning = winningCells.Contains(row * 5 + col);
                symbolImage.color = isWinning ? Color.white : dimColor;

                if (wildBadgeImages != null && wildBadgeImages[col, row] != null && wildBadgeImages[col, row].gameObject.activeSelf)
                {
                    wildBadgeImages[col, row].color = isWinning ? Color.white : dimColor;
                }
            }
        }
    }

    internal void RestoreAllSymbolColors(bool killTweens = false)
    {
        if (reelImagesList != null)
        {
            foreach (var reel in reelImagesList)
            {
                if (reel.images == null) continue;
                foreach (var image in reel.images)
                {
                    if (image == null) continue;
                    if (killTweens)
                    {
                        image.DOKill();
                        image.transform.localScale = Vector3.one;
                    }
                    image.color = Color.white;
                }
            }
        }

        if (wildBadgeImages != null)
        {
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    var badge = wildBadgeImages[c, r];
                    if (badge == null) continue;
                    if (killTweens)
                    {
                        badge.DOKill();
                        badge.transform.localScale = Vector3.one;
                    }
                    badge.color = Color.white;
                }
            }
        }
    }

    #endregion


    
    internal List<List<int>> GetCurrentDisplayMatrix()
    {
        return currentDisplayMatrix;
    }

    internal bool IsSpinning()
    {
        return isSpinning;
    }


    private void KillAllTweens()
    {
        AudioManager.Instance?.StopReelSpinLoop();
        AudioManager.Instance?.StopReelTeaser();
        foreach (var tween in spinTweens)
        {
            tween?.Kill();
        }
        spinTweens.Clear();

        KillWinTweens();
    }

    #region Cleanup

    private void OnDestroy()
    {
        KillAllTweens();
    }

    #endregion
}

[System.Serializable]
public class ReelImages
{
    public List<Image> images = new List<Image>(16);
}


[System.Serializable]
public class ColumnOverlays
{
    [Tooltip("Row 0 = top, Row 1, Row 2 = bottom")]
    public GameObject[] rows = new GameObject[3];
}