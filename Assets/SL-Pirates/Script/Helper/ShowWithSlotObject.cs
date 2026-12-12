using UnityEngine;

/// <summary>
/// Put this on SlotObject. The listed objects (the Pirate logos) are shown only while SlotObject is on screen
/// and resting in its place. They hide while it is off (bonus screens) or sliding in/out.
/// </summary>
public class ShowWithSlotObject : MonoBehaviour
{
    [Tooltip("Shown only while the base reels are on screen and not sliding (e.g. PirateLogoLandscape, PirateLogoPotray).")]
    [SerializeField] private GameObject[] linkedObjects;
    [Tooltip("How far (UI units) SlotObject may be from its resting position and still count as in place.")]
    [SerializeField] private float restTolerance = 1f;

    private RectTransform rt;
    private Vector2 restPos;
    private bool hasRest;
    private bool isShown;
    private bool initialized;

    private void Awake()
    {
        rt = transform as RectTransform;
        if (rt != null)
        {
            restPos = rt.anchoredPosition;
            hasRest = true;
        }
    }

    private void OnEnable() => Refresh();
    private void LateUpdate() => Refresh();
    private void OnDisable() => SetLinked(false);

    private void Refresh()
    {
        bool inPlace = !hasRest || (rt.anchoredPosition - restPos).sqrMagnitude <= restTolerance * restTolerance;
        SetLinked(inPlace);
    }

    private void SetLinked(bool show)
    {
        if (initialized && show == isShown) return;
        initialized = true;
        isShown = show;
        if (linkedObjects == null) return;
        foreach (var go in linkedObjects)
            if (go != null && go.activeSelf != show) go.SetActive(show);
    }
}
