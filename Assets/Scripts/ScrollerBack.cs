using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScrollerBack : MonoBehaviour
{
    [SerializeField] RawImage scroller;
    float _x, _y;
    
    void Update()
    {
        scroller.uvRect = new Rect(scroller.uvRect.position + new Vector2(_x, _y) * Time.deltaTime, scroller.uvRect.size);
    }
}
