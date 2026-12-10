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

    public RectTransform Disc => disc;
    public GameObject Wheel => wheel;
    public RectTransform Plate => plate;
    public TMP_Text AmountText => amountText;
    public SpriteNumberText LegacyAmount => legacyAmount;
    public TMP_Text[] SegLabels => segLabels;
    public ImageAnimation Particle => particle;
    public Image CoverDisc => coverDisc;
}
