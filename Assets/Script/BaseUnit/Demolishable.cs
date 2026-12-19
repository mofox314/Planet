using System.Collections.Generic;
using UnityEngine;

public abstract class Demolishable : BaseUnit
{
    protected const int WorkPerMaterial = 2;
    private const float RefundChance = 0.25f;

    public ItemTypeToNumberDictionary constructionMaterials { get; private set; }
    public ItemTypeToNumberDictionary remainingMaterials { get; private set; }
    public int maxHp { get; private set; }
    public int hp { get; private set; }

    private Task demolishTask;
    private Material demolitionMaterial;
    private SpriteRenderer[] demolitionSprites;

    protected bool isDemolishing => demolishTask != null;
    protected virtual Cell demolitionCell => currentCell;
    protected virtual bool demolishImmediately => false;

    protected void EnableDemolition(Material material, SpriteRenderer[] sprites)
    {
        demolitionMaterial = material;
        demolitionSprites = sprites;
        GetActionEvent(ActionType.Demolish).AddListener(StartDemolishTask);
        GetActionEvent(ActionType.CancelDemolish).AddListener(CancelDemolishTask);
        AddActionType(this, ActionType.Demolish);
    }

    protected void SetDemolitionMaterials(ItemTypeToNumberDictionary materials)
    {
        constructionMaterials = new ItemTypeToNumberDictionary(materials);
        remainingMaterials = new ItemTypeToNumberDictionary(materials);
        int count = 0;
        foreach (int number in remainingMaterials.Values) count += number;
        hp = maxHp = count * WorkPerMaterial;
    }

    protected void ResetDemolitionMaterials()
    {
        constructionMaterials = null;
        remainingMaterials = null;
        hp = maxHp = 0;
    }

    private void StartDemolishTask()
    {
        if (isDemolishing || !gameObject.activeInHierarchy) return;
        Cell target = demolitionCell;
        if (target == null) return;

        OnDemolitionStarted();
        if (constructionMaterials == null) return;
        if (demolishImmediately)
        {
            RemoveImmediately(target);
            return;
        }

        demolishTask = new Task(TaskType.Demolish, new BaseUnit[] { this });
        TaskManager.instance.AddTaskWithoutCreatureFindTask(demolishTask);
        TaskManager.instance.RequestTaskSearch();
        AddActionType(this, ActionType.CancelDemolish);
        RemoveActionType(this, ActionType.Demolish);
        RefreshDemolitionPanel();
    }

    private void RemoveImmediately(Cell dropCell)
    {
        List<ItemType> refunds = new List<ItemType>();
        foreach (var material in remainingMaterials)
        {
            for (int i = 0; i < material.Value; i++)
                if (Random.value < RefundChance) refunds.Add(material.Key);
        }

        DestoryBaseUnit();
        foreach (ItemType itemType in refunds) PoolManager.instance.SpawnItem(itemType, dropCell);
    }

    private void CancelDemolishTask()
    {
        StopDemolition();
        AddActionType(this, ActionType.Demolish);
        RemoveActionType(this, ActionType.CancelDemolish);
        OnDemolitionCancelled();
        RefreshDemolitionPanel();
    }

    protected void StopDemolition()
    {
        if (!isDemolishing) return;
        TaskManager.instance.RemoveTaskWithoutCreatureFindTask(demolishTask);
        demolishTask = null;
        TaskManager.instance.RequestTaskSearch();
    }

    protected virtual void OnDemolitionStarted() { }
    protected virtual void OnDemolitionCancelled() { }
    protected virtual void OnDemolitionMaterialRemoved(ItemType itemType) { }

    public List<Cell> FindDemolishPath(Cell start, System.Func<Cell, ICollection<Cell>, List<Cell>> findPath)
    {
        Cell source = demolitionCell;
        if (start == null || source == null) return null;

        HashSet<Cell> targets = new HashSet<Cell>();
        AddTarget(source);
        for (int i = 0; i < 4; i++) AddTarget(source.neighbourCellNodes[i].cell);
        return findPath(start, targets);

        void AddTarget(Cell target)
        {
            if (target == null || target.neighbourCellNodes[1].cell?.canStand != true ||
                (target.building != null && target.building.isBlock)) return;

            targets.Add(target);
        }
    }

    public void DemolishHit(Creature creature)
    {
        if (!isDemolishing || creature.task != demolishTask) return;

        int materialIndex = Random.Range(0, hp / WorkPerMaterial);
        ItemType? removedMaterial = null;
        foreach (var material in remainingMaterials)
        {
            materialIndex -= material.Value;
            if (materialIndex >= 0) continue;
            removedMaterial = material.Key;
            break;
        }
        hp = Mathf.Max(0, hp - WorkPerMaterial);

        Cell dropCell = demolitionCell;
        if (hp > 0 && dropCell?.building?.isBlock == true)
            dropCell = creature.currentCell ?? dropCell;

        bool refund = false;
        if (removedMaterial.HasValue)
        {
            ItemType itemType = removedMaterial.Value;
            remainingMaterials[itemType]--;
            OnDemolitionMaterialRemoved(itemType);
            refund = Random.value < RefundChance;
        }

        if (hp == 0)
        {
            StopDemolition();
            DestoryBaseUnit();
        }
        else
        {
            UpdateDemolishAppearance();
            RefreshDemolitionPanel();
        }

        if (refund) PoolManager.instance.SpawnItem(removedMaterial.Value, dropCell);
    }

    private void UpdateDemolishAppearance()
    {
        if (demolitionMaterial == null) return;

        float wear = 1f - (float)hp / maxHp;
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        foreach (SpriteRenderer sprite in demolitionSprites)
        {
            if (sprite == null || (selectionRectangle != null && sprite.transform.IsChildOf(selectionRectangle.transform))) continue;
            if (sprite.sharedMaterial != demolitionMaterial) sprite.sharedMaterial = demolitionMaterial;
            sprite.GetPropertyBlock(properties);
            properties.SetFloat("_DemolishAmount", wear);
            sprite.SetPropertyBlock(properties);
        }
    }

    private void RefreshDemolitionPanel()
    {
        MouseManager mouse = MouseManager.instance;
        if (mouse != null && mouse.IsBaseUnitSelected(this)) mouse.baseUnitInfoPanel.SetBaseUnitInfoPanel(this);
    }
}
