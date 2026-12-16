using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UltraBonusController : MonoBehaviour
{
    // One lane of the 3-lane bonus reels: Slot_0 (above), Slot_1 (center), Slot_2 (below) — UltraLaneSlot prefab instances.
    [System.Serializable]
    public class UltraLane
    {
        public UltraLaneSlot[] slots = new UltraLaneSlot[3];
    }
    // The 22 segment labels of one Ultra wheel disc (Seg_0..Seg_21), assigned in the Inspector.
    [System.Serializable]
    public class UltraWheelLabels
    {
        public TMP_Text[] labels = new TMP_Text[22];
    }

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private GameObject slotObject;
    [Tooltip("The base reels inside SlotObject (SlotHolder). Hidden while the bonus lanes are shown in the same frame.")]
    [SerializeField] private GameObject baseReelsRoot;
    [Tooltip("The 3 bonus lanes inside SlotObject's frame (BonusLanesPanel). One frame for both: never a copy.")]
    [SerializeField] private GameObject bonusLanesPanel;
    [SerializeField] private SlotView slotView;

    [Header("Trigger Highlight (before transition)")]
    [Tooltip("Seconds the Ultra Wheel symbols stay highlighted (win box, dim, particle) before the transition starts.")]
    [SerializeField] private float triggerHighlightHold = 3f;
    private readonly List<ScatterWheelCell> highlightCells = new List<ScatterWheelCell>();
    private readonly List<int> highlightFlat = new List<int>(); // Ultra trigger cells (flat) of the current highlight
    private bool highlightKeepsScatter;
    private bool highlightActive;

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

    [Tooltip("Lane 0..2: its three UltraLaneSlot instances. Slot visuals (sprites, spin, particle) live on the UltraLaneSlot prefab.")]
    [SerializeField] private UltraLane[] lanes = new UltraLane[3];

    [Header("Bonus Lanes Layout & Motion")]
    [Tooltip("Distance between Slot_0 / Slot_1 / Slot_2 centers. Bigger = less of the top/bottom neighbour icons peeks in. Right-click the component > Apply Lane Layout to preview.")]
    [SerializeField] private float laneIconSpacing = 450f;
    [Tooltip("Strip Y where the center slot sits exactly in the middle of the lane.")]
    [SerializeField] private float laneLandY = 0f;
    [Tooltip("How far above laneLandY the strip starts its landing bounce.")]
    [SerializeField] private float laneLandBounce = 40f;
    [SerializeField] private float laneLandDuration = 0.18f;
    [SerializeField] private float laneScrollSpeed = 2200f;
    [Tooltip("Lane spin: seconds every lane spins before the first one starts landing.")]
    [SerializeField] private float laneSpinMinTime = 1.2f;
    [Tooltip("Lane spin: seconds between one lane landing and the next one starting to land.")]
    [SerializeField] private float laneStopStagger = 0.35f;
    [Tooltip("Lane spin: chance (0-1) that a passing slot is empty, like the reference strip.")]
    [Range(0f, 1f)] [SerializeField] private float laneBlankChance = 0.3f;

    [Header("Bonus Reels Exit (frame slides down before the wheels)")]
    [Tooltip("Seconds the landed wheels stay in the lanes before the frame starts sliding down.")]
    [SerializeField] private float reelsExitClearHold = 0.5f;
    [Tooltip("How far down (UI units) the BonusReels frame slides. Must be enough to leave the screen.")]
    [SerializeField] private float reelsExitDistance = 1300f;
    [SerializeField] private float reelsExitDuration = 1.0f;

    [Header("Total Win Popup")]
    [Tooltip("Seconds after the Total Win popup opens before the base reels come back behind it (TAKE stays on the popup).")]
    [SerializeField] private float returnToReelsDelay = 1.0f;
    [SerializeField] private Ease reelsExitEase = Ease.InOutSine;

    [Header("Wheel Stage Enter / Exit (like the reference)")]
    [Tooltip("Seconds of plain background between the bonus reels leaving and the wheel stage coming in.")]
    [SerializeField] private float stageGapHold = 0.3f;
    [Tooltip("Character on the wheel stage. Rises together with the wheels.")]
    [SerializeField] private RectTransform stageCharacter;
    [Tooltip("The wheels (Wheel_1..3). They rise from below together with the character.")]
    [SerializeField] private RectTransform[] stageWheels = new RectTransform[3];
    [SerializeField] private float wheelsEnterOffsetY = -1300f;
    [SerializeField] private float wheelsEnterDuration = 0.6f;
    [SerializeField] private Ease wheelsEnterEase = Ease.OutBack;
    [Tooltip("How far down the whole wheel stage slides when it leaves. Must be enough to leave the screen.")]
    [SerializeField] private float stageExitDistance = 1700f;
    [SerializeField] private float stageExitDuration = 1.5f;
    [SerializeField] private Ease stageExitEase = Ease.InOutSine;
    [Tooltip("Seconds of plain background between the wheel stage leaving and the base reels coming up.")]
    [SerializeField] private float returnGapHold = 0.4f;
    [SerializeField] private float slotEnterDuration = 0.6f;
    [SerializeField] private Ease slotEnterEase = Ease.Linear;
    private bool reelsRestCached;
    private Vector2 reelsRestPos;


    private const int WheelSegmentCount = 22;

    [Header("3-Wheel Stage (C2 Part 1)")]
    [SerializeField] private GameObject wheelStageRoot;
    [SerializeField] private CanvasGroup wheelStageGroup;
    [SerializeField] private RectTransform[] wheelDiscs = new RectTransform[3];
    [Tooltip("Wheel 0..2: Award1Text..3Text. Not used for display any more; the code only keeps them off.")]
    [SerializeField] private TMP_Text[] wheelAwardTMP = new TMP_Text[3];
    [Tooltip("Wheel 0..2: its 22 segment labels (Disc/Seg_0..Seg_21). Assigned in the Inspector.")]
    [SerializeField] private UltraWheelLabels[] wheelSegLabels = new UltraWheelLabels[3];
    [Tooltip("Wheel 0..2: particle effect drawn on top of the wheel. Off by default; turns on only when that wheel has spun and stopped on its result.")]
    [SerializeField] private ImageAnimation[] wheelParticles = new ImageAnimation[3];

    private bool warnedMissingRefs;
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
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 6B - UltraBonusController.PlayUltraBonus (totalAward={result.totalAward:0.00})");
#endif
        EnsureCells();
        AudioManager.Instance?.PlayUltraTransition();

        yield return ShowTriggerHighlight(result.triggerPositions);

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

        // Bonus reels screen: the same slot frame, its base reels swapped for the 3 bonus lanes.
        if (slotObject != null) slotObject.SetActive(true);
        ShowBonusLanesInFrame(true);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(true);
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(false);
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        LayoutLanes();
        ClearAllLanes();
        // Like the reference: the lanes already show wheel icons while waiting for START (never blank).
        for (int l = 0; l < 3; l++) FillLaneRandom(l);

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
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 6B - UltraBonusController Waiting START (Lanes)");
#endif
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

        // Spin the 3 lanes; after laneSpinMinTime they land one by one (laneStopStagger apart), like the reference.
        AudioManager.Instance?.PlayUltraBonusReelsSpin();
        bool[] stopRequested = new bool[3];
        bool[] landed = new bool[3];
        for (int lane = 0; lane < 3; lane++)
        {
            int l = lane;
            int wheelType = (result.bonusReels != null && l < result.bonusReels.Count) ? result.bonusReels[l] : 0;
            StartCoroutine(SpinBonusLaneRoutine(l, wheelType, () => stopRequested[l], () => { landed[l] = true; }));
        }

        yield return new WaitForSeconds(laneSpinMinTime);

        for (int lane = 0; lane < 3; lane++)
        {
            stopRequested[lane] = true;
            while (!landed[lane]) yield return null;
            if (lane < 2 && laneStopStagger > 0f) yield return new WaitForSeconds(laneStopStagger);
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
        // Like the reference: the landed wheels stay in the lanes, then the slot frame itself (with the lanes) slides down off screen.
        if (reelsExitClearHold > 0f) yield return new WaitForSeconds(reelsExitClearHold);
        if (slotObject != null)
        {
            CacheReturnRestPositions();
            KillReturnSlides();
            var soRt = (RectTransform)slotObject.transform;
            var down = soRt.DOAnchorPosY(slotObjectRestPos.y - reelsExitDistance, reelsExitDuration).SetEase(reelsExitEase);
            returnTweens.Add(down);
            yield return down.WaitForCompletion();
            returnTweens.Clear();

            // Matching hide, done while off screen: frame hidden, lanes emptied, base reels back inside it, frame back in place.
            slotObject.SetActive(false);
            ShowBonusLanesInFrame(false);
            ClearAllLanes();
            soRt.anchoredPosition = slotObjectRestPos;
        }
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(false);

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

                if (wheelAwardTMP != null && i < wheelAwardTMP.Length && wheelAwardTMP[i] != null) wheelAwardTMP[i].gameObject.SetActive(false);
                SetWheelParticle(i, false);
            }
            // Like the reference: short empty background, then the character and the wheels rise from below.
            yield return StageEnterSlide();
        }

        startPressed = false;
        if (uiManager != null)
        {
            uiManager.SetSpinButtonState(SpinButtonState.Start);
            uiManager.SetSpinButtonInteractable(true);
            uiManager.OnUltraStartPressed = OnStartPressed;
        }

        IsWaitingForPlayerInput = true;
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 6B - UltraBonusController.OnBonusReelsComplete Waiting START (WheelStage)");
#endif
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
        }

        int[] plateValues = new int[3];
        var uw = gameManager?.gameConfig?.piratesFeatures?.ultraWheel;
        List<int>[] awardLists = new List<int>[] { uw?.wheel1Awards, uw?.wheel2Awards, uw?.wheel3Awards };

        // Like the reference: all 3 wheels keep their full colour, even the ones that don't spin this round.

        if (result.wheelSpins != null)
        {
            foreach (var spin in result.wheelSpins)
            {
                if (spin == null) continue;
                int wIdx = Mathf.Clamp(spin.wheelId - 1, 0, 2);
                RectTransform disc = wheelDiscs != null && wIdx < wheelDiscs.Length ? wheelDiscs[wIdx] : null;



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




                // This wheel ran and selected its result: its particle comes on (wheels that don't run stay off).
                SetWheelParticle(wIdx, true);

                yield return new WaitForSeconds(0.4f);
            }
        }

        // Part 2: Total Win Summary (wheels stay visible behind) + TAKE
        bool takeClicked = false;
        if (uiManager != null)
        {
            IsWaitingForPlayerInput = true;
            // Like the reference: the base reels come back BEHIND the open Total Win popup; TAKE then just closes the popup.
            // Same kind of move as entering the wheels: the wheel stage slides DOWN off screen, then the base reels slide UP into place.
            bool returnStarted = false;
            bool returnFinished = false;
            System.Action finishReturnNow = () =>
            {
                if (returnFinished) return;
                returnFinished = true;
                returnStarted = true;
                if (returnSlideCo != null) { StopCoroutine(returnSlideCo); returnSlideCo = null; }
                KillReturnSlides();
                if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
                if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
                ResetReturnSlidePositions();
                ClearTriggerHighlight();
                ShowBonusLanesInFrame(false);
                if (slotObject != null) slotObject.SetActive(true);
            };
            uiManager.OnUltraTakeClosingStarted = finishReturnNow; // safety: TAKE pressed before/while the slide runs -> snap to the end state
#if UNITY_EDITOR
            Debug.Log($"[FLOW] Step 6B - UltraBonusController -> ShowUltraTotalWinPopup ({result.totalAward:0.00})");
#endif
            uiManager.ShowUltraTotalWinPopup(result.totalAward, () => { takeClicked = true; }, plateValues);
            // Like the reference: TAKE works only after the base reels have landed (an early TAKE would snap the slide).
            uiManager.SetSpinButtonInteractable(false);
            float waited = 0f;
            while (!takeClicked)
            {
                waited += Time.deltaTime;
                if (!returnStarted && waited >= returnToReelsDelay)
                {
                    returnStarted = true;
                    returnSlideCo = StartCoroutine(ReturnToReelsSlide(() =>
                    {
                        finishReturnNow();
                        uiManager.SetSpinButtonInteractable(true);
                    }));
                }
                yield return null;
            }
            IsWaitingForPlayerInput = false;
        }

        // Cleanup & return to base game
        CleanupAll();
        ClearTriggerHighlight();
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        ShowBonusLanesInFrame(false);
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
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 6B Done - UltraBonusController.OnBonusReelsComplete -> onComplete");
#endif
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

        // Drive one unwrapped angle (DORotate + FastBeyond360 reads the wrapped start angle and adds extra turns at the end).
        float angle = currentZ;
        System.Action<float> apply = a => { angle = a; disc.localEulerAngles = new Vector3(0f, 0f, a); };
        Sequence wheelSeq = DOTween.Sequence();
        wheelSeq.Append(DOTween.To(() => angle, x => apply(x), spinStartZ, 0.2f).SetEase(Ease.InQuad));
        wheelSeq.Append(DOTween.To(() => angle, x => apply(x), overshootZ, mainDur).SetEase(Ease.OutCubic));
        wheelSeq.Append(DOTween.To(() => angle, x => apply(x), finalZ, 0.15f).SetEase(Ease.InOutSine));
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
            var wheelView = wheelDiscs[w].GetComponentInParent<UltraWheelView>(true); // stage may still be hidden here
            if (wheelView != null)
            {
                wheelView.ApplyCyclicAwards(list, 0);
                continue;
            }
            var segs = (wheelSegLabels != null && w < wheelSegLabels.Length && wheelSegLabels[w] != null) ? wheelSegLabels[w].labels : null;
            if (segs == null) { WarnMissingRefs($"wheelSegLabels[{w}]"); continue; }
            for (int s = 0; s < WheelSegmentCount && s < segs.Length; s++)
            {
                var lbl = segs[s];
                if (lbl == null) { WarnMissingRefs($"wheelSegLabels[{w}].labels[{s}]"); continue; }
                if (list != null && list.Count > 0)
                {
                    lbl.text = list[s % list.Count].ToString(CultureInfo.InvariantCulture);
                }
                else
                {
                    lbl.text = "0";
                }
            }
        }
    }

    // ---------------- Bonus lanes ----------------
    // Layout: Slot_0 above, Slot_1 center, Slot_2 below, laneIconSpacing apart. The lane's RectMask2D clips
    // Slot_0/Slot_2 so only their edges peek in. Each slot is an UltraLaneSlot prefab that handles its own visuals;
    // this controller only decides what each slot shows and moves the strips.

    [ContextMenu("Apply Lane Layout")]
    private void LayoutLanes()
    {
        if (lanes == null) return;
        for (int l = 0; l < lanes.Length && l < 3; l++)
        {
            int n = LaneSlotCount(l), center = LaneCenter(l);
            for (int s = 0; s < n; s++)
            {
                var slot = Slot(l, s);
                if (slot == null) continue;
                var slotRt = (RectTransform)slot.transform;
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RecordObject(slotRt, "Apply Lane Layout");
#endif
                // slots[] is top -> bottom; the middle one sits in the lane centre.
                slotRt.anchoredPosition = new Vector2(0f, (center - s) * laneIconSpacing);
            }
            if (laneStrips != null && l < laneStrips.Length && laneStrips[l] != null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RecordObject(laneStrips[l], "Apply Lane Layout");
#endif
                laneStrips[l].anchoredPosition = new Vector2(0f, laneLandY);
            }
        }
    }

    // ---- Lane content: what each slot of a lane shows (0 = empty, 1..3 = wheel type), top -> bottom ----
    private int[][] laneContent;

    private int LaneSlotCount(int lane)
    {
        return (lanes != null && lane >= 0 && lane < lanes.Length && lanes[lane] != null && lanes[lane].slots != null)
            ? lanes[lane].slots.Length : 0;
    }

    private int LaneCenter(int lane) { return LaneSlotCount(lane) / 2; }

    private int RandomLaneContent() { return Random.value < laneBlankChance ? 0 : Random.Range(1, 4); }

    private void EnsureLaneContent(int lane)
    {
        if (laneContent == null || laneContent.Length != 3) laneContent = new int[3][];
        int n = LaneSlotCount(lane);
        if (laneContent[lane] == null || laneContent[lane].Length != n) laneContent[lane] = new int[n];
    }

    private void ApplyLaneContent(int lane)
    {
        var c = laneContent[lane];
        for (int s = 0; s < c.Length; s++)
        {
            var slot = Slot(lane, s);
            if (slot == null) continue;
            slot.StopSpin();
            if (c[s] >= 1 && c[s] <= 3) slot.ShowWheel(c[s], pop: false);
            else slot.ShowEmpty();
        }
    }

    // Like a real reel: everything moves down one place and a new icon (or a gap) comes in at the top.
    private void ShiftLaneDown(int lane, int incoming)
    {
        var c = laneContent[lane];
        for (int s = c.Length - 1; s > 0; s--) c[s] = c[s - 1];
        if (c.Length > 0) c[0] = incoming;
        ApplyLaneContent(lane);
    }

    private void FillLaneRandom(int lane)
    {
        EnsureLaneContent(lane);
        var c = laneContent[lane];
        int center = LaneCenter(lane);
        // The waiting lanes always show a wheel in the middle (never blank), like the reference.
        for (int s = 0; s < c.Length; s++) c[s] = s == center ? Random.Range(1, 4) : RandomLaneContent();
        ApplyLaneContent(lane);
    }

    // One lane: scrolls down at a constant speed. Once told to stop, the result enters at the (hidden) top,
    // scrolls into view like any other icon and glides into the middle with a small overshoot.
    private IEnumerator SpinBonusLaneRoutine(int lane, int resultType, System.Func<bool> stopRequested, System.Action onLanded)
    {
        RectTransform strip = (laneStrips != null && lane < laneStrips.Length) ? laneStrips[lane] : null;
        EnsureLaneContent(lane);
        int center = LaneCenter(lane);
        int wrapsLeft = -1; // -1 = result not placed yet; 0 = result is one place above the middle
        float scrollY = laneLandY;
        if (strip != null)
        {
            strip.DOKill();
            strip.anchoredPosition = new Vector2(0f, scrollY);
        }

        while (true)
        {
            scrollY -= laneScrollSpeed * Time.deltaTime;
            if (scrollY <= laneLandY - laneIconSpacing)
            {
                scrollY += laneIconSpacing;
                if (wrapsLeft < 0 && stopRequested())
                {
                    ShiftLaneDown(lane, resultType);
                    wrapsLeft = Mathf.Max(0, center - 1);
                }
                else
                {
                    ShiftLaneDown(lane, RandomLaneContent());
                    if (wrapsLeft > 0) wrapsLeft--;
                }
                if (wrapsLeft == 0)
                {
                    if (strip != null) strip.anchoredPosition = new Vector2(0f, scrollY);
                    break;
                }
            }
            if (strip != null) strip.anchoredPosition = new Vector2(0f, scrollY);
            yield return null;
        }

        // Last place: glide down with a soft overshoot, then settle (content moves down, strip back to rest).
        if (strip != null)
        {
            float y = scrollY;
            var glide = DOTween.To(() => y, v => { y = v; strip.anchoredPosition = new Vector2(0f, v); },
                    laneLandY - laneIconSpacing, Mathf.Max(0.05f, laneLandDuration))
                .SetEase(Ease.OutBack, Mathf.Max(0.5f, laneLandBounce / 25f))
                .SetTarget(strip);
            yield return glide.WaitForCompletion();
            strip.anchoredPosition = new Vector2(0f, laneLandY);
        }
        ShiftLaneDown(lane, RandomLaneContent());

        var centerSlot = Slot(lane, center);
        if (centerSlot != null && resultType >= 1 && resultType <= 3)
        {
            centerSlot.ShowWheel(resultType, pop: true);
            centerSlot.StartSpin();
        }
        AudioManager.Instance?.PlayReelStop();
        onLanded?.Invoke();
    }

    private void ClearAllLanes()
    {
        for (int l = 0; l < 3; l++)
        {
            if (laneStrips != null && l < laneStrips.Length && laneStrips[l] != null)
            {
                laneStrips[l].DOKill();
                laneStrips[l].anchoredPosition = new Vector2(0f, laneLandY);
            }
            for (int s = 0; s < LaneSlotCount(l); s++)
            {
                // '?.' skips Unity's destroyed-object check (e.g. disconnect while Play mode stops), so test with != null.
                var slot = Slot(l, s);
                if (slot != null) slot.ResetSlot();
            }
        }
    }
    // ---- Wheel stage -> base reels (matching the reels -> wheels exit) ----
    private bool returnRestCached;
    private Coroutine returnSlideCo;
    private Vector2 wheelStageRestPos;
    private Vector2 slotObjectRestPos;
    private Vector2 characterRestPos;
    private readonly Vector2[] wheelsRestPos = new Vector2[3];
    private readonly List<Tween> returnTweens = new List<Tween>();

    // Read fresh at the start of each slide (everything is resting then). Not cached once: OCController moves
    // WheelStage and the character for portrait/landscape, so an old value would put them in the wrong place.
    private void CacheReturnRestPositions()
    {
        if (wheelStageRoot != null) wheelStageRestPos = ((RectTransform)wheelStageRoot.transform).anchoredPosition;
        if (slotObject != null) slotObjectRestPos = ((RectTransform)slotObject.transform).anchoredPosition;
        if (stageCharacter != null) characterRestPos = stageCharacter.anchoredPosition;
        for (int i = 0; i < stageWheels.Length && i < wheelsRestPos.Length; i++)
            if (stageWheels[i] != null) wheelsRestPos[i] = stageWheels[i].anchoredPosition;
        returnRestCached = true;
    }

    private IEnumerator ReturnToReelsSlide(System.Action onDone)
    {
        CacheReturnRestPositions();
        KillReturnSlides();

        // 1. Wheel stage slides down and away.
        if (wheelStageRoot != null && wheelStageRoot.activeInHierarchy)
        {
            var ws = (RectTransform)wheelStageRoot.transform;
            AudioManager.Instance?.PlaySpinStart(); // whoosh as the wheels leave
            AudioManager.Instance?.PlayWheelToNormal();
            var down = ws.DOAnchorPosY(wheelStageRestPos.y - stageExitDistance, stageExitDuration).SetEase(stageExitEase);
            returnTweens.Add(down);
            yield return down.WaitForCompletion();
        }
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        ClearTriggerHighlight();
        if (returnGapHold > 0f) yield return new WaitForSeconds(returnGapHold);

        // 2. Base reels come up from below into their place, with the main game music fading back in.
        AudioManager.Instance?.ExitBonusMusic();
        AudioManager.Instance?.PlayUltraReturnWin();
        if (slotObject != null)
        {
            var so = (RectTransform)slotObject.transform;
            so.anchoredPosition = new Vector2(slotObjectRestPos.x, slotObjectRestPos.y - reelsExitDistance);
            slotObject.SetActive(true);
            var up = so.DOAnchorPosY(slotObjectRestPos.y, slotEnterDuration).SetEase(slotEnterEase);
            returnTweens.Add(up);
            yield return up.WaitForCompletion();
        }

        onDone?.Invoke();
    }

    private void KillReturnSlides()
    {
        foreach (var tw in returnTweens) tw?.Kill();
        returnTweens.Clear();
    }

    // Matching hide for the return slide: both objects back at their resting positions.
    private void ResetReturnSlidePositions()
    {
        if (!returnRestCached) return;
        if (wheelStageRoot != null) ((RectTransform)wheelStageRoot.transform).anchoredPosition = wheelStageRestPos;
        if (slotObject != null) ((RectTransform)slotObject.transform).anchoredPosition = slotObjectRestPos;
        if (stageCharacter != null) stageCharacter.anchoredPosition = characterRestPos;
        for (int i = 0; i < stageWheels.Length && i < wheelsRestPos.Length; i++)
            if (stageWheels[i] != null) stageWheels[i].anchoredPosition = wheelsRestPos[i];
    }

    // Wheel stage comes in: empty background, then the character and the wheels rise from below together.
    // Matching hide: ReturnToReelsSlide / ResetReturnSlidePositions.
    private IEnumerator StageEnterSlide()
    {
        CacheReturnRestPositions();
        KillReturnSlides();
        ResetReturnSlidePositions();
        if (wheelStageGroup != null) wheelStageGroup.alpha = 1f;

        if (stageCharacter != null) stageCharacter.anchoredPosition = characterRestPos + new Vector2(0f, wheelsEnterOffsetY);
        for (int i = 0; i < stageWheels.Length && i < wheelsRestPos.Length; i++)
            if (stageWheels[i] != null) stageWheels[i].anchoredPosition = wheelsRestPos[i] + new Vector2(0f, wheelsEnterOffsetY);

        if (stageGapHold > 0f) yield return new WaitForSeconds(stageGapHold);

        Tween last = null;
        if (stageCharacter != null)
        {
            last = stageCharacter.DOAnchorPos(characterRestPos, wheelsEnterDuration).SetEase(wheelsEnterEase);
            returnTweens.Add(last);
        }
        for (int i = 0; i < stageWheels.Length && i < wheelsRestPos.Length; i++)
        {
            if (stageWheels[i] == null) continue;
            last = stageWheels[i].DOAnchorPos(wheelsRestPos[i], wheelsEnterDuration).SetEase(wheelsEnterEase);
            returnTweens.Add(last);
        }
        if (last != null) yield return last.WaitForCompletion();
        returnTweens.Clear();
    }

    // One owner for what shows inside the slot frame: the base reels or the 3 bonus lanes.
    private void ShowBonusLanesInFrame(bool lanes)
    {
        if (baseReelsRoot != null) baseReelsRoot.SetActive(!lanes);
        if (bonusLanesPanel != null) bonusLanesPanel.SetActive(lanes);
    }

    private void CacheReelsRestPosition()
    {
        if (reelsRestCached || bonusReelsGroup == null) return;
        reelsRestPos = ((RectTransform)bonusReelsGroup.transform).anchoredPosition;
        reelsRestCached = true;
    }

    // Puts the BonusReels frame back where it rests (matching hide for the exit slide).
    private void ResetReelsPosition()
    {
        if (bonusReelsGroup == null) return;
        CacheReelsRestPosition();
        var rt = (RectTransform)bonusReelsGroup.transform;
        rt.DOKill();
        rt.anchoredPosition = reelsRestPos;
    }

    public void ForceStop()
    {
        StopAllCoroutines();
        ResetReelsPosition();
        KillReturnSlides();
        ResetReturnSlidePositions();
        CleanupAll();
        ClearTriggerHighlight();
        if (ultraTransitionRoot != null) ultraTransitionRoot.SetActive(false);
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(false);
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        ShowBonusLanesInFrame(false);
        if (slotObject != null) slotObject.SetActive(true);
        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.OnUltraTakeClosingStarted = null;
        }
        IsWaitingForPlayerInput = false;
        IsActive = false;
    }

    // Highlights the Ultra Wheel symbols on the reels (win box, particle, dim) before the transition.
    // One owner: ShowTriggerHighlight shows it, ClearTriggerHighlight hides it (safe to call any time).
    private IEnumerator ShowTriggerHighlight(List<ServerPosition> positions)
    {
        ClearTriggerHighlight();
        if (slotView == null || positions == null || positions.Count == 0) yield break;

        var flat = new List<int>(positions.Count);
        foreach (var pos in positions)
        {
            if (pos == null || pos.col < 0 || pos.col >= 5 || pos.row < 0 || pos.row >= 3) continue;
            flat.Add(pos.row * 5 + pos.col);

            var cell = slotView.GetCellOverlayParent(pos.col, pos.row)?.GetComponent<ScatterWheelCell>();
            if (cell != null)
            {
                // The symbol's own frame animation (drawn above the sparkles) shows the logo, so no static copy is needed.
                cell.ShowParticle(false);
                highlightCells.Add(cell);
            }
        }
        if (flat.Count == 0) yield break;

        // When a Scatter bonus already played this spin, its wheels, dim and boxes are on screen: don't re-dim (that would
        // un-hide the symbols under the scatter wheels). Just add the Ultra boxes and particles.
        highlightActive = true;
        highlightKeepsScatter = IsScatterDisplayedThisSpin();
        highlightFlat.Clear();
        highlightFlat.AddRange(flat);
        if (!highlightKeepsScatter) slotView.DimOnlyCells(flat);
        else slotView.SetCellsGrayCover(flat, false); // Scatter dimmed these too: lift the gray only off the Ultra icons
        slotView.ShowWinBoxes(flat);
        slotView.PlayTriggerSymbolAnims(flat);

        if (triggerHighlightHold > 0f) yield return new WaitForSeconds(triggerHighlightHold);
    }

    private void ClearTriggerHighlight()
    {
        foreach (var hc in highlightCells)
            if (hc != null) hc.HideParticle();
        highlightCells.Clear();
        if (slotView != null) slotView.StopTriggerSymbolAnims();

        if (!highlightActive || slotView == null) return;
        highlightActive = false;
        slotView.HideWinBoxes();
        if (highlightKeepsScatter)
        {
            // Put the Scatter boxes back; Scatter keeps its display until the next spin.
            var sb = gameManager != null && gameManager.lastResult != null ? gameManager.lastResult.scatterBonus : null;
            if (sb != null && sb.triggerPositions != null)
            {
                var flat = new List<int>();
                foreach (var pos in sb.triggerPositions) if (pos != null) flat.Add(pos.row * 5 + pos.col);
                slotView.ShowWinBoxes(flat);
            }
            slotView.SetCellsGrayCover(highlightFlat, true); // matching hide: back to the Scatter display
        }
        else
        {
            slotView.RestoreAllSymbolColors();
        }
        highlightKeepsScatter = false;
        highlightFlat.Clear();
    }

    private bool IsScatterDisplayedThisSpin()
    {
        var sb = gameManager != null && gameManager.lastResult != null ? gameManager.lastResult.scatterBonus : null;
        return sb != null && sb.isTriggered;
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
        for (int i = 0; i < 3; i++) SetWheelParticle(i, false);
    }

    // One owner for each wheel's particle: on = visible + looping, off = stopped + hidden.
    private void SetWheelParticle(int wheel, bool on)
    {
        if (wheelParticles == null || wheel < 0 || wheel >= wheelParticles.Length) return;
        var p = wheelParticles[wheel];
        if (p == null) return;
        if (on)
        {
            p.gameObject.SetActive(true);
            p.doLoopAnimation = true;
            p.StartAnimation();
        }
        else
        {
            p.StopAnimation();
            p.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        CleanupAll();
    }

    // References are assigned in the Inspector. This only reports what is missing (once); it never searches or creates.
    private void EnsureCells()
    {
        if (lanes == null || lanes.Length < 3) WarnMissingRefs("lanes (needs 3)");
        if (wheelSegLabels == null || wheelSegLabels.Length < 3) WarnMissingRefs("wheelSegLabels (needs 3)");
        if (slotView == null) WarnMissingRefs("slotView");
    }

    private UltraLaneSlot Slot(int lane, int slot)
    {
        if (lanes == null || lane < 0 || lane >= lanes.Length || lanes[lane] == null) return null;
        var arr = lanes[lane].slots;
        var s = (arr != null && slot >= 0 && slot < arr.Length) ? arr[slot] : null;
        if (ReferenceEquals(s, null)) { WarnMissingRefs($"lanes[{lane}].slots[{slot}]"); return null; }
        return s != null ? s : null; // destroyed (scene unloading / Play mode stopping): quietly treat as missing
    }
    private void WarnMissingRefs(string what)
    {
        if (warnedMissingRefs) return;
        warnedMissingRefs = true;
        Debug.LogWarning($"[UltraBonusController] Missing Inspector reference: {what}. Assign it on the UltraBonusController component.");
    }
}
