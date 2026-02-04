/*
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;
using Unity.Collections;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

public class Splash : SingletonMono<SimpleSplash>
{
    private float loadDuration;
    private float currentTime;
    private float currentProgress;
    private float targetProgress;
    private float stopTimer = 0f;
    private float smoothSpeed = 0.02f;
    private int currentMessageIndex;
    public GameObject loading;
    public Image loadingBar;
    public TMP_Text loadingText;
    
    [SerializeField] private RectTransform logo; 
    [SerializeField] private float logoIntroDuration = 0.7f;
    [SerializeField] private float logoIdleMove = 20f;
    [SerializeField] private float logoIdleDuration = 1.5f;
    
    [ReadOnly]


    public string[] loadingTxt = new string[]
    {
            "Checking network connection...",
            "Loading user profile data...",
            "Initializing game assets...",
            "Fetching remote configurations...",
            "Initializing Firebase services...",
            "Loading ads configuration...",
            "Preparing game environment...",
            "Syncing player data...",
            "Setting up audio manager...",
            "Loading game resources...",
            "Initializing leaderboard...",
            "Establishing server connection...",
            "Loading in-game tutorials...",
            "Setting up user preferences...",
            "Finalizing game setup..."
    };
    Vector2 _logoStartPos;
    bool enableCollapseAdsEndStep = false;
    ModeTest modeTest = ModeTest.Both;

    private void Awake()
    {
        modeTest = GameConfig.instance.InGameConfig.modeTest;
        Application.targetFrameRate = 60;
    }


    private void Start()
    {
        StartCoroutine(AdsControl());
        StartCoroutine(WaitToLoadScene());
        StartCoroutine(AnimateDots());
        AudioManager.Instance.PlayMusic();
        if (logo)
        {
            _logoStartPos = logo.anchoredPosition;
            PlayLogoIntro();
        }
    }

    IEnumerator AnimateDots()
    {
        string baseText = "Loading";
        int i = 0;
        while (true)
        {
            i = (i + 1) % 4;
            if (loadingText) loadingText.text = baseText + new string('.', i);
            if (loadingText) loadingText.rectTransform.DOPunchScale(Vector3.one * 0.05f, 0.2f, 6, 0.8f);
            yield return new WaitForSeconds(0.25f);
        }
    }
    
    private void PlayLogoIntro()
    {
        logo.localScale = Vector3.zero;

        var seq = DOTween.Sequence();
        seq.Append(logo.DOScale(1f, logoIntroDuration)
            .SetEase(Ease.OutBack));
        seq.Append(logo.DOScale(1f, 0.25f)
            .SetEase(Ease.OutSine));
        seq.OnComplete(PlayLogoIdle);
    }
    private void PlayLogoIdle()
    {
        logo.DOAnchorPosY(_logoStartPos.y + logoIdleMove, logoIdleDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private IEnumerator AdsControl()
    {
        yield return new WaitUntil(() => CommonRemoteConfig.instance.fetchComplete);
        yield return new WaitForSeconds(1);
        SplashTracking.TrackRetryInternet();
        CallAdsManager.LoadBanner();
        CallAdsManager.LoadInterByGroup("launch");
        CallAdsManager.InitONA("menu");
        CallAdsManager.LoadInterByGroup("reward");
#if USE_IMMERSIVE_ADMOB
        CallAdsManager.InitImmersive("menu");
#endif
        loading.HideObject();
    }

    private IEnumerator WaitToLoadScene()
    {
        yield return new WaitForEndOfFrame();

        float fbTimeout = 5;
        while (fbTimeout > 0 && (RemoteConfig.Ins == null || !RemoteConfig.Ins.isDataFetched))
        {
            fbTimeout -= Time.deltaTime;
            yield return null;
        }

        loadDuration = CommonRemoteConfig.instance.commonConfig.splashTime;
        loadingBar.fillAmount = 0;
        while (currentTime < loadDuration)
        {
            HandleLoadingProgress();
            yield return null;
        }

        FinishLoadingPhase();
        AppOpenCaller.IgnoreAppOpenResume = true;
        SplashTracking.SetUserProperty();
        CallAdsManager.ShowInter("launch");
        FinishLoading();
    }

    private void FinishLoadingPhase()
    {
        loadingText.text = "Starting game";
        loadingBar.DOFillAmount(1, 0.5f);
    }

    private void HandleLoadingProgress()
    {
        int canStop = Random.Range(0, 4);
        if (stopTimer <= 0f && canStop == 3)
        {
            float speedModifier = Random.Range(0.05f, 0.1f);
            currentProgress = Mathf.MoveTowards(currentProgress, targetProgress, speedModifier);
            if (Random.value > 0.9f)
                stopTimer = Random.Range(0.35f, 0.85f);
        }
        else
        {
            stopTimer -= Time.deltaTime;
        }

        loadingBar.fillAmount = Mathf.Lerp(loadingBar.fillAmount, currentProgress, smoothSpeed);

        if (currentProgress >= (float)(currentMessageIndex + 1) / loadingTxt.Length &&
            currentMessageIndex < loadingTxt.Length - 1)
        {
            currentMessageIndex++;
            //loadingText.text = loadingTxt[currentMessageIndex];
        }

        currentTime += Time.deltaTime;
        targetProgress = Mathf.Clamp01(currentTime / loadDuration);
    }

    private void FinishLoading()
    {
       FinishSplash();
        LoadingScene.instance.LoadMenu();
        AppOpenCaller.IgnoreAppOpenResume = false;
    }
    public void FinishSplash()
    {
        CallAdsManager.LoadBanner();

        CallAdsManager.StopReloadFS("launch");
        CallAdsManager.LoadInterByGroup("gameplay");
        CallAdsManager.LoadReward();
    }
}
*/
