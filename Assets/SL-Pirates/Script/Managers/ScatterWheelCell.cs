using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Holds static Inspector references for a single cell's ScatterWheel.
/// segLabels[s] must sit at s * 45 degrees clockwise from the top of the disc (Seg_0 at the top),
/// because the spin stop angle uses that order.
/// </summary>
public class ScatterWheelCell : MonoBehaviour
{
    [SerializeField] private RectTransform disc;
    [SerializeField] private GameObject wheel;
    [SerializeField] private RectTransform plate;
    [SerializeField] private TMP_Text amountText;
    [SerializeField] private SpriteNumberText legacyAmount;   // old "Amount" under Plate, keep for fallback
    [SerializeField] private TMP_Text[] segLabels = new TMP_Text[8]; // Seg_0..Seg_7 in stop order
    [SerializeField] private ImageAnimation particle;
    [SerializeField] private Image coverDisc;
    [Tooltip("Copy of the symbol drawn above the particle, so the sparkles sit behind the logo.")]
    [SerializeField] private Image symbolFront;
    [SerializeField] private Image symbolSource;   // the SlotIcon root Image

    public RectTransform Disc => disc;
    public GameObject Wheel => wheel;
    public RectTransform Plate => plate;
    public TMP_Text AmountText => amountText;
    public SpriteNumberText LegacyAmount => legacyAmount;
    public TMP_Text[] SegLabels => segLabels;
    public ImageAnimation Particle => particle;
    public Image CoverDisc => coverDisc;

    // One owner for the cell particle. symbolInFront: draw a copy of the symbol over the sparkles
    // (Ultra trigger). Scatter passes false because its wheel already sits above the particle.
    public void ShowParticle(bool symbolInFront)
    {
        if (particle != null)
        {
            particle.doLoopAnimation = true;
            particle.gameObject.SetActive(true);
            particle.StartAnimation();
        }
        if (symbolFront == null) return;
        bool show = symbolInFront && symbolSource != null && symbolSource.sprite != null;
        if (show)
        {
            symbolFront.sprite = symbolSource.sprite;
            symbolFront.color = symbolSource.color;
            symbolFront.preserveAspect = symbolSource.preserveAspect;
        }
        symbolFront.gameObject.SetActive(show);
    }

    public void HideParticle()
    {
        if (particle != null)
        {
            particle.StopAnimation();
            particle.gameObject.SetActive(false);
        }
        if (symbolFront != null) symbolFront.gameObject.SetActive(false);
    }
}
