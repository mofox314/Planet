using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class ItemTypeToNumberDictionary : SerializableDictionary<ItemType, int>
{
    public ItemTypeToNumberDictionary(ItemTypeToNumberDictionary other)
    {
        if (other != null)
        {
            foreach (var kvp in other)
            {
                Add(kvp.Key, kvp.Value);
            }
        }
    }
    public ItemTypeToNumberDictionary() { }
}
public class PlacedObject : Demolishable
{
    public List<Dot> dots = new List<Dot>() { new Dot(0, 0, 0) };

    //public List<ItemNode> itemNodes = new List<ItemNode>();
    //stored items
    [HideInInspector]
    public ItemTypeToNumberDictionary itemTypeToNumber = new ItemTypeToNumberDictionary();
    //required items, need to validate in the inspector
    public ItemTypeToNumberDictionary requiredItemTypeToNumber = new ItemTypeToNumberDictionary();
    //requiring items' types
    [HideInInspector]
    public List<ItemType> requiredItemTypes = new List<ItemType>();

    public Dictionary<Item, Task> itemToTask = new Dictionary<Item, Task>();

    public Building buildingPrefab;
    public Material demolishMaterial;

    public Task task = null;

    public int totalItemNumber => requiredItemTypeToNumber.Values.Sum();
    public int workRequired => totalItemNumber * WorkPerMaterial;
    [HideInInspector]
    public float itemNumber;
    [HideInInspector]
    public float buildingProgress;

    public SpriteRenderer spriteRenderer;
    public MaterialPropertyBlock mpb;

    public GameObject buildTip;
    private Material constructionMaterial;

    public void Awake()
    {

        //Debug.Log(baseUnitInfo.actionTypes.Count);
        GetActionEvent(ActionType.CancelBuild).AddListener(CancelTaskButton);
        GetActionEvent(ActionType.Build).AddListener(StartTaskButton);
        constructionMaterial = spriteRenderer.sharedMaterial;

        clickCircles = buildingPrefab.clickCircles;
        if (clickRectangles.Count == 0) clickRectangles = buildingPrefab.clickRectangles;
        dots = buildingPrefab.dots;

        mpb = new MaterialPropertyBlock();
        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_FillAmount_White", 0);
        mpb.SetFloat("_FillAmount_Original", 0);
        spriteRenderer.SetPropertyBlock(mpb);

        foreach (var itemNode in requiredItemTypeToNumber)
        {
            requiredItemTypes.Add(itemNode.Key);
            itemTypeToNumber[itemNode.Key] = 0;
        }
        canClick = false;

        //Debug.Log(baseUnitInfo.actionTypes.Count);
    }
    public void SetPlacedObject(Cell cell)
    {
        canClick = true;
        transform.position = cell.position;

        foreach (Cell occupied in GetFootprint(cell)) occupied.placedObject = this;
        transform.localScale = new Vector3(planet.CellScale(cell.radiusIdx), 1, 1);
        MouseManager.instance.placedObject = null;
        if (totalItemNumber == 0)
        {
            SetBuilding(true);
            return;
        }

        EnableDemolition(demolishMaterial, new[] { spriteRenderer });
        buildTip.SetActive(true);

        if (IsItemAvailable()) StartMoveItemTask();
        else CancelMoveItemTask();

        MouseManager.instance.placedBlueprints.Add(this);
        MouseManager.instance.SelectBaseUnit(this);
    }
    private void OnDisable()
    {
        if (canClick && MouseManager.instance != null) MouseManager.instance.placedBlueprints.Remove(this);
    }
    public void StartMoveItemTask()
    {
        task = new Task(TaskType.MoveItem, new BaseUnit[] { this });
        TaskManager.instance.AddTaskWithoutCreatureFindTask(task);
        TaskManager.instance.RequestTaskSearch();
        planet.ItemHitGroundEvent.RemoveListener(ItemHitGround);
    }
    public void CancelMoveItemTask()
    {
        TaskManager.instance.RemoveTask(task);
        planet.ItemHitGroundEvent.AddListener(ItemHitGround);
        task = null;
    }
    public void StartBuildTask()
    {
        task = new Task(TaskType.Build, new BaseUnit[] { this });
        TaskManager.instance.AddTaskWithoutCreatureFindTask(task);
        TaskManager.instance.RequestTaskSearch();
    }
    public void CancelBuildTask()
    {
        TaskManager.instance.RemoveTask(task);
        task = null;
    }
    public void StartTaskButton()
    {
        if (isDemolishing) return;
        ResetDemolitionMaterials();
        spriteRenderer.sharedMaterial = constructionMaterial;

        AddActionType(this, ActionType.CancelBuild);
        RemoveActionType(this, ActionType.Build);

        if (itemNumber < totalItemNumber)
        {
            if (IsItemAvailable()) StartMoveItemTask();
            else CancelMoveItemTask();
        }
        else
        {
            StartBuildTask();
        }

        buildTip.SetActive(true);
        RefreshBaseUnitInfoPanel();
    }
    public void CancelTaskButton()
    {

        AddActionType(this, ActionType.Build);
        RemoveActionType(this, ActionType.CancelBuild);

        if (task == null) planet.ItemHitGroundEvent.RemoveListener(ItemHitGround);
        else
            switch (task.taskType)
            {
                case TaskType.MoveItem:
                    TaskManager.instance.RemoveTask(task);
                    planet.ItemHitGroundEvent.RemoveListener(ItemHitGround);
                    task = null;
                    break;
                case TaskType.Build:
                    CancelBuildTask();
                    break;
            }

        buildTip.SetActive(false);
    }
    public bool IsItemAvailable()
    {
        foreach (var it in planet.items)
        {
            if (requiredItemTypes.Contains(it.itemType) && !it.isInAir) return true;
        }
        foreach (var warehouse in planet.warehouseModules)
        {
            if (warehouse.IsItemAvailable(requiredItemTypes)) return true;
        }
        return false;
    }
    public override void DestoryBaseUnit()
    {
        StopDemolition();
        StopBuildWork();

        foreach (Cell occupied in GetFootprint(currentCell))
        {
            if (occupied.placedObject == this) occupied.placedObject = null;
        }

        base.DestoryBaseUnit();
    }

    private IEnumerable<Cell> GetFootprint(Cell anchor)
    {
        if (anchor == null) yield break;

        Planet map = anchor.planet;
        foreach (Dot dot in dots)
        {
            int radius = anchor.radiusIdx + dot.y;
            int layer = anchor.layerIdx - dot.z;
            if (radius < map.innerRadius || radius >= map.outerRadius || layer < 0 || layer >= map.LayerCount) continue;
            int angle = (anchor.angleIdx - dot.x) % map.circleCellNumber;
            if (angle < 0) angle += map.circleCellNumber;
            Cell occupied = map.grid[radius, angle, layer];
            if (occupied != null) yield return occupied;
        }
    }

    public List<Cell> FindConstructionPath(Cell start, out Cell targetCell,
        System.Func<Cell, ICollection<Cell>, List<Cell>> findPath)
    {
        targetCell = null;
        if (start == null) return null;

        Dictionary<Cell, Cell> targetsByStand = new Dictionary<Cell, Cell>();
        foreach (Cell occupied in GetFootprint(currentCell))
        {
            if (occupied.placedObject != this) continue;
            if (occupied.building?.isBlock != true && occupied.neighbourCellNodes[1].cell?.canStand == true)
                targetsByStand[occupied] = occupied;

            // Angular neighbors share a side on the same radial row.
            for (int side = 2; side <= 3; side++)
            {
                Cell stand = occupied.neighbourCellNodes[side].cell;
                if (stand == null || stand.placedObject == this || stand.building?.isBlock == true ||
                    stand.neighbourCellNodes[1].cell?.canStand != true) continue;

                if (!targetsByStand.ContainsKey(stand)) targetsByStand.Add(stand, occupied);
            }
        }

        List<Cell> path = findPath(start, targetsByStand.Keys);
        if (path != null) targetCell = targetsByStand[path[path.Count - 1]];
        return path;
    }

    protected override bool demolishImmediately => buildingProgress <= 0f;

    protected override void OnDemolitionStarted()
    {
        StopBuildWork();
        RemoveActionType(this, ActionType.Build);
        RemoveActionType(this, ActionType.CancelBuild);
        if (constructionMaterials == null) SetDemolitionMaterials(itemTypeToNumber);
    }

    protected override void OnDemolitionCancelled()
    {
        AddActionType(this, ActionType.Build);
    }

    protected override void OnDemolitionMaterialRemoved(ItemType itemType)
    {
        itemTypeToNumber[itemType]--;
        itemNumber--;
        if (!requiredItemTypes.Contains(itemType)) requiredItemTypes.Add(itemType);
        buildingProgress = Mathf.Min(buildingProgress, itemNumber * WorkPerMaterial);

        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_FillAmount_White", itemNumber / totalItemNumber);
        mpb.SetFloat("_FillAmount_Original", buildingProgress / workRequired);
        spriteRenderer.SetPropertyBlock(mpb);
    }

    private void StopBuildWork()
    {
        planet.ItemHitGroundEvent.RemoveListener(ItemHitGround);
        TaskManager.instance.RemoveTaskWithoutCreatureFindTask(task);
        TaskManager.instance.RequestTaskSearch();
        task = null;
        buildTip.SetActive(false);
    }
    public override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
    }
    public void ItemHitGround(ItemType itemType)
    {
        if (isDemolishing || task != null || !requiredItemTypes.Contains(itemType)) return;
        StartMoveItemTask();
    }
    public int GetMissingMaterialCount(ItemType itemType)
    {
        if (!requiredItemTypeToNumber.TryGetValue(itemType, out int total)) return 0;
        itemTypeToNumber.TryGetValue(itemType, out int delivered);
        return Mathf.Max(0, total - delivered);
    }

    public void AddItem(Item item)
    {
        itemTypeToNumber[item.itemType]++;
        item.DestoryBaseUnit();
        // Debug.Log(1);

        itemNumber++;
        spriteRenderer.GetPropertyBlock(mpb);
        //Debug.Log(Mathf.Clamp01(itemNumber / totalItemNumber));
        mpb.SetFloat("_FillAmount_White", Mathf.Clamp01(itemNumber / totalItemNumber));
        spriteRenderer.SetPropertyBlock(mpb);


        if (itemTypeToNumber[item.itemType] >= requiredItemTypeToNumber[item.itemType])
        {
            requiredItemTypes.Remove(item.itemType);


            if (itemNumber >= totalItemNumber)
            {
                TaskManager.instance.RemoveTaskWithoutCreatureFindTask(task);
                StartBuildTask();
            }

        }
        RefreshBaseUnitInfoPanel();
    }
    public void BuildPlacedObject(float p)
    {
        buildingProgress += p;
        if (buildingProgress >= workRequired)
        {
            SetBuilding();
            return;
        }

        spriteRenderer.GetPropertyBlock(mpb);
        mpb.SetFloat("_FillAmount_Original", Mathf.Clamp01(buildingProgress / workRequired));
        spriteRenderer.SetPropertyBlock(mpb);

        RefreshBaseUnitInfoPanel();
    }
    private void SetBuilding(bool selectBuilding = false)
    {
        selectBuilding = selectBuilding || MouseManager.instance.IsBaseUnitSelected(this);
        Building building = Instantiate(buildingPrefab, transform.position, transform.rotation);
        building.ChangeLayer(building.gameObject, gameObject.layer);
        building.SetConstructionMaterials(requiredItemTypeToNumber, demolishMaterial);
        building.SetBuilding(currentCell);

        DestoryBaseUnit();
        if (selectBuilding) MouseManager.instance.SelectBaseUnit(building);
    }
    public void RefreshBaseUnitInfoPanel()
    {
        if (MouseManager.instance.baseUnit == this) MouseManager.instance.baseUnitInfoPanel.SetBaseUnitInfoPanel(this);
    }
}
