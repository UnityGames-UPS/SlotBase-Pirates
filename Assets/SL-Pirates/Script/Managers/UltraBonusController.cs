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

    [Header("Bonus Reels Screen (3 Zoomed Lanes)")]
    [SerializeField] private GameObject ultraBonusRoot;
    [SerializeField] private GameObject bonusReelsRoot;
    [SerializeField] private CanvasGroup bonusReelsGroup;
    [SerializeField] private RectTransform[] laneStrips = new RectTransform[3];
    [SerializeField] private RectTransform pressPanelRect;
    [SerializeField] private Sprite[] wheelIconSprites = new Sprite[3];   // 1..3 Ultra Slot Wheel
    [SerializeField] private Sprite[] wheelBadgeSprites = new Sprite[3];  // 1..3 Number badges
    [SerializeField] private Transform cellsContainer;

    private const int WheelSegmentCount = 22;
    private const float LaneIconSpacing = 340f;

    [Header("3-Wheel Stage (C2 Part 1)")]
    [SerializeField] private GameObject wheelStageRoot;
    [SerializeField] private CanvasGroup wheelStageGroup;
    [SerializeField] private RectTransform[] wheelDiscs = new RectTransform[3];
    [SerializeField] private SpriteNumberText[] wheelAwardNumbers = new SpriteNumberText[3];
    [Tooltip("TMP text with a number sprite asset. When assigned it is used instead of the old SpriteNumberText above.")]
    [SerializeField] private TMP_Text[] wheelAwardTMP = new TMP_Text[3];

    private Image[,] laneSlotIcons;
    private Image[,] laneSlotBadges;
    private bool startPressed;
    private Tween pressPulseTween;
    private readonly List<Tween> activeTweens = new List<Tween>();

    public bool IsActive { get; private set; }
    public bool IsWaitingForPlayerInput { get; private set; }

    public IEnumerator PlayUltraBonus(UltraWheelResult result, System.Action onComplete)
    {
        if (result == null || !result.isTriggered)
        {
            onComplete?.Invoke();
            yield break;
        }

        IsActive = true;
        EnsureCells();
        AudioManager.Instance?.EnterBonusMusic();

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
            AudioManager.Instance?.PlayUltraTransition();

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

        // Bonus reels screen (3 zoomed lanes)
        if (slotObject != null) slotObject.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(true);
        if (cellsContainer != null) cellsContainer.gameObject.SetActive(false);
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(true);
        if (bonusReelsGroup != null)
        {
            bonusReelsGroup.gameObject.SetActive(true);
            bonusReelsGroup.alpha = 1f;
        }
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        ClearAllLanes();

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

        IsWaitingForPlayerInput = true;
        while (!startPressed)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                OnStartPressed();
            }
            yield return null;
        }
        IsWaitingForPlayerInput = false;

        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.SetSpinButtonInteractable(false);
            uiManager.CloseUltraPressButtonPopup();
        }

        // Spin 3 lanes vertically and stop staggered 0.3s
        AudioManager.Instance?.PlayUltraBonusReelsSpin();
        bool[] laneStopped = new bool[3];
        Coroutine[] spinCoroutines = new Coroutine[3];
        for (int lane = 0; lane < 3; lane++)
        {
            int l = lane;
            spinCoroutines[lane] = StartCoroutine(SpinBonusLaneRoutine(l, () => laneStopped[l]));
        }

        yield return new WaitForSeconds(0.9f);

        for (int lane = 0; lane < 3; lane++)
        {
            if (lane > 0) yield return new WaitForSeconds(0.3f);
            laneStopped[lane] = true;
            if (spinCoroutines[lane] != null) StopCoroutine(spinCoroutines[lane]);

            int wheelType = (result.bonusReels != null && lane < result.bonusReels.Count) ? result.bonusReels[lane] : 0;
            SetLandedLane(lane, wheelType);
            AudioManager.Instance?.PlayReelStop();
        }
        AudioManager.Instance?.StopUltraBonusReelsSpin();

        yield return new WaitForSeconds(1.0f);
        yield return StartCoroutine(OnBonusReelsComplete(result, onComplete));
    }

    public void OnStartPressed()
    {
        if (!IsActive || startPressed) return;
        AudioManager.Instance?.PlayButton();
        startPressed = true;
    }

    private IEnumerator OnBonusReelsComplete(UltraWheelResult result, System.Action onComplete)
    {
        // Hide slot/Ultra frame & bonus reels -> show WheelStage over game background
        if (bonusReelsGroup != null)
        {
            yield return bonusReelsGroup.DOFade(0f, 0.25f).WaitForCompletion();
            bonusReelsGroup.gameObject.SetActive(false);
        }
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(false);
        if (cellsContainer != null) cellsContainer.gameObject.SetActive(false);

        if (uiManager != null)
        {
            uiManager.SetSpinButtonState(SpinButtonState.Start);
            uiManager.SetSpinButtonInteractable(false);
            uiManager.UpdateWinDisplay(0);
        }

        PopulateWheelStageAwards();

        if (wheelStageRoot != null)
        {
            wheelStageRoot.SetActive(true);
            for (int i = 0; i < 3; i++)
            {
                if (wheelDiscs[i] != null) wheelDiscs[i].localRotation = Quaternion.identity;
                if (wheelAwardNumbers[i] != null) wheelAwardNumbers[i].gameObject.SetActive(false);
                if (wheelAwardTMP != null && i < wheelAwardTMP.Length && wheelAwardTMP[i] != null) wheelAwardTMP[i].gameObject.SetActive(false);
            }
            if (wheelStageGroup != null)
            {
                wheelStageGroup.alpha = 0f;
                yield return wheelStageGroup.DOFade(1f, 0.25f).WaitForCompletion();
            }
        }

        int[] plateValues = new int[3];
        var uw = gameManager?.gameConfig?.piratesFeatures?.ultraWheel;
        List<int>[] awardLists = new List<int>[] { uw?.wheel1Awards, uw?.wheel2Awards, uw?.wheel3Awards };

        // Dim wheels that are not in this round's activeWheels; full colour for the ones that spin
        for (int wi = 0; wi < 3; wi++)
        {
            bool spinsThisRound = false;
            if (result.wheelSpins != null)
                foreach (var s in result.wheelSpins) if (s != null && s.wheelId - 1 == wi) { spinsThisRound = true; break; }
            RectTransform d = (wheelDiscs != null && wi < wheelDiscs.Length) ? wheelDiscs[wi] : null;
            if (d == null) continue;
            var view = d.GetComponentInParent<UltraWheelView>();
            Transform wheelRoot = view != null ? view.transform : d.parent;
            if (wheelRoot == null) continue;
            float c = spinsThisRound ? 1f : 0.6f;
            foreach (var g in wheelRoot.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
            {
                if (g is TMPro.TMP_Text) continue;
                g.color = new Color(c, c, c, g.color.a);
            }
        }

        if (result.wheelSpins != null)
        {
            foreach (var spin in result.wheelSpins)
            {
                if (spin == null) continue;
                int wIdx = Mathf.Clamp(spin.wheelId - 1, 0, 2);
                RectTransform disc = wheelDiscs != null && wIdx < wheelDiscs.Length ? wheelDiscs[wIdx] : null;
                SpriteNumberText awardSNT = wheelAwardNumbers != null && wIdx < wheelAwardNumbers.Length ? wheelAwardNumbers[wIdx] : null;
                TMP_Text awardTMP = wheelAwardTMP != null && wIdx < wheelAwardTMP.Length ? wheelAwardTMP[wIdx] : null;

                var list = awardLists[wIdx];
                if (list != null && list.Count > 0)
                {
                    int sIdx = ((spin.stopIndex % list.Count) + list.Count) % list.Count;
                    plateValues[wIdx] += list[sIdx];
                }

                if (disc != null)
                {
                    var wheelView = disc.GetComponentInParent<UltraWheelView>();
                    if (wheelView != null)
                    {
                        wheelView.ApplyCyclicAwards(list, spin.stopIndex);
                        yield return StartCoroutine(wheelView.SpinFullTurns(2.0f));
                    }
                    else
                    {
                        yield return StartCoroutine(RotateWheelToStop(disc, spin.stopIndex, WheelSegmentCount, 2.0f));
                    }
                }

                AudioManager.Instance?.PlayWheelStop();

                if (awardTMP != null)
                {
                    awardTMP.gameObject.SetActive(true);
                    SpriteFontNumber.Set(awardTMP, spin.awardValue);
                    awardTMP.transform.DOKill();
                    awardTMP.transform.localScale = Vector3.one;
                    awardTMP.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 5, 0.5f);
                }
                else if (awardSNT != null)
                {
                    awardSNT.gameObject.SetActive(true);
                    awardSNT.SetValue(spin.awardValue);
                    awardSNT.transform.localScale = Vector3.one;
                    awardSNT.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 5, 0.5f);
                }

                yield return new WaitForSeconds(0.4f);
            }
        }

        // Part 2: Total Win Summary (wheels stay visible behind) + TAKE
        bool takeClicked = false;
        if (uiManager != null)
        {
            IsWaitingForPlayerInput = true;
            uiManager.OnUltraTakeClosingStarted = () =>
            {
                if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
                if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
                if (slotObject != null) slotObject.SetActive(true);
            };
            uiManager.ShowUltraTotalWinPopup(result.totalAward, () => { takeClicked = true; }, plateValues);
            while (!takeClicked)
            {
                yield return null;
            }
            IsWaitingForPlayerInput = false;
        }

        // Cleanup & return to base game
        CleanupAll();
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        if (slotObject != null) slotObject.SetActive(true);

        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.OnUltraTakeClosingStarted = null;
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

    private IEnumerator RotateWheelToStop(RectTransform disc, int stopIndex, int segmentCount, float duration)
    {
        if (disc == null) yield break;

        float stepAngle = 360f / Mathf.Max(1, segmentCount);
        float targetAngle = stopIndex * stepAngle;
        float currentZ = disc.localEulerAngles.z;
        float spinStartZ = currentZ - 180f;
        float overshootZ = targetAngle - 1440f - 8f;
        float finalZ = targetAngle - 1440f;
        float mainDur = Mathf.Max(0.4f, duration - 0.35f);

        AudioManager.Instance?.PlayWheelRotating();

        Sequence wheelSeq = DOTween.Sequence();
        wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, spinStartZ), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
        wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, overshootZ), mainDur, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
        wheelSeq.Append(disc.DORotate(new Vector3(0f, 0f, finalZ), 0.15f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine));
        yield return wheelSeq.WaitForCompletion();
        AudioManager.Instance?.StopWheelRotating();
    }

    public void PopulateWheelStageAwards()
    {
        var uw = gameManager?.gameConfig?.piratesFeatures?.ultraWheel;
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
            var wheelView = wheelDiscs[w].GetComponentInParent<UltraWheelView>();
            if (wheelView != null)
            {
                wheelView.ApplyCyclicAwards(list, 0);
                continue;
            }
            for (int s = 0; s < WheelSegmentCount; s++)
            {
                var lbl = wheelDiscs[w].Find($"Seg_{s}")?.GetComponent<TMP_Text>();
                if (lbl == null) continue;
                if (list != null && list.Count > 0)
                {
                    lbl.text = list[s % list.Count].ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    lbl.text = "--";
                }
            }
        }
    }

    private IEnumerator SpinBonusLaneRoutine(int lane, System.Func<bool> isStopped)
    {
        RectTransform strip = (laneStrips != null && lane < laneStrips.Length) ? laneStrips[lane] : null;
        float scrollY = 0f;
        float speed = 2200f;
        while (!isStopped())
        {
            if (strip != null)
            {
                scrollY -= speed * Time.deltaTime;
                if (scrollY <= -LaneIconSpacing)
                {
                    scrollY += LaneIconSpacing;
                }
                strip.anchoredPosition = new Vector2(0f, scrollY);
            }
            for (int slot = 0; slot < 3; slot++)
            {
                SetLaneSlotVisual(lane, slot, Random.Range(1, 4), animated: false);
            }
            yield return null;
        }
    }

    private void SetLandedLane(int lane, int wheelType)
    {
        RectTransform strip = (laneStrips != null && lane < laneStrips.Length) ? laneStrips[lane] : null;
        if (strip != null)
        {
            strip.DOKill();
            strip.anchoredPosition = new Vector2(0f, 60f);
            strip.DOAnchorPosY(20f, 0.18f).SetEase(Ease.OutBack);
        }

        if (wheelType >= 1 && wheelType <= 3)
        {
            SetLaneSlotVisual(lane, 0, ((wheelType) % 3) + 1, animated: false);
            SetLaneSlotVisual(lane, 1, wheelType, animated: true);
            SetLaneSlotVisual(lane, 2, ((wheelType + 1) % 3) + 1, animated: false);
        }
        else
        {
            for (int slot = 0; slot < 3; slot++) SetLaneSlotVisual(lane, slot, 0, animated: false);
        }
    }

    private void SetLaneSlotVisual(int lane, int slot, int wheelType, bool animated)
    {
        if (laneSlotIcons == null || lane < 0 || lane >= 3 || slot < 0 || slot >= 3) return;
        var icon = laneSlotIcons[lane, slot];
        var badge = laneSlotBadges[lane, slot];
        if (icon == null) return;

        if (wheelType >= 1 && wheelType <= 3)
        {
            int idx = wheelType - 1;
            icon.sprite = (wheelIconSprites != null && idx < wheelIconSprites.Length) ? wheelIconSprites[idx] : null;
            icon.gameObject.SetActive(icon.sprite != null);
            if (animated)
            {
                icon.transform.DOKill();
                icon.transform.localScale = Vector3.one * 0.85f;
                icon.transform.DOScale(1.0f, 0.18f).SetEase(Ease.OutBack);
            }
            else
            {
                icon.transform.localScale = Vector3.one;
            }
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

    private void ClearAllLanes()
    {
        if (laneSlotIcons == null) return;
        for (int l = 0; l < 3; l++)
        {
            if (laneStrips != null && l < laneStrips.Length && laneStrips[l] != null)
            {
                laneStrips[l].DOKill();
                laneStrips[l].anchoredPosition = new Vector2(0f, 20f);
            }
            for (int s = 0; s < 3; s++)
            {
                if (laneSlotIcons[l, s] != null)
                {
                    laneSlotIcons[l, s].transform.DOKill();
                    laneSlotIcons[l, s].transform.localScale = Vector3.one;
                    laneSlotIcons[l, s].gameObject.SetActive(false);
                }
                if (laneSlotBadges[l, s] != null) laneSlotBadges[l, s].gameObject.SetActive(false);
            }
        }
    }

    public void ForceStop()
    {
        StopAllCoroutines();
        CleanupAll();
        if (ultraTransitionRoot != null) ultraTransitionRoot.SetActive(false);
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(false);
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        if (slotObject != null) slotObject.SetActive(true);
        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.OnUltraTakeClosingStarted = null;
        }
        IsWaitingForPlayerInput = false;
        IsActive = false;
    }

    private void CleanupAll()
    {
        IsWaitingForPlayerInput = false;
        AudioManager.Instance?.StopUltraTransition();
        AudioManager.Instance?.StopPressButtonPopup();
        AudioManager.Instance?.StopUltraBonusReelsSpin();
        AudioManager.Instance?.StopWheelRotating();
        AudioManager.Instance?.StopWinCountUp();
        AudioManager.Instance?.ExitBonusMusic();
        pressPulseTween?.Kill();
        pressPulseTween = null;
        foreach (var tw in activeTweens) tw?.Kill();
        activeTweens.Clear();
        ClearAllLanes();
    }

    private void OnDestroy()
    {
        CleanupAll();
    }

    private void EnsureCells()
    {
        if (laneSlotIcons != null) return;
        laneSlotIcons = new Image[3, 3];
        laneSlotBadges = new Image[3, 3];
        if (laneStrips == null) return;

        for (int l = 0; l < 3; l++)
        {
            if (laneStrips[l] == null) continue;
            for (int s = 0; s < 3; s++)
            {
                var slotT = laneStrips[l].Find($"Slot_{s}");
                if (slotT == null) continue;
                laneSlotIcons[l, s] = slotT.GetComponent<Image>();
                laneSlotBadges[l, s] = slotT.Find("Badge")?.GetComponent<Image>();
            }
        }
    }
}
