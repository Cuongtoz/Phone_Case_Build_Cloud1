/*
using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

using UnityEngine;

public class GameConfig : SingletonMono<GameConfig>
{
    public bool fetchComplete = false;
    public InGameConfig InGameConfig;
    public static Action FetchDone;

    private void Awake()
    {
        DontDestroyOnLoad(this);
    }


}

[Serializable]
public class InGameConfig
{
    public bool loadingGameMode = false;
    public bool adStep2Enable = false;
    public bool enableImmersiveAd = false;
    public bool enablePreviewAd = false;
    public float timeBeforeShowNextCollapse = 25;
    public float timeBetweenInterAndONA = 25;
    public bool useLoopForPos = true;
    public int countShowNA = 1;
    public int countShowFA = 1;
    
    public int modePlay = 2;
    public int playIndexPlan = 0;

    public AdsType adsType = AdsType.Inter;
    public AdsConfigEndGame[] adsConfigEndGame;
    public ModeTest modeTest = ModeTest.Both;
    public float timeBreak;
    public int nextAdIndex;
}
public enum AdsType
{
    x2Collapse, 
    x1CollapseOld, 
    x1CollapseNew, 
    Inter, 
    InterAndCollapse,
    Mrec
}

public enum ModeTest
{
    Both, 
    OnlyFA,
    OnlyCollapse
}
public class AdsConfigEndGame
{
    public int playIndex;
    public AdsType AdsType;
}
*/

