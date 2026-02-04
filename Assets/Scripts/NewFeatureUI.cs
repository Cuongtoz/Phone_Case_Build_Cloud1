using System;
using System.Collections.Generic;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NewFeatureUI : MonoBehaviour
{
    [Header("Root")]
    [SerializeField] private CanvasGroup root;
    [SerializeField] private RectTransform banner;
    [SerializeField] private RectTransform itemUnlock;
    [SerializeField] private CanvasGroup tapToContinue;
    [SerializeField] private List<ToolRef> listTools;

    [Header("Name Pill")]
    [SerializeField] private RectTransform namePill;
    [SerializeField] private CanvasGroup nameGroup;
    [SerializeField] private TMP_Text nameText;

    // Tween refs
    private Sequence _intro;
    private Tween _idleChar;
    private Tween _idleTap;
    private Tween _idleName;
    private readonly List<Tween> _idleStars = new();    // để dùng sau nếu thêm star

    // Cached positions
    private Vector2 _bannerPos;
    private Vector3 _itemBasePos;
    private Vector2 _namePos;

    private Image ItemUnlockImage => itemUnlock.GetComponent<Image>();

    private void Awake()
    {
        if (banner)     _bannerPos   = banner.anchoredPosition;
        if (itemUnlock) _itemBasePos = itemUnlock.localPosition;
        if (namePill)   _namePos     = namePill.anchoredPosition;
    }

    private void OnDisable()
    {
        KillAll();
    }

    // ==============================
    //  PUBLIC API
    // ==============================

    public void SetUpUnlockItem(STEP tool)
    {
        var toolRef = listTools.Find(x => x.tool == tool);
        if (toolRef != null && ItemUnlockImage)
            ItemUnlockImage.sprite = toolRef.sprite;
    }

    public void SetIcon(Sprite icon)
    {
        if (ItemUnlockImage)
            ItemUnlockImage.sprite = icon;
    }

    public void SetName(string displayName)
    {
        if (!nameText) return;
        nameText.text = displayName;
        nameText.maxVisibleCharacters = 0;
    }

    [Button]
    public void PlayIntro()
    {
        KillAll();

        // Reset trạng thái
        root.gameObject.SetActive(true);
        if (root)
        {
            root.alpha = 1f; // giả sử popup đã được fade-in trước
        }

        if (banner)
            banner.anchoredPosition = _bannerPos + new Vector2(0, 280f);

        if (itemUnlock)
            itemUnlock.localScale = Vector3.zero;

        if (tapToContinue)
        {
            tapToContinue.alpha = 0f;
            tapToContinue.transform.localScale = Vector3.one * 0.9f;
        }

        if (nameGroup)
            nameGroup.alpha = 0f;

        if (namePill)
        {
            namePill.localScale = Vector3.one * 0.6f;
            namePill.anchoredPosition = _namePos + new Vector2(0, -60f);
        }

        if (nameText)
            nameText.maxVisibleCharacters = 0;

        // Intro sequence
        _intro = DOTween.Sequence();

        // Banner trượt xuống
        if (banner)
        {
            _intro.Join(
                banner.DOAnchorPos(_bannerPos, 0.55f)
                    .SetEase(Ease.OutBack, 1.4f)
            );
        }

        // Item unlock pop lên
        if (itemUnlock)
        {
            _intro.Insert(0.12f,
                itemUnlock.DOScale(1f, 0.55f)
                    .SetEase(Ease.OutBack)
            );
        }

        // Name pill + fade
        if (namePill && nameGroup)
        {
            _intro.Insert(0.28f,
                nameGroup.DOFade(1f, 0.25f)
            );
            _intro.Insert(0.28f,
                namePill.DOAnchorPos(_namePos, 0.35f)
                    .SetEase(Ease.OutCubic)
            );
            _intro.Insert(0.28f,
                namePill.DOScale(1.06f, 0.35f)
                    .SetEase(Ease.OutBack)
                    .OnComplete(() =>
                    {
                        namePill.DOScale(1f, 0.15f);
                    })
            );
        }

        // Type-on text
        if (nameText)
        {
            _intro.InsertCallback(0.33f, () =>
            {
                DOTween.To(
                        () => nameText.maxVisibleCharacters,
                        v => nameText.maxVisibleCharacters = v,
                        nameText.text.Length,
                        0.40f
                    )
                    .SetEase(Ease.Linear);
            });
        }

        // Tap to continue fade in
        if (tapToContinue)
        {
            _intro.Insert(0.45f,
                tapToContinue.DOFade(1f, 0.25f)
            );
        }

        // Khi intro xong → bắt đầu idle
        _intro.OnComplete(StartIdleLoops);
    }

    /// <summary>
    /// Đóng UI bằng animation nhỏ rồi disable gameObject.
    /// </summary>
    public void Hide(Action onDone = null)
    {
        KillIdlesOnly();

        var seq = DOTween.Sequence();

        if (tapToContinue)
            seq.Join(tapToContinue.DOFade(0, 0.15f));

        if (nameGroup)
            seq.Join(nameGroup.DOFade(0, 0.15f));

        if (namePill)
            seq.Join(namePill.DOScale(0.9f, 0.15f));

        if (itemUnlock)
            seq.Join(itemUnlock.DOScale(0.9f, 0.15f));

        if (banner)
            seq.Join(
                banner.DOAnchorPos(_bannerPos + new Vector2(0, 220f), 0.22f)
                    .SetEase(Ease.InQuad)
            );

        if (root)
            seq.Join(root.DOFade(0, 0.22f));

        seq.OnComplete(() =>
        {
            onDone?.Invoke();
            gameObject.SetActive(false);
        });
    }

    public void PopUpOpen()
    {
        if (!root) return;

        root.gameObject.SetActive(true);
        root.alpha = 0f;
        root.DOFade(1, 0.2f);
    }

    public void PopUpClose()
    {
        if (!root) return;

        root.DOFade(0f, 0.2f)
            .OnComplete(() =>
            {
                root.gameObject.SetActive(false);
            });
    }

    public void OnPopUpClosed()
    {
        LevelRewardsManager.instance.OnPopupClosed();
    }

    // ==============================
    //  IDLE / TWEENS
    // ==============================

    private void StartIdleLoops()
    {
        KillIdlesOnly();

        // Item unlock bob theo trục Y sau khi show xong
        if (itemUnlock)
        {
            var pos = itemUnlock.localPosition;
            _idleChar = itemUnlock
                .DOLocalMoveY(pos.y + 15f, 0.9f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        // Tap to continue scale nhịp nhịp
        if (tapToContinue)
        {
            _idleTap = tapToContinue.transform
                .DOScale(1.06f, 0.6f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        // Name pill thở nhẹ
        if (namePill)
        {
            _idleName = namePill
                .DOScale(1.03f, 1.0f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }

    private void KillIdlesOnly()
    {
        _idleChar?.Kill();
        _idleChar = null;

        _idleTap?.Kill();
        _idleTap = null;

        _idleName?.Kill();
        _idleName = null;

        foreach (var t in _idleStars)
            t?.Kill();
        _idleStars.Clear();
    }

    private void KillAll()
    {
        _intro?.Kill();
        _intro = null;

        KillIdlesOnly();
    }
}

[Serializable]
public class ToolRef
{
    public STEP tool;
    public Sprite sprite;
}
