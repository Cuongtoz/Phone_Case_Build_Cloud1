using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class GameUI : SingletonMono<GameUI>
{
    
    [SerializeField] private List<Entry> entries = new List<Entry>();
    [SerializeField] GameObject rating;
    private void Start()
    {
        Show(UIScreen.Home);
        //UserInventory.ChangeCurrency(CurrencyType.CASH, 100000);
        // UserGameData.UnlockMode(GAMEMODE.POPIT);
        // UserGameData.UnlockMode(GAMEMODE.ACRYLIC);
        // UserGameData.UnlockMode(GAMEMODE.COLORFUL);
        // UserGameData.UnlockMode(GAMEMODE.CHRISTMAS);
        // UserGameData.UnlockMode(GAMEMODE.SPRAY);
    }

  
    public void Play_OnClick()
    {
        
    }

    public void Play_OnClickVip()
    {
        if (PlayerPrefs.GetInt("CharacterCount", 0) >= 3)
        {
            CallAdsManager.ShowRewardVideo("vip_character", () =>
            {
                SingletonMono<Gameplay>.instance.IngameBG.gameObject.SetActive(true);
                Show(UIScreen.ChooseMode);
                UserTracking.CurrentCustomer = "vip_350";
            });
        }
    }

    public void ShowDecorUI()
    {
        Show(UIScreen.Decor);
        Gameplay.instance.CharacterManager.HideCurrentModel();
        Gameplay.instance.EnableTable(false);
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.DECORATION);
        DOVirtual.DelayedCall(1f, () =>
        {
            DecorManager.Instance.DecorOrbitDrag.gameObject.SetActive(true);
        });
    }

    
    public void HideDecorUI()
    {
        Hide(UIScreen.Decor);
        DecorManager.Instance.DecorOrbitDrag.gameObject.SetActive(false);
        Gameplay.instance.EnableTable(true);
        Gameplay.instance.CharacterManager.ShowCurrentModel();
        CameraController.instance.MoveCamera(CameraController.instance.MainCam.transform, CAMERA_POINT.DEFAULT);
        DOVirtual.DelayedCall(0.5f, () =>
        {
            Show(UIScreen.Home);
        });
    }
    
    public void ShowShopUI()
    {
        Show(UIScreen.Shop);
    }
    
    public void HideShopUI()
    {
        Hide(UIScreen.Shop);
        Show(UIScreen.Home);
    }
    
    public void Skip()
    {
        Hide(UIScreen.Home);
        SingletonMono<Gameplay>.instance.CharacterManager.SkipVipGroupAndNext();
    }

    public void ShowRating()
    {
        rating.gameObject.SetActive(true);
    }
    
    public void HideRating()
    {
        rating.gameObject.SetActive(false);
    }

    public void CloseSettings()
    {
        Hide(UIScreen.Settings);
        Show(UIScreen.Home);
    }
    
    public void OpenSettings()
    {
        Show(UIScreen.Settings);
    }
    
    public void Show(UIScreen screen)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.panel)
            {
                e.panel.SetActive(e.screen == screen);
            }
        }
    }
    
    public void Hide(UIScreen screen)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.panel && e.screen == screen) e.panel.SetActive(false);
        }
    }
    
    public void HideAll()
    {
        for (int i = 0; i < entries.Count; i++)
        {
            var p = entries[i].panel;
            if (p) p.SetActive(false);
        }
    }
}

[Serializable]
public struct Entry
{
    public UIScreen screen;
    public GameObject panel;
}

[Serializable]
public enum UIScreen
{
    Home = 0,
    ChooseMode = 1,
    EndGame = 2,
    Settings = 3,
    Rating = 4,
    Decor = 5,
    Shop = 6
}