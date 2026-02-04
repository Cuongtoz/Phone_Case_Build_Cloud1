using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChooseLipStickStep : StepBase
{
    [SerializeField] LipStickItemUI lipstickItemUIPrefab;
    [SerializeField] List<LipStickItemUI> lipstickItemUIs;
    [SerializeField] Transform content;
    
    PhoneCase phoneCase;
    public override void SetUp(PhoneCase phoneCase)
    {
        this.phoneCase = phoneCase;
        SpawnItems();
    }

    public void SpawnItems()
    {
        if(lipstickItemUIs.Count > 0) return;
        
        var data = ItemDataManager.Instance.listLipStick;
        for (int i = 0; i < data.Count; i++)
        {
            var item = Instantiate(lipstickItemUIPrefab, content);
            item.SetUp(data[i], ()=> OnSelectLipStick(item));
            lipstickItemUIs.Add(item);
        }
        
    }

    public void OnSelectLipStick(LipStickItemUI lipstickItem)
    {
        phoneCase.LipStickObject.SetActive(true);
        phoneCase.LipStickMaterial.color = lipstickItem.LipStickData.color;
    }

    public override void CompleteStep()
    {
        gameObject.SetActive(false);
        //StepFlow.instance.Next();
    }

    public override void AfterAdStep()
    {
    }
}
