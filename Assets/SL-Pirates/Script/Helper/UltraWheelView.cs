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

    public RectTransform DiscRect => discRect;

    /// <summary>
    /// Re-assigns segment label texts cyclically so label 0 (top under baked pointer at rotation 0)
    /// displays awards[(0 + offset) % count] == awarded value at stopIndex.
    /// </summary>
    public void ApplyCyclicAwards(List<int> awards, int offset = 0)
    {
        if (discRect == null) return;
        for (int k = 0; k < segmentCount; k++)
        {
            var lbl = discRect.Find("Seg_" + k)?.GetComponent<TMP_Text>();
            if (lbl == null) continue;
            if (awards != null && awards.Count > 0)
            {
                int idx = ((k + offset) % awards.Count + awards.Count) % awards.Count;
                lbl.text = awards[idx].ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                lbl.text = "--";
            }
        }
    }

    /// <summary>
    /// Spins exact full turns (5 * 360 deg, ease-out + overshoot-settle) so rotation always ends at 0
    /// and the baked pointer, crown, and hub remain upright at the top.
    /// </summary>
    public IEnumerator SpinFullTurns(float duration)
    {
        if (discRect == null) yield break;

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
    }
}
