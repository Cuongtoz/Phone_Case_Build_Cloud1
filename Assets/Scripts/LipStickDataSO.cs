using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "LipStick Data", menuName = "Phone Case/LipStick Data")]
public class LipStickDataSO : ScriptableObject
{
    public int id;
    public Sprite icon;  
    public Color color;  
}
