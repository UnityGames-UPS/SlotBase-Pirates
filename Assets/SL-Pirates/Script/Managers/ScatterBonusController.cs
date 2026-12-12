using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class ScatterBonusController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private SlotView slotView;
    [SerializeField] private UIManager uiManager;

    [Header("Timing")]
    [SerializeField] private float wheelSpinDuration = 2.0f;
    [SerializeField] private float wheelStaggerDelay = 0.5f;
    [Tooltip("Size of the Scatter wheel on its cell. 1 = the 300x300 art; ~0.85 fits the 250 cell like the reference (pointer sits just above).")]
    [SerializeField] private float wheelScale = 0.85f;
    [Tooltip("Seconds the landed Scatter symbols play their own animation before the wheels appear. 0 = skip.")]
    [SerializeField] private float scatterSymbolAnimHold = 2.9f;
    [SerializeField] private float appearDuration = 0.25f;
    [SerializeField] private float coverHold = 0.3f;
    [SerializeField] private float coverFadeDuration = 0.2f;
    [SerializeField] private float coverDiscFadeDuration = 0.15f;
    [SerializeField] private float windUpDeg = 15f;
    [SerializeField] private float windUpDuration = 0.15f;
    [SerializeField] private float stopOvershootDeg = 12f;
    [SerializeField] private float stopSettleDuration = 0.3f;
    [SerializeField] private float popupDelay = 0.5f;

    [Header("Selected Number Animation")]
    [SerializeField] private float amountStartRise = 158f;
    [SerializeField] private float amountPopDuration = 0.2f;
    [SerializeField] private float amountSlideDuration = 0.35f;
    [SerializeField] private float amountBlinkLow = 0f;
    [SerializeField] private float amountBlinkHalf = 0.25f;

    private class CellWheelRefs
    {
        public int col;
        public int row;
        public GameObject root;
        public RectTransform disc;
        public GameObject wheel;
        public RectTransform plate;
        public SpriteNumberText numberText;
        public TMP_Text numberTMP;
        public TMP_Text[] segLabels;
        public ImageAnimation particle;
        public ScatterWheelCell cell;
        public Image coverDisc;
        public bool hasCachedEndOffsets;
        public Vector2 endOffsetMin;
        public Vector2 endOffsetMax;
    }

    private CellWheelRefs[,] cellWheels;
    private readonly List<Tween> activeTweens = new List<Tween>();
    private bool warnedMissingSegLabels;
    private bool warnedDiscAmtParentMismatch;
    private bool hasActiveScatterDisplay;
    private bool isExitingWithReels;

    public bool IsActive { get; private set; }

    public IEnumerator PlayScatterBonus(ScatterBonusResult bonus, System.Action onComplete)
    {
        if (bonus == null || !bonus.isTriggered)
        {
            onComplete?.Invoke();
            yield break;
        }

        var triggers = bonus.triggerPositions;
        var spins = bonus.wheelSpins;
        if (triggers == null || spins == null || triggers.Count == 0 || spins.Count == 0)
        {
            Debug.LogWarning($"[SCATTER RAW] Missing scatter data (triggers={triggers?.Count ?? 0}, spins={spins?.Count ?? 0}). Skipping Scatter wheels.");
            IsActive = false;
            onComplete?.Invoke();
            yield break;
        }
        // Valid server data can have more scatter symbols than wheels (max one wheel per wheel type).
        // Pair positions with wheels in server order; extra scatter cells keep their normal symbol.
        int pairCount = Mathf.Min(triggers.Count, spins.Count);
#if UNITY_EDITOR
        Debug.Log($"[FLOW] Step 6A - ScatterBonusController.PlayScatterBonus (wheels={pairCount}, totalAward={bonus.totalAward:0.00})");
#endif

        EnsureCellWheels();
        if (cellWheels != null)
        {
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    if (cellWheels[c, r] != null)
                        cellWheels[c, r].hasCachedEndOffsets = false;
                }
            }
        }
        isExitingWithReels = false;
        if (slotView != null) slotView.OnReelCycled -= HandleReelCycled;
        IsActive = true;
        hasActiveScatterDisplay = true;
        AudioManager.Instance?.EnterBonusMusic();

        // 1. Dim all non-scatter cells and show win boxes on scatter cells
        var scatterFlatPositions = new List<int>(triggers.Count);
        for (int i = 0; i < triggers.Count; i++)
        {
            var pos = triggers[i];
            if (pos != null)
            {
                scatterFlatPositions.Add(pos.row * 5 + pos.col);
            }
        }

        if (slotView != null)
        {
            slotView.DimOnlyCells(scatterFlatPositions);
            slotView.ShowWinBoxes(scatterFlatPositions);
            // Like the reference: the Scatter symbols play their own animation first, then the wheels appear.
            if (scatterSymbolAnimHold > 0f)
            {
                slotView.PlayTriggerSymbolAnims(scatterFlatPositions);
                yield return new WaitForSeconds(scatterSymbolAnimHold);
                slotView.StopTriggerSymbolAnims();
            }
        }

        // Pair and sort triggered wheel cells by column (left -> right), then row (top -> bottom)
        var orderedPairs = new List<(ServerPosition pos, ScatterWheelSpin spin)>(pairCount);
        for (int i = 0; i < pairCount; i++)
        {
            orderedPairs.Add((triggers[i], spins[i]));
        }
        orderedPairs.Sort((a, b) =>
        {
            int colA = a.pos != null ? a.pos.col : int.MaxValue;
            int colB = b.pos != null ? b.pos.col : int.MaxValue;
            int cmp = colA.CompareTo(colB);
            if (cmp != 0) return cmp;
            int rowA = a.pos != null ? a.pos.row : int.MaxValue;
            int rowB = b.pos != null ? b.pos.row : int.MaxValue;
            return rowA.CompareTo(rowB);
        });

        int completedCount = 0;
        int spinningCount = 0;
        for (int i = 0; i < orderedPairs.Count; i++)
        {
            var pair = orderedPairs[i];
            float startDelay = i * wheelStaggerDelay;
            PlaySingleWheel(pair.pos, pair.spin, startDelay,
                onSpinStart: () =>
                {
                    if (spinningCount == 0)
                        AudioManager.Instance?.PlayWheelRotating();
                    spinningCount++;
                },
                onSpinStop: () =>
                {
                    AudioManager.Instance?.PlayWheelStop();
                    spinningCount--;
                    if (spinningCount <= 0)
                    {
                        spinningCount = 0;
                        AudioManager.Instance?.StopWheelRotating();
                    }
                },
                onSlideDone: () =>
                {
                    completedCount++;
                });
        }

        while (completedCount < orderedPairs.Count)
        {
            yield return null;
        }
        AudioManager.Instance?.StopWheelRotating();

        // Wait popupDelay after the last wheel's number finishes sliding
        yield return new WaitForSeconds(popupDelay);

        // Show Congratulations popup with totalAward and wait for close
        bool popupClosed = false;
        if (uiManager != null)
        {
#if UNITY_EDITOR
            Debug.Log($"[FLOW] Step 6A - ScatterBonusController -> ShowScatterCongratulationsPopup ({bonus.totalAward:0.00})");
#endif
            uiManager.ShowScatterCongratulationsPopup(bonus.totalAward, () =>
            {
                popupClosed = true;
            });
            while (!popupClosed)
            {
                yield return null;
            }
        }

        // Wheels, blinking numbers, particles, win boxes, and dim stay until the next spin (ClearScatterWheels).
        AudioManager.Instance?.StopWheelRotating();
        AudioManager.Instance?.ExitBonusMusic();
        IsActive = false;
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 6A Done - ScatterBonusController.PlayScatterBonus -> onComplete");
#endif
        onComplete?.Invoke();
    }

    private void PlaySingleWheel(
        ServerPosition pos,
        ScatterWheelSpin spin,
        float startDelay,
        System.Action onSpinStart,
        System.Action onSpinStop,
        System.Action onSlideDone)
    {
        if (pos == null || spin == null || pos.col < 0 || pos.col >= 5 || pos.row < 0 || pos.row >= 3)
        {
            onSlideDone?.Invoke();
            return;
        }

        var cell = cellWheels[pos.col, pos.row];
        if (cell == null || cell.root == null)
        {
            onSlideDone?.Invoke();
            return;
        }

        if (slotView != null)
        {
            slotView.SetCellSymbolHidden(pos.col, pos.row, true);
        }

        cell.root.SetActive(true);
        cell.root.transform.DOKill();
        cell.root.transform.localScale = Vector3.zero;

        Image coverImg = cell.wheel != null ? cell.wheel.GetComponent<Image>() : null;
        if (cell.wheel != null)
        {
            cell.wheel.SetActive(true);
            if (coverImg != null)
            {
                coverImg.DOKill();
                var cc = coverImg.color;
                cc.a = 1f;
                coverImg.color = cc;
            }
        }

        if (cell.disc != null)
        {
            cell.disc.DOKill();
            cell.disc.gameObject.SetActive(true);
            cell.disc.localRotation = Quaternion.identity;
            PopulateDiscSegments(cell, spin.wheelIndex);
        }

        if (cell.coverDisc != null)
        {
            cell.coverDisc.DOKill();
            var cdc = cell.coverDisc.color;
            cdc.a = 1f;
            cell.coverDisc.color = cdc;
            cell.coverDisc.gameObject.SetActive(true);
        }

        if (cell.plate != null)
        {
            cell.plate.gameObject.SetActive(false);
            cell.plate.localScale = Vector3.one;
        }

        if (cell.numberTMP != null)
        {
            cell.numberTMP.DOKill();
            cell.numberTMP.rectTransform.DOKill();
            var ac = cell.numberTMP.color;
            ac.a = 1f;
            cell.numberTMP.color = ac;
            cell.numberTMP.gameObject.SetActive(false);
        }

        if (cell.cell != null) cell.cell.ShowParticle(false);

        Sequence seq = DOTween.Sequence();
        // 1. Appear together: root scale 0 -> 1 over appearDuration (Ease.OutBack)
        seq.Append(cell.root.transform.DOScale(wheelScale, appearDuration).SetEase(Ease.OutBack));

        // Stagger only from cover hold -> cover fade -> spin -> number
        if (startDelay > 0f)
        {
            seq.AppendInterval(startDelay);
        }

        // 2. Cover hold & fade out (leave GameObject active)
        seq.AppendInterval(coverHold);
        if (coverImg != null)
        {
            seq.Append(coverImg.DOFade(0f, coverFadeDuration));
        }

        // 3. Spin (wind-up + single main spin + smooth settle)
        if (cell.disc != null)
        {
            int stopIdx = Mathf.Clamp(spin.stopIndex, 0, 7);
            float targetZ = -1800f + stopIdx * 45f;
            seq.AppendCallback(() =>
            {
                onSpinStart?.Invoke();
                if (cell.coverDisc != null)
                {
                    cell.coverDisc.DOKill();
                    var cd = cell.coverDisc;
                    var fadeTw = cd.DOFade(0f, coverDiscFadeDuration)
                        .OnComplete(() => { if (cd != null) cd.gameObject.SetActive(false); });
                    activeTweens.Add(fadeTw);
                }
            });
            float angle = 0f;
            System.Action<float> apply = a => { angle = a; cell.disc.localEulerAngles = new Vector3(0f, 0f, a); };
            seq.Append(DOTween.To(() => angle, x => apply(x), windUpDeg, windUpDuration).SetEase(Ease.OutSine));
            seq.Append(DOTween.To(() => angle, x => apply(x), targetZ - stopOvershootDeg, wheelSpinDuration).SetEase(Ease.OutQuart));
            seq.Append(DOTween.To(() => angle, x => apply(x), targetZ, stopSettleDuration).SetEase(Ease.InOutSine));
            seq.AppendCallback(() => onSpinStop?.Invoke());
        }

        // 4. Number pop & slide together
        if (cell.numberTMP != null)
        {
            var amtRt = cell.numberTMP.rectTransform;
            float riseVal = amountStartRise;
            seq.AppendCallback(() =>
            {
                EnsureEndOffsetsCached(cell);
                SpriteFontNumber.Set(cell.numberTMP, ScatterHubValue(spin), "0");
                cell.numberTMP.DOKill();
                amtRt.DOKill();
                var col = cell.numberTMP.color;
                col.a = 1f;
                cell.numberTMP.color = col;
                SetAmtOffsetsWithRise(cell, amountStartRise);
                amtRt.localScale = Vector3.one * 0.6f;
                cell.numberTMP.gameObject.SetActive(true);
            });
            seq.Append(DOTween.To(() => riseVal, r => { riseVal = r; SetAmtOffsetsWithRise(cell, r); }, 0f, amountSlideDuration).SetEase(Ease.OutQuad));
            seq.Join(amtRt.DOScale(1f, amountPopDuration).SetEase(Ease.OutBack));
        }

        seq.OnComplete(() =>
        {
            if (cell.numberTMP != null)
            {
                var blinkCol = cell.numberTMP.color;
                blinkCol.a = 1f;
                cell.numberTMP.color = blinkCol;
                var blinkTw = cell.numberTMP.DOFade(amountBlinkLow, amountBlinkHalf)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
                activeTweens.Add(blinkTw);
            }
            onSlideDone?.Invoke();
        });

        activeTweens.Add(seq);
    }

    public void BeginExitWithReels()
    {
        if (!hasActiveScatterDisplay || cellWheels == null || slotView == null)
        {
            ClearScatterWheels();
            return;
        }

        StopAllCoroutines();
        AudioManager.Instance?.StopWheelRotating();
        foreach (var tw in activeTweens)
        {
            tw?.Kill();
        }
        activeTweens.Clear();

        bool anyVisible = false;
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var cell = cellWheels[c, r];
                if (cell == null) continue;

                if (cell.cell != null) cell.cell.HideParticle();

                if (cell.root != null && cell.root.activeSelf)
                {
                    anyVisible = true;
                    if (cell.numberTMP != null)
                    {
                        cell.numberTMP.DOKill();
                        cell.numberTMP.rectTransform.DOKill();
                        var col = cell.numberTMP.color;
                        col.a = 1f;
                        cell.numberTMP.color = col;
                    }
                    slotView.SetCellSymbolHidden(c, r, true);
                }
            }
        }

        if (!anyVisible)
        {
            ClearScatterWheels();
            return;
        }

        isExitingWithReels = true;
#if UNITY_EDITOR
        Debug.Log("[FLOW] Step 3 Recycle - ScatterBonusController.BeginExitWithReels");
#endif
        slotView.OnReelCycled -= HandleReelCycled;
        slotView.OnReelCycled += HandleReelCycled;
    }

    private void HandleReelCycled(int col)
    {
        if (!isExitingWithReels || cellWheels == null || col < 0 || col >= 5) return;

        for (int r = 2; r >= 0; r--)
        {
            var src = cellWheels[col, r];
            if (src == null || src.root == null || !src.root.activeSelf) continue;

            if (r == 2)
            {
                ClearCell(col, r, restoreSymbol: true);
            }
            else
            {
                var dst = cellWheels[col, r + 1];
                if (dst != null && dst.root != null)
                {
                    CopyWheelVisualState(src, dst);
                    slotView?.SetCellSymbolHidden(col, r + 1, true);
                }
                ClearCell(col, r, restoreSymbol: true);
            }
        }

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var cell = cellWheels[c, r];
                if (cell != null && cell.root != null && cell.root.activeSelf)
                    return;
            }
        }

        if (slotView != null)
        {
            slotView.OnReelCycled -= HandleReelCycled;
        }
        isExitingWithReels = false;
        hasActiveScatterDisplay = false;
    }

    private void CopyWheelVisualState(CellWheelRefs src, CellWheelRefs dst)
    {
        dst.root.SetActive(true);
        dst.root.transform.DOKill();
        dst.root.transform.localScale = Vector3.one * wheelScale;

        if (dst.disc != null && src.disc != null)
        {
            dst.disc.DOKill();
            dst.disc.gameObject.SetActive(true);
            dst.disc.localEulerAngles = src.disc.localEulerAngles;
        }

        if (src.segLabels != null && dst.segLabels != null)
        {
            int len = Mathf.Min(src.segLabels.Length, dst.segLabels.Length);
            for (int s = 0; s < len; s++)
            {
                if (dst.segLabels[s] != null && src.segLabels[s] != null)
                    dst.segLabels[s].text = src.segLabels[s].text;
            }
        }

        if (dst.numberTMP != null && src.numberTMP != null)
        {
            EnsureEndOffsetsCached(dst);
            dst.numberTMP.DOKill();
            dst.numberTMP.rectTransform.DOKill();
            dst.numberTMP.text = src.numberTMP.text;
            var col = dst.numberTMP.color;
            col.a = 1f;
            dst.numberTMP.color = col;
            dst.numberTMP.rectTransform.localScale = Vector3.one;
            if (dst.hasCachedEndOffsets)
            {
                SetAmtOffsetsWithRise(dst, 0f);
            }
            dst.numberTMP.gameObject.SetActive(src.numberTMP.gameObject.activeSelf);
        }

        if (dst.wheel != null)
        {
            dst.wheel.SetActive(src.wheel != null ? src.wheel.activeSelf : true);
            var dstCover = dst.wheel.GetComponent<Image>();
            var srcCover = src.wheel != null ? src.wheel.GetComponent<Image>() : null;
            if (dstCover != null && srcCover != null)
            {
                dstCover.DOKill();
                var cc = dstCover.color;
                cc.a = srcCover.color.a;
                dstCover.color = cc;
            }
        }

        if (dst.coverDisc != null && src.coverDisc != null)
        {
            dst.coverDisc.DOKill();
            var cdc = dst.coverDisc.color;
            cdc.a = src.coverDisc.color.a;
            dst.coverDisc.color = cdc;
            dst.coverDisc.gameObject.SetActive(src.coverDisc.gameObject.activeSelf);
        }
    }

    private void ClearCell(int c, int r, bool restoreSymbol)
    {
        if (cellWheels == null) return;
        var cell = cellWheels[c, r];
        if (cell == null) return;

        if (cell.numberTMP != null)
        {
            cell.numberTMP.DOKill();
            cell.numberTMP.rectTransform.DOKill();
            var col = cell.numberTMP.color;
            col.a = 1f;
            cell.numberTMP.color = col;
            if (cell.hasCachedEndOffsets)
            {
                SetAmtOffsetsWithRise(cell, 0f);
            }
            cell.numberTMP.rectTransform.localScale = Vector3.one;
            cell.numberTMP.gameObject.SetActive(false);
        }
        if (cell.wheel != null)
        {
            var coverImg = cell.wheel.GetComponent<Image>();
            if (coverImg != null)
            {
                coverImg.DOKill();
                var cc = coverImg.color;
                cc.a = 1f;
                coverImg.color = cc;
            }
            cell.wheel.SetActive(true);
        }
        if (cell.disc != null)
        {
            cell.disc.DOKill();
            cell.disc.localRotation = Quaternion.identity;
        }
        if (cell.coverDisc != null)
        {
            cell.coverDisc.DOKill();
            var cdc = cell.coverDisc.color;
            cdc.a = 1f;
            cell.coverDisc.color = cdc;
            cell.coverDisc.gameObject.SetActive(true);
        }
        if (cell.cell != null) cell.cell.HideParticle();
        if (cell.root != null)
        {
            cell.root.transform.DOKill();
            cell.root.transform.localScale = Vector3.one * wheelScale;
            cell.root.SetActive(false);
        }
        if (restoreSymbol && slotView != null)
        {
            slotView.SetCellSymbolHidden(c, r, false);
        }
    }

    public void ForceStop()
    {
        StopAllCoroutines();
        if (slotView != null) slotView.StopTriggerSymbolAnims();
        ClearScatterWheels();
        IsActive = false;
    }

    public void ClearScatterWheels()
    {
        StopAllCoroutines();
        isExitingWithReels = false;
        if (slotView != null)
        {
            slotView.OnReelCycled -= HandleReelCycled;
        }
        AudioManager.Instance?.StopWheelRotating();
        if (IsActive)
        {
            AudioManager.Instance?.ExitBonusMusic();
        }
        foreach (var tw in activeTweens)
        {
            tw?.Kill();
        }
        activeTweens.Clear();

        if (cellWheels != null)
        {
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 3; r++)
                {
                    ClearCell(c, r, restoreSymbol: hasActiveScatterDisplay);
                }
            }
        }

        if (hasActiveScatterDisplay && slotView != null)
        {
            slotView.HideWinBoxes();
            slotView.RestoreAllSymbolColors(killTweens: true);
        }
        hasActiveScatterDisplay = false;
    }

    private void OnDestroy()
    {
        ClearScatterWheels();
    }

    private void EnsureCellWheels()
    {
        if (cellWheels != null) return;
        cellWheels = new CellWheelRefs[5, 3];
        if (slotView == null) return;

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var cellComp = slotView.GetCellOverlayParent(c, r)?.GetComponent<ScatterWheelCell>();
                if (cellComp == null || cellComp.Disc == null)
                {
                    Debug.LogWarning($"[ScatterBonusController] Missing ScatterWheelCell or Disc on cell ({c},{r}).");
                    continue;
                }

                var refs = new CellWheelRefs
                {
                    col = c,
                    row = r,
                    root = cellComp.Disc.parent != null ? cellComp.Disc.parent.gameObject : null,
                    disc = cellComp.Disc,
                    wheel = cellComp.Wheel,
                    plate = cellComp.Plate,
                    numberTMP = cellComp.AmountText,
                    numberText = cellComp.LegacyAmount,
                    segLabels = cellComp.SegLabels,
                    particle = cellComp.Particle,
                    cell = cellComp,
                    coverDisc = cellComp.CoverDisc
                };
                if (refs.numberTMP != null && refs.numberText != null)
                {
                    refs.numberText.gameObject.SetActive(false);
                }
                cellWheels[c, r] = refs;
            }
        }
    }

    // The hub shows the multiplier the wheel stopped on (same numbers as the segments), like the reference.
    private double ScatterHubValue(ScatterWheelSpin spin)
    {
        var sw = gameManager?.gameConfig?.piratesFeatures?.scatterWheel;
        if (sw != null && sw.wheels != null && sw.wheels.Count > 0)
        {
            var aw = sw.wheels[Mathf.Clamp(spin.wheelIndex, 0, sw.wheels.Count - 1)]?.awards;
            if (aw != null && spin.stopIndex >= 0 && spin.stopIndex < aw.Count) return aw[spin.stopIndex];
        }
        double bet = (gameManager != null && gameManager.currentBetAmount > 0) ? gameManager.currentBetAmount : 0.01;
        return System.Math.Round(spin.awardValue / bet);
    }

    private void PopulateDiscSegments(CellWheelRefs cell, int wheelIndex)
    {
        if (cell == null) return;
        if (cell.segLabels == null || cell.segLabels.Length < 8)
        {
            if (!warnedMissingSegLabels)
            {
                warnedMissingSegLabels = true;
                Debug.LogWarning("[ScatterBonusController] segLabels missing or shorter than 8 on ScatterWheelCell.");
            }
            return;
        }
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();

        List<int> awards = null;
        var swFeature = gameManager?.gameConfig?.piratesFeatures?.scatterWheel;
        if (swFeature != null && swFeature.wheels != null && swFeature.wheels.Count > 0)
        {
            int idx = Mathf.Clamp(wheelIndex, 0, swFeature.wheels.Count - 1);
            awards = swFeature.wheels[idx]?.awards;
        }


        for (int s = 0; s < 8; s++)
        {
            var tmp = cell.segLabels[s];
            if (tmp == null)
            {
                if (!warnedMissingSegLabels)
                {
                    warnedMissingSegLabels = true;
                    Debug.LogWarning($"[ScatterBonusController] Missing Seg_{s} on cell ({cell.col},{cell.row}).");
                }
                continue;
            }

            if (awards != null && s < awards.Count)
            {
                // Like the reference: the wheel shows the award multipliers (9, 21, 150...), not money.
                double val = awards[s];
                if (tmp.spriteAsset != null)
                    SpriteFontNumber.Set(tmp, val, "0");
                else
                    tmp.text = val.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                tmp.text = "";
            }
        }
    }

    private void EnsureEndOffsetsCached(CellWheelRefs cell)
    {
        if (cell == null || cell.hasCachedEndOffsets || cell.numberTMP == null || cell.disc == null) return;
        RectTransform amt = cell.numberTMP.rectTransform;
        RectTransform parent = amt.parent as RectTransform;
        if (parent == null) return;

        Vector2 discCenter;
        if (cell.disc.parent == amt.parent)
        {
            discCenter = (Vector2)cell.disc.localPosition + cell.disc.rect.center;
        }
        else
        {
            if (!warnedDiscAmtParentMismatch)
            {
                warnedDiscAmtParentMismatch = true;
                Debug.LogWarning($"[ScatterBonusController] Disc and AmountText do not share the same parent on cell ({cell.col},{cell.row}). Falling back to TransformPoint.");
            }
            discCenter = parent.InverseTransformPoint(cell.disc.TransformPoint(cell.disc.rect.center));
        }
        Vector2 amtCenter = (Vector2)amt.localPosition + amt.rect.center;
        Vector2 delta = discCenter - amtCenter;
        cell.endOffsetMin = amt.offsetMin + delta;
        cell.endOffsetMax = amt.offsetMax + delta;
        cell.hasCachedEndOffsets = true;
    }

    private static void SetAmtOffsetsWithRise(CellWheelRefs cell, float rise)
    {
        if (cell == null || !cell.hasCachedEndOffsets || cell.numberTMP == null) return;
        RectTransform amt = cell.numberTMP.rectTransform;
        amt.offsetMin = cell.endOffsetMin + new Vector2(0f, rise);
        amt.offsetMax = cell.endOffsetMax + new Vector2(0f, rise);
    }
}
