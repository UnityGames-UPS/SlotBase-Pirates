using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class UltraBonusController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private UIManager uiManager;
    [SerializeField] private GameObject slotObject;

    [Header("Transition (Part 2)")]
    [SerializeField] private GameObject ultraTransitionRoot;
    [SerializeField] private ImageAnimation waterfallAnim;
    [SerializeField] private List<Sprite> waterfallSprites = new List<Sprite>();
    [SerializeField] private RectTransform transitionTitleRect;
    [SerializeField] private CanvasGroup transitionFadeGroup;

    [Header("Bonus Reels Screen (Part 3)")]
    [SerializeField] private GameObject ultraBonusRoot;
    [SerializeField] private RectTransform pressPanelRect;
    [SerializeField] private CanvasGroup pressPanelGroup;
    [SerializeField] private Sprite[] wheelIconSprites = new Sprite[3];   // 1..3 Ultra Slot Wheel
    [SerializeField] private Sprite[] wheelBadgeSprites = new Sprite[3];  // 1..3 Number badges

    [Header("Cell Grid (5x3)")]
    [SerializeField] private Transform cellsContainer;

    private Image[,] cellIcons;
    private Image[,] cellBadges;
    private bool startPressed;
    private Tween pressPulseTween;
    private readonly List<Tween> activeTweens = new List<Tween>();

    public bool IsActive { get; private set; }

    public IEnumerator PlayUltraBonus(UltraWheelResult result, System.Action onComplete)
    {
        if (result == null || !result.isTriggered)
        {
            onComplete?.Invoke();
            yield break;
        }

        IsActive = true;
        EnsureCells();

        // PART 2 — Transition
        if (ultraTransitionRoot != null)
        {
            ultraTransitionRoot.SetActive(true);
            if (transitionFadeGroup != null) transitionFadeGroup.alpha = 0f;
            if (transitionTitleRect != null)
            {
                transitionTitleRect.gameObject.SetActive(false);
                transitionTitleRect.localScale = Vector3.one * 0.5f;
            }

            if (waterfallAnim != null && waterfallSprites != null && waterfallSprites.Count > 0)
            {
                waterfallAnim.textureArray = waterfallSprites;
                waterfallAnim.doLoopAnimation = true;
                waterfallAnim.gameObject.SetActive(true);
                waterfallAnim.StartAnimation();
            }

            yield return new WaitForSeconds(1.5f);

            if (transitionTitleRect != null)
            {
                transitionTitleRect.gameObject.SetActive(true);
                transitionTitleRect.localScale = Vector3.one * 0.5f;
                Sequence titleSeq = DOTween.Sequence();
                titleSeq.Append(transitionTitleRect.DOScale(1.05f, 0.35f).SetEase(Ease.OutBack));
                titleSeq.Append(transitionTitleRect.DOScale(1.0f, 0.15f).SetEase(Ease.InOutSine));
                yield return titleSeq.WaitForCompletion();
            }

            yield return new WaitForSeconds(1.0f);

            if (transitionFadeGroup != null)
            {
                yield return transitionFadeGroup.DOFade(1f, 0.25f).WaitForCompletion();
            }

            if (waterfallAnim != null)
            {
                waterfallAnim.StopAnimation();
                waterfallAnim.gameObject.SetActive(false);
            }
            if (transitionTitleRect != null) transitionTitleRect.gameObject.SetActive(false);
        }

        // PART 3 — Bonus reels screen
        if (slotObject != null) slotObject.SetActive(false);
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(true);
        ClearAllCells();

        if (pressPanelRect != null)
        {
            pressPanelRect.gameObject.SetActive(true);
            pressPanelRect.localScale = Vector3.one;
            if (pressPanelGroup != null) pressPanelGroup.alpha = 1f;
            pressPulseTween?.Kill();
            pressPulseTween = pressPanelRect
                .DOScale(1.05f, 0.4f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        if (transitionFadeGroup != null)
        {
            yield return transitionFadeGroup.DOFade(0f, 0.25f).WaitForCompletion();
        }
        if (ultraTransitionRoot != null) ultraTransitionRoot.SetActive(false);

        // Wait for player to press START (button or Space)
        startPressed = false;
        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = OnStartPressed;
            uiManager.SetSpinButtonState(SpinButtonState.Start);
            uiManager.SetSpinButtonInteractable(true);
        }

        while (!startPressed)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                OnStartPressed();
            }
            yield return null;
        }

        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.SetSpinButtonInteractable(false);
        }

        pressPulseTween?.Kill();
        pressPulseTween = null;

        if (pressPanelRect != null)
        {
            if (pressPanelGroup != null)
            {
                yield return pressPanelGroup.DOFade(0f, 0.2f).WaitForCompletion();
            }
            pressPanelRect.gameObject.SetActive(false);
        }

        // Spin the 5 bonus reels and stop left-to-right 0.3s apart
        bool[] reelStopped = new bool[5];
        var spinCoros = new Coroutine[5];
        for (int col = 0; col < 5; col++)
        {
            int c = col;
            spinCoros[c] = StartCoroutine(SpinBonusReelRoutine(c, () => reelStopped[c]));
        }

        for (int col = 0; col < 5; col++)
        {
            float delay = col == 0 ? 0.6f : 0.3f;
            yield return new WaitForSeconds(delay);
            reelStopped[col] = true;

            for (int row = 0; row < 3; row++)
            {
                int wheelType = 0;
                if (result.bonusReels != null && col < result.bonusReels.Count &&
                    result.bonusReels[col] != null && row < result.bonusReels[col].Count)
                {
                    wheelType = result.bonusReels[col][row];
                }
                SetLandedCell(col, row, wheelType);
            }
            AudioManager.Instance?.PlayReelStop();
        }

        yield return new WaitForSeconds(1.0f);
        OnBonusReelsComplete(result, onComplete);
    }

    public void OnStartPressed()
    {
        if (!IsActive) return;
        AudioManager.Instance?.PlayPrimaryActionButton();
        startPressed = true;
    }

    private void OnBonusReelsComplete(UltraWheelResult result, System.Action onComplete)
    {
        Debug.Log($"[UltraBonusController] OnBonusReelsComplete() reached (C1 end). wheelSpins={result?.wheelSpins?.Count ?? 0}, totalAward={result?.totalAward ?? 0:F2}");

        CleanupAll();
        if (ultraBonusRoot != null) ultraBonusRoot.SetActive(false);
        if (slotObject != null) slotObject.SetActive(true);
        if (uiManager != null)
        {
            uiManager.OnUltraStartPressed = null;
            uiManager.SetSpinButtonState(SpinButtonState.Spin);
            uiManager.SetSpinButtonInteractable(true);
        }

        IsActive = false;
        onComplete?.Invoke();
    }

    private IEnumerator SpinBonusReelRoutine(int col, System.Func<bool> isStopped)
    {
        while (!isStopped())
        {
            for (int row = 0; row < 3; row++)
            {
                var icon = cellIcons[col, row];
                var badge = cellBadges[col, row];
                if (badge != null) badge.gameObject.SetActive(false);
                if (icon != null && wheelIconSprites != null && wheelIconSprites.Length >= 3)
                {
                    int rnd = Random.Range(0, 3);
                    icon.sprite = wheelIconSprites[rnd];
                    icon.gameObject.SetActive(icon.sprite != null);
                    icon.transform.localScale = Vector3.one;
                }
            }
            yield return new WaitForSeconds(0.08f);
        }
    }

    private void SetLandedCell(int col, int row, int wheelType)
    {
        var icon = cellIcons[col, row];
        var badge = cellBadges[col, row];
        if (icon == null) return;

        if (wheelType >= 1 && wheelType <= 3)
        {
            int idx = wheelType - 1;
            icon.sprite = (wheelIconSprites != null && idx < wheelIconSprites.Length) ? wheelIconSprites[idx] : null;
            icon.gameObject.SetActive(icon.sprite != null);
            icon.transform.localScale = Vector3.zero;
            Sequence pop = DOTween.Sequence();
            pop.Append(icon.transform.DOScale(1.1f, 0.15f).SetEase(Ease.OutQuad));
            pop.Append(icon.transform.DOScale(1.0f, 0.10f).SetEase(Ease.InOutSine));
            activeTweens.Add(pop);

            if (badge != null)
            {
                badge.sprite = (wheelBadgeSprites != null && idx < wheelBadgeSprites.Length) ? wheelBadgeSprites[idx] : null;
                badge.gameObject.SetActive(badge.sprite != null);
            }
        }
        else
        {
            icon.gameObject.SetActive(false);
            if (badge != null) badge.gameObject.SetActive(false);
        }
    }

    private void ClearAllCells()
    {
        if (cellIcons == null) return;
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                if (cellIcons[c, r] != null)
                {
                    cellIcons[c, r].transform.DOKill();
                    cellIcons[c, r].transform.localScale = Vector3.one;
                    cellIcons[c, r].gameObject.SetActive(false);
                }
                if (cellBadges[c, r] != null) cellBadges[c, r].gameObject.SetActive(false);
            }
        }
    }

    private void CleanupAll()
    {
        pressPulseTween?.Kill();
        pressPulseTween = null;
        foreach (var tw in activeTweens) tw?.Kill();
        activeTweens.Clear();
        ClearAllCells();
    }

    private void EnsureCells()
    {
        if (cellIcons != null) return;
        cellIcons = new Image[5, 3];
        cellBadges = new Image[5, 3];
        if (cellsContainer == null) return;

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 3; r++)
            {
                var cellT = cellsContainer.Find($"Cell_{c}_{r}");
                if (cellT == null) continue;
                cellIcons[c, r] = cellT.Find("Icon")?.GetComponent<Image>();
                cellBadges[c, r] = cellT.Find("Badge")?.GetComponent<Image>();
            }
        }
    }
}
