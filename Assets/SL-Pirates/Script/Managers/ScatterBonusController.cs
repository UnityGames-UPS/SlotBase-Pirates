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
    [SerializeField] private float appearDuration = 0.25f;
    [SerializeField] private float coverHold = 0.3f;
    [SerializeField] private float coverFadeDuration = 0.2f;
    [SerializeField] private float stopOvershootDeg = 12f;
    [SerializeField] private float stopSettleDuration = 0.3f;
    [SerializeField] private float popupDelay = 0.5f;

    [Header("Selected Number Animation")]
    [SerializeField] private float amountStartTop = 27f;
    [SerializeField] private float amountEndTop = 185f;
    [SerializeField] private float amountPopDuration = 0.2f;
    [SerializeField] private float amountSlideDuration = 0.35f;
    [SerializeField] private float amountBlinkLow = 0.3f;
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
    }

    private CellWheelRefs[,] cellWheels;
    private readonly List<Tween> activeTweens = new List<Tween>();
    private bool warnedMissingSegLabels;
    private bool hasActiveScatterDisplay;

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

        EnsureCellWheels();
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
            StartCoroutine(PlaySingleWheelRoutine(pair.pos, pair.spin, startDelay,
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
                }));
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
        onComplete?.Invoke();
    }

    private IEnumerator PlaySingleWheelRoutine(
        ServerPosition pos,
        ScatterWheelSpin spin,
        float startDelay,
        System.Action onSpinStart,
        System.Action onSpinStop,
        System.Action onSlideDone)
    {
        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        if (pos == null || spin == null || pos.col < 0 || pos.col >= 5 || pos.row < 0 || pos.row >= 3)
        {
            onSlideDone?.Invoke();
            yield break;
        }

        var cell = cellWheels[pos.col, pos.row];
        if (cell == null || cell.root == null)
        {
            onSlideDone?.Invoke();
            yield break;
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

        if (cell.particle != null)
        {
            cell.particle.doLoopAnimation = true;
            cell.particle.gameObject.SetActive(true);
            cell.particle.StartAnimation();
        }

        Sequence seq = DOTween.Sequence();
        // 1. Appear: root scale 0 -> 1 over appearDuration (Ease.OutBack)
        seq.Append(cell.root.transform.DOScale(1f, appearDuration).SetEase(Ease.OutBack));

        // 2. Cover hold & fade out (leave GameObject active)
        seq.AppendInterval(coverHold);
        if (coverImg != null)
        {
            seq.Append(coverImg.DOFade(0f, coverFadeDuration));
        }

        // 3. Spin (wind-up + main spin + overshoot settle)
        if (cell.disc != null)
        {
            int stopIdx = Mathf.Clamp(spin.stopIndex, 0, 7);
            float targetZ = -1800f + stopIdx * 45f;
            float mainSpinDur = Mathf.Max(0.4f, wheelSpinDuration - 0.35f);
            seq.AppendCallback(() => onSpinStart?.Invoke());
            seq.Append(cell.disc.DORotate(new Vector3(0f, 0f, -180f), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
            seq.Append(cell.disc.DORotate(new Vector3(0f, 0f, targetZ - stopOvershootDeg), mainSpinDur, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
            seq.Append(cell.disc.DORotate(new Vector3(0f, 0f, targetZ), stopSettleDuration, RotateMode.FastBeyond360).SetEase(Ease.OutBack));
            seq.AppendCallback(() => onSpinStop?.Invoke());
        }

        // 4. Number pop & slide
        if (cell.numberTMP != null)
        {
            var amtRt = cell.numberTMP.rectTransform;
            float topVal = amountStartTop;
            seq.AppendCallback(() =>
            {
                SpriteFontNumber.Set(cell.numberTMP, spin.awardValue);
                cell.numberTMP.DOKill();
                amtRt.DOKill();
                var col = cell.numberTMP.color;
                col.a = 1f;
                cell.numberTMP.color = col;
                SetRectTop(amtRt, amountStartTop);
                amtRt.localScale = Vector3.one * 0.6f;
                cell.numberTMP.gameObject.SetActive(true);
            });
            seq.Append(amtRt.DOScale(1f, amountPopDuration).SetEase(Ease.OutBack));
            seq.Append(DOTween.To(() => topVal, t => { topVal = t; SetRectTop(amtRt, t); }, amountEndTop, amountSlideDuration).SetEase(Ease.OutQuad));
        }

        seq.OnComplete(() =>
        {
            if (cell.numberTMP != null)
            {
                var blinkTw = cell.numberTMP.DOFade(amountBlinkLow, amountBlinkHalf)
                    .SetEase(Ease.Linear)
                    .SetLoops(-1, LoopType.Yoyo);
                activeTweens.Add(blinkTw);
            }
            onSlideDone?.Invoke();
        });

        activeTweens.Add(seq);
    }

    public void ForceStop()
    {
        StopAllCoroutines();
        ClearScatterWheels();
        IsActive = false;
    }

    public void ClearScatterWheels()
    {
        StopAllCoroutines();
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
                    var cell = cellWheels[c, r];
                    if (cell == null) continue;
                    if (cell.numberTMP != null)
                    {
                        cell.numberTMP.DOKill();
                        cell.numberTMP.rectTransform.DOKill();
                        var col = cell.numberTMP.color;
                        col.a = 1f;
                        cell.numberTMP.color = col;
                        SetRectTop(cell.numberTMP.rectTransform, amountEndTop);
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
                    if (cell.particle != null)
                    {
                        cell.particle.StopAnimation();
                        cell.particle.gameObject.SetActive(false);
                    }
                    if (cell.root != null)
                    {
                        cell.root.transform.DOKill();
                        cell.root.transform.localScale = Vector3.one;
                        cell.root.SetActive(false);
                    }
                    if (hasActiveScatterDisplay && slotView != null)
                    {
                        slotView.SetCellSymbolHidden(c, r, false);
                    }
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
                    particle = cellComp.Particle
                };
                if (refs.numberTMP != null && refs.numberText != null)
                {
                    refs.numberText.gameObject.SetActive(false);
                }
                cellWheels[c, r] = refs;
            }
        }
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

        double betPerLine = (gameManager != null && gameManager.currentBetAmount > 0)
            ? gameManager.currentBetAmount
            : 0.01;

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
                double val = awards[s] * betPerLine;
                if (tmp.spriteAsset != null)
                    SpriteFontNumber.Set(tmp, val, "0.##");
                else
                    tmp.text = val.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                tmp.text = "";
            }
        }
    }

    private static void SetRectTop(RectTransform rt, float top)
    {
        if (rt == null) return;
        float deltaY = (-top) - rt.offsetMax.y;
        rt.offsetMin = new Vector2(rt.offsetMin.x, rt.offsetMin.y + deltaY);
        rt.offsetMax = new Vector2(rt.offsetMax.x, -top);
    }
}
