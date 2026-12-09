using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class BillInfo
{
    public ItemRecipe itemRecipe;
    public int itemNCount = 1;

    public float craftProgress;

    public BillInfo(ItemRecipe _itemRecie)
    {
        itemRecipe = _itemRecie;
        //craftProcess = 0f;
    }
    public void Craft(float p)
    {
        //craftProcess += p;
    }
    public void CarftItem()
    {
        //itemCount--;
        //carftProgress = 0;
    }
}
public class BillInfoItem : MonoBehaviour
{
    public Text itemTypeText;
    public Text itemCountText;

    public void SetData(BillInfo bi)
    {
        itemTypeText.text = bi.itemRecipe.itemType.ToString();
    }
}
