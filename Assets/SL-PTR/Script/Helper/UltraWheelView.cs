using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using TMPro;
using DG.Tweening;

/// <summary>
/// Controls one Ultra big wheel: single wheel image + radial segment labels rotating together.
/// Label count and top-segment index come from the existing hierarchy/list with no hardcoded positions.
/// </summary>
public class UltraWheelView : MonoBehaviour
{
    [SerializeField] private RectTransform discRect;
    [SerializeField] private int topSegmentIndex = 0;
    [SerializeField] private List<TMP_Text> segmentLabels = new List<TMP_Text>();
    [SerializeField] private TMP_Text topSlotLabel;

    private Sequence activeSpinSeq;

    public RectTransform DiscRect => discRect;

    private void Awake()
    {
        EnsureSegmentLabels();
        SetTopLabelMode(atRest: true);
    }

    private void OnEnable()
    {
        EnsureSegmentLabels();
        SetTopLabelMode(atRest: true);
    }

    private void OnDisable()
    {
        if (activeSpinSeq != null && activeSpinSeq.IsActive())
        {
            activeSpinSeq.Kill();
            activeSpinSeq = null;
        }
        AudioManager.Instance?.StopWheelRotating();
        if (discRect != null) discRect.localRotation = Quaternion.identity;
        SetTopLabelMode(atRest: true);
    }

    private void EnsureSegmentLabels()
    {
        if (discRect == null) return;
        if (segmentLabels != null && segmentLabels.Count > 0)
        {
            segmentLabels.RemoveAll(l => l == null);
            if (segmentLabels.Count > 0) return;
        }

        segmentLabels = new List<TMP_Text>();
        var indexed = new List<KeyValuePair<int, TMP_Text>>();
        var fallback = new List<TMP_Text>();

        for (int i = 0; i < discRect.childCount; i++)
        {
            var child = discRect.GetChild(i);
            var tmp = child.GetComponent<TMP_Text>();
            if (tmp == null) continue;

            if (child.name.StartsWith("Seg_") && int.TryParse(child.name.Substring(4), NumberStyles.Integer, CultureInfo.InvariantCulture, out int segIdx))
            {
                indexed.Add(new KeyValuePair<int, TMP_Text>(segIdx, tmp));
            }
            else
            {
                fallback.Add(tmp);
            }
        }

        if (indexed.Count > 0)
        {
            indexed.Sort((a, b) => a.Key.CompareTo(b.Key));
            for (int i = 0; i < indexed.Count; i++)
            {
                segmentLabels.Add(indexed[i].Value);
            }
        }
        else
        {
            segmentLabels.AddRange(fallback);
        }
    }

    private int GetNormalizedTopIndex()
    {
        if (segmentLabels == null || segmentLabels.Count == 0) return -1;
        int n = segmentLabels.Count;
        return ((topSegmentIndex % n) + n) % n;
    }

    private void SetTopLabelMode(bool atRest)
    {
        EnsureSegmentLabels();
        int topIdx = GetNormalizedTopIndex();
        TMP_Text discTopLabel = (topIdx >= 0 && topIdx < segmentLabels.Count) ? segmentLabels[topIdx] : null;

        if (topSlotLabel != null)
        {
            if (discTopLabel != null) discTopLabel.gameObject.SetActive(!atRest);
            topSlotLabel.gameObject.SetActive(atRest);
        }
        else if (discTopLabel != null)
        {
            discTopLabel.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Re-assigns existing segment label texts so the top segment displays awards[offset],
    /// spreads values evenly without adjacent equal neighbours, and enforces single top-label visibility.
    /// </summary>
    public void ApplyCyclicAwards(List<int> awards, int offset = 0)
    {
        EnsureSegmentLabels();
        if (segmentLabels == null || segmentLabels.Count == 0) return;

        int count = segmentLabels.Count;
        int topIdx = GetNormalizedTopIndex();
        int[] values = BuildNonAdjacentValues(awards, count, offset);

        for (int i = 0; i < count; i++)
        {
            var lbl = segmentLabels[(topIdx + i) % count];
            if (lbl == null) continue;
            lbl.text = values != null
                ? StackDigits(values[i])
                : "0";
        }

        if (topSlotLabel != null)
        {
            topSlotLabel.text = values != null
                ? values[0].ToString(CultureInfo.InvariantCulture)
                : "0";
        }

        SetTopLabelMode(atRest: true);
    }

    // Reference style: one digit per line, read from the rim inward.
    private static string StackDigits(int value)
    {
        string s = value.ToString(CultureInfo.InvariantCulture);
        var sb = new System.Text.StringBuilder(s.Length * 2);
        for (int i = 0; i < s.Length; i++)
        {
            if (i > 0) sb.Append('\n');
            sb.Append(s[i]);
        }
        return sb.ToString();
    }

    private static int[] BuildNonAdjacentValues(List<int> awards, int count, int offset)
    {
        if (awards == null || awards.Count == 0 || count <= 0) return null;

        int n = awards.Count;
        int startIdx = ((offset % n) + n) % n;
        int[] result = new int[count];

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
    /// Spins exact full turns (5 * 360 deg, ease-out + overshoot-settle) so rotation always ends at 0.
    /// Shows the rotating disc top label during spin and restores TopSlotLabel once stopped.
    /// </summary>
    public IEnumerator SpinFullTurns(float duration)
    {
        if (discRect == null) yield break;

        if (activeSpinSeq != null && activeSpinSeq.IsActive())
        {
            activeSpinSeq.Kill();
            activeSpinSeq = null;
        }

        SetTopLabelMode(atRest: false);

        discRect.localRotation = Quaternion.identity;
        float fullTurns = -1800f;
        float mainDur = Mathf.Max(0.4f, duration - 0.35f);

        AudioManager.Instance?.PlayWheelRotating();

        // Drive one unwrapped angle (DORotate + FastBeyond360 reads the wrapped start angle and adds extra turns at the end).
        float angle = 0f;
        System.Action<float> apply = a => { angle = a; discRect.localEulerAngles = new Vector3(0f, 0f, a); };
        activeSpinSeq = DOTween.Sequence();
        activeSpinSeq.Append(DOTween.To(() => angle, x => apply(x), -180f, 0.2f).SetEase(Ease.InQuad));
        activeSpinSeq.Append(DOTween.To(() => angle, x => apply(x), fullTurns - 8f, mainDur).SetEase(Ease.OutCubic));
        activeSpinSeq.Append(DOTween.To(() => angle, x => apply(x), fullTurns, 0.15f).SetEase(Ease.InOutSine));
        yield return activeSpinSeq.WaitForCompletion();
        activeSpinSeq = null;

        AudioManager.Instance?.StopWheelRotating();
        discRect.localRotation = Quaternion.identity;

        SetTopLabelMode(atRest: true);
    }
}
