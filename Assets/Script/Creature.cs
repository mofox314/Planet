using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public enum CreatureState
{
    Air,
    Idle,
    Walk,
    CutTree,
    MineStone,
    Build,
    Craft,
    Sleep,
    Research,
}
public enum ProfessionType
{
    None,
    Lumberjack,
    Miner,
    Mover,
}

[System.Serializable]
public class GameObjectList
{
    public List<GameObject> gameObjects = new List<GameObject>();
}
[System.Serializable]
public class ProfessionShowItemDictionary : SerializableDictionary<ProfessionType, GameObjectList> { }

public class Creature : MonoBehaviour
{
    public const int MaxHp = 100;
    private const int MaxJumpUpCells = 1;
    private const int MaxJumpDownCells = 2;
    private const int SafeFallCells = 4;
    private const int FallDamage = 10;
    private const float FallStep = 1f / 60f;

    public int hp { get; private set; } = MaxHp;
    public BaseUnit baseUnit;
    Planet _planet;
    private Planet planet
    {
        get
        {
            if (_planet == null)
                _planet = MouseManager.instance.planets[0];
            return _planet;
        }
        set { _planet = value; }
    }
    public Cell currentCell
    {
        get
        {
            if (planet == null) return null;
            return planet.PosToCell(transform.position);
        }
    }

    public CreatureState creatureState;
    public Animator animator;
    public float lastNormalizedTime;
    public PolarCoord polarCoord
    {
        get { return planet.PosToPolarCoord(transform.position); }
    }
    public Cell lastCurrentCell;
    public float currentAngle
    {
        get { return Vector2.SignedAngle(Vector2.right, transform.position - planet.transform.position); }
    }
    public Vector3 velocity;
    public float creatureHeight;

    public Task task;
    public bool isSettingTask = false;

    public float minIdleWalkInterval, maxIdleWalkInterval;
    private float idleWalkTimer, idleWalkInterval;
    public float idleWalkAngleOffset;

    public List<Cell> path = new List<Cell>();
    public float walkSpeed;
    public float moverSpeed;
    public float climbSpeed;
    //horizontal walk offset
    public float walkAngleOffset = 0f;

    public List<TaskType> priorityTaskTypes = new List<TaskType>();

    public float progressPerCutTree;
    public float lumberjackProgress;
    [HideInInspector] public Wood wood;
    public float progressPreMineStone;
    public float minerProgress;
    [HideInInspector] public Stone stone;
    private Vector2 punchStoneDirection;
    private Cell constructionStandCell;
    private Cell constructionTargetCell;
    private bool constructionFacesLeft;
    public float processPerCraft;
    [HideInInspector] public BillModule billModule;
    public float processPerBuildPlacedObject;
    [HideInInspector] public ResearchBench researchBench;
    public float processPerResearch;

    public Item reservedItem;
    public WarehouseModule reservedWarehouseModule;
    private sealed class HaulPlan
    {
        public Item item;
        public WarehouseModule source;
        public ItemType itemType;
        public float seconds;
    }
    public Transform itemPos;

    private Cell jumpTarget;
    private MathEx.JumpTrajectory pathJump;
    private float jumpTime;
    private int peakFallRow;
    private bool taskPendingLanding;

    public Transform groundEffectPos;
    public GameObject groundEffectPrefab;

    [Header("Profession")]
    public ProfessionType professionType = ProfessionType.None;
    public ProfessionShowItemDictionary professionTypeToGameobjects = new ProfessionShowItemDictionary();

    [Header("Sleep")]
    [Range(0, 1)] public float energy = 1;
    public float idleEnergyDecrease;
    public float walkEnergyDecrease;
    public float workEnergyDecrease;
    public float sleepEnergyIncrease;

    public float tiredThreshold;
    public float restedThreshold;
    public float wakeUpOffset;
    public RestPoint restPoint;

    public GameObject sleepTip;
    private Transform selectionFrame;
    private Vector3 selectionFramePosition;
    private Vector3 selectionFrameScale;

    public void Awake()
    {
        task = new Task(TaskType.None, new BaseUnit[0]);

        if (baseUnit.selectionRectangle != null)
        {
            selectionFrame = baseUnit.selectionRectangle.transform;
            selectionFramePosition = selectionFrame.localPosition;
            selectionFrameScale = selectionFrame.localScale;
        }
    }
    public void Start()
    {

        planet = MouseManager.instance.planets[0];
        lastCurrentCell = currentCell;
        //ChangeCreatureState(CreatureState.Idle);

        idleWalkInterval = UnityEngine.Random.Range(minIdleWalkInterval, maxIdleWalkInterval);
        idleWalkAngleOffset = UnityEngine.Random.Range(-planet.cellIntervalAngle / 2, planet.cellIntervalAngle / 2);

        ChangeCreatureState(CreatureState.Air);
        TaskManager.instance.RequestTaskSearch();
        //CancelTaskWithoutFindTask();
        TimeManager.instance.ChangeTimeScaleEvent.AddListener(OnTimeScaleChange);

        //AddForce(new Vector2(10, 10f));
    }
    public void Update()
    {
        //Debug.Log(planet.CellRadiusFromDistance(Vector2.Distance(transform.position, planet.transform.position)) + " " + currentCell.radiusIdx);
        //Debug.Log(currentCell.radiusIdx + " " + currentCell.angleIdx + " " + lastCurrentCell.radiusIdx + " " + lastCurrentCell.angleIdx);

        Vector2 dir = transform.position - planet.transform.position;
        dir = dir.normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90;
        transform.rotation = Quaternion.Euler(0, 0, angle);

        if (creatureState != CreatureState.Air && currentCell?.neighbourCellNodes[1].cell?.canStand != true)
        {
            CancelTaskWithoutFindTask();
            ChangeCreatureState(CreatureState.Air);
        }
        /*
        Cell belowCell = currentCell.neighbourCellNodes[1].cell;
        if ((belowCell != null && !belowCell.canStand) || currentCell.radiusIdx * planet.cellHeight - Vector2.Distance(transform.position, planet.transform.position) < 0) ChangeCreatureState(CreatureState.Air);
        */

        switch (creatureState)
        {
            case CreatureState.Air:
                if (jumpTarget != null)
                {
                    UpdatePathJump();
                    break;
                }
                UpdateFreeFall();
                break;

            case CreatureState.Idle:
                /*
                idleWalkTimer += TimeManager.deltaTime;
                if (idleWalkInterval > idleWalkTimer)
                {
                    walkAngleOffset = idleWalkAngleOffset;

                    idleWalkAngleOffset = UnityEngine.Random.Range(-planet.cellIntervalAngle / 2, planet.cellIntervalAngle / 2);
                    idleWalkInterval = UnityEngine.Random.Range(minIdleWalkInterval, maxIdleWalkInterval);
                    idleWalkTimer = 0;
                }
                */
                break;
            case CreatureState.Walk:
                //if creature is not at the last cell pr work horizontally, do not consider the angle offset
                foreach (var cell in path) if (cell.neighbourCellNodes[1].cell?.canStand != true)
                    {
                        ChangeCreatureState(CreatureState.Idle);
                        CancelTask();
                        break;
                    }
                if (path.Count > 0)
                {
                    //Debug.Log(currentCell.radiusIdx * planet.cellHeight + " " + Vector2.Distance(transform.position, planet.transform.position));
                    //x walk
                    //Debug.Log(path[0].angleIdx + " " + path[0].radiusIdx + " " + path[0].layerIdx);
                    //Debug.Log(lastCurrentCell.angleIdx + " " + lastCurrentCell.radiusIdx + " " + lastCurrentCell.layerIdx);
                    if (AreAnglesAdjacent(path[0], lastCurrentCell) && path[0].radiusIdx == lastCurrentCell.radiusIdx && path[0].layerIdx == lastCurrentCell.layerIdx)
                    //&& Math.Abs(planet.CellRadiusDistance(currentCell.radiusIdx) - Vector2.Distance(transform.position, planet.transform.position)) <= 0.01f)
                    {
                        //Debug.Log("x");
                        //Debug.Log(currentCell.radiusIdx * planet.cellHeight - Vector2.Distance(transform.position, planet.transform.position) + " " + 1 + " " + Time.time);
                        float step = walkSpeed / planet.CellRadiusDistance(currentCell.radiusIdx) * TimeManager.deltaTime * Mathf.Rad2Deg;
                        //float targetAngle = polarCoord.a * planet.cellIntervalAngle + idleWalkAngleOffset;
                        float targetAngle = path[0].angleIdx * planet.cellIntervalAngle;
                        if (path.Count == 1) targetAngle += walkAngleOffset;
                        float angleDiff = Mathf.DeltaAngle(targetAngle, currentAngle);
                        if (Mathf.Abs(angleDiff) <= step)
                        {
                            transform.RotateAround(planet.transform.position, Vector3.forward, -angleDiff);
                            lastCurrentCell = path[0];
                            path.RemoveAt(0);
                        }
                        else transform.RotateAround(planet.transform.position, Vector3.forward, step * -Mathf.Sign(angleDiff));
                    }
                    //y walk
                    else if (Mathf.Abs(path[0].radiusIdx - lastCurrentCell.radiusIdx) == 1 && path[0].angleIdx == lastCurrentCell.angleIdx && path[0].layerIdx == lastCurrentCell.layerIdx)
                    {
                        //Debug.Log("y");
                        float step = climbSpeed * TimeManager.deltaTime;
                        float distanceDiff = Vector2.Distance(path[0].position, planet.transform.position) - Vector2.Distance(transform.position, planet.transform.position);
                        //Debug.Log(distanceDiff + " " + step);
                        if (Mathf.Abs(distanceDiff) <= step)
                        {
                            if (path.Count > 1 && Mathf.Abs(path[0].radiusIdx - path[1].radiusIdx) == 1 && path[0].angleIdx == path[1].angleIdx && path[0].layerIdx == path[1].layerIdx)
                                transform.position += transform.up * step * Mathf.Sign(distanceDiff);
                            else transform.position += transform.up * distanceDiff;
                            lastCurrentCell = path[0];
                            path.RemoveAt(0);
                        }
                        else transform.position += transform.up * step * Mathf.Sign(distanceDiff);
                    }
                    else if (IsJumpStep(lastCurrentCell, path[0]))
                    {
                        if (!StartPathJump(lastCurrentCell, path[0])) CancelTask();
                        break;
                    }
                    else if (path[0].layerIdx == lastCurrentCell.layerIdx && path[0].radiusIdx == lastCurrentCell.radiusIdx && path[0].angleIdx == lastCurrentCell.angleIdx)
                    {
                        //Debug.Log("x");
                        //Debug.Log(currentCell.radiusIdx * planet.cellHeight - Vector2.Distance(transform.position, planet.transform.position) + " " + 1 + " " + Time.time);
                        float step = walkSpeed / planet.CellRadiusDistance(currentCell.radiusIdx) * TimeManager.deltaTime * Mathf.Rad2Deg;
                        //float targetAngle = polarCoord.a * planet.cellIntervalAngle + idleWalkAngleOffset;
                        float targetAngle = path[0].angleIdx * planet.cellIntervalAngle;
                        if (path.Count == 1) targetAngle += walkAngleOffset;
                        float angleDiff = Mathf.DeltaAngle(targetAngle, currentAngle);
                        if (Mathf.Abs(angleDiff) <= step)
                        {
                            transform.RotateAround(planet.transform.position, Vector3.forward, -angleDiff);
                            lastCurrentCell = path[0];
                            path.RemoveAt(0);
                        }
                        else transform.RotateAround(planet.transform.position, Vector3.forward, step * -Mathf.Sign(angleDiff));

                    }
                    else
                    {
                        Debug.Log("null");
                        CancelTask();
                    }
                }
                if (path.Count == 0)
                {

                    switch (task.taskType)
                    {
                        case TaskType.None:
                            ChangeCreatureState(CreatureState.Idle);
                            if (restPoint != null) StartSleep();
                            break;
                        case TaskType.CutTree:
                            ChangeCreatureState(CreatureState.CutTree);
                            break;
                        case TaskType.MineStone:
                            ChangeCreatureState(CreatureState.MineStone);
                            break;
                        case TaskType.Build:
                            StartConstruction();
                            break;
                        case TaskType.Demolish:
                            ChangeCreatureState(CreatureState.Build);
                            break;
                        case TaskType.Craft:
                            ChangeCreatureState(CreatureState.Craft);
                            break;
                        case TaskType.Research:
                            ChangeCreatureState(CreatureState.Research);
                            break;
                        case TaskType.MoveItem:
                            if (task.isHaul) ContinueHaul();
                            else
                            {
                                Item weapon = (Item)task.baseUnits[0];
                                ArmWeapon(weapon.itemType);
                                CancelTaskWithoutFindTask();
                                weapon.DestoryBaseUnit();
                            }
                            break;

                    }

                }
                break;

        }

        float ed = 0;
        switch (creatureState)
        {
            case CreatureState.Idle:
                ed = idleEnergyDecrease;
                break;
            case CreatureState.Walk:
                ed = walkEnergyDecrease;
                break;
            case CreatureState.CutTree:
            case CreatureState.MineStone:
            case CreatureState.Craft:
            case CreatureState.Build:
            case CreatureState.Research:
                ed = workEnergyDecrease;
                break;
            case CreatureState.Sleep:
                ed = sleepEnergyIncrease;
                if (restPoint != null) ed *= restPoint.energyRestoreBonus;
                break;
        }
        energy += ed * TimeManager.deltaTime;
        energy = Mathf.Clamp01(energy);
        RefreshBaseUnitInfoPanel();
        if (energy < tiredThreshold && task.taskType == TaskType.None && creatureState != CreatureState.Air && creatureState != CreatureState.Sleep && restPoint == null) GetClosestRestPoint();
        if (creatureState == CreatureState.Sleep && energy > restedThreshold + wakeUpOffset) EndSleep();
    }
    public void GetClosestRestPoint()
    {
        restPoint = null;
        float tempCost = float.MaxValue;
        List<Cell> tempPath = new List<Cell>();
        foreach (var rp in planet.restPoints)
        {
            if (rp.IsAvailable())
            {
                List<Cell> tempPath1 = FindMovementPath(currentCell, rp.building.currentCell);
                float tempCost1 = GetTravelSeconds(tempPath1);
                if (tempCost1 < tempCost)
                {
                    tempCost = tempCost1;
                    restPoint = rp;
                    tempPath = tempPath1;
                }
            }
        }
        if (restPoint != null)
        {
            SetPath(tempPath);
            restPoint.creatures.Add(this);
            walkAngleOffset = UnityEngine.Random.Range(-planet.cellIntervalAngle / 2, planet.cellIntervalAngle / 2);
        }
        else StartSleep();
    }
    public void StartSleep()
    {
        wakeUpOffset = UnityEngine.Random.Range(0, 1 - restedThreshold);
        ChangeCreatureState(CreatureState.Sleep);
        sleepTip.SetActive(true);
    }
    public void EndSleep()
    {
        ChangeCreatureState(CreatureState.Idle);
        sleepTip.SetActive(false);

        if (restPoint != null) restPoint.RemoveCreature(this);
        restPoint = null;
        TaskManager.instance.RequestTaskSearch();
    }
    public void RefreshBaseUnitInfoPanel()
    {
        if (MouseManager.instance.baseUnit == this) MouseManager.instance.baseUnitInfoPanel.SetBaseUnitInfoPanel(baseUnit);
    }
    public void LateUpdate()
    {
        isSettingTask = false;

        if (selectionFrame == null || !selectionFrame.gameObject.activeSelf) return;

        // Fall and left-facing animations scale the root. Keep the selection frame at its authored size and offset.
        Vector3 bodyScale = transform.localScale;
        if (Mathf.Approximately(bodyScale.x, 0f) || Mathf.Approximately(bodyScale.y, 0f) || Mathf.Approximately(bodyScale.z, 0f)) return;
        Vector3 inverseScale = new Vector3(1f / bodyScale.x, 1f / bodyScale.y, 1f / bodyScale.z);
        selectionFrame.localPosition = Vector3.Scale(selectionFramePosition, inverseScale);
        selectionFrame.localScale = Vector3.Scale(selectionFrameScale, inverseScale);
    }
    public void ChangeCreatureState(CreatureState cs)
    {
        if (cs == CreatureState.Air && creatureState != CreatureState.Air)
        {
            peakFallRow = GetFallRow(transform.position);
            if (task.taskType == TaskType.None) TaskManager.instance.RequestTaskSearch();
        }
        transform.localScale = Vector3.one;
        creatureState = cs;
        switch (cs)
        {
            case CreatureState.Idle:
                path.Clear();
                animator.Play("Idle", 0, 0f);
                //animator.Update(0f);
                break;
            case CreatureState.Walk:
                animator.Play("Walk", 0, 0f);
                //animator.Update(0f);
                break;
            case CreatureState.CutTree:
                animator.Play("PunchTree", 0, 0f);
                //animator.Update(0f);
                break;
            case CreatureState.MineStone:
                string dir = "";
                if (punchStoneDirection == Vector2.down) dir = "Down";
                else if (punchStoneDirection == Vector2.right) dir = "Right";
                else if (punchStoneDirection == Vector2.left) dir = "Left";
                if (punchStoneDirection == Vector2.left) transform.localScale = new Vector3(-1, 1, 1);
                animator.Play("PunchStone" + dir, 0, 0f);
                break;
            case CreatureState.Air:
                peakFallRow = Mathf.Max(peakFallRow, GetFallRow(transform.position));
                animator.Play("Fall", 0, 0f);
                break;
            case CreatureState.Build:
                string buildAnimation = "Build";
                if (task.taskType == TaskType.Build && constructionFacesLeft)
                {
                    transform.localScale = new Vector3(-1, 1, 1);
                    buildAnimation = "PunchStoneLeft";
                }
                animator.Play(buildAnimation, 0, 0f);
                break;
            case CreatureState.Craft:
                animator.Play("Craft", 0, 0f);
                break;
            case CreatureState.Research:
                animator.Play("Research", 0, 0f);
                break;
            case CreatureState.Sleep:
                animator.Play("Sleep", 0, 0f);
                break;
        }
    }
    public void CutTree()
    {
        wood.CutTree(progressPerCutTree);
    }
    public void MineStone()
    {
        if (creatureState == CreatureState.Build) BuildPlacedObject();
        else if (creatureState == CreatureState.MineStone && stone != null) stone.MineStone(progressPreMineStone);
    }
    public void Craft()
    {
        billModule.Craft(processPerCraft);
    }
    public void Research()
    {
        researchBench.Research(processPerResearch);
    }
    public void BuildPlacedObject()
    {
        if (creatureState != CreatureState.Build) return;
        if (task.taskType == TaskType.Build)
        {
            PlacedObject blueprint = (PlacedObject)task.baseUnits[0];
            if (blueprint.task == task && CanWorkFromConstructionCell(blueprint))
                blueprint.BuildPlacedObject(processPerBuildPlacedObject);
            else CancelTask();
        }
        else if (task.taskType == TaskType.Demolish)
            ((Demolishable)task.baseUnits[0]).DemolishHit(this);
    }
    private bool CanWorkFromConstructionCell(PlacedObject blueprint)
    {
        Cell stand = currentCell;
        return stand != null && stand == constructionStandCell && stand.building?.isBlock != true &&
            stand.neighbourCellNodes[1].cell?.canStand == true && constructionTargetCell?.placedObject == blueprint;
    }
    private void StartConstruction()
    {
        PlacedObject blueprint = (PlacedObject)task.baseUnits[0];
        if (blueprint.task != task || !CanWorkFromConstructionCell(blueprint))
        {
            CancelTask();
            return;
        }

        float stanceAngle = constructionStandCell.angleIdx * planet.cellIntervalAngle + walkAngleOffset;
        transform.RotateAround(planet.transform.position, Vector3.forward, Mathf.DeltaAngle(currentAngle, stanceAngle));
        ChangeCreatureState(CreatureState.Build);
    }
    private bool AreAnglesAdjacent(Cell a, Cell b)
    {
        int difference = Mathf.Abs(a.angleIdx - b.angleIdx);
        return difference == 1 || difference == planet.circleCellNumber - 1;
    }
    private bool IsJumpStep(Cell from, Cell to)
    {
        return from.layerIdx != to.layerIdx ||
            (from.radiusIdx != to.radiusIdx && from.angleIdx != to.angleIdx);
    }
    private static bool IsJumpHeightAllowed(Cell from, Cell to)
    {
        int height = to.radiusIdx - from.radiusIdx;
        return height >= -MaxJumpDownCells && height <= MaxJumpUpCells;
    }
    private bool CanLandOn(Cell cell)
    {
        return cell.neighbourCellNodes[1].cell?.canStand == true && cell.building?.isBlock != true;
    }
    private Vector3 GetStandingPosition(Cell cell)
    {
        Cell ground = cell.neighbourCellNodes[1].cell;
        Vector3 up = cell.rotation * Vector3.up;
        float radius = planet.CellRadiusDistance(ground.radiusIdx) + planet.CellHeight(ground.radiusIdx) * 0.5f + creatureHeight;
        Vector3 position = planet.transform.position + up * radius;
        position.z = cell.position.z;
        return position;
    }
    private bool IsJumpPositionClear(Vector3 position)
    {
        Vector2 up = ((Vector2)(position - planet.transform.position)).normalized;
        Vector3 feet = position - (Vector3)(up * (creatureHeight - 0.03f));
        return planet.PosToCell(position)?.building?.isBlock != true &&
            planet.PosToCell(feet)?.building?.isBlock != true;
    }
    private bool IsJumpSegmentClear(MathEx.JumpTrajectory trajectory, float from, float to)
    {
        float maxSpeed = Mathf.Max(trajectory.VelocityAt(from).magnitude, trajectory.VelocityAt(to).magnitude);
        float samplesByDistance = maxSpeed * trajectory.duration / (planet.cellHeight * 0.2f);
        int samples = Mathf.Max(1, Mathf.CeilToInt((to - from) * Mathf.Max(24f, samplesByDistance)));
        for (int i = 1; i <= samples; i++)
        {
            if (!IsJumpPositionClear(trajectory.PositionAt(Mathf.Lerp(from, to, (float)i / samples)))) return false;
        }
        return true;
    }
    private bool TryPlanJump(Vector3 start, Cell target, out MathEx.JumpTrajectory trajectory)
    {
        trajectory = default;
        if (!CanLandOn(target)) return false;

        Vector3 end = GetStandingPosition(target);
        if (planet.PosToCell(end) != target) return false;

        Vector2 up = ((Vector2)(start - planet.transform.position)).normalized +
            ((Vector2)(end - planet.transform.position)).normalized;
        up.Normalize();
        float rise = Mathf.Abs(Vector2.Dot(end - start, up));
        float height = Mathf.Max(0.28f, rise * 0.5f + 0.08f);
        float heightStep = planet.cellHeight * 0.2f;
        for (int attempt = 0; attempt < 5; attempt++)
        {
            trajectory = new MathEx.JumpTrajectory(start, end, up, height + attempt * heightStep, planet.gravity);
            int highest = Mathf.Max(GetFallRow(start), GetFallRow(trajectory.PositionAt(trajectory.apex)));
            if (hp <= GetLandingDamage(highest, target)) return false;
            if (IsJumpSegmentClear(trajectory, 0f, 1f)) return true;
        }
        return false;
    }
    private IEnumerable<Cell> GetMovementNeighbours(Cell from)
    {
        foreach (Cell neighbor in from.GetNeighbours()) yield return neighbor;
        if (!CanLandOn(from)) yield break;

        for (int i = 2; i < from.neighbourCellNodes.Length; i++)
        {
            Cell side = from.neighbourCellNodes[i].cell;
            if (side == null || CanLandOn(side)) continue;
            for (Cell below = side; below != null && IsJumpHeightAllowed(from, below) && below.building?.isBlock != true;
                below = below.neighbourCellNodes[1].cell)
            {
                if (!CanLandOn(below)) continue;
                if (from.radiusIdx - below.radiusIdx > 1) yield return below;
                break;
            }
        }
    }
    private List<Cell> FindMovementPath(Cell start, Cell target)
    {
        return target == null ? null : FindFastestPath(start, new[] { target });
    }
    private List<Cell> FindFastestPath(Cell start, ICollection<Cell> targets)
    {
        return planet.FindPathToClosest(start, targets, GetMovementNeighbours, GetMovementStepSeconds);
    }
    private float GetMovementStepSeconds(Cell from, Cell to)
    {
        if (IsJumpStep(from, to))
        {
            if (IsJumpHeightAllowed(from, to) && CanLandOn(from) &&
                TryPlanJump(GetStandingPosition(from), to, out MathEx.JumpTrajectory jump))
                return jump.duration;
            return float.PositiveInfinity;
        }

        float fromRadius = planet.CellRadiusDistance(from.radiusIdx);
        if (from.radiusIdx != to.radiusIdx)
            return Mathf.Abs(planet.CellRadiusDistance(to.radiusIdx) - fromRadius) / climbSpeed;

        return planet.cellIntervalAngle * Mathf.Deg2Rad * fromRadius / walkSpeed;
    }
    private bool StartPathJump(Cell from, Cell target)
    {
        if (!IsJumpHeightAllowed(from, target)) return false;

        if (!TryPlanJump(transform.position, target, out pathJump))
        {
            if (!CanLandOn(from)) return false;
            Vector3 takeoff = GetStandingPosition(from);
            if (!TryPlanJump(takeoff, target, out pathJump)) return false;
            transform.position = takeoff;
        }

        jumpTarget = target;
        jumpTime = 0f;
        velocity = pathJump.VelocityAt(0f);
        ChangeCreatureState(CreatureState.Air);
        return true;
    }

    private int GetFallRow(Vector3 position)
    {
        return planet.CellRadiusFromDistance(Vector2.Distance(position, planet.transform.position));
    }

    private static int GetLandingDamage(int highestRow, Cell landing)
    {
        return highestRow - landing.radiusIdx > SafeFallCells ? FallDamage : 0;
    }

    private bool AdvanceFall(ref Vector3 position, ref Vector3 speed, float elapsed, out Cell landing)
    {
        Vector2 center = planet.transform.position;
        Vector2 direction = ((Vector2)position - center).normalized;
        speed -= (Vector3)direction * (planet.gravity * elapsed);
        speed.z = 0f;
        Vector3 next = position + speed * elapsed;
        landing = null;
        float fromRadius = Vector2.Distance(position, center);
        float toRadius = Vector2.Distance(next, center);
        if (toRadius <= fromRadius && Vector2.Dot(speed, direction) < 0f)
        {
            int layer = Mathf.RoundToInt(position.z);
            int top = Mathf.Min(planet.outerRadius - 1, planet.CellRadiusFromDistance(fromRadius));
            int bottom = Mathf.Max(planet.innerRadius, planet.CellRadiusFromDistance(toRadius) - 2);
            for (int row = top; layer >= 0 && layer < planet.LayerCount && row >= bottom; row--)
            {
                float contactRadius = planet.CellRadiusDistance(row) + planet.CellHeight(row) * 0.5f + creatureHeight;
                if (contactRadius > fromRadius + 0.06f || contactRadius < toRadius) continue;

                float fraction = Mathf.InverseLerp(fromRadius, toRadius, contactRadius);
                Vector2 contactDir = ((Vector2)Vector3.Lerp(position, next, fraction) - center).normalized;
                float angle = Mathf.Repeat(Mathf.Atan2(contactDir.y, contactDir.x) * Mathf.Rad2Deg + planet.cellIntervalAngle * 0.5f, 360f);
                int column = (int)(angle / planet.cellIntervalAngle) % planet.circleCellNumber;
                if (row + 1 >= planet.outerRadius) continue;
                Cell candidate = planet.grid[row + 1, column, layer];
                if (candidate == null || !CanLandOn(candidate)) continue;

                Vector2 contact = center + contactDir * contactRadius;
                position = new Vector3(contact.x, contact.y, layer);
                landing = candidate;
                return true;
            }
        }

        position = next;
        return false;
    }

    private void UpdateFreeFall()
    {
        float remainingTime = TimeManager.deltaTime;
        Vector3 position = transform.position;
        while (remainingTime > 0f)
        {
            float elapsed = Mathf.Min(remainingTime, FallStep);
            if (AdvanceFall(ref position, ref velocity, elapsed, out Cell landing))
            {
                transform.position = position;
                FinishLanding(landing);
                return;
            }
            peakFallRow = Mathf.Max(peakFallRow, GetFallRow(position));
            remainingTime -= elapsed;
        }
        transform.position = position;
    }

    private bool TryPredictLanding(out Cell landing, out float seconds)
    {
        if (jumpTarget != null && CanLandOn(jumpTarget))
        {
            landing = jumpTarget;
            seconds = Mathf.Max(0f, pathJump.duration - jumpTime);
            return true;
        }

        Vector3 position = transform.position;
        Vector3 speed = velocity;
        for (int step = 1; step <= 720; step++)
        {
            if (AdvanceFall(ref position, ref speed, FallStep, out landing))
            {
                seconds = step * FallStep;
                return true;
            }
            if (GetFallRow(position) < planet.innerRadius) break;
        }
        landing = null;
        seconds = 0f;
        return false;
    }
    private void UpdatePathJump()
    {
        float elapsed = Mathf.Min(jumpTime + TimeManager.deltaTime, pathJump.duration);
        float progress = elapsed / pathJump.duration;
        if (!CanLandOn(jumpTarget) || !IsJumpSegmentClear(pathJump, jumpTime / pathJump.duration, progress))
        {
            jumpTarget = null;
            CancelTaskWithoutFindTask();
            ChangeCreatureState(CreatureState.Air);
            return;
        }

        Vector3 next = pathJump.PositionAt(progress);
        if (transform.position.z != next.z)
            baseUnit.ChangeLayer(gameObject, LayerMask.NameToLayer(Mathf.RoundToInt(next.z).ToString()));
        transform.position = next;
        velocity = pathJump.VelocityAt(progress);
        peakFallRow = Mathf.Max(peakFallRow, GetFallRow(next));
        if (jumpTime < pathJump.duration * pathJump.apex && progress >= pathJump.apex)
            peakFallRow = Mathf.Max(peakFallRow, GetFallRow(pathJump.PositionAt(pathJump.apex)));
        jumpTime = elapsed;
        if (elapsed < pathJump.duration) return;

        Cell landed = jumpTarget;
        jumpTarget = null;
        FinishLanding(landed);
    }

    private void FinishLanding(Cell landed)
    {
        lastCurrentCell = landed;
        velocity = Vector3.zero;
        transform.rotation = landed.rotation;
        hp = Mathf.Max(0, hp - GetLandingDamage(peakFallRow, landed));
        if (hp == 0)
        {
            CancelTaskWithoutFindTask();
            TaskManager.instance.creatures.Remove(this);
            TaskManager.instance.RequestTaskSearch();
            TimeManager.instance.ChangeTimeScaleEvent.RemoveListener(OnTimeScaleChange);
            QtreeManager.instance.baseUnits.Remove(baseUnit);
            baseUnit.DestoryBaseUnit();
            return;
        }

        GameObject groundEffect = Instantiate(groundEffectPrefab, groundEffectPos.position, transform.rotation);
        groundEffect.transform.GetChild(0).gameObject.layer = gameObject.layer;

        if (taskPendingLanding && TaskManager.instance.tasks.Contains(task))
        {
            taskPendingLanding = false;
            ChangeCreatureState(CreatureState.Idle);
            BeginTaskMovement();
        }
        else if (path.Count > 0 && path[0] == landed)
        {
            if (path.Count > 1 || Mathf.Approximately(walkAngleOffset, 0f)) path.RemoveAt(0);
            ChangeCreatureState(CreatureState.Walk);
        }
        else
        {
            ChangeCreatureState(CreatureState.Idle);
            CancelTask();
        }
    }
    public void PickUpItem(Item it)
    {
        it.transform.SetParent(transform);
        it.transform.position = itemPos.position;
        it.gameObject.SetActive(true);
        it.PickUp();

    }
    public void SetTargetCell(Cell tc)
    {
        List<Cell> temp = FindMovementPath(planet.PosToCell(transform.position), tc);
        if (temp == null) CancelTaskWithoutFindTask();
        else SetPath(temp);
    }
    public void SetPath(List<Cell> p)
    {
        if (p == null || p.Count == 0) return;

        path = p;
        lastCurrentCell = path[0];
        if (path.Count > 1 && AreAnglesAdjacent(path[0], path[1]) &&
            path[0].radiusIdx == path[1].radiusIdx && path[0].layerIdx == path[1].layerIdx)
            path.RemoveAt(0);

        ChangeCreatureState(CreatureState.Walk);
    }
    private void SetTask(Task t, float c, HaulPlan haulPlan)
    {
        if (t.taskType == TaskType.None)
        {
            //ChangeCreatureState(CreatureState.Idle);
            return;
        }
        //Debug.Log(Time.tim;
        Debug.Log(t.taskType + " " + gameObject.name + " " + Time.time);
        if (task != t && TaskManager.instance.taskToCreatureTaskNodes.TryGetValue(task, out List<CreatureTaskNode> previousAssignments))
            previousAssignments.RemoveAll(node => node.creature == this);
        isSettingTask = true;
        task = t;
        if (!IsSharedTask(t)) TaskManager.instance.taskToCreatureTaskNodes[t].Clear();
        TaskManager.instance.taskToCreatureTaskNodes[t].Add(new CreatureTaskNode(this, c));
        if (haulPlan != null)
        {
            reservedWarehouseModule = haulPlan.source;
            reservedItem = haulPlan.source != null ? haulPlan.source.ReserveItem(haulPlan.itemType) : haulPlan.item;
            reservedItem.reserver = this;
        }
        taskPendingLanding = creatureState == CreatureState.Air;
        if (!taskPendingLanding) BeginTaskMovement();
    }

    private void BeginTaskMovement()
    {
        walkAngleOffset = 0;
        //Debug.Log("SetTask" + " " + task.taskType + " " + Time.time);
        switch (task.taskType)
        {
            case TaskType.CutTree:
                SetTargetCell(task.baseUnits[0].currentCell);
                wood = task.baseUnits[0].GetComponent<Wood>();
                break;
            case TaskType.MineStone:
                if (punchStoneDirection == Vector2.right)
                {
                    walkAngleOffset = -0.3f;
                    SetTargetCell(task.baseUnits[0].currentCell.neighbourCellNodes[2].cell);
                }
                else if (punchStoneDirection == Vector2.left)
                {
                    walkAngleOffset = 0.3f;
                    SetTargetCell(task.baseUnits[0].currentCell.neighbourCellNodes[3].cell);
                }
                else
                {
                    walkAngleOffset = 0;
                    SetTargetCell(task.baseUnits[0].currentCell.neighbourCellNodes[0].cell);
                }

                stone = task.baseUnits[0].GetComponent<Stone>();
                break;
            case TaskType.Craft:
                SetTargetCell(task.baseUnits[0].currentCell);
                billModule = task.baseUnits[0].GetComponent<BillModule>();
                break;
            case TaskType.Research:
                SetTargetCell(task.baseUnits[0].currentCell);
                researchBench = task.baseUnits[0].GetComponent<ResearchBench>();
                break;
            case TaskType.MoveItem:
                SetTargetCell(task.isHaul ? reservedItem?.currentCell : task.baseUnits[0].currentCell);
                break;
            case TaskType.Build:
                PlacedObject blueprint = (PlacedObject)task.baseUnits[0];
                List<Cell> constructionPath = blueprint.FindConstructionPath(currentCell, out constructionTargetCell, FindFastestPath);
                if (constructionPath == null)
                {
                    CancelTaskWithoutFindTask();
                    return;
                }
                constructionStandCell = constructionPath[constructionPath.Count - 1];
                float standAngle = constructionStandCell.angleIdx * planet.cellIntervalAngle;
                if (constructionStandCell == constructionTargetCell)
                {
                    float approachAngle = constructionPath.Count > 1
                        ? constructionPath[constructionPath.Count - 2].angleIdx * planet.cellIntervalAngle
                        : currentAngle;
                    float edge = Mathf.DeltaAngle(standAngle, approachAngle) >= 0f ? 1f : -1f;
                    constructionFacesLeft = edge < 0f;
                    walkAngleOffset = edge * planet.cellIntervalAngle * 0.25f;
                }
                else
                {
                    float targetAngle = constructionTargetCell.angleIdx * planet.cellIntervalAngle;
                    float turn = Mathf.DeltaAngle(standAngle, targetAngle);
                    constructionFacesLeft = turn > 0f;
                    walkAngleOffset = Mathf.Sign(turn) * planet.cellIntervalAngle * 0.4f;
                }
                SetPath(constructionPath);
                break;
            case TaskType.Demolish:
                List<Cell> demolishPath = ((Demolishable)task.baseUnits[0]).FindDemolishPath(currentCell, FindFastestPath);
                if (demolishPath == null)
                {
                    CancelTaskWithoutFindTask();
                    return;
                }
                SetPath(demolishPath);
                break;
        }
        /*
        string temp = "";
        foreach (var cell in path) temp += cell.radiusIdx + " " + cell.angleIdx + " " + cell.layerIdx + " | ";
        Debug.Log(temp);
        */
    }
    public void FindTask()
    {
        if (hp == 0 || !isActiveAndEnabled) return;
        if (task.taskType != TaskType.None && !isSettingTask) return;
        if (creatureState == CreatureState.Sleep || restPoint != null) return;

        Cell routeStart = currentCell;
        float landingSeconds = 0f;
        if (creatureState == CreatureState.Air)
        {
            if (!TryPredictLanding(out routeStart, out landingSeconds)) return;
        }
        else if (routeStart?.neighbourCellNodes[1].cell?.canStand != true)
        {
            CancelTaskWithoutFindTask();
            ChangeCreatureState(CreatureState.Air);
            return;
        }

        //Debug.Log("FindingTask" + " " + Time.time);
        isSettingTask = false;
        //UnbindReservedItem();
        //float tempDis = float.MaxValue;
        Task tempTask = new Task(TaskType.None, new BaseUnit[0]);
        float tempCost = float.MaxValue;
        HaulPlan bestHaul = null;
        Creature tempCreature = null;
        Vector2 bestPunchDirection = Vector2.zero;

        foreach (Task t in TaskManager.instance.tasks)
        {
            if (t == task || t.baseUnits.Length == 0 || t.baseUnits[0] == null) continue;
            List<CreatureTaskNode> assigned = TaskManager.instance.taskToCreatureTaskNodes[t];
            CreatureTaskNode incumbent = !IsSharedTask(t) && assigned.Count > 0 ? assigned[0] : null;
            if (incumbent != null && !incumbent.creature.isSettingTask) continue;
            if (t.taskType == TaskType.MoveItem && t.baseUnits[0] is Item && professionType != ProfessionType.None) continue;

            Vector2 tempPunchStoneDirection = Vector2.zero;
            HaulPlan haul = null;
            List<Cell> tempPath = null;
            //Debug.Log(t.taskType + " " + t.baseUnits[0].transform.position);
            switch (t.taskType)
            {
                case TaskType.MoveItem when t.isHaul:
                    haul = FindHaulPlan(t, routeStart, assigned);
                    break;
                case TaskType.Build:
                    tempPath = ((PlacedObject)t.baseUnits[0]).FindConstructionPath(routeStart, out _, FindFastestPath);
                    break;
                case TaskType.Demolish:
                    tempPath = ((Demolishable)t.baseUnits[0]).FindDemolishPath(routeStart, FindFastestPath);
                    break;
                case TaskType.MineStone:
                    tempPath = FindMovementPath(routeStart, t.baseUnits[0].currentCell.neighbourCellNodes[0].cell);
                    tempPunchStoneDirection = Vector2.down;
                    List<Cell> tempPath1 = FindMovementPath(routeStart, t.baseUnits[0].currentCell.neighbourCellNodes[2].cell);
                    if (GetTravelSeconds(tempPath1) < GetTravelSeconds(tempPath))
                    {
                        tempPath = new List<Cell>(tempPath1);
                        tempPunchStoneDirection = Vector2.right;
                    }
                    tempPath1 = FindMovementPath(routeStart, t.baseUnits[0].currentCell.neighbourCellNodes[3].cell);
                    if (GetTravelSeconds(tempPath1) < GetTravelSeconds(tempPath))
                    {
                        tempPath = new List<Cell>(tempPath1);
                        tempPunchStoneDirection = Vector2.left;
                    }
                    break;
                default:
                    tempPath = FindMovementPath(routeStart, t.baseUnits[0].currentCell);
                    break;
            }
            float cost = (haul != null ? haul.seconds : GetTravelSeconds(tempPath)) + landingSeconds;
            //Debug.Log(cost + " " + Time.time);
            if (cost >= tempCost || cost == float.MaxValue) continue;

            if (incumbent != null && cost >= incumbent.cost) continue;
            tempCost = cost;
            tempTask = t;
            tempCreature = incumbent?.creature;
            bestHaul = haul;
            bestPunchDirection = tempPunchStoneDirection;
        }
        if (tempTask.taskType == TaskType.None) return;
        if (tempCreature != null) tempCreature.CancelTaskWithoutFindTask();
        UnbindReservedItem();
        punchStoneDirection = bestPunchDirection;
        SetTask(tempTask, tempCost, bestHaul);
    }

    private bool IsSharedTask(Task candidate)
    {
        return candidate.isHaul || (candidate.taskType != TaskType.MoveItem && TaskManager.instance.sharedTaskTypes.Contains(candidate.taskType));
    }

    private HaulPlan FindHaulPlan(Task candidate, Cell start, List<CreatureTaskNode> assigned)
    {
        BaseUnit destination = candidate.baseUnits[0];
        PlacedObject blueprint = destination as PlacedObject;
        WarehouseModule warehouse = destination.GetComponent<WarehouseModule>();
        BillModule bill = warehouse != null ? warehouse.GetComponent<BillModule>() : null;
        Dictionary<ItemType, int> incoming = new Dictionary<ItemType, int>();
        int incomingCount = 0;
        foreach (CreatureTaskNode assignment in assigned)
        {
            Item incomingItem = assignment.creature.reservedItem;
            if (incomingItem == null || assignment.creature == this) continue;
            incoming.TryGetValue(incomingItem.itemType, out int count);
            incoming[incomingItem.itemType] = count + 1;
            incomingCount++;
        }
        if (warehouse != null && warehouse.storage + incomingCount >= warehouse.capacity) return null;

        HaulPlan best = null;
        Dictionary<Cell, float> costBySource = new Dictionary<Cell, float>();
        foreach (Item item in planet.items)
        {
            if (item.reserver == null && !item.isInAir && !item.isPickedUp)
                Consider(item.itemType, item.currentCell, item, null);
        }
        if (blueprint != null || bill != null)
        {
            foreach (WarehouseModule source in planet.warehouseModules)
            {
                if (source == warehouse || source.GetComponent<BillModule>() != null) continue;
                foreach (var material in source.itemTypeToNumber)
                {
                    if (material.Value > 0) Consider(material.Key, source.baseUnit.currentCell, null, source);
                }
            }
        }
        return best;

        void Consider(ItemType itemType, Cell pickup, Item item, WarehouseModule source)
        {
            incoming.TryGetValue(itemType, out int reservedCount);
            if (pickup == null || GetHaulDemand(blueprint, warehouse, bill, itemType) <= reservedCount) return;

            if (!costBySource.TryGetValue(pickup, out float seconds))
            {
                seconds = GetTravelSeconds(FindMovementPath(start, pickup));
                if (!float.IsInfinity(seconds)) seconds += GetTravelSeconds(FindDeliveryPath(blueprint, destination, pickup));
                costBySource.Add(pickup, seconds);
            }
            if (float.IsInfinity(seconds) || (best != null && seconds >= best.seconds)) return;
            best = new HaulPlan { item = item, source = source, itemType = itemType, seconds = seconds };
        }
    }

    private int GetHaulDemand(PlacedObject blueprint, WarehouseModule warehouse, BillModule bill, ItemType itemType)
    {
        if (blueprint != null) return blueprint.GetMissingMaterialCount(itemType);
        if (warehouse == null || warehouse.IsFull()) return 0;
        if (bill != null) return bill.missingItems.TryGetValue(itemType, out int count) ? count : 0;
        bool accepts = warehouse.isAllItemTypesNeeded
            ? !PoolManager.instance.weaponItemTypes.Contains(itemType)
            : warehouse.neededItemTypes.Contains(itemType);
        return accepts ? warehouse.capacity - warehouse.storage : 0;
    }

    private List<Cell> FindDeliveryPath(PlacedObject blueprint, BaseUnit destination, Cell from)
    {
        return blueprint != null
            ? blueprint.FindConstructionPath(from, out _, FindFastestPath)
            : FindMovementPath(from, destination.currentCell);
    }

    private void ContinueHaul()
    {
        Item item = reservedItem;
        BaseUnit destination = task.baseUnits[0];
        PlacedObject blueprint = destination as PlacedObject;
        WarehouseModule warehouse = destination.GetComponent<WarehouseModule>();
        BillModule bill = warehouse != null ? warehouse.GetComponent<BillModule>() : null;
        if (item == null || GetHaulDemand(blueprint, warehouse, bill, item.itemType) <= 0)
        {
            CancelTaskWithoutFindTask();
            return;
        }

        if (!item.isPickedUp)
        {
            if (reservedWarehouseModule == null && item.isInAir)
            {
                CancelTaskWithoutFindTask();
                return;
            }
            if (item.currentCell != currentCell)
            {
                SetTargetCell(item.currentCell);
                return;
            }
            List<Cell> deliveryPath = FindDeliveryPath(blueprint, destination, currentCell);
            if (deliveryPath == null)
            {
                CancelTaskWithoutFindTask();
                return;
            }
            PickUpItem(item);
            if (reservedWarehouseModule != null)
            {
                reservedWarehouseModule.RemoveItem(item.itemType);
                reservedWarehouseModule = null;
            }
            SetPath(deliveryPath);
            return;
        }

        reservedItem = null;
        item.reserver = null;
        if (blueprint != null) blueprint.AddItem(item);
        else
        {
            ItemType itemType = item.itemType;
            item.DestoryBaseUnit();
            warehouse.AddItem(itemType);
        }
        CancelTaskWithoutFindTask();
    }

    private float GetTravelSeconds(List<Cell> route)
    {
        if (route == null || route.Count == 0) return float.PositiveInfinity;
        float seconds = 0f;
        for (int i = 1; i < route.Count; i++)
            seconds += GetMovementStepSeconds(route[i - 1], route[i]);
        return seconds;
    }
    public void CancelTask()
    {
        CancelTaskWithoutFindTask();
        TaskManager.instance.RequestTaskSearch();
    }
    public void CancelTaskWithoutFindTask()
    {
        if (task.taskType != TaskType.None) TaskManager.instance.RequestTaskSearch();
        isSettingTask = false;
        UnbindReservedItem();
        if (task.taskType != TaskType.None) Debug.Log("Cancel" + " " + task.taskType + " " + Time.time);
        if (task.taskType != TaskType.None && TaskManager.instance.taskToCreatureTaskNodes.Keys.Contains(task)) for (int i = 0; i < TaskManager.instance.taskToCreatureTaskNodes[task].Count; i++) if (TaskManager.instance.taskToCreatureTaskNodes[task][i].creature == this) TaskManager.instance.taskToCreatureTaskNodes[task].RemoveAt(i);
        task = new Task(TaskType.None, new BaseUnit[0]);
        taskPendingLanding = false;
        if (creatureState == CreatureState.Air) path.Clear();
        else ChangeCreatureState(CreatureState.Idle);

    }
    public void UnbindReservedItem()
    {
        if (reservedItem == null) return;
        Item item = reservedItem;
        WarehouseModule warehouse = reservedWarehouseModule;
        reservedItem = null;
        reservedWarehouseModule = null;
        TaskManager.instance.RequestTaskSearch();

        if (warehouse != null)
        {
            warehouse.itemTypeToNumber.TryGetValue(item.itemType, out int count);
            warehouse.itemTypeToNumber[item.itemType] = count + 1;
            item.reserver = null;
            item.DestoryBaseUnit();
        }
        else
        {
            bool dropItem = item.isPickedUp && item.gameObject.activeInHierarchy;
            item.ResetItem();
            Cell dropCell = currentCell ?? lastCurrentCell;
            if (dropItem && dropCell != null) item.PlaceInCell(dropCell);
        }
    }
    public void ArmWeapon(ItemType itemType)
    {
        switch (itemType)
        {
            case ItemType.Axe:
                ChangeProfession(ProfessionType.Lumberjack);
                break;
            case ItemType.Pickaxe:
                ChangeProfession(ProfessionType.Miner);
                break;
            case ItemType.Shoe:
                ChangeProfession(ProfessionType.Mover);
                break;
        }
    }
    public void ChangeProfession(ProfessionType pt)
    {
        foreach (var gameObject in professionTypeToGameobjects[professionType].gameObjects) gameObject.SetActive(false);
        professionType = pt;
        foreach (var gameObject in professionTypeToGameobjects[professionType].gameObjects) gameObject.SetActive(true);

        switch (professionType)
        {
            case ProfessionType.Lumberjack:
                progressPerCutTree = lumberjackProgress;
                break;
            case ProfessionType.Miner:
                progressPreMineStone = minerProgress;
                break;
            case ProfessionType.Mover:
                walkSpeed = moverSpeed;
                break;
        }

    }
    public void OnTimeScaleChange(float ts)
    {
        animator.speed = ts;
    }

    //physics
    public void AddForce(Vector2 force)
    {
        ChangeCreatureState(CreatureState.Air);
        velocity += (Vector3)force;
    }
    public void AddForce(Vector3 force)
    {
        ChangeCreatureState(CreatureState.Air);
        velocity += force;
    }

    public void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position, transform.position - new Vector3(0, creatureHeight));
    }
}
