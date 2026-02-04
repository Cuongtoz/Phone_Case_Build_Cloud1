using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using Random = UnityEngine.Random;

public class Gameplay : SingletonMono<Gameplay>
{
    [SerializeField] PhoneCase phoneCase;

    [SerializeField] Transform phonePos;

    [SerializeField] CharacterManager characterManager;

    [SerializeField] StepFlow stepFlow;

    [SerializeField] GameModeSO spray;

    [SerializeField] GameModeSO halloween;

    [SerializeField] GameModeSO tutorial;

    [SerializeField] GameModeSO fixPhone1;

    [SerializeField] GameModeSO fixPhone2;

    [SerializeField] GameModeSO lipstick;

    [SerializeField] GameModeSO Airpod;

    public Transform IngameBG;

    public Transform verticalObj;

    public Transform horizontalObj;

    public Transform previewObj;

    public Transform screwObj;

    public PhoneCase currentPhoneCase;

    public ParticleSystem particleEndGame;

    [SerializeField] public RectTransform AdsPos;

    [SerializeField] public GameObject table;
    [SerializeField] public GameObject mrecPos;
    [SerializeField] public Camera uiCamera;

    [SerializeField] private PlayIndexPlanSO playIndexPlan;
    [SerializeField] private List<PlayIndexPlanSO> playIndexPlans;

    public CharacterManager CharacterManager => characterManager;

    private bool isMinigameFixPhone = false;
    private bool isMinigameFixPhone2 = false;
    bool loadingGameMode = false;
    int play_index = 0;

    private void Awake()
    {
        play_index = PlayerPrefs.GetInt("level_play_index", 0);
        //Application.targetFrameRate = 60;
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.DEFAULT, false);
    }

    private void Start()
    {
        if (PlayerPrefs.GetInt("Tutorial") == 0)
        {
            Tutorial();
        }
        else
        {
            GameUI.instance.Show(UIScreen.Home);
            characterManager.FirstSpawnCharacter();
        }

        if (loadingGameMode)
        {
            
        }
    }

    private int GetNextPlayIndex()
    {
        return PlayerPrefs.GetInt("level_play_index", 0)/* + 1*/;
    }

    public void PlayBtn()
    {
        if (PlayerPrefs.GetInt("Tutorial") == 0)
        {
            Tutorial();
            return;
        }

        StartByPlayIndexPlan();
    }

    private void SaveCurrentMode(GAMEMODE mode)
    {
        PlayerPrefs.SetInt("current_mode", (int)mode);
        PlayerPrefs.Save();
    }

    private void StartByPlayIndexPlan()
    {
        // Nếu chưa có plan thì fallback sang logic cũ (ở đây mình chọn ChooseMode)
        int nextPlayIndex = GetNextPlayIndex();

        PlayIndexPlanSO.Entry entry = null;
        if (playIndexPlan != null)
            entry = playIndexPlan.Get(nextPlayIndex);
        
        var startType = (entry != null)
            ? entry.startType
            : (playIndexPlan != null ? playIndexPlan.defaultStartType : PlayIndexPlanSO.StartType.ChooseMode);
        Debug.Log("aaaaa" + startType);
        if (startType == PlayIndexPlanSO.StartType.ChooseMode)
        {
            Debug.Log("choose mode");
            // Quan trọng: KHÔNG CountPlayIndex ở đây
            GameUI.instance.Show(UIScreen.ChooseMode);
            return;
        }

        // AutoPlay
        GameModeSO modeToPlay =
            (entry != null && entry.mode != null)
                ? entry.mode
                : (playIndexPlan != null ? playIndexPlan.defaultMode : null);

        bool ignoreUnlock =
            (entry != null) ? entry.ignoreUnlock : (playIndexPlan != null && playIndexPlan.defaultIgnoreUnlock);
        Debug.Log("ignoreUnlock: " + ignoreUnlock);
        // Nếu bạn quên gán mode trong plan, fallback tạm qua lipstick để khỏi null
        if (modeToPlay == null) modeToPlay = lipstick;

        StartAutoPlayMode(modeToPlay, ignoreUnlock);
    }

    private void StartAutoPlayMode(GameModeSO modeToPlay, bool ignoreUnlock)
    {
        SingletonMono<GameUI>.instance.HideAll();
        stepFlow.Steps = BuildStepsForMode(modeToPlay, ignoreUnlock);

        UserTracking.CurrentMode = modeToPlay.gameMode;
        stepFlow.CurrentMode = modeToPlay.gameMode;
        
        IngameBG.gameObject.SetActive(true);
        // Chỉ tăng play_index khi THỰC SỰ bắt đầu game
        //CountPlayIndex();
        
        UserTracking.LevelAction(LevelAction.start);

        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.PREVIEW);
        SpawnPhone(modeToPlay);

        phoneCase.SetUpVerticalPos(() =>
        {
            phoneCase.transform
                .DOLocalRotate(Vector3.up * 360f, 0.6f, RotateMode.LocalAxisAdd)
                .SetEase(Ease.OutCubic);

            DOVirtual.DelayedCall(1.5f, () =>
            {
                PlayAirPodIfNeeded(() =>
                {
                    CameraController.instance.MoveCamera(
                    CameraController.instance.MainCam.transform,
                    CAMERA_POINT.ONTABLE);
                    phoneCase.SetupHorizonPos(() =>
                    {
                        UserTracking.LevelStart(stepFlow.Steps.Count);
                        stepFlow.JumpTo(0);
                    });
                });
            });
        });
    }

    public string[] GetByPlayIndexPlan()
    {
        int nextPlayIndex = GetNextPlayIndex();

        PlayIndexPlanSO.Entry entry = null;
        if (playIndexPlan != null)
            entry = playIndexPlan.Get(nextPlayIndex);

        var startType = (entry != null)
            ? entry.startType
            : (playIndexPlan != null ? playIndexPlan.defaultStartType : PlayIndexPlanSO.StartType.ChooseMode);

        if (startType == PlayIndexPlanSO.StartType.ChooseMode)
        {
            return null;
        }

        GameModeSO modeToPlay =
            (entry != null && entry.mode != null)
                ? entry.mode
                : (playIndexPlan != null ? playIndexPlan.defaultMode : null);

        return modeToPlay.listChatBox;
    }

    public void SpawnPhoneCase()
    {
        var list = ItemDataManager.Instance.listPhoneCases;
        phoneCase = Instantiate(list[Random.Range(0, list.Count)], phonePos, true);
        phoneCase.SetupStartFlatPosition(horizontalObj, verticalObj, previewObj, screwObj);
        phoneCase.transform.position = verticalObj.position;
        phoneCase.gameObject.SetActive(true);
        stepFlow.PhoneCase = phoneCase;
    }

    public void SpawnPopitCase(PhoneCase popitCase)
    {
        phoneCase?.gameObject.SetActive(false);
        phoneCase = Instantiate(popitCase, phonePos, true);
        phoneCase.SetupStartFlatPosition(horizontalObj, verticalObj, previewObj, screwObj);
        stepFlow.PhoneCase = phoneCase;
        phoneCase.transform.position = horizontalObj.position;
        phoneCase.gameObject.SetActive(true);
        phoneCase.transform.rotation = Quaternion.Euler(90, 0, 0);
    }

    public void SpawnPhone(GameModeSO mode)
    {
        var index = Random.Range(0, mode.listPhoneCase.Count);
        phoneCase = Instantiate(mode.listPhoneCase[index], phonePos, true);
        phoneCase.SetupStartFlatPosition(horizontalObj, verticalObj, previewObj, screwObj);
        phoneCase.transform.position = verticalObj.position;
        phoneCase.gameObject.SetActive(true);
        stepFlow.PhoneCase = phoneCase;
    }

    private List<StepBase> BuildStepsForMode(GameModeSO mode, bool ignoreUnlock = false)
    {
        var ordered = new List<StepBase>();
        if (mode == null || mode.listSteps == null) return ordered;
        SingletonMono<ProgressionStep>.instance.IconsParent.gameObject.SetActive(true);
        SingletonMono<ProgressionStep>.instance.ClearIcons();

        foreach (var step in stepFlow.AllSteps)
        {
            step.GetStepUnLocked(fixPhone1);
            step.GetStepUnLocked(fixPhone2);
        }

        foreach (var s in mode.listSteps)
        {
            var entry = stepFlow.AllSteps.Find(b => b.step == s && (ignoreUnlock || b.GetStepUnlocked()));
            if (entry != null)
            {
                SingletonMono<ProgressionStep>.instance.AddStep(entry.step);
                ordered.Add(entry);
            }
        }

        foreach (var st in ordered)
            if (st)
                st.gameObject.SetActive(false);
        return ordered;
    }

    public void ChooseMode(GameModeSO mode, bool tryMode = false)
    {
        SingletonMono<GameUI>.instance.HideAll();
        stepFlow.Steps = BuildStepsForMode(mode, tryMode);
        //CountPlayIndex();
        IngameBG.gameObject.SetActive(true);
        if (mode.gameMode == GAMEMODE.POPIT)
        {
            UserTracking.CurrentMode = GAMEMODE.POPIT;
            stepFlow.CurrentMode = GAMEMODE.POPIT;
            CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.ONTABLE,
                false);
            stepFlow.JumpTo(0);
            UserTracking.LevelStart(stepFlow.Steps.Count);
        }
        else
        {
            UserTracking.CurrentMode = mode.gameMode;
            stepFlow.CurrentMode = mode.gameMode;
            CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.PREVIEW);
            SpawnPhoneCase();
            phoneCase.SetUpVerticalPos(() =>
            {
                phoneCase.transform
                    .DOLocalRotate(Vector3.up * 360f, 0.6f, RotateMode.LocalAxisAdd)
                    .SetEase(Ease.OutCubic);

                DOVirtual.DelayedCall(1.5f, () =>
                {
                    PlayAirPodIfNeeded(() =>
                    {
                        CameraController.instance.MoveCamera(
                        CameraController.instance.MainCam.transform,
                        CAMERA_POINT.ONTABLE);

                        phoneCase.SetupHorizonPos(() =>
                        {
                            UserTracking.LevelStart(stepFlow.Steps.Count);
                            stepFlow.JumpTo(0);
                        });
                    });
                });
            });
        }

        UserTracking.LevelAction(LevelAction.start);
        StartCoroutine(ShowAdsBanner());
    }
    
    
    private void PlayAirPodIfNeeded(Action onDone)
    {
        if (!phoneCase.AirPod)
        {
            onDone?.Invoke();
            return;
        }

        phoneCase.PlayAirPod();
        DOVirtual.DelayedCall(3f, () => onDone?.Invoke());
    }

    public void CountPlayIndex()
    {
        int play_index = PlayerPrefs.GetInt("level_play_index", 0) + 1;
        Debug.Log("PLAY_INDEX: " + play_index);
        PlayerPrefs.SetInt("level_play_index", play_index);
        PlayerPrefs.Save();
    }

    IEnumerator ShowAdsBanner()
    {
        if (!loadingGameMode)
        {
           
        }

        if (PlayerPrefs.GetInt("Tutorial") != 0)
        {
          
        }

        yield return new WaitForSeconds(4f);
        
    }

    public void Preview()
    {
        phoneCase.SetupPreviewPos(null);
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.PREVIEW);
    }

    public void EndGame()
    {
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.PREVIEW);
        SingletonMono<GameUI>.instance.HideAll();
        phoneCase.SetupPreviewPos(() =>
        {
            particleEndGame.Play();
            AudioManager.Instance.PlayComplete();
            phoneCase.transform.DOLocalRotate(Vector3.up * 360f, 0.6f, RotateMode.LocalAxisAdd).SetEase(Ease.OutCubic);
            DOTween.Sequence()
                .AppendInterval(1.5f)
                .AppendCallback(() =>
                {
                    CameraController.instance.CapCam.gameObject.SetActive(true);
                    SingletonMono<GameUI>.instance.Show(UIScreen.EndGame);
                    
                    if (isMinigameFixPhone) PlayerPrefs.SetInt("FIX_PHONE_1", 1);
                    if (isMinigameFixPhone2) PlayerPrefs.SetInt("FIX_PHONE_2", 1);
                    
                    UserTracking.TutorialAction(ActionTut.finish);
                    UserTracking.LevelEndInternal("Win");

                    if (PlayerPrefs.GetInt("Tutorial") != 0)
                    {
                        UserTracking.LevelAction(LevelAction.finish);
                        //config endlevel ở đây
                        int play_index = PlayerPrefs.GetInt("level_play_index", 0);

                    }
                    

                    DOVirtual.DelayedCall(2f, () =>
                    {
                        if (CharacterManager.CurrentModel == null)
                        {
                            phoneCase.gameObject.SetActive(false);
                        }
                        CharacterManager?.CurrentModel?.AttachPhone(phoneCase);
                    });
                });
            Debug.Log("end 3");
        });
       
    }


    public void Complete()
    {
        CountPlayIndex();
        SingletonMono<GameUI>.instance.Hide(UIScreen.EndGame);
        ProgressionStep.instance.ClearIcons();
        IngameBG.gameObject.SetActive(false);
        //phoneCase?.gameObject.SetActive(false);
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.DEFAULT, false);
        characterManager.NextCharacter(ModelController.ANIMATION.INSPECT_PHONE);
    }

    public void Tutorial()
    {
        UserTracking.TutorialAction(ActionTut.start);
        IngameBG.gameObject.SetActive(true);
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.ONTABLE, false);
        SingletonMono<GameUI>.instance.HideAll();
        stepFlow.Steps = BuildStepsForMode(tutorial);
        var list = tutorial.listPhoneCase;
        phoneCase = Instantiate(list[0], phonePos, true);
        stepFlow.PhoneCase = phoneCase;
        phoneCase.transform.position = horizontalObj.position;
        phoneCase.transform.rotation = Quaternion.Euler(90, 0, 0);
        phoneCase.gameObject.SetActive(true);
        phoneCase.SetupStartFlatPosition(horizontalObj, verticalObj, previewObj, screwObj);
        DOVirtual.DelayedCall(0.5f, () =>
        {
            stepFlow.CurrentMode = GAMEMODE.TUTORIAL;
            stepFlow.JumpTo(0);
        });
    }


    public void OnApplicationPause(bool pauseStatus)
    {
        if (Application.platform != RuntimePlatform.Android) return;
        if (pauseStatus && GameState.State == State.RUNNING)
        {
            UserTracking.LevelExit();
        }
    }

    public void EnableTable(bool enable)
    {
        table.SetActive(enable);
    }
}