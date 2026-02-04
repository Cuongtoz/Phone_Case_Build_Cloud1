using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class LipStickItemUI : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] LipStickDataSO lipstickData;
    [SerializeField] private Button btn;
    
    public LipStickDataSO LipStickData => lipstickData;

    public void SetUp(LipStickDataSO lipstickData, Action OnClick)
    {
        this.lipstickData = lipstickData;
        icon.sprite = lipstickData.icon;
        Debug.Log(lipstickData.name);
        btn.onClick.AddListener(() => OnClick?.Invoke());
    }
}
