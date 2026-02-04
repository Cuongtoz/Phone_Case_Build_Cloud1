using UnityEngine;

[CreateAssetMenu(menuName = "PhoneCase/Blur Tool Data")]
public class BlurToolData : ScriptableObject
{
    [Header("ID / Save")]
    public string id = "default";     

    [Header("Prefab")]
    public GameObject toolPrefab;     

    [Header("Animation Names")]
    public string idleState = "Drier";
    public string runState  = "Drier";

    [Header("Offsets")]
    public float surfaceOffset = 0.004f;
}