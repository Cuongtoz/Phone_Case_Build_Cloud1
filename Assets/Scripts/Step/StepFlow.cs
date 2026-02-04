// StepFlow.cs

using System;
using System.Collections.Generic;
using _0.DucLib.Scripts.Common;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;

public class StepFlow : SingletonMono<StepFlow>
{
    [Header("Refs")]
    [SerializeField] private PhoneCase phoneCase;
    [SerializeField] EmojiEndStep emojiEndStep;
    [Header("Steps")]
    [SerializeField] private List<StepBase> steps = new List<StepBase>();
    [SerializeField] private List<StepBase> allsteps = new List<StepBase>();
    [SerializeField] private bool deactivateInactiveSteps = true;
    [SerializeField] private int startIndex = 0;
    bool enableCollapseAdsEndStep = false;
    bool useLoopForPos = true;
    int play_index = 0;
    private static int adShowCounter = 0; 
    private static int countShowNA = 0;
    private static int countShowFA = 0;

    public StepBase CurrentStep;
    public GAMEMODE CurrentMode;

    public int CurrentIndex { get; private set; } = -1;
    public PhoneCase PhoneCase
    {
        get => phoneCase;
        set => phoneCase = value;
    }

    public List<StepBase> Steps
    {
        get => steps;
        set => steps = value;
    }

    public List<StepBase> AllSteps
    {
        get => allsteps;
        set => allsteps = value;
    }

    public StepBase Current =>
        (CurrentIndex >= 0 && CurrentIndex < steps.Count) ? steps[CurrentIndex] : null;

    [Header("Events")]
    public UnityEvent<int, StepBase> onStepStarted;
    public UnityEvent<int, StepBase> onStepCompleted;
    public UnityEvent onAllStepsCompleted;

    protected override void Init()
    {
        base.Init();
        if (deactivateInactiveSteps)
            foreach (var s in steps) if (s) s.gameObject.SetActive(false);
    }


    private void Awake()
    {
    }

    private void Start()
    {
        if (steps.Count == 0)
        {
            Debug.LogWarning("[StepFlow] Chưa có step nào.");
            return;
        }
        
        //JumpTo(0);
    }

    public void JumpTo(int index)
    {
        if (index < 0 || index >= steps.Count)
        {
            Debug.LogWarning("[StepFlow] Index không hợp lệ.");
            return;
        }
        CurrentStep = steps[index];
        SingletonMono<ProgressionStep>.instance.SetIndex(index);
        if (deactivateInactiveSteps)
            for (int i = 0; i < steps.Count; i++)
                if (steps[i]) steps[i].gameObject.SetActive(i == index);

        CurrentIndex = index;
        var step = Current;
        DOVirtual.DelayedCall(0.15f, () =>
        {
            step?.SetUp(phoneCase);
        });
        onStepStarted?.Invoke(CurrentIndex, step);
    }

    public void Next()
    {
        if (Current == null) return;
        Current.CompleteStep();
        UserTracking.LevelStepCleared();
        AudioManager.Instance.PlayCompleteStep();
        if (CurrentMode != GAMEMODE.FIX_PHONE_1 &&
            CurrentMode != GAMEMODE.FIX_PHONE_2 &&
            CurrentMode != GAMEMODE.TUTORIAL)
        {
            Debug.Log("false");
            PreviewMode.instance.EnableContent(false);
        }
        onStepCompleted?.Invoke(CurrentIndex, Current);
         play_index = PlayerPrefs.GetInt("level_play_index", 0);
      
        if (CheckLoad(3))
        {
            //for (int i = 0; i < adsConfigEndGame.Length; i++)
            //{
            //    var ads = adsConfigEndGame[i];
            //    if (ads.playIndex == play_index)
            //    {
            //        ConfigAdsEndGame(ads.AdsType);
            //    }
            //}

           
        }

        if (PlayerPrefs.GetInt("Tutorial") == 0)
        {
            
        }
        else
        {
            ShowAdStep2(countShowNA, countShowFA, () =>
            {
                Current?.AfterAdStep();
            });
        }

            int next = CurrentIndex + 1;
        if (next >= steps.Count)
        {
            if (deactivateInactiveSteps && Current) Current.gameObject.SetActive(false);
            onAllStepsCompleted?.Invoke();
            return;
        }
        emojiEndStep.gameObject.SetActive(true);
        emojiEndStep.ShowEmojiHappy();
        DOVirtual.DelayedCall(2f, () =>
        {
            JumpTo(next);
            if (CurrentMode != GAMEMODE.FIX_PHONE_1 &&
                CurrentMode != GAMEMODE.FIX_PHONE_2 &&
                CurrentMode != GAMEMODE.TUTORIAL)
            {
                Debug.Log("true");
                PreviewMode.instance.EnableContent(true);
            }
        });
    }


    public void AddStep(StepBase step)
    {
        steps.Add(step);
    }

    private static string lastShownAdType = null; // "NA" hoặc "FA"
   
    public void ShowAdStep2(int countShowNA, int countShowFA, Action afterAd)
    {
        
    }



    public bool CheckLoad(int remainingSteps)
    {
        int stepsLeft = steps.Count - (CurrentIndex + 1);
        bool shouldLoad = stepsLeft == remainingSteps - 1;

        if (shouldLoad)
            Debug.Log($"[Tutorial] Load ad at step {CurrentIndex} (remaining: {stepsLeft})");

        return shouldLoad;
    }
}

[Serializable]
public enum STEP
{
    Spray = 0,
    Colorful = 1,
    Acrylic = 2,
    Glue = 3,
    Blur = 4,
    Glitter = 5,
    Sticker2D = 6,
    Sticker3D = 7,
    PhoneStrap = 8,
    ChooseCase = 9,
    Popit = 10,
    Halloween = 11,
    PeelGlass = 12,
    ScrewOut = 13,
    ScreenOut = 14,
    RemoveScreen = 15,
    ChangeScreen = 16,
    GlueScreen = 17,
    LipStick = 18,
}
