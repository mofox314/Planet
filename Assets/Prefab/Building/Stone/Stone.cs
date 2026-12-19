using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum MineralType
{
    Stone,
    Iron,
    Soil,
}
[Serializable]
public class MineralNode
{
    public Sprite sprite;
    public ItemType itemType;
}
[Serializable]
public class MineralDictionary : SerializableDictionary<MineralType, MineralNode> { }
public class Stone : MonoBehaviour
{
    public Building building;

    public SpriteRenderer spriteRenderer;
    public MineralDictionary mineralDictionary = new MineralDictionary();
    public MineralType mineralType;

    public GameObject mineStoneTip;
    public GameObject fog;

    public Task mineStoneTask;

    [HideInInspector]
    public float stoneMineProgress;
    public float totalStoneMineProgress;
    public Slider stoneMiningProgressSlider;
    public GameObject sliderTickMarkPrefab;

    public int minStoneItemNumber;
    public int maxStoneItemNumber;

    void Start()
    {
        stoneMineProgress = totalStoneMineProgress;

        building.GetActionEvent(ActionType.MineStone).AddListener(StartMineStoneTask);
        building.GetActionEvent(ActionType.CancelMineStone).AddListener(CancelMineStoneTask);

        //CheckFog();
    }

    public void MineStone(float p)
    {
        stoneMineProgress -= p;
        //if (!stoneMiningProgressSlider.gameObject.activeInHierarchy) stoneMiningProgressSlider.gameObject.SetActive(true);
        //stoneMiningProgressSlider.value = stoneMineProgress / totalStoneMineProgress;
        if ((stoneMineProgress) <= 0f) OnMinedOut();
    }
    public void OnMinedOut()
    {
        int stoneItemNumber = UnityEngine.Random.Range(minStoneItemNumber, maxStoneItemNumber);
        for (int i = 0; i < stoneItemNumber; i++)
            PoolManager.instance.SpawnItem(mineralDictionary[mineralType].itemType, building.cell);


        building.ClearState();
        CancelMineStoneTask();
        /*
        for (int i = 0; i < 6; i++)
        {
            Cell neighbourCell = building.cell.neighbourCellNodes[i].cell;
            if (neighbourCell != null && neighbourCell.building != null && neighbourCell.building.isBlock)
            {
                Stone s = neighbourCell.building.GetComponent<Stone>();
                s.CheckFog();
            }
        }
        */
        building.OnlyDestory();
    }
    public void StartMineStoneTask()
    {
        mineStoneTip.SetActive(true);
        building.AddActionType(building, ActionType.CancelMineStone);
        building.RemoveActionType(building, ActionType.MineStone);
        mineStoneTask = new Task(TaskType.MineStone, new BaseUnit[] { building });
        TaskManager.instance.AddTask(mineStoneTask);

    }
    public void CancelMineStoneTask()
    {
        mineStoneTip.SetActive(false);
        building.AddActionType(building, ActionType.MineStone);
        building.RemoveActionType(building, ActionType.CancelMineStone);
        TaskManager.instance.RemoveTask(mineStoneTask);
    }
    public void SetMineralType(MineralType mt)
    {
        mineralType = mt;
        Cell cell = building.cell;
        var terrain = cell.planet.GetTerrainSprite(mineralDictionary[mineralType].sprite, cell.radiusIdx);
        spriteRenderer.sprite = terrain.sprite;

        // The ground sprite already uses world dimensions for its radial row.
        Transform visual = spriteRenderer.transform;
        Vector3 parentScale = visual.parent.lossyScale;
        visual.localScale = new Vector3(terrain.scale.x / parentScale.x, terrain.scale.y / parentScale.y, visual.localScale.z);
    }
    public void CheckFog()
    {
        for (int i = 0; i < 4; i++)
        {
            Cell neighbourCell = building.cell.neighbourCellNodes[i].cell;
            if (neighbourCell == null || !(neighbourCell.building != null && neighbourCell.building.isBlock))
            {
                fog.SetActive(false);
                return;
            }
        }
        for (int i = 5; i < 6; i++)
        {
            Cell neighbourCell = building.cell.neighbourCellNodes[i].cell;
            if (neighbourCell == null) continue;
            if (!(neighbourCell.building != null && neighbourCell.building.isBlock))
            {
                fog.SetActive(false);
                return;
            }
        }
        fog.SetActive(true);
    }
}
