using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UltraBonusController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private GameObject slotObject;

    [Header("Transition (C1 Part 2)")]
    [SerializeField] private GameObject ultraTransitionRoot;
    [SerializeField] private ImageAnimation waterfallAnim;
    [SerializeField] private List<Sprite> waterfallSprites = new List<Sprite>();
    [SerializeField] private RectTransform transitionTitleRect;
    [SerializeField] private CanvasGroup transitionFadeGroup;

    [Header("Bonus Reels Screen (C1 Part 3)")]
    [SerializeField] private GameObject ultraBonusRoot;
    [SerializeField] private CanvasGroup bonusReelsGroup;
    [SerializeField] private RectTransform pressPanelRect;
    [SerializeField] private CanvasGroup pressPanelGroup;
    [SerializeField] private Sprite[] wheelIconSprites = new Sprite[3];   // 1..3 Ultra Slot Wheel
    [SerializeField] private Sprite[] wheelBadgeSprites = new Sprite[3];  // 1..3 Number badges
    [SerializeField] private Transform cellsContainer;

    [Header("3-Wheel Stage (C2 Part 1)")]
    [SerializeField] private GameObject wheelStageRoot;
    [SerializeField] private CanvasGroup wheelStageGroup;
    [SerializeField] private RectTransform[] wheelDiscs = new RectTransform[3];
    [SerializeField] private SpriteNumberText[] wheelAwardNumbers = new SpriteNumberText[3];

    private Image[,] cellIcons;
    private Image[,] cellBadges;
    private bool startPressed;
    private Tween pressPulseTween;
    private readonly List<Tween> activeTweens = new List<Tween>();

    public bool IsActive { get; private set; }

    public IEnumerator PlayUltraBonus(UltraWheelResult result, System.Action onComplete)
    {
        if (result == null || !result.isTriggered)
        {
            onComplete?.Invoke();
            yield break;
        }

        IsActive = true;
        EnsureCells();

        // Transition
        if (ultraTransitionRoot != null)
        {
            ultraTransitionRoot.SetActive(true);
            if (transitionFadeGroup != null) transitionFadeGroup.alpha = 0f;
            if (transitionTitleRect != null)
            {
                transitionTitleRect.gameObject.SetActive(false);
                transitionTitleRect.localScale = Vector3.one * 0.5f;
            }

            if (waterfallAnim != null && waterfallSprites != null && waterfallSprites.Count > 0)
            {
                waterfallAnim.textureArray = waterfallSprites;
                waterfallAnim.doLoopAnimation = true;
                waterfallAnim.gameObject.SetActive(true);
                waterfallAnim.StartAnimation();
            }

            yield return new WaitForSeconds(1.5f);

            if (transitionTitleRect != null)
            {
                transitionTitleRect.gameObject.SetActive(true);
                transitionTitleRect.localScale = Vector3.one * 0.5f;
                Sequence titleSeq = DOTween.Sequence();
                titleSeq.Append(transitionTitleRect.DOScale(1.05f, 0.35f).SetEase(Ease.OutBack));
                titleSeq.Append(transitionTitleRect.DOScale(1.0f, 0.15f).SetEase(Ease.InOutSine));
                yield return titleSeq.WaitForCompletion();
            }

            yield return new WaitForSeconds(1.0f);

            if (transitionFadeGroup != null)
            {
                yield return transitionFadeGroup.DOFade(1f, 0.25f).WaitForCompletion();
            }

            if (waterfallAnim != null)
            {
                waterfallAnim.StopAnimation();
                waterfallAnim.gameObject.SetActive(false);
            }
            if (transitionTitleRect != null) transitionTitleRect.gameObject.SetActive(false);
        }

        // Bonus reels screen
        if (slotObject != null) slotObject.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(true);
        if (bonusReelsGroup != null)
        {
            bonusReelsGroup.gameObject.SetActive(true);
            bonusReelsGroup.alpha = 1f;
        }
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        ClearAllCells();

        if (pressPanelRect != null) pressPanelRect.gameObject.SetActive(false);

        if (transitionFadeGroup != null)
        {
            yield return transitionFadeGroup.DOFade(0f, 0.25f).WaitForCompletion();
        }
        if (ultraTransitionRoot != null) ultraTransitionRoot.SetActive(false);

        startPressed = false;
        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = OnStartPressed;
            uiManager.ShowUltraPressButtonPopup();
        }

        while (!startPressed)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                OnStartPressed();
            }
            yield return null;
        }

        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.SetSpinButtonInteractable(false);
            uiManager.CloseUltraPressButtonPopup();
        }

        bool[] reelStopped = new bool[5];
        for (int col = 0; col < 5; col++)
        {
            int c = col;
            StartCoroutine(SpinBonusReelRoutine(c, () => reelStopped[c]));
        }

        for (int col = 0; col < 5; col++)
        {
            float delay = col == 0 ? 0.6f : 0.3f;
            yield return new WaitForSeconds(delay);
            reelStopped[col] = true;

            for (int row = 0; row < 3; row++)
            {
                int wheelType = 0;
                if (result.bonusReels != null && col < result.bonusReels.Count &&
                    result.bonusReels[col] != null && row < result.bonusReels[col].Count)
                {
                    wheelType = result.bonusReels[col][row];
                }
                SetLandedCell(col, row, wheelType);
            }
            AudioManager.Instance?.PlayReelStop();
        }

        yield return new WaitForSeconds(1.0f);
        yield return StartCoroutine(OnBonusReelsComplete(result, onComplete));
    }

    public void OnStartPressed()
    {
        if (!IsActive) return;
        AudioManager.Instance?.PlayPrimaryActionButton();
        startPressed = true;
    }

    private IEnumerator OnBonusReelsComplete(UltraWheelResult result, System.Action onComplete)
    {
        // Fade bonus reels out -> WheelStage in
        if (bonusReelsGroup == null && cellsContainer != null)
        {
            bonusReelsGroup = cellsContainer.GetComponent<CanvasGroup>();
        }
        if (bonusReelsGroup != null)
        {
            yield return bonusReelsGroup.DOFade(0f, 0.25f).WaitForCompletion();
            bonusReelsGroup.gameObject.SetActive(false);
        }
        else if (cellsContainer != null)
        {
            cellsContainer.gameObject.SetActive(false);
        }

        PopulateWheelStageAwards();

        if (wheelStageRoot != null)
        {
            wheelStageRoot.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                if (wheelDiscs[i] != null) wheelDiscs[i].localRotation = Quaternion.identity;
                if (wheelAwardNumbers[i] != null) wheelAwardNumbers[i].gameObject.SetActive(false);
            }
            if (wheelStageGroup != null)
            {
                wheelStageGroup.alpha = 0f;
                AudioManager.Instance?.PlayWheelAppear();
                yield return wheelStageGroup.DOFade(1f, 0.25f).WaitForCompletion();
            }
        }

        double runningTotal = (gameManager != null && gameManager.lastResult != null)
            ? (gameManager.lastResult.winAmount - result.totalAward)
            : 0.0;
        if (runningTotal < 0) runningTotal = 0;

        if (result.wheelSpins != null)
        {
            foreach (var spin in result.wheelSpins)
            {
                if (spin == null) continue;
                int wIdx = Mathf.Clamp(spin.wheelId - 1, 0, 2);
                RectTransform disc = wheelDiscs != null && wIdx < wheelDiscs.Length ? wheelDiscs[wIdx] : null;
                SpriteNumberText awardSNT = wheelAwardNumbers != null && wIdx < wheelAwardNumbers.Length ? wheelAwardNumbers[wIdx] : null;

                if (disc != null)
                {
                    // Segment i placed at i*36 deg CW from top -> rotating Disc Z to +i*36 aligns segment i under top pointer
                    float targetAngle = spin.stopIndex * 36f;
                    float currentZ = disc.localEulerAngles.z;
                    float spinStartZ = currentZ - 180f;
                    float overshootZ = targetAngle - 1440f - 8f;
                    float finalZ = targetAngle - 1440f;

                    AudioManager.Instance?.PlayWheelSegmentTick();

                    Sequence wheelSeq = DOTween.Sequence();
                    wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, spinStartZ), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
                    wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, overshootZ), 1.65f, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
                    wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, finalZ), 0.15f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine));
                    yield return wheelSeq.WaitForCompletion();
                }

                AudioManager.Instance?.PlayReelStop();

                if (awardSNT != null)
                {
                    awardSNT.gameObject.SetActive(true);
                    awardSNT.SetValue(spin.awardValue);
                    awardSNT.transform.localScale = Vector3.one;
                    awardSNT.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 5, 0.5f);
                }

                runningTotal += spin.awardValue;

                yield return new WaitForSeconds(0.4f);
            }
        }

        // Part 2: Total Win popup + TAKE (closes ONLY on TAKE)
        bool takeClicked = false;
        if (uiManager != null)
        {
            uiManager.ShowUltraTotalWinPopup(result.totalAward, () => { takeClicked = true; });
            while (!takeClicked)
            {
                yield return null;
            }
        }

        // Cleanup & return to base game
        CleanupAll();
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        if (slotObject != null) slotObject.SetActive(true);

        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            if (gameManager != null && gameManager.lastResult != null)
            {
                uiManager.UpdateWinDisplay(gameManager.lastResult.winAmount);
            }
            uiManager.SetSpinButtonState(SpinButtonState.Spin);
            uiManager.SetSpinButtonInteractable(true);
        }

        IsActive = false;
        onComplete?.Invoke();
    }

    public void PopulateWheelStageAwards()
    {
        var uw = gameManager?.gameConfig?.piratesFeatures?.ultraWheel;
        double betPerLine = (gameManager != null && gameManager.currentBetAmount > 0) ? gameManager.currentBetAmount : 0.01;
        List<int>[] awardLists = new List<int>[]
        {
            uw?.wheel1Awards,
            uw?.wheel2Awards,
            uw?.wheel3Awards
        };

        for (int w = 0; w < 3; w++)
        {
            if (wheelDiscs == null || w >= wheelDiscs.Length || wheelDiscs[w] == null) continue;
            var list = awardLists[w];
            for (int s = 0; s < 10; s++)
            {
                var lbl = wheelDiscs[w].Find($"Seg_{s}")?.GetComponent<TMP_Text>();
                if (lbl == null) continue;
                if (list != null && s < list.Count)
                {
                    lbl.text = (list[s] * betPerLine).ToString("0.00", CultureInfo.InvariantCulture);
                }
                else
                {
                    lbl.text = "--";
                }
            }
        }
    }

    private IEnumerator SpinBonusReelRoutine(int col, System.Func<bool> isStopped)
    {
        while (!isStopped())
        {
            for (int row = 0; row < 3; row++)
            {
                var icon = cellIcons[col, row];
                var badge = cellBadges[col, row];
                if (badge != null) badge.gameObject.SetActive(false);
                if (icon != null && wheelIconSprites != null && wheelIconSprites.Length >= 3)
                {
                    int rnd = Random.Range(0, 3);
                    icon.sprite = wheelIconSprites[rnd];
                    icon.gameObject.SetActive(icon.sprite != null);
                    icon.transform.localScale = Vector3.one;
                }
            }
            yield return new WaitForSeconds(0.08f);
        }
    }

    private void SetLandedCell(int col, int row, int wheelType)
    {
        var icon = cellIcons[col, row];
        var badge = cellBadges[col, row];
        if (icon == null) return;

        if (wheelType >= 1 && wheelType <= 3)
        {
            int idx = wheelType - 1;
            icon.sprite = (wheelIconSprites != null && idx < wheelIconSprites.Length) ? wheelIconSprites[idx] : null;
            icon.gameObject.SetActive(icon.sprite != null);
            icon.transform.localScale = Vector3.zero;
            Sequence pop = DOTween.Sequence();
            pop.Append(icon.transform.DOScale(1.1f, 0.15f).SetEase(Ease.OutQuad));
            pop.Append(icon.transform.DOScale(1.0f, 0.10f).SetEase(Ease.InOutSine));
            activeTweens.Add(pop);

            if (badge != null)
            {
                badge.sprite = (wheelBadgeSprites != null && idx < wheelBadgeSprites.Length) ? wheelBadgeSprites[idx] : null;
                badge.gameObject.SetActive(badge.sprite != null);
            }
        }
        else
        {
            icon.gameObject.SetActive(false);
            if (badge != null) badge.gameObject.SetActive(false);
        }
    }

    private void ClearAllCells()
    {
        if (cellIcons == null) return;
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                if (cellIcons[c, r] != null)
                {
                    cellIcons[c, r].transform.DOKill();
                    cellIcons[c, r].transform.localScale = Vector3.one;
                    cellIcons[c, r].gameObject.SetActive(false);
                }
                if (cellBadges[c, r] != null) cellBadges[c, r].gameObject.SetActive(false);
            }
        }
    }

    private void CleanupAll()
    {
        pressPulseTween?.Kill();
        pressPulseTween = null;
        foreach (var tw in activeTweens) tw?.Kill();
        activeTweens.Clear();
        ClearAllCells();
    }

    private void EnsureCells()
    {
        if (cellIcons != null) return;
        cellIcons = new Image[5, 3];
        cellBadges = new Image[5, 3];
        if (cellsContainer == null) return;

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var cellT = cellsContainer.Find($"Cell_{c}_{r}");
                if (cellT == null) continue;
                cellIcons[c, r] = cellT.Find("Icon")?.GetComponent<Image>();
                cellBadges[c, r] = cellT.Find("Badge")?.GetComponent<Image>();
            }
        }
    }
}
