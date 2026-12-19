using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class BaseUnitButtonNode
{
    public ActionType actionType;
    public ActionButton actionButton;
}

[Serializable]
public class MaterialInfoSlot
{
    public Text label;
    public Text currentQuantity;
    public Text totalQuantity;
    public Image icon;
}

public class BaseUnitInfoPanel : MonoBehaviour
{
    public Text nameText;
    public Text descriptionText;

    public List<BaseUnitButtonNode> baseUnitButtonNodes = new List<BaseUnitButtonNode>();
    public Dictionary<ActionType, ActionButton> actionTypeToButton = new Dictionary<ActionType, ActionButton>();

    public GameObject activeActionButtonPool;
    public List<ActionButton> activeActionButtons = new List<ActionButton>();
    public GameObject disabledActionButtonPool;
    public List<ActionButton> disabledActionButtons = new List<ActionButton>();

    public Transform showWorkProgressTextsPool;
    public List<MaterialInfoSlot> materialInfoSlots = new List<MaterialInfoSlot>();
    public GameObject workProgressRow;
    public Slider workProgressSlider;
    public Text workProgressLabel;
    public Text workProgressCurrent;
    public Text workProgressTotal;

    public GameObject creaturePool;
    public Slider energySlider;
    public Text energyText;
    public Text taskTypeText;
    public Text creatureHealthText;
    private void Awake()
    {
        foreach (BaseUnitButtonNode bubn in baseUnitButtonNodes)
        {
            actionTypeToButton[bubn.actionType] = bubn.actionButton;
            disabledActionButtons.Add(bubn.actionButton);
            bubn.actionButton.transform.SetParent(disabledActionButtonPool.transform);
            bubn.actionButton.actionType = bubn.actionType;
        }
        gameObject.SetActive(false);
    }
    public void SetBaseUnitInfoPanel(BaseUnit bu)
    {
        BaseUnitInfo bsi = bu.baseUnitInfo;
        ShowUnitInfo(bsi);
        foreach (var type in bsi.actionTypes) ActivateActionButton(type);

        switch (bu)
        {
            case Demolishable target when target.constructionMaterials != null:
                SetDemolitionProgress(target);
                break;
            case PlacedObject po:
                SetPlacedObject(po);
                break;
        }
        if (bu.name.Contains("Creature")) SetCreature(bu.GetComponent<Creature>());

    }

    public void ShowBuildingPreview(PlacedObject blueprint)
    {
        ShowUnitInfo(blueprint.baseUnitInfo);
        SetWorkProgress("Workload", 0, blueprint.workRequired, null, blueprint.requiredItemTypeToNumber);
    }

    private void ShowUnitInfo(BaseUnitInfo info)
    {
        gameObject.SetActive(true);
        DisableAllActionButtons();
        nameText.text = info.baseUnitName;
        descriptionText.text = info.baseUnitDescription;
        showWorkProgressTextsPool.gameObject.SetActive(false);
        workProgressRow.SetActive(false);
        creaturePool.SetActive(false);
    }
    public void ActivateActionButton(ActionType type)
    {
        ActionButton button = actionTypeToButton[type];
        if (activeActionButtons.Contains(button)) return;
        disabledActionButtons.Remove(button);
        activeActionButtons.Add(button);
        button.gameObject.transform.SetParent(activeActionButtonPool.transform);
    }
    public void DisableActionButton(ActionType type)
    {
        ActionButton button = actionTypeToButton[type];
        if (disabledActionButtons.Contains(button)) return;
        activeActionButtons.Remove(button);
        disabledActionButtons.Add(button);
        button.gameObject.transform.SetParent(disabledActionButtonPool.transform);
    }
    public void DisableAllActionButtons()
    {
        foreach (ActionType type in System.Enum.GetValues(typeof(ActionType))) DisableActionButton(type);
    }
    public void SetPlacedObject(PlacedObject placedObject)
    {
        int workRequired = placedObject.workRequired;
        float workCompleted = Mathf.Clamp(placedObject.buildingProgress, 0f, workRequired);
        SetWorkProgress("Workload", workCompleted, workRequired,
            placedObject.itemTypeToNumber, placedObject.requiredItemTypeToNumber);
    }
    private void SetDemolitionProgress(Demolishable target)
    {
        SetWorkProgress("HP", target.hp, target.maxHp, target.remainingMaterials, target.constructionMaterials);
    }
    private void SetWorkProgress(string label, float current, float total, ItemTypeToNumberDictionary materials, ItemTypeToNumberDictionary totalMaterials)
    {
        showWorkProgressTextsPool.gameObject.SetActive(true);

        workProgressRow.SetActive(true);
        workProgressSlider.SetValueWithoutNotify(total > 0f ? Mathf.Clamp01(current / total) : 0f);
        workProgressLabel.text = label;
        workProgressCurrent.text = current.ToString("0.#");
        workProgressTotal.text = total.ToString("0.#");

        int i = 0;
        PoolManager pool = PoolManager.instance;
        foreach (var material in totalMaterials.OrderBy(material => material.Key != ItemType.Wood))
        {
            if (i >= materialInfoSlots.Count) break;
            MaterialInfoSlot slot = materialInfoSlots[i];
            int number = 0;
            materials?.TryGetValue(material.Key, out number);
            slot.label.text = material.Key.ToString();
            slot.currentQuantity.text = number.ToString();
            slot.totalQuantity.text = material.Value.ToString();
            Sprite icon = null;
            if (pool != null) pool.itemTypeToSprite.TryGetValue(material.Key, out icon);
            slot.icon.sprite = icon;
            slot.icon.enabled = icon != null;
            slot.label.transform.parent.gameObject.SetActive(true);
            i++;
        }
        for (int j = i; j < materialInfoSlots.Count; j++) materialInfoSlots[j].label.transform.parent.gameObject.SetActive(false);
    }
    public void SetCreature(Creature creature)
    {
        creaturePool.SetActive(true);
        energySlider.value = creature.energy / 1f;
        float tempEnergy = creature.energy * 100f;
        energyText.text = tempEnergy.ToString("F0");

        taskTypeText.text = creature.task.taskType.ToString();
        creatureHealthText.text = $"HP {creature.hp}/{Creature.MaxHp}";
    }
}
