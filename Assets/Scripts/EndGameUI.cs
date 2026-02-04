using _0.DucLib.Scripts.Common;
using DG.Tweening;
using Sirenix.OdinInspector;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public class EndGameUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private Image imageCase;
    [SerializeField] private TMP_Text txtMoney;
    [SerializeField] private Text txtClaimMoney;
    [SerializeField] private bool autoCaptureOnEnable = true;
    [SerializeField] private bool preserveAspect = true;
    [SerializeField] private float spritePixelsPerUnit = 100f;
    [SerializeField] private Transform walletIcon;

    [Header("Animation")]
    [SerializeField] private RectTransform titleFantastic;
    [SerializeField] private RectTransform[] starTransforms;
    [SerializeField] private RectTransform caseHolder;          // khung chứa imageCase
    [SerializeField] private CanvasGroup moneyGroup;            // group chứa text +100
    [SerializeField] private RectTransform btnClaimX2;          // nút claim x2
    [SerializeField] private CanvasGroup btnClaimCanvas;
    [SerializeField] private CanvasGroup noThanksCanvas;

    private bool isClaim = false;
    private Sprite _runtimeSprite;
    private bool _progressGranted;

    // Lưu lại vị trí gốc cho idle
    private Vector2 _titleBasePos;
    private float _btnClaimBaseY;

    private void Awake()
    {
       
    }

    private void OnEnable()
    {
        isClaim = false;

        if (CameraController.instance)
            CameraController.instance.onImageReady.AddListener(OnImageReady);

        if (autoCaptureOnEnable)
            CameraController.instance?.CaptureImage();

        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            txtMoney.text = "+300";
            txtClaimMoney.text = "+300";
        }
        else
        {
            txtMoney.text = "+100";
            txtClaimMoney.text = "+100";
        }

        _progressGranted = false;

        PlayShowAnimation();
    }

    private void OnDisable()
    {
        KillTweens();

        if (CameraController.instance)
            CameraController.instance.onImageReady.RemoveListener(OnImageReady);
    }

    private void OnDestroy()
    {
        KillTweens();

        if (_runtimeSprite) Destroy(_runtimeSprite);
    }

    // ==============================
    //  KILL TWEENS
    // ==============================
    void KillTweens()
    {
        // Kill Sequence được SetTarget(this)
        DOTween.Kill(this);

        if (panel) panel.DOKill();
        if (titleFantastic) titleFantastic.DOKill();

        if (starTransforms != null)
        {
            foreach (var star in starTransforms)
            {
                if (!star) continue;
                star.DOKill();
            }
        }

        if (caseHolder) caseHolder.DOKill();
        if (moneyGroup) moneyGroup.DOKill();
        if (btnClaimX2) btnClaimX2.DOKill();
        if (btnClaimCanvas) btnClaimCanvas.DOKill();
        if (noThanksCanvas) noThanksCanvas.DOKill();
        if (walletIcon) walletIcon.DOKill();
    }

    // ==============================
    //  ANIMATION
    // ==============================
    void PlayShowAnimation()
    {
        KillTweens();

        // =============== RESET STATE ===============
        // Panel
        if (panel)
        {
            panel.alpha = 0f;
            panel.transform.localScale = Vector3.one * 1.1f;
        }

        // Fantastic title
        if (titleFantastic)
        {
            // reset về base
            
            titleFantastic.localScale = Vector3.one * 0.4f;
            titleFantastic.localRotation = Quaternion.identity;
            _titleBasePos = titleFantastic.anchoredPosition;
        }

        // Stars
        if (starTransforms != null)
        {
            foreach (var star in starTransforms)
            {
                if (!star) continue;
                star.localScale = Vector3.zero;
                star.localRotation = Quaternion.identity;
            }
        }

        // Case
        if (caseHolder)
        {
            caseHolder.localScale = Vector3.zero;
            caseHolder.localRotation = Quaternion.identity;
        }

        // Money
        if (moneyGroup)
        {
            moneyGroup.alpha = 0f;
            moneyGroup.transform.localScale = Vector3.one * 0.5f;
        }

        // Claim x2
        if (btnClaimX2)
        {
            var pos = btnClaimX2.anchoredPosition;
            btnClaimX2.anchoredPosition = new Vector2(pos.x, _btnClaimBaseY - 200f);
            btnClaimX2.localScale = Vector3.one;
        }
        if (btnClaimCanvas)
            btnClaimCanvas.alpha = 0f;

        // No thanks
        if (noThanksCanvas)
            noThanksCanvas.alpha = 0f;

        // =============== MAIN SEQUENCE ===============
        Sequence seq = DOTween.Sequence().SetTarget(this);

        // 1) Panel fade + zoom nhẹ
        if (panel)
        {
            seq.Append(panel.DOFade(1f, 0.25f));
            seq.Join(panel.transform.DOScale(1f, 0.35f).SetEase(Ease.OutQuad));
        }

        // 2) Fantastic pop + trượt xuống
        if (titleFantastic)
        {
            seq.Append(
                titleFantastic.DOScale(1.1f, 0.3f)
                    .SetEase(Ease.OutBack)
            );
            seq.Join(
                titleFantastic.DOAnchorPosY(_titleBasePos.y, 0.3f)
                    .SetEase(Ease.OutQuad)
            );
            seq.Append(titleFantastic.DOScale(1f, 0.1f));
        }

        // 3) Stars bật lần lượt + xoay 1 vòng
        if (starTransforms != null && starTransforms.Length > 0)
        {
            float baseTime = 0.15f;
            float delay = 0.06f;

            for (int i = 0; i < starTransforms.Length; i++)
            {
                var star = starTransforms[i];
                if (!star) continue;

                seq.Insert(baseTime + i * delay,
                    star.DOScale(1.2f, 0.25f)
                        .SetEase(Ease.OutBack)
                        .OnComplete(() => star.DOScale(1f, 0.1f))
                );

                seq.Insert(baseTime + i * delay,
                    star.DORotate(new Vector3(0, 0, 360f), 0.4f, RotateMode.FastBeyond360)
                        .SetEase(Ease.OutQuad)
                );
            }
        }

        // 4) Case scale từ giữa ra + hơi overshoot
        if (caseHolder)
        {
            seq.Append(
                caseHolder.DOScale(0.8f, 0.4f)
                    .SetEase(Ease.OutBack)
            );
        }

        // 5) Money +100 pop
        if (moneyGroup)
        {
            seq.Append(moneyGroup.DOFade(1f, 0.2f));
            seq.Join(moneyGroup.transform.DOScale(1f, 0.25f).SetEase(Ease.OutBack));
        }

        // 6) Claim x2 bay lên
        if (btnClaimX2 && btnClaimCanvas)
        {
            seq.Append(btnClaimCanvas.DOFade(1f, 0.2f));
            seq.Join(
                btnClaimX2.DOAnchorPosY(_btnClaimBaseY, 0.4f)
                    .SetEase(Ease.OutBack)
            );
        }

        // 7) "No thanks" xuất hiện trễ
        if (noThanksCanvas)
            seq.Append(noThanksCanvas.DOFade(1f, 0.3f).SetDelay(0.15f));

        // 8) Idle loop sau khi vào hết
        seq.OnComplete(() =>
        {
            // Case lắc nhẹ scale
            if (caseHolder)
            {
                caseHolder
                    .DOScale(0.83f, 0.7f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }

            // Nút Claim X2 nhịp nhịp
            if (btnClaimX2)
            {
                btnClaimX2
                    .DOScale(0.95f, 0.7f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }

            // ===== TITLE FANTASTIC IDLE =====
            if (titleFantastic)
            {
                // Thở nhẹ (scale đều)
                titleFantastic
                    .DOScale(1.04f, 1.4f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);

                // Trôi lên xuống
                titleFantastic
                    .DOAnchorPosY(_titleBasePos.y + 10f, 1.8f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);

                // Nghiêng trái phải
                titleFantastic
                    .DORotate(new Vector3(0, 0, 3f), 2f)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }

            // ===== STARS IDLE (nhún Y + xoay nhẹ) =====
            if (starTransforms != null)
            {
                float delay = 0.15f;
                foreach (var star in starTransforms)
                {
                    if (!star) continue;

                    delay += 0.15f;
                    star
                        .DOScaleY(1.1f, 0.5f)
                        .SetEase(Ease.InOutSine)
                        .SetLoops(-1, LoopType.Yoyo)
                        .SetDelay(delay)
                        ;            
                }
            }
        });
    }

    // ==============================
    //  Image Capture
    // ==============================
    private void OnImageReady(Texture2D tex)
    {
        if (!imageCase || !tex) return;

        if (_runtimeSprite) Destroy(_runtimeSprite);
        _progressGranted = false;
        _runtimeSprite = Sprite.Create(
            tex,
            new Rect(0, 0, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            spritePixelsPerUnit
        );
        imageCase.sprite = _runtimeSprite;
        imageCase.preserveAspect = preserveAspect;
    }

    public void CaptureNow() => CameraController.instance?.CaptureImage();

    // ==============================
    //  BUTTON FUNCTIONS
    // ==============================
    public void OnClick_Share()
    {
        UserInventory.ChangeCurrency(CurrencyType.CASH, 100);
        PlayerPrefs.SetInt("Tutorial", 1);
        CheckLevelUp();
    }

    public void OnClick_ClaimX2()
    {
       
        if (isClaim) return;
        isClaim = true;
        
        CallAdsManager.ShowRewardVideo("reward_x2", () =>
        {
            if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
                Claim(600);
            else
                Claim(200);

            DOVirtual.DelayedCall(1f, () =>
            {
                PlayerPrefs.SetInt("Tutorial", 1);
                CheckLevelUp();
            });
        });
        
        UserTracking.TutorialAction(ActionTut.click_claim_x2);
        UserTracking.LevelAction(LevelAction.click_claim_x2);
        if (PlayerPrefs.GetInt("Tutorial") != 0)
        {
            
        }
    }

    public void OnClick_NoThanks()
    {
        if (isClaim) return;
        isClaim = true;

        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
            Claim(300);
        else
            Claim(100);

        
       
        if (PlayerPrefs.GetInt("Tutorial") != 0)
        {
            
        }
        UserTracking.TutorialAction(ActionTut.no_thanks);
        UserTracking.LevelAction(LevelAction.no_thanks);
        
        DOVirtual.DelayedCall(1f, () =>
        {
            PlayerPrefs.SetInt("Tutorial", 1);
            CheckLevelUp();
        });
    }

    void CheckLevelUp()
    {
        int prevLv = UserLevel.Level;
        int ups = UserLevel.AddPlay();
        if (ups <= 0)
        {
            Gameplay.instance.Complete();
            Hide();
            return;
        }
        
        for (int i = 1; i <= ups; i++)
        {
            int reachedLv = prevLv + i;
            LevelRewardsManager.instance.OnLevelReached(reachedLv);
        }
        Hide();
    }

    void Claim(int coinReward)
    {
        CoinFlyFX.Instance.PlayAnimation();
        StartCoroutine(AddAfter(0.65f, coinReward));
    }

    IEnumerator AddAfter(float delay, int amount)
    {
        yield return new WaitForSeconds(Mathf.Max(0f, delay));
        if (walletIcon)
            walletIcon.DOScale(1.1f, 0.08f).SetLoops(2, LoopType.Yoyo);

        UserInventory.ChangeCurrency(CurrencyType.CASH, amount, true, true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
