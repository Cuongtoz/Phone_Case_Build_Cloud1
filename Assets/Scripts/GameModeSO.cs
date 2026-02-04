using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "GameMode", menuName = "Phone Case/Game Mode")]
public class GameModeSO : ScriptableObject
{
    public GAMEMODE gameMode;

    public bool isUnlock = false;
    
    public List<STEP> listSteps;
    
    public List<PhoneCase> listPhoneCase;
    
    public string[] listChatBox;
}

[Serializable]
public enum GAMEMODE
{
    SPRAY = 0,
    ACRYLIC = 1,
    CHRISTMAS = 2,
    POPIT = 3,
    COLORFUL = 4,
    SPRAY_ART = 5,
    COMMINGSOON = 6,
    TUTORIAL = 7,
    FIX_PHONE_1 = 8,
    FIX_PHONE_2 = 9,
    AIR_POD = 10,
    LIP_STICK = 11,
}