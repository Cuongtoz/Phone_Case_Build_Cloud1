using UnityEngine;

public class TestAds : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Invoke("CallAdsTest", 3f);
    }

    // Update is called once per frame
    void CallAdsTest()
    {
        AdCommonUnityPlugin.Instance.ShowRewardAd();
        Debug.Log("Call Ads Test");
    }
}
