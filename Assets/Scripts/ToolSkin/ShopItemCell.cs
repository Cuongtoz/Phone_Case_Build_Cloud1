using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemCell : MonoBehaviour
{
    [Header("Refs")]
    public Image icon;
    public GameObject lockOverlay;
    public GameObject unlockOverlay;
    public GameObject selectMark;
    public Button button;

    [Header("Visual Root (animate this, not the slot)")]
    [SerializeField] RectTransform visualRoot; // child nằm trong cell để tween
    [SerializeField] CanvasGroup visualCg;     // fade riêng cho visual

    [Header("Idle FX")]
    public bool idlePulseWhenLocked = true;

    public string SkinId { get; private set; }
    bool _unlocked;
    public bool Unlocked => _unlocked;

    // Lưu lại target position cho enter anim
    Vector2 _enterTargetPos;

    void Awake()
    {
        if (!visualRoot) visualRoot = transform as RectTransform; // fallback
        if (!visualCg)   visualCg   = visualRoot.GetComponent<CanvasGroup>();
        if (!visualCg)   visualCg   = visualRoot.gameObject.AddComponent<CanvasGroup>();
    }

    void Reset()
    {
        if (!button) button = GetComponent<Button>();
    }

    public void SetSkinId(string id) => SkinId = id;

    public void Setup(Sprite icon, bool unlocked, bool selected, System.Action onClick)
    {
        if (this.icon) this.icon.sprite = icon;
        _unlocked = unlocked;

        if (lockOverlay)   lockOverlay.SetActive(!unlocked);
        if (unlockOverlay) unlockOverlay.SetActive(unlocked);
        if (selectMark)    selectMark.SetActive(selected);

        if (button)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick.Invoke());
        }

        PlayIdle(unlocked);
    }

    // ---------- Enter animation helpers (animate the child, not the slot) ----------
    public void PrepareEnter(float slideDistance, float startScale = 0.96f)
    {
        visualRoot.DOKill();
        visualCg.DOKill();

        _enterTargetPos = visualRoot.anchoredPosition;

        // Visual bắt đầu ở dưới + mờ + scale nhẹ
        visualRoot.anchoredPosition = _enterTargetPos - new Vector2(0f, slideDistance);
        visualRoot.localScale       = Vector3.one * startScale;
        visualCg.alpha              = 0f;
    }

    public void PlayEnter(float delay, float moveDur, float fadeDur, Ease moveEase)
    {
        visualRoot.DOKill();
        visualCg.DOKill();

        visualRoot
            .DOAnchorPos(_enterTargetPos, moveDur)
            .SetDelay(delay)
            .SetEase(moveEase);

        visualRoot
            .DOScale(1f, moveDur)
            .SetDelay(delay)
            .SetEase(Ease.OutBack);

        visualCg
            .DOFade(1f, fadeDur)
            .SetDelay(delay)
            .SetEase(Ease.Linear);
    }
    // ------------------------------------------------------------------------------

    void PlayIdle(bool unlocked)
    {
        visualRoot.DOKill();
        visualRoot.localScale = Vector3.one;

        if (!unlocked && idlePulseWhenLocked)
        {
            visualRoot
                .DOScale(1.06f, 0.6f)
                .SetLoops(-1, LoopType.Yoyo)
                .SetEase(Ease.InOutSine);
        }
    }

    public void SetSelected(bool selected)
    {
        if (selectMark) selectMark.SetActive(selected);
        if (selected)
        {
        }
        else
        {
            PlayIdle(_unlocked);
        }
    }

    public void PlayLockedNudge()
    {
        visualRoot.DOKill();
        visualRoot
            .DOShakePosition(0.2f, strength: new Vector3(10, 0, 0), vibrato: 30)
            .OnComplete(() => PlayIdle(_unlocked));
    }

    public void PlayUnlockFX()
    {
        _unlocked = true;
        if (lockOverlay)   lockOverlay.SetActive(false);
        if (unlockOverlay) unlockOverlay.SetActive(true);

        visualRoot.DOKill();
        visualRoot.localScale = Vector3.one * 1.2f;
        visualRoot
            .DOScale(1f, 0.25f)
            .SetEase(Ease.OutBack);
    }

    // ====== Helper cho animation quay random (roulette) ======

    /// <summary>
    /// Bật/tắt highlight (sử dụng selectMark làm ô đang chọn tạm thời).
    /// </summary>
    public void SetHighlight(bool on)
    {
        if (selectMark) selectMark.SetActive(on);
    }

    /// <summary>
    /// Pulse nhẹ cho từng bước roulette.
    /// </summary>
    public void PlayRoulettePulse(float punch = 0.08f, float duration = 0.18f)
    {
        visualRoot.DOKill();
        visualRoot.localScale = Vector3.one;
        visualRoot
            .DOPunchScale(Vector3.one * punch, duration, 10, 0.9f);
    }
}
