using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum TaskType
{
    None,
    CutTree,
    MineStone,
    Build,
    MoveItem,
    Craft,
    Research,
    Demolish,
}
public class CreatureTaskNode
{
    public Creature creature;
    public float cost;

    public CreatureTaskNode(Creature creature, float cost)
    {
        this.creature = creature;
        this.cost = cost;
    }
}
[Serializable]
public class Task
{
    public TaskType taskType;
    public BaseUnit[] baseUnits;
    public bool isHaul => taskType == TaskType.MoveItem && baseUnits.Length > 0 && !(baseUnits[0] is Item);

    public Task(TaskType taskType, BaseUnit[] baseUnits)
    {
        this.taskType = taskType;
        this.baseUnits = baseUnits;
    }
}
public class TaskManager : MonoBehaviour
{
    public static TaskManager instance;

    public List<Task> tasks = new List<Task>();
    public List<Creature> creatures = new List<Creature>();
    public Dictionary<Task, List<CreatureTaskNode>> taskToCreatureTaskNodes = new Dictionary<Task, List<CreatureTaskNode>>();

    public List<TaskType> sharedTaskTypes = new List<TaskType>();

    public Item item;

    public bool isCreatureFindTaskFrame = false;

    private void Awake()
    {
        instance = this;

        creatures = new List<Creature>(FindObjectsOfType<Creature>());
    }
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        //if (taskToCreatureTaskNodes.Count > 0) Debug.Log(taskToCreatureTaskNodes[taskToCreatureTaskNodes.Keys.First()].Count());
        //Debug.Log(tasks.Count);
    }
    public void AddTask(Task t)
    {
        if (t == null) return;
        AddTaskWithoutCreatureFindTask(t);
        RequestTaskSearch();
    }
    public void AddTaskWithoutCreatureFindTask(Task t)
    {
        if (t == null) return;
        tasks.Add(t);
        taskToCreatureTaskNodes[t] = new List<CreatureTaskNode>();
    }
    public void RemoveTask(Task t)
    {
        if (t == null || !tasks.Contains(t)) return;
        RemoveTaskWithoutCreatureFindTask(t);
        RequestTaskSearch();
    }
    public void RemoveTaskWithoutCancelCreatureTask(Task t)
    {
        if (t == null || !tasks.Contains(t)) return;
        tasks.Remove(t);
        taskToCreatureTaskNodes.Remove(t);
    }
    public void RemoveTaskWithoutCreatureFindTask(Task t)
    {
        if (t == null || !tasks.Contains(t)) return;
        tasks.Remove(t);
        foreach (CreatureTaskNode node in taskToCreatureTaskNodes[t].ToArray()) node.creature.CancelTaskWithoutFindTask();
        taskToCreatureTaskNodes.Remove(t);
    }
    public void RequestTaskSearch()
    {
        isCreatureFindTaskFrame = true;
    }

    private void LateUpdate()
    {
        if (!isCreatureFindTaskFrame) return;

        isCreatureFindTaskFrame = false;
        foreach (Creature creature in creatures)
        {
            creature.FindTask();
        }
    }
}
