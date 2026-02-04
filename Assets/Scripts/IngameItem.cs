using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IngameItem : MonoBehaviour
{
    public Button button;
    public Sprite sprite;
    private void Awake()
    {
    }

    public void ChangeSprite(SpriteRenderer renderer)
    {
        Debug.Log(sprite);
        renderer.sprite = sprite;
        Debug.Log(renderer.sprite);
    }
}
