using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ItemNode
{
    public ItemType itemType;
    public int number;

    public ItemNode(ItemType itemType, int number)
    {
        this.itemType = itemType;
        this.number = number;
    }
}
public enum ItemType
{
    Wood,
    Stone,
    Iron,
    Axe,
    Pickaxe,
    Shoe,
}
public class Item : BaseUnit
{
    public SpriteRenderer spriteRenderer;

    public ItemType itemType;
    public float itemHeight;

    public PolarCoord polarCoord
    {
        get { return planet.PosToPolarCoord(transform.position); }
    }

    public bool isInAir;
    public bool isInAirLastFrame;

    public Vector3 velocity;

    public float pickUpSize;
    public bool isPickedUp;
    public Creature reserver;

    public bool isWeapon = false;
    public Task armTask;

    public  void Awake()
    {
        reserver = null;
        armTask = new Task(TaskType.MoveItem, new BaseUnit[] { this });
    }
    // Start is called before the first frame update
    public void Start()
    {
        planet = MouseManager.instance.planets[0];

        if (currentCell == null) return;
        Cell belowCell = currentCell.neighbourCellNodes[1].cell;
        isInAir = !(belowCell != null && belowCell.canStand && (currentCell.radiusIdx - 1f / 2f) * planet.cellHeight - Vector2.Distance(transform.position, planet.transform.position) >= -itemHeight / 2f);
        isInAirLastFrame = isInAir;
        if (!isInAir) HitGround();
    }

    // Update is called once per frame
    
    public void Update()
    {
        Vector3 dir = transform.position - planet.transform.position;
        float angle = Vector2.SignedAngle(Vector2.right, dir);
        float angleRad = angle * Mathf.Deg2Rad;
        Vector3 direction = new Vector3(Mathf.Cos(angleRad), Mathf.Sin(angleRad)).normalized;
        transform.rotation = Quaternion.Euler(0, 0, -Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg);

        velocity = planet.transform.position - transform.position;
        velocity = velocity.normalized;

        if (currentCell != null && !isPickedUp)
        {

            Cell belowCell = currentCell.neighbourCellNodes[1].cell;
            isInAir = !(belowCell != null && belowCell.canStand && Vector2.Distance(transform.position, planet.transform.position) - planet.CellRadiusDistance(belowCell.radiusIdx) - planet.CellHeight(belowCell.radiusIdx) / 2 <= itemHeight / 2f);

            if (isInAir) transform.position += velocity * TimeManager.deltaTime;

            if (isInAir && !isInAirLastFrame) LeaveGround();
            if (!isInAir && isInAirLastFrame) HitGround();
        }
    }
    
    public void LateUpdate()
    {

        isInAirLastFrame = isInAir;

    }
    public void HitGround()
    {
        if (reserver == null) planet.ItemHitGround(this);
        if (isWeapon && !TaskManager.instance.tasks.Contains(armTask)) TaskManager.instance.AddTask(armTask);
    }
    public void LeaveGround()
    {
        if (isWeapon && TaskManager.instance.tasks.Contains(armTask)) TaskManager.instance.RemoveTask(armTask);
    }
    public void PickUp()
    {
        isPickedUp = true;
        transform.localScale = Vector3.one * pickUpSize;
        planet.items.Remove(this);

        if (isWeapon) TaskManager.instance.RemoveTask(armTask);
    }
    public void ResetItem()
    {
        //planet.items.Add(this);
        isPickedUp = false;
        reserver = null;
        transform.localScale = Vector3.one;
        transform.SetParent(null);
    }

    public override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position - new Vector3(0, itemHeight / 2), transform.position + new Vector3(0, itemHeight / 2));
    }
}
