using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// One slot of an Ultra bonus lane. Owns its parts and behaviour; UltraBonusController only calls the public methods.
//   UltraLaneSlot (root)  - position, show/hide, pop scale
//    |- WheelArt          - wheel icon, the only part that rotates on Z
//    |- Particle Effect   - ImageAnimation, off until the wheel spins
//    '- Badge             - number, never rotates, drawn on top
public class UltraLaneSlot : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private Image wheelArt;
    [SerializeField] private ImageAnimation particle;
    [SerializeField] private Image badge;

    [Header("Wheel types 1..3 (index 0 = type 1)")]
    [SerializeField] private Sprite[] iconSprites = new Sprite[3];
    [SerializeField] private Sprite[] badgeSprites = new Sprite[3];

    [Header("Motion")]
    [Tooltip("Degrees per second the wheel art spins on Z.")]
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private bool spinClockwise = true;
    [Tooltip("Scale the slot starts from when it pops in.")]
    [SerializeField] private float popScale = 0.85f;
    [SerializeField] private float popDuration = 0.18f;

    private Tween spinTween;

    // Shows wheel type 1..3. Any other value shows the empty space.
    public void ShowWheel(int type, bool pop)
    {
        if (type < 1 || type > 3) { ShowEmpty(); return; }
        int idx = type - 1;

        gameObject.SetActive(true);
        if (wheelArt != null)
        {
            wheelArt.sprite = (iconSprites != null && idx < iconSprites.Length) ? iconSprites[idx] : null;
            wheelArt.rectTransform.localRotation = Quaternion.identity;
            wheelArt.gameObject.SetActive(wheelArt.sprite != null);
        }
        if (badge != null)
        {
            badge.sprite = (badgeSprites != null && idx < badgeSprites.Length) ? badgeSprites[idx] : null;
            badge.gameObject.SetActive(badge.sprite != null);
        }

        transform.DOKill();
        if (pop)
        {
            transform.localScale = Vector3.one * popScale;
            transform.DOScale(1f, popDuration).SetEase(Ease.OutBack);
        }
        else
        {
            transform.localScale = Vector3.one;
        }
    }

    // Empty space: nothing drawn, slot stays in place.
    public void ShowEmpty()
    {
        StopSpin();
        transform.DOKill();
        transform.localScale = Vector3.one;
        if (wheelArt != null) wheelArt.gameObject.SetActive(false);
        if (badge != null) badge.gameObject.SetActive(false);
    }

    // Wheel art rotates on Z and the particle effect plays. Matching hide: StopSpin.
    public void StartSpin()
    {
        StopSpin();
        if (wheelArt == null || !wheelArt.gameObject.activeSelf || spinSpeed <= 0f) return;

        float dir = spinClockwise ? -1f : 1f;
        spinTween = wheelArt.rectTransform
            .DOLocalRotate(new Vector3(0f, 0f, dir * 360f), 360f / spinSpeed, RotateMode.LocalAxisAdd)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Incremental);

        if (particle != null)
        {
            particle.gameObject.SetActive(true);
            particle.doLoopAnimation = true;
            particle.StartAnimation();
        }
    }

    public void StopSpin()
    {
        spinTween?.Kill();
        spinTween = null;
        if (wheelArt != null) wheelArt.rectTransform.localRotation = Quaternion.identity;
        if (particle != null)
        {
            particle.StopAnimation();
            particle.gameObject.SetActive(false);
        }
    }

    // Start-of-game state: everything off.
    public void ResetSlot()
    {
        StopSpin();
        transform.DOKill();
        transform.localScale = Vector3.one;
        if (wheelArt != null) wheelArt.gameObject.SetActive(false);
        if (badge != null) badge.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        spinTween?.Kill();
        spinTween = null;
    }
}