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
    [SerializeField] private float wheelStaggerDelay = 0.3f;
    [SerializeField] private float postStopDelay = 1.0f;

    private class CellWheelRefs
    {
        public GameObject root;
        public RectTransform disc;
        public GameObject wheel;
        public RectTransform plate;
        public SpriteNumberText numberText;
        public TMP_Text numberTMP;
        public TextMeshProUGUI[] segLabels;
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
        AudioManager.Instance?.EnterBonusMusic();

        // 1. Dim all non-scatter cells and hide scatter symbols/animations in scatter cells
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

        // 2. Show ScatterWheel with Disc only on each scatter cell, appear scale 0->1.1->1.0 (0.25s, staggered 0.1s),
        // then spin Disc (0.2s ease-in -> ease-out + overshoot settle)
        int stoppedCount = 0;
        bool spinAudioStarted = false;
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
            cell.root.transform.localScale = Vector3.one * 0.8f;
            Sequence appearSeq = DOTween.Sequence();
            appearSeq.Append(cell.root.transform.DOScale(1.08f, 0.15f).SetEase(Ease.OutQuad));
            appearSeq.Append(cell.root.transform.DOScale(1.0f, 0.10f).SetEase(Ease.InOutSine));
            activeTweens.Add(appearSeq);

            if (cell.disc != null)
            {
                cell.disc.gameObject.SetActive(true);
                cell.disc.localRotation = Quaternion.identity;
                PopulateDiscSegments(cell, spin.wheelIndex);
            }
            if (cell.wheel != null) cell.wheel.SetActive(false);
            if (cell.plate != null)
            {
                cell.plate.gameObject.SetActive(false);
                cell.plate.localScale = Vector3.one;
                if (cell.numberTMP != null) SpriteFontNumber.Set(cell.numberTMP, spin.awardValue);
            }

            float startDelay = i * wheelStaggerDelay;
            if (cell.disc != null)
            {
                int stopIdx = Mathf.Clamp(spin.stopIndex, 0, 7);
                float targetZ = -1800f + stopIdx * 45f;
                float mainSpinDur = Mathf.Max(0.4f, wheelSpinDuration - 0.35f);
                Sequence spinSeq = DOTween.Sequence();
                spinSeq.SetDelay(startDelay);
                if (!spinAudioStarted)
                {
                    spinAudioStarted = true;
                    spinSeq.AppendCallback(() => AudioManager.Instance?.PlayWheelRotating());
                }
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, -180f), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, targetZ - 8f), mainSpinDur, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
                spinSeq.Append(cell.disc.DORotate(new Vector3(0f, 0f, targetZ), 0.15f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine));
                spinSeq.OnComplete(() =>
                {
                    AudioManager.Instance?.PlayWheelStop();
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
        AudioManager.Instance?.StopWheelRotating();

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
        AudioManager.Instance?.StopWheelRotating();
        AudioManager.Instance?.ExitBonusMusic();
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
            slotView.HideWinBoxes();
            slotView.RestoreAllSymbolColors(killTweens: true);
        }
    }

    private void OnDestroy()
    {
        CleanupWheelsAndRestore();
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
                    refs.numberTMP = refs.plate.Find("AmountText")?.GetComponent<TMP_Text>();
                    if (refs.numberTMP != null && refs.numberText != null)
                    {
                        refs.numberText.gameObject.SetActive(false);
                    }
                }
                cellWheels[c, r] = refs;
            }
        }
    }

    private void PopulateDiscSegments(CellWheelRefs cell, int wheelIndex)
    {
        if (cell == null || cell.disc == null) return;
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();

        float discSize = Mathf.Min(cell.disc.rect.width, cell.disc.rect.height);
        if (discSize < 10f) discSize = 210f;
        float radius = discSize * 0.34f;

        if (cell.segLabels == null || cell.segLabels.Length != 8)
        {
            cell.segLabels = new TextMeshProUGUI[8];
            for (int s = 0; s < 8; s++)
            {
                string segName = "Seg_" + s;
                Transform existing = cell.disc.Find(segName);
                GameObject go = existing != null ? existing.gameObject : new GameObject(segName, typeof(RectTransform));
                if (existing == null)
                {
                    go.transform.SetParent(cell.disc, false);
                }
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(72f, 34f);

                var tmp = go.GetComponent<TextMeshProUGUI>();
                if (tmp == null) tmp = go.AddComponent<TextMeshProUGUI>();
                if (tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontSize = 24f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = Color.white;
                if (tmp.font != null)
                {
                    tmp.outlineWidth = 0.28f;
                    tmp.outlineColor = new Color32(0, 0, 0, 255);
                }
                tmp.raycastTarget = false;
                tmp.enableWordWrapping = false;
                cell.segLabels[s] = tmp;
            }
        }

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
            if (tmp == null) continue;
            float cwDeg = s * 45f;
            float rad = cwDeg * Mathf.Deg2Rad;
            var rt = tmp.rectTransform;
            rt.anchoredPosition = new Vector2(Mathf.Sin(rad) * radius, Mathf.Cos(rad) * radius);
            rt.localEulerAngles = new Vector3(0f, 0f, -cwDeg);

            if (awards != null && s < awards.Count)
            {
                double val = awards[s] * betPerLine;
                tmp.text = val.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                tmp.text = "";
            }
        }
    }
}
