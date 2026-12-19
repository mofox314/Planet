using UnityEngine;

public class MiningDrill : MonoBehaviour
{
    public Building building;
    private Planet planet;

    public float drillMoveSpeed;
    public GameObject drill;
    public Transform drillPoint;
    public GameObject dustParticle;

    public Transform fixedPoint;
    public Transform drillContactPoint;
    public GameObject rope;

    public float mineInterval;
    private float mineTimer;
    public float progressPreMineStone;

    public Stone stone;

    private Vector3 dir;
    private void Awake()
    {
        dustParticle.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (building.cell == null) return;
        if (planet == null)
        {
            planet = building.cell.planet;
            dir = ((Vector2)(drillPoint.position - planet.transform.position)).normalized;
        }

        float tipRadius = Vector2.Distance(drillPoint.position, planet.transform.position);
        int angle = (int)planet.PosToPolarCoord(drillPoint.position).a % planet.circleCellNumber;
        int firstRow = Mathf.Min(planet.outerRadius - 1, planet.CellRadiusFromDistance(tipRadius));
        float stopRadius = planet.CellRadiusDistance(planet.innerRadius) - planet.CellHeight(planet.innerRadius) * 0.5f;
        Stone targetStone = null;
        for (int row = firstRow; row >= planet.innerRadius; row--)
        {
            Building obstacle = planet.grid[row, angle, building.cell.layerIdx]?.building;
            if (obstacle == null || obstacle == building || !obstacle.isBlock) continue;
            stopRadius = planet.CellRadiusDistance(row) + planet.CellHeight(row) * 0.5f;
            targetStone = obstacle.GetComponent<Stone>();
            break;
        }

        if (stone != targetStone) mineTimer = 0f;
        stone = targetStone;
        float travel = Mathf.Min(Mathf.Max(0f, tipRadius - stopRadius), drillMoveSpeed * TimeManager.deltaTime);
        drill.transform.position -= dir * travel;
        bool mining = stone != null && tipRadius - travel <= stopRadius + 0.05f;
        if (mining)
        {
            mineTimer += TimeManager.deltaTime;
            if (mineTimer >= mineInterval)
            {
                mineTimer -= mineInterval;
                stone.MineStone(progressPreMineStone);
            }
        }
        if (dustParticle.activeSelf != mining) dustParticle.SetActive(mining);

        rope.transform.position = (fixedPoint.position + drillContactPoint.position) / 2f;
        rope.transform.localScale = new Vector3(rope.transform.localScale.x, Vector2.Distance(fixedPoint.position, drillContactPoint.position), 1f);
    }
}
