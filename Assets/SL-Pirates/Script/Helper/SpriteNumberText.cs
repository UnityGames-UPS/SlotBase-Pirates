using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders a formatted decimal number ("0.00") using digit Sprites inside a HorizontalLayoutGroup.
/// </summary>
[RequireComponent(typeof(HorizontalLayoutGroup))]
public class SpriteNumberText : MonoBehaviour
{
    [Header("Digit Sprites (0-9 + dot)")]
    [SerializeField] private Sprite[] digitSprites = new Sprite[10];
    [SerializeField] private Sprite dotSprite;

    [Header("Layout")]
    [SerializeField] private float digitHeight = 40f;
    [SerializeField] private float spacing = -2f;
    [SerializeField] private bool addDropShadow = false;

    private readonly List<Image> pooledImages = new List<Image>();
    private HorizontalLayoutGroup layoutGroup;

    private void Awake()
    {
        EnsureLayoutGroup();
    }

    public void ConfigureSprites(Sprite[] digits, Sprite dot, float height = -1f)
    {
        if (digits != null && digits.Length >= 10)
        {
            digitSprites = digits;
        }
        if (dot != null)
        {
            dotSprite = dot;
        }
        if (height > 0f)
        {
            digitHeight = height;
        }
        EnsureLayoutGroup();
    }

    public void SetDropShadow(bool enabled)
    {
        addDropShadow = enabled;
        foreach (var img in pooledImages)
        {
            if (img == null) continue;
            var sh = img.GetComponent<Shadow>();
            if (enabled && sh == null)
            {
                sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
                sh.effectDistance = new Vector2(4f, -4f);
            }
            else if (sh != null)
            {
                sh.enabled = enabled;
            }
        }
    }

    public void SetValue(double value)
    {
        EnsureLayoutGroup();
        string formatted = value.ToString("0.00", CultureInfo.InvariantCulture);

        float refHeight = (digitSprites != null && digitSprites.Length > 0 && digitSprites[0] != null && digitSprites[0].rect.height > 0f)
            ? digitSprites[0].rect.height
            : 157f;

        int used = 0;
        foreach (char ch in formatted)
        {
            Sprite sp = null;
            if (ch >= '0' && ch <= '9')
            {
                int idx = ch - '0';
                if (digitSprites != null && idx < digitSprites.Length)
                    sp = digitSprites[idx];
            }
            else if (ch == '.')
            {
                sp = dotSprite;
            }

            if (sp == null) continue;

            Image img = GetOrCreateImage(used++);
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;

            float h = digitHeight * (sp.rect.height / refHeight);
            float w = sp.rect.height > 0f ? h * (sp.rect.width / sp.rect.height) : h;
            img.rectTransform.sizeDelta = new Vector2(w, h);
            img.gameObject.SetActive(true);
        }

        for (int i = used; i < pooledImages.Count; i++)
        {
            if (pooledImages[i] != null)
            {
                pooledImages[i].gameObject.SetActive(false);
            }
        }
    }

    private void EnsureLayoutGroup()
    {
        if (layoutGroup == null)
        {
            layoutGroup = GetComponent<HorizontalLayoutGroup>();
            if (layoutGroup == null)
            {
                layoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
            }
        }
        layoutGroup.childAlignment = TextAnchor.LowerCenter;
        layoutGroup.spacing = spacing;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;
    }

    private Image GetOrCreateImage(int index)
    {
        while (pooledImages.Count <= index)
        {
            var go = new GameObject($"Digit_{pooledImages.Count}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            if (addDropShadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
                sh.effectDistance = new Vector2(4f, -4f);
            }
            pooledImages.Add(img);
        }
        return pooledImages[index];
    }
}
