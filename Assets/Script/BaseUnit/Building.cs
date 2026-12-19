using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UIElements;

public enum BuildingType
{
    Tree,
    Ladder,
    Campfire,
}
public class Building : Demolishable
{
    [Header("Building")]
    public BuildingType buildingType;

    public Cell cell;
    public List<Dot> dots = new List<Dot>();
    public List<Dot> standDots = new List<Dot>();
    public UnityEvent SetBuildingEvent = new UnityEvent();

    public bool isBlock = false;

    public bool isStackable = false;

    protected override Cell demolitionCell => cell;

    public void SetConstructionMaterials(ItemTypeToNumberDictionary materials, Material demolishMaterial)
    {
        if (constructionMaterials != null) return;
        SetDemolitionMaterials(materials);
        EnableDemolition(demolishMaterial, GetComponentsInChildren<SpriteRenderer>(true));
    }
    public virtual void SetBuilding(Cell c)
    {
        cell = c;
        foreach (Dot d in dots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;

                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                if (!isStackable) processingCell.building = this;
                else processingCell.stackBuildings.Add(this);
            }
        }
        foreach (Dot d in standDots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;
                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                processingCell.AddStandNumber(1);

            }
        }
        SetBuildingEvent.Invoke();

        QtreeManager.instance.AddStillBaseunit(this);

        transform.localScale = Vector3.one * (planet.CellScale(cell.radiusIdx) + 0.008f) + new Vector3(1, 0) * (planet.surfaceRadius - cell.radiusIdx) / 300f;
    }
    public override void DestoryBaseUnit()
    {
        foreach (Dot d in dots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;

                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                if (!isStackable) processingCell.building = null;
                else processingCell.stackBuildings.Remove(this);
            }
        }
        foreach (Dot d in standDots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;
                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                processingCell.AddStandNumber(-1);
            }
        }
        OnlyDestory();
    }
    public void ClearState()
    {

        foreach (Dot d in dots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;
                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                processingCell.building = null;
            }
        }
        foreach (Dot d in standDots)
        {
            int radiusIdx = d.y + cell.radiusIdx, angleIdx = -d.x + cell.angleIdx, layerIdx = -d.z + cell.layerIdx;
            if (radiusIdx >= cell.planet.innerRadius && radiusIdx < cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;
                Cell processingCell = cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                processingCell.AddStandNumber(-1);
            }
        }
    }
    public void OnlyDestory()
    {
        TaskManager taskManager = TaskManager.instance;
        if (taskManager != null)
        {
            StopDemolition();
            List<Task> buildingTasks = taskManager.tasks.FindAll(task => task.baseUnits.Length > 0 && task.baseUnits[0] == this);
            foreach (Task task in buildingTasks) taskManager.RemoveTaskWithoutCreatureFindTask(task);
            taskManager.RequestTaskSearch();
        }
        if (QtreeManager.instance != null) QtreeManager.instance.stillBaseUnits.Remove(this);
        base.DestoryBaseUnit();
    }
}
