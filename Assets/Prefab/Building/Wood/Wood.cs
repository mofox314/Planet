using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Wood : MonoBehaviour
{
    public Building building;
    public Task cutTreeTask;
    public GameObject cutTreeTip;
    [HideInInspector]
    public float treeCutProgress;
    public float totalTreeCutProgress;
    public Slider treeCutProcessSlider;
    public GameObject sliderTickMarkPrefab;

    public int minWoodItemNumber;
    public int maxWoodItemNumber;

    public GameObject destoryEffectPrefab;
    public Transform destoryEffectPos;

    [HideInInspector] public UnityEvent<Wood> OnCuttedDownEvent = new UnityEvent<Wood>();
    public void Awake()
    {
        treeCutProgress = totalTreeCutProgress;

    }
    // Start is called before the first frame update
    public void Start()
    {
        building.GetActionEvent(ActionType.CutTree).AddListener(StartCutTreeTask);
        building.GetActionEvent(ActionType.CancelCutTree).AddListener(CancelCutTreeTask);

    }

    // Update is called once per frame
    public void Update()
    {

    }
    public void CutTree(float p)
    {
        treeCutProgress -= p;
        //if (!treeCutProcessSlider.gameObject.activeInHierarchy) treeCutProcessSlider.gameObject.SetActive(true);
        //treeCutProcessSlider.value = treeCutProgress / totalTreeCutProgress;
        if (treeCutProgress <= 0f) OnCuttedDown();
    }
    public void SetBuilding()
    {

    }
    public void OnCuttedDown()
    {
        int woodItemNumber = Random.Range(minWoodItemNumber, maxWoodItemNumber);
        for (int i = 0; i < woodItemNumber; i++)
            PoolManager.instance.SpawnItem(ItemType.Wood, building.cell);

        OnCuttedDownEvent.Invoke(this);
        //Instantiate(destoryEffectPrefab, destoryEffectPos.position, transform.rotation);

        CancelCutTreeTask();
        building.DestoryBaseUnit();

    }

    public void StartCutTreeTask()
    {
        cutTreeTip.SetActive(true);
        building.AddActionType(building, ActionType.CancelCutTree);
        building.RemoveActionType(building, ActionType.CutTree);
        cutTreeTask = new Task(TaskType.CutTree, new BaseUnit[] { building });
        TaskManager.instance.AddTask(cutTreeTask);

    }
    public void CancelCutTreeTask()
    {
        cutTreeTip.SetActive(false);
        building.AddActionType(building, ActionType.CutTree);
        building.RemoveActionType(building, ActionType.CancelCutTree);
        TaskManager.instance.RemoveTask(cutTreeTask);
    }
}
