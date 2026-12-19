using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

[Serializable]
public class ItemRecipe
{
    public ItemType itemType;
    public ItemTypeToNumberDictionary itemTypeToNumberDictionary = new ItemTypeToNumberDictionary();
}
public class BillModule : MonoBehaviour
{
    public BaseUnit baseUnit;
    public WarehouseModule warehouseModule;

    public Task craftTask;

    public List<ItemRecipe> itemRecipes = new List<ItemRecipe>();
    public UnityEvent<ItemType> OnOptionItemClickedEvent = new UnityEvent<ItemType>();

    public List<BillInfo> billInfos = new List<BillInfo>();

    public ItemTypeToNumberDictionary missingItems = new ItemTypeToNumberDictionary();

    public Transform spawnItemPos;
    private void Awake()
    {
        baseUnit.OnBaseUnitSelectedEvent.AddListener(OnBaseUnitSelected);
        baseUnit.OnBaseUnitDeselectedEvent.AddListener(OnBaseUnitDeselected);

        warehouseModule.AddItemEvent.AddListener(WarehouseModuleAddItem);
    }
    public void OnOptionItemClicked(ItemRecipe ir)
    {
        billInfos.Add(new BillInfo(ir));

        if (billInfos.Count == 1)
        {
            missingItems = new ItemTypeToNumberDictionary(ir.itemTypeToNumberDictionary);
            warehouseModule.SetNeededItemTypes(new List<ItemType>(missingItems.Keys));
            //warehouseModule.SetNeededItems(new Dictionary<ItemType, int>(missingItems));
        }
    }
    public void WarehouseModuleAddItem(ItemType itemType)
    {
        missingItems[itemType]--;
        if (missingItems[itemType] == 0)
        {
            missingItems.Remove(itemType);
            warehouseModule.SetNeededItemTypes(new List<ItemType>(missingItems.Keys));
            if (missingItems.Keys.Count == 0) StartCraftTask();
        }
    }
    public void Craft(float p)
    {
        Cell source = baseUnit.currentCell;
        if (source == null) return;

        BillInfo billInfo = billInfos[0];
        billInfo.Craft(p);
        if (true)//billInfo.craftProcess >= 3)
        {
            Vector3 spawnPosition = spawnItemPos.position;
            spawnPosition.z = source.position.z;
            Cell spawnCell = source.planet.PosToCell(spawnPosition) ?? source;
            PoolManager.instance.SpawnItem(billInfo.itemRecipe.itemType, spawnCell);

            warehouseModule.RemoveItemsDirectly(new Dictionary<ItemType, int>(billInfo.itemRecipe.itemTypeToNumberDictionary));
            MouseManager.instance.billInfoPanel.RefreshShownValue();

            if (true)//billInfo.itemCount <= 0)
            {
                billInfos.RemoveAt(0);
                //warehouseModule.ClearNeededItems();
                CancelCraftTask();
            }

            if (billInfos.Count > 0)
            {
                missingItems = new ItemTypeToNumberDictionary(billInfos[0].itemRecipe.itemTypeToNumberDictionary);
                warehouseModule.SetNeededItemTypes(new List<ItemType>(missingItems.Keys));
                //warehouseModule.SetNeededItems(new Dictionary<ItemType, int>(missingItems));
            }
        }
    }
    public void StartCraftTask()
    {
        craftTask = new Task(TaskType.Craft, new BaseUnit[] { baseUnit });
        TaskManager.instance.AddTaskWithoutCreatureFindTask(craftTask);
    }
    public void CancelCraftTask()
    {
        TaskManager.instance.RemoveTask(craftTask);
    }
    public void OnBaseUnitSelected()
    {
        MouseManager.instance.billInfoPanel.SetBillInfoPanel(this);
    }
    public void OnBaseUnitDeselected()
    {
        MouseManager.instance.billInfoPanel.gameObject.SetActive(false);
    }
}
