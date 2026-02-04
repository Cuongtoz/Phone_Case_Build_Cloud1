using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class StepBase : MonoBehaviour, IStep
{
    public Sprite Icon { get; }

    public STEP step;
    
    [SerializeField]
    protected Transform _btnDone, _btnRevert;

    public abstract void SetUp(PhoneCase phoneCase);

    public abstract void CompleteStep();
    public abstract void AfterAdStep();

  
    public bool GetStepUnlocked()
    {
        if (step == STEP.Blur || step == STEP.Spray || step == STEP.Glue || step == STEP.LipStick)
        {
            return true;
        }
        else
        {
            return UserGameData.IsToolUnlocked(step);
        }
    }

    public bool GetStepUnLocked(GameModeSO mode)
    {
        if (mode.gameMode == GAMEMODE.FIX_PHONE_1 || mode.gameMode == GAMEMODE.FIX_PHONE_2 || mode.gameMode == GAMEMODE.LIP_STICK)
        {
            foreach (var step in mode.listSteps)
            {
                UserGameData.UnlockTool(step);
            }
            return true;
        }
        return false;
    }
}

