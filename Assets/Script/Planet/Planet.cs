using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public struct PolarCoord
{
    public float r;
    public float a;
    public float l;
    public PolarCoord(float r, float a, float l)
    {
        this.r = r;
        this.a = a;
        this.l = l;
    }
}


public class Planet : MonoBehaviour
{
    private static readonly Vector2 LayerTerrainNoiseShift = new Vector2(0.15f, -0.10f);
    private const int TerrainArcSegments = 4;
    private readonly Dictionary<(Sprite, int), (Sprite sprite, Vector2 scale)> terrainSprites =
        new Dictionary<(Sprite, int), (Sprite sprite, Vector2 scale)>();

    public Cell[,,] grid; //[radius,angle,layer]
    public int LayerCount { get; private set; } = 1;

    public Cell cellPrefab;
    public int innerRadius, outerRadius, surfaceRadius;
    public float cellHeight, cellIntervalAngle;
    [SerializeField, Min(0f)] private float terrainSeamOverlap = 0.002f;
    private float surfaceCellCenter;
    private float radialHalfWidth;
    private float radialGrowth;
    private float logRadialGrowth;

    [Header("Territory")]
    public float noiseScale;
    public float noiseAmplitude;
    public float minSurfaceNoiseThreshold;
    public float maxSurfaceNoiseThreshold;
    public int maxHeight;
    public int maxDepth;


    public List<Item> items = new List<Item>();
    public List<WarehouseModule> warehouseModules = new List<WarehouseModule>();

    public List<RestPoint> restPoints = new List<RestPoint>();

    public float gravity;

    public Building woodBuildingPrefab;
    public float woodPossibility;
    public Building stoneBuildingPrefab;
    public float mineralThreshold;
    public float xMineralNoiseScale;
    public float yMineralNoiseScale;

    public UnityEvent<ItemType> ItemHitGroundEvent = new UnityEvent<ItemType>();

    [Header("Mountain")]
    public int mountainNumber;
    public int minMountainHeight;
    public int maxMountainHeight;
    public float risePossibility;
    public int maxRiseHeight;
    //public float riseParameterCorrection;

    [SerializeField] private bool generateSecondLayer;
    [SerializeField] private GameObject changeLayerButton;
    public int currentLayer = 0;
    public List<GameObject> frontGameObjects = new List<GameObject>();
    public List<Transform> layers = new List<Transform>();
    public Camera frontCamera;
    public Camera backCamera;
    public GameObject layerMask;

    public WaterModule waterModule;

    public Sun sun;
    public StarfieldBackground starfieldBackground;
    public PlanetCore planetCore;

    public int seed;

    public int circleCellNumber
    {
        get { return Mathf.RoundToInt(360f / cellIntervalAngle); }
    }

    private void Awake()
    {
        surfaceCellCenter = (surfaceRadius + 1f) * cellHeight;
        radialHalfWidth = Mathf.Sin(cellIntervalAngle * Mathf.Deg2Rad * 0.5f);
        // Each outer edge is also the next cell's inner edge.
        radialGrowth = (1f + radialHalfWidth) / (1f - radialHalfWidth);
        logRadialGrowth = Mathf.Log(radialGrowth);

        LayerCount = generateSecondLayer ? 2 : 1;
        grid = new Cell[2000, 2000, LayerCount];
        if (LayerCount == 1) currentLayer = 0;
        if (changeLayerButton != null) changeLayerButton.SetActive(LayerCount > 1);
    }
    // Start is called before the first frame update
    void Start()
    {
        //for (int i = 0; i < 200; i++) for (int j = 0; j < 2000; j++) grid[i, j] = new Cell();
        GenerateMap();
    }

    // Update is called once per frame
    void Update()
    {
    }
    public float CellScale(int row)
    {
        return Mathf.Pow(radialGrowth, row - surfaceRadius);
    }
    public float CellRadiusDistance(int i)
    {
        return surfaceCellCenter * CellScale(i);
    }
    public float CellHeight(int i)
    {
        return 2f * radialHalfWidth * CellRadiusDistance(i);
    }

    public (Sprite sprite, Vector2 scale) GetTerrainSprite(Sprite source, int row)
    {
        if (terrainSprites.TryGetValue((source, row), out var cached)) return cached;

        float centerRadius = CellRadiusDistance(row);
        float height = CellHeight(row);
        float innerRadius = centerRadius - height * 0.5f;
        float outerRadius = centerRadius + height * 0.5f;
        float seamPadding = height * terrainSeamOverlap;
        innerRadius -= seamPadding;
        outerRadius += seamPadding;
        float halfAngle = cellIntervalAngle * Mathf.Deg2Rad * 0.5f + seamPadding / centerRadius;
        float halfWidth = outerRadius * Mathf.Sin(halfAngle);
        float halfHeight = Mathf.Max(outerRadius - centerRadius, centerRadius - innerRadius * Mathf.Cos(halfAngle));

        Rect rect = source.rect;
        Vector2[] vertices = new Vector2[(TerrainArcSegments + 1) * 2];
        ushort[] triangles = new ushort[TerrainArcSegments * 6];
        for (int i = 0; i <= TerrainArcSegments; i++)
        {
            float angle = Mathf.Lerp(-halfAngle, halfAngle, (float)i / TerrainArcSegments);
            float sine = Mathf.Sin(angle);
            float cosine = Mathf.Cos(angle);
            ushort vertex = (ushort)(2 * i);
            vertices[vertex] = ToSpritePosition(innerRadius, sine, cosine);
            vertices[vertex + 1] = ToSpritePosition(outerRadius, sine, cosine);
            if (i == TerrainArcSegments) break;

            int triangle = i * 6;
            triangles[triangle] = vertex;
            triangles[triangle + 1] = (ushort)(vertex + 1);
            triangles[triangle + 2] = (ushort)(vertex + 2);
            triangles[triangle + 3] = (ushort)(vertex + 2);
            triangles[triangle + 4] = (ushort)(vertex + 1);
            triangles[triangle + 5] = (ushort)(vertex + 3);
        }

        // Unity 2020 only permits overriding geometry on a Tight sprite.
        Sprite sprite = Sprite.Create(source.texture, rect, Vector2.one * 0.5f, source.pixelsPerUnit, 0, SpriteMeshType.Tight);
        sprite.OverrideGeometry(vertices, triangles);
        Vector2 scale = new Vector2(2f * halfWidth * source.pixelsPerUnit / rect.width,
            2f * halfHeight * source.pixelsPerUnit / rect.height);
        cached = (sprite, scale);
        terrainSprites.Add((source, row), cached);
        return cached;

        Vector2 ToSpritePosition(float radius, float sine, float cosine)
        {
            float x = radius * sine / halfWidth;
            float y = (radius * cosine - centerRadius) / halfHeight;
            return new Vector2(Mathf.Clamp01(x * 0.5f + 0.5f) * rect.width,
                Mathf.Clamp01(y * 0.5f + 0.5f) * rect.height);
        }
    }

    private void OnDestroy()
    {
        foreach (var terrain in terrainSprites.Values) Destroy(terrain.sprite);
    }

    private void GenerateMap()
    {
        UnityEngine.Random.InitState(seed);
        List<Cell> tempCells = new List<Cell>();
        for (int l = 0; l < LayerCount; l++)
        {
            for (int i = innerRadius; i < outerRadius; i++)
            {
                for (int j = 0; j < Mathf.RoundToInt(360f / cellIntervalAngle); j++)
                {
                    Vector3 dir = Vector2.right;
                    dir = Quaternion.Euler(0, 0, cellIntervalAngle * j) * dir;

                    //cells are entity
                    /*
                    Cell cell = Instantiate(cellPrefab, transform.position + dir.normalized * CellRadiusDistance(i) + new Vector3(0, 0, l), Quaternion.Euler(0, 0, -Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg));
                    cell.transform.localScale = Vector3.one * CellScale(i);
                    grid[i, j, l] = cell;// new Cell(i, j);
                    cell.SetCell(this, i, j, l);
                    tempCells.Add(cell);
                    */

                    //cells are data
                    Cell cell = new Cell();
                    grid[i, j, l] = cell;// new Cell(i, j);
                    cell.SetCell(this, i, j, l);
                    tempCells.Add(cell);
                }
            }

        }
        foreach (Cell cell in tempCells) cell.SetCellNeighbours();

        Vector2 terrainNoiseOffset = Vector2.one * UnityEngine.Random.Range(0, 10000f);
        for (int l = 0; l < LayerCount; l++)
        {
            int layer = LayerMask.NameToLayer(l.ToString());
            Vector2 layerNoiseOffset = terrainNoiseOffset + LayerTerrainNoiseShift * l;
            Dictionary<int, int> angleIdxToMaxRadiusIdx = new Dictionary<int, int>();
            for (int a = 0; a < circleCellNumber; a++)
            {
                float h = MathEx.CircularNoise(a, circleCellNumber, noiseScale, layerNoiseOffset);
                h = (h * 2 - 1) * noiseAmplitude;
                if (h < 0) h /= 1.2f;
                h = Mathf.Clamp01((h + 1) / 2);

                int r = surfaceRadius;
                float parameter1 = 0;
                int parameter2 = 0;
                if (h > maxSurfaceNoiseThreshold)
                {
                    parameter1 = h - maxSurfaceNoiseThreshold;
                    parameter2 = maxHeight * 2;
                }
                else if (h < minSurfaceNoiseThreshold)
                {
                    parameter1 = h - minSurfaceNoiseThreshold;
                    parameter2 = maxDepth * 2;
                }
                r += Mathf.RoundToInt(parameter1 * parameter2);
                angleIdxToMaxRadiusIdx.Add(a, r);

                Vector3 dir = Vector2.right;
                dir = Quaternion.Euler(0, 0, cellIntervalAngle * a) * dir;

                Building stoneBuilding = Instantiate(stoneBuildingPrefab, transform.position + dir.normalized * CellRadiusDistance(r) + new Vector3(0, 0, l), Quaternion.Euler(0, 0, -Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg));
                stoneBuilding.SetBuilding(grid[r, a, l]);
                stoneBuilding.transform.SetParent(layers[l]);
                stoneBuilding.ChangeLayer(stoneBuilding.gameObject, layer);
                Stone stone = stoneBuilding.GetComponent<Stone>();

                if (r != surfaceRadius) stone.SetMineralType(MineralType.Stone);
                else stone.SetMineralType(MineralType.Soil);

            }

            for (int a = 0; a < circleCellNumber; a++)
            {
                for (int r = innerRadius; r < angleIdxToMaxRadiusIdx[a]; r++)
                {
                    Vector3 dir = Vector2.right;
                    dir = Quaternion.Euler(0, 0, cellIntervalAngle * a) * dir;

                    Building stoneBuilding = Instantiate(stoneBuildingPrefab, transform.position + dir.normalized * CellRadiusDistance(r) + new Vector3(0, 0, l), Quaternion.Euler(0, 0, -Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg));
                    stoneBuilding.SetBuilding(grid[r, a, l]);
                    stoneBuilding.transform.SetParent(layers[l]);
                    stoneBuilding.ChangeLayer(stoneBuilding.gameObject, layer);

                    float possibility = MathEx.SimpleNoise(a * xMineralNoiseScale, r * yMineralNoiseScale);
                    Stone stone = stoneBuilding.GetComponent<Stone>();
                    if (possibility > mineralThreshold) stone.SetMineralType(MineralType.Iron);
                    else stone.SetMineralType(MineralType.Stone);

                    stone.totalStoneMineProgress += Mathf.Max(0, surfaceRadius - r) * 5;
                }

                if (angleIdxToMaxRadiusIdx[a] < surfaceRadius)
                {
                    for (int r = angleIdxToMaxRadiusIdx[a] + 1; r <= surfaceRadius; r++) grid[r, a, l].water.SetWaterAmount(1f);
                }

            }

            for (int a = 0; a < circleCellNumber; a++)
            {
                if (angleIdxToMaxRadiusIdx[a] != surfaceRadius) continue;
                int tempIdx = surfaceRadius + 1;
                //if (grid[tempIdx, j, l].building != null) continue;
                Vector3 dir = Vector2.right;
                dir = Quaternion.Euler(0, 0, cellIntervalAngle * a) * dir;
                if (UnityEngine.Random.Range(0f, 1f) < woodPossibility)
                {
                    Building woodBuilding = Instantiate(woodBuildingPrefab, transform.position + dir.normalized * CellRadiusDistance(tempIdx) + new Vector3(0, 0, l), Quaternion.Euler(0, 0, -Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg));
                    woodBuilding.SetBuilding(grid[tempIdx, a, l]);
                    woodBuilding.transform.SetParent(layers[l]);
                    woodBuilding.ChangeLayer(woodBuilding.gameObject, layer);
                    //woodBuilding.spriteRenderers[0].gameObject.layer = layer;

                }
            }
        }

        if (planetCore != null)
            planetCore.Generate(CellRadiusDistance(innerRadius) - CellHeight(innerRadius) * 0.5f, seed);

        if (starfieldBackground != null)
        {
            int edgeIndex = outerRadius - 1;
            float planetRadius = CellRadiusDistance(edgeIndex) + CellHeight(edgeIndex) * 0.5f;
            starfieldBackground.Generate(planetRadius, backCamera);
        }
    }
    public List<Cell> FindPath(Cell start, Cell end, Func<Cell, Cell, bool> canTraverse = null)
    {
        if (start == null || end == null) return null;

        var openSet = new PriorityQueue<Cell>();
        var cameFrom = new Dictionary<Cell, Cell>();
        var gScore = new Dictionary<Cell, float>();
        var fScore = new Dictionary<Cell, float>();
        var closedSet = new HashSet<Cell>();

        int Heuristic(Cell a, Cell b)
        {
            int angleGap = Mathf.Abs(a.angleIdx - b.angleIdx);
            int wrappedGap = Mathf.Min(angleGap, circleCellNumber - angleGap);
            return Mathf.Max(wrappedGap, Mathf.Max(Mathf.Abs(a.radiusIdx - b.radiusIdx), Mathf.Abs(a.layerIdx - b.layerIdx)));
        }

        openSet.Enqueue(start, 0);
        gScore[start] = 0;
        fScore[start] = Heuristic(start, end);

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();

            if (current == end)
                return ReconstructPath(current, cameFrom);

            closedSet.Add(current);

            foreach (var neighbor in current.GetNeighbours())
            {
                if (/*!neighbor.canStand || */closedSet.Contains(neighbor))
                    continue;

                //if (neighbor.water.waterAmount > 0.7f) continue;

                float currentG = gScore.TryGetValue(current, out var g) ? g : float.MaxValue;
                float neighborG = gScore.TryGetValue(neighbor, out var ng) ? ng : float.MaxValue;

                float moveCost = current.GetMoveCostTo(neighbor);
                float tentativeG = currentG + moveCost;

                if (tentativeG < neighborG && (canTraverse == null || canTraverse(current, neighbor)))
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, end);

                    if (!openSet.Contains(neighbor))
                        openSet.Enqueue(neighbor, fScore[neighbor]);
                    else
                        openSet.UpdatePriority(neighbor, fScore[neighbor]); // 如果支持
                }
            }
        }

        return null; // 无路径
    }

    public List<Cell> FindPathToClosest(Cell start, ICollection<Cell> destinations,
        Func<Cell, IEnumerable<Cell>> getNeighbours, Func<Cell, Cell, float> getStepSeconds)
    {
        if (start == null || destinations.Count == 0) return null;

        PriorityQueue<Cell> pending = new PriorityQueue<Cell>();
        Dictionary<Cell, Cell> cameFrom = new Dictionary<Cell, Cell>();
        Dictionary<Cell, float> costs = new Dictionary<Cell, float> { { start, 0f } };
        HashSet<Cell> visited = new HashSet<Cell>();
        pending.Enqueue(start, 0f);

        while (pending.Count > 0)
        {
            Cell current = pending.Dequeue();
            if (!visited.Add(current)) continue;
            if (destinations.Contains(current)) return ReconstructPath(current, cameFrom);

            foreach (Cell neighbor in getNeighbours(current))
            {
                if (visited.Contains(neighbor)) continue;
                float cost = costs[current] + getStepSeconds(current, neighbor);
                if (cost >= float.MaxValue || (costs.TryGetValue(neighbor, out float previousCost) && cost >= previousCost)) continue;

                costs[neighbor] = cost;
                cameFrom[neighbor] = current;
                pending.Enqueue(neighbor, cost);
            }
        }
        return null;
    }

    private static List<Cell> ReconstructPath(Cell end, Dictionary<Cell, Cell> cameFrom)
    {
        List<Cell> path = new List<Cell> { end };
        while (cameFrom.TryGetValue(end, out Cell previous))
        {
            end = previous;
            path.Add(end);
        }
        path.Reverse();
        return path;
    }

    public List<Cell> FindPathWithMaxDistance(Cell start, Cell end, float maxDistance)
    {
        var openSet = new PriorityQueue<Cell>();
        var cameFrom = new Dictionary<Cell, Cell>();
        var gScore = new Dictionary<Cell, float>();
        var fScore = new Dictionary<Cell, float>();

        float Heuristic(Cell a, Cell b) =>
            Mathf.Abs(a.position.x - b.position.x) +
            Mathf.Abs(a.position.y - b.position.y);

        openSet.Enqueue(start, 0);
        gScore[start] = 0;
        fScore[start] = Heuristic(start, end);

        while (openSet.Count > 0)
        {
            var current = openSet.Dequeue();

            // 1. 先检查是否到达终点（且距离在限制内才返回）
            if (current == end)
            {
                if (gScore[current] <= maxDistance)
                {
                    var path = new List<Cell> { current };
                    while (cameFrom.ContainsKey(current))
                    {
                        current = cameFrom[current];
                        path.Add(current);
                    }
                    path.Reverse();
                    return path;
                }
                // 如果终点超出距离，继续搜索其他节点（不返回）
                continue;
            }

            // 2. 如果当前节点的路径长度已经 >= maxDistance，则跳过它，不扩展邻居
            if (gScore[current] >= maxDistance)
                continue;   // 原代码为 return null，现已改为跳过该节点

            // 3. 扩展邻居（原逻辑不变）
            foreach (var neighbor in current.GetNeighbours())
            {
                //if (!neighbor.canStand||neighbor.water.waterAmount>0.7f) continue;

                if (neighbor.water.waterAmount > 0.7f) continue;

                float tentativeG = gScore.TryGetValue(current, out var g) ? g : float.MaxValue;
                tentativeG += current.GetMoveCostTo(neighbor);

                if (tentativeG < (gScore.TryGetValue(neighbor, out var ng) ? ng : float.MaxValue))
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, end);

                    if (!openSet.Contains(neighbor))
                        openSet.Enqueue(neighbor, fScore[neighbor]);
                    else
                        openSet.UpdatePriority(neighbor, fScore[neighbor]);
                }
            }
        }

        return null; // 无法找到满足距离限制的路径
    }

    public float GetPathLength(List<Cell> path)
    {
        if (path == null || path.Count == 0) return float.MaxValue;
        float totalLength = 0f;

        for (int i = 0; i < path.Count - 1; i++) totalLength += path[i].GetMoveCostTo(path[i + 1]);
        return totalLength;
    }
    public void ItemHitGround(Item item)
    {
        if (!items.Contains(item)) items.Add(item);
        ItemHitGround(item.itemType);
    }
    public void ItemHitGround(ItemType itemType)
    {
        ItemHitGroundEvent.Invoke(itemType);
        TaskManager.instance.RequestTaskSearch();
    }
    public Cell IndexToCell(int id)
    {
        int sizeA = circleCellNumber + 1;
        int r = id / (2 * sizeA);
        int a = (id / 2) % sizeA;
        int l = id % 2;
        return l < LayerCount ? grid[r, a, l] : null;
    }
    public Cell PosToCell(Vector3 pos)
    {
        Vector3 dir = pos - transform.position;
        // if (dir.magnitude < (innerRadius - 1f / 2f) * cellHeight && dir.magnitude > (outerRadius - 1f / 2f) * cellHeight) return null;
        float angle = Vector2.SignedAngle(Vector2.right, dir) + cellIntervalAngle / 2;
        if (angle < 0) angle += 360f;
        //angle += 360f;
        int ri = CellRadiusFromDistance(Vector2.Distance(transform.position, pos));
        int li = Mathf.RoundToInt(pos.z);
        if (ri >= outerRadius || ri < innerRadius) return null;
        if (li < 0 || li >= LayerCount) return null;
        //Debug.Log((int)(distance / cellHeight) + " " + (int)(angle / cellIntervalAngle));
        return grid[ri, (int)(angle / cellIntervalAngle), li];
    }
    public PolarCoord PosToPolarCoord(Vector3 pos)
    {
        Vector3 dir = pos - transform.position;
        float angle = Vector2.SignedAngle(Vector2.right, dir) + cellIntervalAngle / 2;
        if (angle < 0) angle += 360f;
        int ri = CellRadiusFromDistance(Vector2.Distance(transform.position, pos));
        int li = Mathf.RoundToInt(pos.z);
        return new PolarCoord(ri, (int)(angle / cellIntervalAngle), li);
    }
    public void ChangeLayer()
    {
        if (LayerCount < 2) return;

        backCamera.cullingMask = LayerMask.GetMask(currentLayer.ToString(), "UI", "Space");
        layerMask.layer = LayerMask.NameToLayer(currentLayer.ToString());
        currentLayer = Mathf.Abs(currentLayer - 1);
        frontCamera.cullingMask = LayerMask.GetMask(currentLayer.ToString(), "UI", "PlanetCore");

        foreach (var go in frontGameObjects) go.layer = LayerMask.NameToLayer(currentLayer.ToString());

    }
    public int CellRadiusFromDistance(float distance)
    {
        if (distance <= 0f) return 1;
        float surfaceInnerEdge = surfaceCellCenter * (1f - radialHalfWidth);
        int rowOffset = Mathf.FloorToInt(Mathf.Log(distance / surfaceInnerEdge) / logRadialGrowth);
        return Mathf.Max(surfaceRadius + rowOffset, 1);
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawSphere(transform.position + new Vector3(surfaceRadius * cellHeight, 0, 0), 0.2f);
    }
}
