using UnityEngine;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine.UI;

public class NoInternetPopupSpawner : SingletonMono<NoInternetPopupSpawner>
{
    [Header("Prefab + Parent")]
    [SerializeField] private GameObject noInternetPopupPrefab; 
    [SerializeField] private Transform uiParent;               

    [Header("Anim Settings")]
    [SerializeField] float enterDuration = 0.25f;
    [SerializeField] float exitDuration  = 0.22f;
    [SerializeField] float holdDuration  = 1.2f;   
    [SerializeField] float enterYOffset  = -60f;   
    [SerializeField] float exitYOffset   = 80f;

    private void Awake()
    {
        //CallAdsManager.rewardNotReadyAction += Show;
    }

    private void OnDisable()
    {
        //CallAdsManager.rewardNotReadyAction = null;
    }

    private void OnDestroy()
    {
        //CallAdsManager.rewardNotReadyAction = null;
    }

    [Button]
    public void Show()
    {
        if (!noInternetPopupPrefab) { Debug.LogWarning("NoInternetPopup prefab chưa gán."); return; }
        if (!uiParent) uiParent = FindAnyObjectByType<Canvas>()?.transform;

        var go = Instantiate(noInternetPopupPrefab, uiParent ? uiParent : null);

        // bảo đảm có CanvasGroup để fade
        var cg = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        // lấy RectTransform để move theo anchoredPosition (chuẩn với UI)
        var rt = go.GetComponent<RectTransform>();
        if (!rt) rt = go.AddComponent<RectTransform>();

        // trạng thái ban đầu (nhỏ + lệch Y)
        go.transform.localScale = Vector3.one * 0.9f;
        var startPos = rt.anchoredPosition;
        rt.anchoredPosition = startPos + new Vector2(0f, enterYOffset);

        // sequence: vào -> giữ -> ra -> Destroy
        Sequence seq = DOTween.Sequence();
        seq.Append(cg.DOFade(1f, enterDuration * 0.9f));
        seq.Join(go.transform.DOScale(1f, enterDuration).SetEase(Ease.OutBack));
        seq.Join(rt.DOAnchorPos(startPos, enterDuration).SetEase(Ease.OutCubic));
        seq.AppendInterval(holdDuration);
        // exit: trượt lên + fade
        seq.Append(rt.DOAnchorPos(startPos + new Vector2(0f, exitYOffset), exitDuration).SetEase(Ease.InCubic));
        seq.Join(cg.DOFade(0f, exitDuration));
        seq.OnComplete(() =>
        {
            if (go) Destroy(go);
        });
    }
}
