using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ScatterBonusController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SlotView slotView;
    [SerializeField] private UIManager uiManager;

    [Header("Timing")]
    [SerializeField] private float wheelSpinDuration = 2.0f;
    [SerializeField] private float wheelStaggerDelay = 0.3f;
    [SerializeField] private float postStopDelay = 1.0f;

    private class CellWheelRefs
    {
        public GameObject root;
        public RectTransform disc;
        public GameObject wheel;
        public RectTransform plate;
        public SpriteNumberText numberText;
    }

    private CellWheelRefs[,] cellWheels;
    private readonly List<Tween> activeTweens = new List<Tween>();

    public bool IsActive { get; private set; }

    public IEnumerator PlayScatterBonus(ScatterBonusResult bonus, System.Action onComplete)
    {
        if (bonus == null || !bonus.isTriggered)
        {
            onComplete?.Invoke();
            yield break;
        }

        EnsureCellWheels();
        IsActive = true;

        var triggers = bonus.triggerPositions ?? new List<ServerPosition>();
        var spins = bonus.wheelSpins ?? new List<ScatterWheelSpin>();
        if (triggers.Count != spins.Count)
        {
            Debug.LogWarning($"[ScatterBonusController] triggerPositions count ({triggers.Count}) != wheelSpins count ({spins.Count}); using smaller count.");
        }
        int pairCount = Mathf.Min(triggers.Count, spins.Count);

        if (pairCount <= 0)
        {
            IsActive = false;
            onComplete?.Invoke();
            yield break;
        }

        // 1. Dim all non-scatter cells and hide scatter symbols/animations in scatter cells
        var scatterFlatPositions = new List<int>(pairCount);
        for (int i = 0; i < pairCount; i++)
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
        }

        // 2. Show ScatterWheel with Disc only on each scatter cell, appear scale 0->1.1->1.0 (0.25s, staggered 0.1s),
        // then spin Disc (0.2s ease-in -> ease-out + overshoot settle)
        AudioManager.Instance?.PlayWheelAppear();

        int stoppedCount = 0;
        for (int i = 0; i < pairCount; i++)
        {
            var pos = triggers[i];
            var spin = spins[i];
            if (pos == null || spin == null || pos.col < 0 || pos.col >= 5 || pos.row < 0 || pos.row >= 3)
            {
                stoppedCount++;
                continue;
            }

            if (slotView != null)
            {
                slotView.SetCellSymbolHidden(pos.col, pos.row, true);
            }

            var cell = cellWheels[pos.col, pos.row];
            if (cell == null || cell.root == null)
            {
                stoppedCount++;
                continue;
            }

            cell.root.SetActive(true);
            cell.root.transform.localScale = Vector3.zero;
            float appearDelay = i * 0.1f;
            Sequence appearSeq = DOTween.Sequence();
            appearSeq.SetDelay(appearDelay);
            appearSeq.Append(cell.root.transform.DOScale(1.1f, 0.15f).SetEase(Ease.OutQuad));
            appearSeq.Append(cell.root.transform.DOScale(1.0f, 0.10f).SetEase(Ease.InOutSine));
            activeTweens.Add(appearSeq);

            if (cell.disc != null)
            {
                cell.disc.gameObject.SetActive(true);
                cell.disc.localRotation = Quaternion.identity;
            }
            if (cell.wheel != null) cell.wheel.SetActive(false);
            if (cell.plate != null)
            {
                cell.plate.gameObject.SetActive(false);
                cell.plate.localScale = Vector3.one;
            }

            float startDelay = i * wheelStaggerDelay;
            if (cell.disc != null)
            {
                double awardVal = spin.awardValue;
                float mainSpinDur = Mathf.Max(0.4f, wheelSpinDuration - 0.35f);
                Sequence spinSeq = DOTween.Sequence();
                spinSeq.SetDelay(startDelay);
                spinSeq.AppendCallback(() => AudioManager.Instance?.PlayWheelSegmentTick());
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, -180f), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, -1808f), mainSpinDur, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, -1800f), 0.15f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine));
                spinSeq.OnComplete(() =>
                {
                    AudioManager.Instance?.PlayReelStop();
                    if (cell.disc != null) cell.disc.gameObject.SetActive(false);
                    if (cell.wheel != null) cell.wheel.SetActive(true);
                    if (cell.plate != null)
                    {
                        cell.plate.gameObject.SetActive(true);
                        cell.plate.localScale = Vector3.zero;

                        Sequence platePop = DOTween.Sequence();
                        platePop.Append(cell.plate.DOScale(1.15f, 0.12f).SetEase(Ease.OutQuad));
                        platePop.Append(cell.plate.DOScale(1.0f, 0.08f).SetEase(Ease.InOutSine));
                        activeTweens.Add(platePop);

                        if (cell.numberText != null)
                        {
                            cell.numberText.SetValue(0);
                            Tween numTween = DOVirtual.Float(0f, (float)awardVal, 0.4f, val =>
                            {
                                if (cell.numberText != null) cell.numberText.SetValue(val);
                            }).OnComplete(() =>
                            {
                                if (cell.numberText != null) cell.numberText.SetValue(awardVal);
                            });
                            activeTweens.Add(numTween);
                        }
                    }
                    stoppedCount++;
                });
                activeTweens.Add(spinSeq);
            }
            else
            {
                stoppedCount++;
            }
        }

        while (stoppedCount < pairCount)
        {
            yield return null;
        }

        // 3. Wait 1.0s after last stop
        yield return new WaitForSeconds(postStopDelay);

        // 4. Show Congratulations popup with totalAward and wait for close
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

        // 5. Cleanup: hide all ScatterWheels, restore symbols/colours
        CleanupWheelsAndRestore();
        IsActive = false;
        onComplete?.Invoke();
    }

    public void ForceStop()
    {
        StopAllCoroutines();
        CleanupWheelsAndRestore();
        IsActive = false;
    }

    private void CleanupWheelsAndRestore()
    {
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
                    if (cell != null && cell.root != null)
                    {
                        cell.root.SetActive(false);
                    }
                }
            }
        }

        if (slotView != null)
        {
            slotView.RestoreAllSymbolColors(killTweens: true);
        }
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
                Transform cellParent = slotView.GetCellOverlayParent(c, r);
                if (cellParent == null) continue;
                Transform sw = cellParent.Find("ScatterWheel");
                if (sw == null) continue;

                var refs = new CellWheelRefs
                {
                    root = sw.gameObject,
                    disc = sw.Find("Disc") as RectTransform,
                    wheel = sw.Find("Wheel")?.gameObject,
                    plate = sw.Find("Plate") as RectTransform
                };
                if (refs.plate != null)
                {
                    refs.numberText = refs.plate.GetComponentInChildren<SpriteNumberText>(true);
                }
                cellWheels[c, r] = refs;
            }
        }
    }
}
