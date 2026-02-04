using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Table : MonoBehaviour
{
    public MeshRenderer table;
    public MeshRenderer table1;
    
    public List<Texture2D> tableTextures;

    private void Awake()
    {
        string id = UserGameData.GetSelected(ToolCategory.Table);
        ChangeTable(int.Parse(id));
    }

    public void ChangeTable(int index)
    {
        table.material.mainTexture = tableTextures[index];
        table1.material.mainTexture = tableTextures[index];
    }
}
