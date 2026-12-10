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
    [SerializeField] private SlotView slotView;

    [Header("Trigger Highlight (before transition)")]
    [Tooltip("Seconds the Ultra Wheel symbols stay highlighted (win box, dim, particle) before the transition starts.")]
    [SerializeField] private float triggerHighlightHold = 1f;
    private readonly List<ImageAnimation> highlightParticles = new List<ImageAnimation>();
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

    [SerializeField] private Transform cellsContainer;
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

    [Header("Bonus Reels Exit (frame slides down before the wheels)")]
    [Tooltip("Seconds the lanes stay empty before the frame starts sliding.")]
    [SerializeField] private float reelsExitClearHold = 0.3f;
    [Tooltip("How far down (UI units) the BonusReels frame slides. Must be enough to leave the screen.")]
    [SerializeField] private float reelsExitDistance = 1300f;
    [SerializeField] private float reelsExitDuration = 0.6f;
    [SerializeField] private Ease reelsExitEase = Ease.InQuad;
    private bool reelsRestCached;
    private Vector2 reelsRestPos;


    private const int WheelSegmentCount = 22;

    [Header("3-Wheel Stage (C2 Part 1)")]
    [SerializeField] private GameObject wheelStageRoot;
    [SerializeField] private CanvasGroup wheelStageGroup;
    [SerializeField] private RectTransform[] wheelDiscs = new RectTransform[3];
    [SerializeField] private SpriteNumberText[] wheelAwardNumbers = new SpriteNumberText[3];
    [Tooltip("TMP text with a number sprite asset. When assigned it is used instead of the old SpriteNumberText above.")]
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
        EnsureCells();
        AudioManager.Instance?.EnterBonusMusic();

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

        // Bonus reels screen (3 zoomed lanes)
        if (slotObject != null) slotObject.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(true);
        if (cellsContainer != null) cellsContainer.gameObject.SetActive(false);
        if (bonusReelsRoot != null) bonusReelsRoot.SetActive(true);
        if (bonusReelsGroup != null)
        {
            ResetReelsPosition();
            bonusReelsGroup.gameObject.SetActive(true);
            bonusReelsGroup.alpha = 1f;
        }
        if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
        LayoutLanes();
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
            // Like the reference: lanes empty out, then the whole frame slides down off screen.
            ClearAllLanes();
            if (reelsExitClearHold > 0f) yield return new WaitForSeconds(reelsExitClearHold);

            var reelsRt = (RectTransform)bonusReelsGroup.transform;
            CacheReelsRestPosition();
            reelsRt.DOKill();
            yield return reelsRt.DOAnchorPosY(reelsRestPos.y - reelsExitDistance, reelsExitDuration)
                .SetEase(reelsExitEase)
                .WaitForCompletion();

            bonusReelsGroup.gameObject.SetActive(false);
            ResetReelsPosition();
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
                SetWheelParticle(i, false);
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
            uiManager.OnUltraTakeClosingStarted = () =>
            {
                if (wheelStageRoot != null) wheelStageRoot.SetActive(false);
                if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
                ClearTriggerHighlight();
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
        ClearTriggerHighlight();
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
            var wheelView = wheelDiscs[w].GetComponentInParent<UltraWheelView>();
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
                    lbl.text = "--";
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
            for (int s = 0; s < 3; s++)
            {
                var slot = Slot(l, s);
                if (slot == null) continue;
                var slotRt = (RectTransform)slot.transform;
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RecordObject(slotRt, "Apply Lane Layout");
#endif
                slotRt.anchoredPosition = new Vector2(0f, (1 - s) * laneIconSpacing);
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

    private IEnumerator SpinBonusLaneRoutine(int lane, System.Func<bool> isStopped)
    {
        RectTransform strip = (laneStrips != null && lane < laneStrips.Length) ? laneStrips[lane] : null;
        FillLaneRandom(lane);

        float scrollY = laneLandY;
        while (!isStopped())
        {
            if (strip != null)
            {
                scrollY -= laneScrollSpeed * Time.deltaTime;
                if (scrollY <= laneLandY - laneIconSpacing)
                {
                    scrollY += laneIconSpacing;
                    // New icons only when the strip wraps (not every frame), like a real reel.
                    FillLaneRandom(lane);
                }
                strip.anchoredPosition = new Vector2(0f, scrollY);
            }
            yield return null;
        }
    }

    private void FillLaneRandom(int lane)
    {
        for (int s = 0; s < 3; s++)
        {
            var slot = Slot(lane, s);
            if (slot == null) continue;
            slot.StopSpin();
            slot.ShowWheel(Random.Range(1, 4), pop: false);
        }
    }

    private void SetLandedLane(int lane, int wheelType)
    {
        RectTransform strip = (laneStrips != null && lane < laneStrips.Length) ? laneStrips[lane] : null;
        if (strip != null)
        {
            strip.DOKill();
            strip.anchoredPosition = new Vector2(0f, laneLandY + laneLandBounce);
            strip.DOAnchorPosY(laneLandY, laneLandDuration).SetEase(Ease.OutBack);
        }

        bool hasWheel = wheelType >= 1 && wheelType <= 3;
        // Neighbours always show an icon so the lane never looks empty; avoid repeating the center type.
        int above = hasWheel ? (wheelType % 3) + 1 : Random.Range(1, 4);
        int below = hasWheel ? ((wheelType + 1) % 3) + 1 : Random.Range(1, 4);

        Slot(lane, 0)?.ShowWheel(above, pop: false);
        Slot(lane, 2)?.ShowWheel(below, pop: false);

        var center = Slot(lane, 1);
        if (center == null) return;
        if (hasWheel)
        {
            center.ShowWheel(wheelType, pop: true);
            center.StartSpin();
        }
        else
        {
            center.ShowEmpty();
        }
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
            for (int s = 0; s < 3; s++) Slot(l, s)?.ResetSlot();
        }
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
        CleanupAll();
        ClearTriggerHighlight();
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
            var particle = cell != null ? cell.Particle : null;
            if (particle != null)
            {
                particle.doLoopAnimation = true;
                particle.gameObject.SetActive(true);
                particle.StartAnimation();
                highlightParticles.Add(particle);
            }
        }
        if (flat.Count == 0) yield break;

        // When a Scatter bonus already played this spin, its wheels, dim and boxes are on screen: don't re-dim (that would
        // un-hide the symbols under the scatter wheels). Just add the Ultra boxes and particles.
        highlightActive = true;
        highlightKeepsScatter = IsScatterDisplayedThisSpin();
        if (!highlightKeepsScatter) slotView.DimOnlyCells(flat);
        slotView.ShowWinBoxes(flat);

        if (triggerHighlightHold > 0f) yield return new WaitForSeconds(triggerHighlightHold);
    }

    private void ClearTriggerHighlight()
    {
        foreach (var particle in highlightParticles)
        {
            if (particle == null) continue;
            particle.StopAnimation();
            particle.gameObject.SetActive(false);
        }
        highlightParticles.Clear();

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
        }
        else
        {
            slotView.RestoreAllSymbolColors();
        }
        highlightKeepsScatter = false;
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
        if (s == null) WarnMissingRefs($"lanes[{lane}].slots[{slot}]");
        return s;
    }
    private void WarnMissingRefs(string what)
    {
        if (warnedMissingRefs) return;
        warnedMissingRefs = true;
        Debug.LogWarning($"[UltraBonusController] Missing Inspector reference: {what}. Assign it on the UltraBonusController component.");
    }
}
