using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameMode : MonoBehaviour
{
    [SerializeField] GameModeSO gameModeSO;
    [SerializeField] Button btn;
    [SerializeField] Transform lockContent;
    [SerializeField] Image gameModeImage;
    [SerializeField] NewTagAnim tagNew;
    [SerializeField] GameObject groupBtn;
    [SerializeField] Button playGoldBtn;
    [SerializeField] Button playRewardBtn;
    bool loadingGameMode = false;

    private void Awake()
    {
    }

    private void Start()
    {
        btn.onClick.AddListener(OnClick_GameMode);
    }


    public void OnClick_GameMode()
    {
        bool unlock = UserGameData.IsModeUnlocked(gameModeSO.gameMode);
        if (unlock)
        {
            if (loadingGameMode)
            {
                SimpleSplashAnim.instance.Play();
                SimpleSplashAnim.instance.onCompleted = null;
                SimpleSplashAnim.instance.onCompleted += () =>
                {
                    SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO);
                    UserTracking.CurrentMode = gameModeSO.gameMode;
                };
               
                return;
            }

            SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO);
            UserTracking.CurrentMode = gameModeSO.gameMode;
           
        }
    }

    public void SetUpUnlock()
    {
        if (gameModeSO.gameMode == GAMEMODE.COMMINGSOON) return;
        if (gameModeSO.gameMode == GAMEMODE.SPRAY)
            UserGameData.UnlockMode(gameModeSO.gameMode);

        bool unlock = UserGameData.IsModeUnlocked(gameModeSO.gameMode);
        Debug.Log(gameModeSO.name + unlock);
        lockContent.gameObject.SetActive(!unlock);
        if (unlock)
        {
            int id = UserTracking.GetPlayIndexMode(gameModeSO.gameMode);
            gameModeImage.color = Color.white;
            if(tagNew && gameModeSO.gameMode != GAMEMODE.SPRAY) tagNew?.gameObject.SetActive(id <= 0);
            groupBtn.gameObject.SetActive(false);
        }
        else
        {
            gameModeImage.color = new Color32(53, 53, 53, 255);
            groupBtn.gameObject.SetActive(true);
            
            playGoldBtn.onClick.RemoveAllListeners();
            playRewardBtn.onClick.RemoveAllListeners();
            playGoldBtn.onClick.AddListener(OnClick_PlayGold);
            playRewardBtn.onClick.AddListener(OnClick_PlayReward);
        }
    }

    public void OnClick_PlayGold()
    {
        UserInventory.ChangeCurrency(CurrencyType.CASH, -50, true, true);
        if (loadingGameMode)
        {
            SimpleSplashAnim.instance.Play();
            SimpleSplashAnim.instance.onCompleted = null;
            SimpleSplashAnim.instance.onCompleted += () =>
            {
                SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO, true);
                UserTracking.CurrentMode = gameModeSO.gameMode;
            };
            return;
        }

        SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO, true);
        UserTracking.CurrentMode = gameModeSO.gameMode;
    }

    public void OnClick_PlayReward()
    {
        CallAdsManager.ShowRewardVideo("reward", () =>
        {
            if (loadingGameMode)
            {
                SimpleSplashAnim.instance.Play();
                SimpleSplashAnim.instance.onCompleted = null;
                SimpleSplashAnim.instance.onCompleted += () =>
                {
                    SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO, true);
                    UserTracking.CurrentMode = gameModeSO.gameMode;
                };
                return;
            }

            SingletonMono<Gameplay>.instance.ChooseMode(gameModeSO, true);
            UserTracking.CurrentMode = gameModeSO.gameMode;
        });
    }
}