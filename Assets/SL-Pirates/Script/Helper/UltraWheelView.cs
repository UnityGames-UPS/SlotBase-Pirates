using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

/// <summary>
/// Controls one Ultra big wheel: single wheel image + radial segment labels rotating together.
/// TODO: when the artist sends split parts (disc / pointer / hub), only the disc rotates
/// and the cyclic label-offset logic is replaced by stopping at stopIndex.
/// </summary>
public class UltraWheelView : MonoBehaviour
{
    [SerializeField] private RectTransform discRect;
    [SerializeField] private int segmentCount = 22;
    [SerializeField] private TMP_Text topSlotLabel;

    public RectTransform DiscRect => discRect;

    private void OnEnable()
    {
        if (discRect != null && topSlotLabel != null)
        {
            var seg0 = discRect.Find("Seg_0");
            if (seg0 != null) seg0.gameObject.SetActive(false);
            topSlotLabel.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Re-assigns segment label texts so label 0 (top under pointer at rotation 0)
    /// displays awards[offset], spreads values across segments, and ensures no two
    /// neighbouring segments (including wrap-around) display equal values.
    /// </summary>
    public void ApplyCyclicAwards(List<int> awards, int offset = 0)
    {
        if (discRect == null) return;

        int[] values = BuildNonAdjacentValues(awards, segmentCount, offset);
        for (int k = 0; k < segmentCount; k++)
        {
            var lbl = discRect.Find("Seg_" + k)?.GetComponent<TMP_Text>();
            if (lbl == null) continue;
            lbl.text = values != null
                ? values[k].ToString(CultureInfo.InvariantCulture)
                : "--";
        }

        if (topSlotLabel != null)
        {
            var seg0 = discRect.Find("Seg_0");
            if (seg0 != null) seg0.gameObject.SetActive(false);
            topSlotLabel.text = values != null
                ? values[0].ToString(CultureInfo.InvariantCulture)
                : "--";
            topSlotLabel.gameObject.SetActive(true);
        }
        else
        {
            var seg0 = discRect.Find("Seg_0");
            if (seg0 != null) seg0.gameObject.SetActive(true);
        }
    }

    private static int[] BuildNonAdjacentValues(List<int> awards, int count, int offset)
    {
        if (awards == null || awards.Count == 0 || count <= 0) return null;

        int n = awards.Count;
        int startIdx = ((offset % n) + n) % n;
        int[] result = new int[count];

        // Fill round-robin passes starting at startIdx, interleaving tail remainder
        int[] rotated = new int[n];
        for (int i = 0; i < n; i++)
        {
            rotated[i] = awards[(startIdx + i) % n];
        }

        int fullPasses = count / n;
        int rem = count % n;
        int write = 0;
        for (int p = 0; p < fullPasses; p++)
        {
            for (int i = 0; i < n; i++)
            {
                result[write++] = rotated[i];
            }
        }
        if (rem > 0)
        {
            int step = Mathf.Max(1, n / rem);
            int idx = 1 % n;
            for (int r = 0; r < rem; r++)
            {
                result[write++] = rotated[(idx + r * step) % n];
            }
        }

        // Repair any adjacent equal values (keeping index 0 locked as the awarded top value)
        for (int pass = 0; pass < 3; pass++)
        {
            bool changed = false;
            for (int k = 0; k < count; k++)
            {
                int next = (k + 1) % count;
                if (result[k] != result[next]) continue;

                int fixIdx = next == 0 ? k : next;
                int prevIdx = (fixIdx - 1 + count) % count;
                int afterIdx = (fixIdx + 1) % count;
                int badVal = result[fixIdx];

                for (int j = 1; j < count; j++)
                {
                    if (j == fixIdx || result[j] == badVal) continue;
                    int jPrev = (j - 1 + count) % count;
                    int jNext = (j + 1) % count;
                    if (result[j] != result[prevIdx] && result[j] != result[afterIdx] &&
                        badVal != result[jPrev] && badVal != result[jNext])
                    {
                        result[fixIdx] = result[j];
                        result[j] = badVal;
                        changed = true;
                        break;
                    }
                }
            }
            if (!changed) break;
        }

        return result;
    }

    /// <summary>
    /// Spins exact full turns (5 * 360 deg, ease-out + overshoot-settle) so rotation always ends at 0
    /// and the baked pointer, crown, and hub remain upright at the top.
    /// </summary>
    public IEnumerator SpinFullTurns(float duration)
    {
        if (discRect == null) yield break;

        if (topSlotLabel != null)
        {
            topSlotLabel.gameObject.SetActive(false);
            var seg0 = discRect.Find("Seg_0");
            if (seg0 != null) seg0.gameObject.SetActive(true);
        }

        discRect.localRotation = Quaternion.identity;
        float fullTurns = -1800f; // 5 * 360 CW
        float mainDur = Mathf.Max(0.4f, duration - 0.35f);

        AudioManager.Instance?.PlayWheelRotating();

        Sequence wheelSeq = DOTween.Sequence();
        wheelSeq.Append(discRect.DORotate(new Vector3(0f, 0f, -180f), 0.2f, RotateMode.FastBeyond360).SetEase(Ease.InQuad));
        wheelSeq.Append(discRect.DORotate(new Vector3(0f, 0f, fullTurns - 8f), mainDur, RotateMode.FastBeyond360).SetEase(Ease.OutCubic));
        wheelSeq.Append(discRect.DORotate(new Vector3(0f, 0f, fullTurns), 0.15f, RotateMode.FastBeyond360).SetEase(Ease.InOutSine));
        yield return wheelSeq.WaitForCompletion();

        AudioManager.Instance?.StopWheelRotating();
        discRect.localRotation = Quaternion.identity;

        if (topSlotLabel != null)
        {
            var seg0 = discRect.Find("Seg_0");
            if (seg0 != null) seg0.gameObject.SetActive(false);
            topSlotLabel.gameObject.SetActive(true);
        }
    }
}
