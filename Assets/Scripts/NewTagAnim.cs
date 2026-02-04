using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class NewTagAnim : MonoBehaviour
{
    [Header("Pulse")]
    [SerializeField] float pulseScale = 1.15f;
    [SerializeField] float pulseDuration = 0.6f;

    [Header("Bob")]
    [SerializeField] float bobDistance = 12f;
    [SerializeField] float bobDuration = 1.2f;

    [Header("Fade")]
    [SerializeField] float enterFade = 0.25f;

    RectTransform rt;
    CanvasGroup cg;
    Sequence seq;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (!cg) cg = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()  => Play();
    void OnDisable() => KillSeq();

    public void Play()
    {
        KillSeq();
        var startY = rt.anchoredPosition.y;
        cg.alpha = 0f;
        rt.localScale = Vector3.one;

        seq = DOTween.Sequence().SetUpdate(true);

        // vào nhẹ
        seq.Append(cg.DOFade(1f, enterFade));

        // loop vô hạn: pulse + bob
        seq.AppendCallback(() =>
        {
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, startY);
            DOTween.Kill(rt); // tránh chồng tween nếu enable nhiều lần
            rt.DOLocalRotate(Vector3.zero, 0f);

            // pulse
            rt.DOScale(pulseScale, pulseDuration).SetEase(Ease.OutBack).SetLoops(-1, LoopType.Yoyo);

            // bob dọc
            rt.DOAnchorPosY(startY + bobDistance, bobDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        });
    }

    public void Stop()
    {
        cg.alpha = 0f;
        KillSeq();
        rt.localScale = Vector3.one;
    }

    void KillSeq()
    {
        if (seq != null && seq.IsActive()) seq.Kill();
        seq = null;
    }
}