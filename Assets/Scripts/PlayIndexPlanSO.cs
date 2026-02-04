using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Play Index Plan", fileName = "PlayIndexPlanSO")]
public class PlayIndexPlanSO : ScriptableObject
{
    public enum StartType
    {
        AutoPlay,
        ChooseMode
    }

    [Serializable]
    public class Entry
    {
        [Min(1)] public int fromPlayIndex = 1;
        [Min(1)] public int toPlayIndex = 1;

        [Header("Start")]
        public StartType startType = StartType.AutoPlay;

        [Header("Gameplay (chỉ dùng khi AutoPlay)")]
        public GameModeSO mode;
        public bool ignoreUnlock = false;

        public bool Match(int playIndex) => playIndex >= fromPlayIndex && playIndex <= toPlayIndex;
    }

    public List<Entry> entries = new List<Entry>();

    [Header("Fallback")]
    public StartType defaultStartType = StartType.AutoPlay;
    public GameModeSO defaultMode;
    public bool defaultIgnoreUnlock = false;

    public Entry Get(int playIndex)
    {
        for (int i = 0; i < entries.Count; i++)
            if (entries[i] != null && entries[i].Match(playIndex))
                return entries[i];
        return null;
    }
}