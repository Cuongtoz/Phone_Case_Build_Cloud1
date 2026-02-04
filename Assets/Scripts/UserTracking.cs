using System.Collections.Generic;
using _0.DucLib.Scripts.Common;
using UnityEngine;

public static class UserTracking
{
    // ===== PlayerPrefs keys =====
    private const string KEY_TOTAL_PLAY = "USER_TOTAL_PLAY_COUNT";
    private static string KeyAttempt(string levelName) => $"LV_ATTEMPT_{levelName}";

    // ===== Public state =====
    public static GAMEMODE CurrentMode { get; set; }
    public static string CurrentCustomer { get; set; }

    // (giữ nguyên) tracking theo "mode"
    static int stepsPlayedInSession;
    static bool modeOpen;

    // ===== Level session (level_start / level_end) =====
    struct LevelCtx
    {
        public bool active;
        public string levelName;
        public string customer;          
        public GAMEMODE mode;
        public int totalSteps;
        public int clearedSteps;
        public int playIndex;            
        public float startRealtime;      
        public int exit_index;      
    }

    static LevelCtx _level;

    public static void LevelStart(int totalSteps)
    {
        
    }

    
    public static void LevelStepCleared()
    {
        if (_level.active)
            _level.clearedSteps = Mathf.Clamp(_level.clearedSteps + 1, 0, Mathf.Max(_level.totalSteps, int.MaxValue));
    }
    public static void LogLevelUp(int level)
    {
      
    }

    public static void ItemPick(string step, int pickId)
    {
        
    }

    // ===== Helpers =====
    private static int IncrementTotalPlayCount()
    {
        int total = PlayerPrefs.GetInt(KEY_TOTAL_PLAY, 0) + 1;
        PlayerPrefs.SetInt(KEY_TOTAL_PLAY, total);
        PlayerPrefs.Save();

        return total;
    }

    public static int GetPlayIndexMode(GAMEMODE mode)
    {
        return PlayerPrefs.GetInt(KeyAttempt(mode.ToString()), 0);;
    }
    
    public static void LevelEndInternal(string result)
    {
        
    }
    
    public static void LevelExit()
    {
        
    }

    public static void TutorialAction(ActionTut action)
    {
        
    }
    
    public static void LevelAction(LevelAction action)
    {
           
    }

    public static void FirstLoadScene()
    {
       
    }
    
    public static void UpgaradeDecor(int level, DecorType decorType, BuyType buyType)
    {
      
    }
    
    public static void UnlockItem(int itemId, ToolCategory toolCategory)
    {
    
    }
    
    public static void Reward500Coins()
    {
       
    }
    
    public static void EndLoadScene()
    {
       
    }
}

[System.Serializable]
public enum ActionTut
{
    start = 0,
    finish = 1,
    spray_art = 2,
    spray_select_item = 98,
    spray_click = 99,
    complete_scan = 3,
    spray_end = 4,
    dry_start = 5,
    complete_dryer = 6,
    dry_end = 7,
    claim_X2 = 8,
    no_thanks = 9,
    unlock_future_start = 10,
    tap_to_continue = 11,
    tap_to_continue_2 = 12,
    unlock_future_end = 13,
    home_show = 14,
    click_claim_x2 = 15,
   
}

[System.Serializable]
public enum LevelAction
{
    start = 0,
    finish = 1,
    spray_art = 2,
    complete_scan = 3,
    spray_end = 4,
    dry_start = 5,
    complete_dryer = 6,
    dry_end = 7,
    claim_X2 = 8,
    no_thanks = 9,
    unlock_future_start = 10,
    tap_to_continue = 11,
    tap_to_continue_2 = 12,
    unlock_future_end = 13,
    home_show = 14,
    glue_start = 15,
    glue_end = 16,
    glitter_start = 17,
    glitter_end = 18,
    keychain_start = 19,
    keychain_end = 20,
    click_claim_x2 = 21,
    sticker2d_start = 22,
    sticker2d_end = 23,
    phonestrap_start = 24,
    phonestrap_end = 25,
    halloween_start = 26,
    halloween_end = 27,
    colorful_start = 28,
    colorful_end = 29,
    acrylic_start = 30,
    acrylic_end = 31,
    spray_end_ads,
    dry_end_ads,
    glue_end_ads,
    glitter_end_ads,
    keychain_end_ads,
    sticker2d_end_ads,
    phonestrap_end_ads,
    halloween_end_ads,
    colorful_end_ads,
    acrylic_end_ads,
    choosePopit_start,
    choosePopit_end,
    choosePopit_end_ad,
    popit_start,
    popit_end,
    popit_end_ad,
    peelGlass_start,
    peelGlass_end,
    peelGlass_end_ads,
    glueScreen_start,
    glueScreen_end,
    glueScreen_end_ads,
    screwOut_start,
    screwOut_end,
    screwOut_end_ads,
    screenOut_start,
    screenOut_end,
    screenOut_end_ads,
    removeScreen_start,
    removeScreen_end,
    removeScreen_end_ads,
    changeScreen_start,
    changeScreen_end,
    changeScreen_end_ads,
}

