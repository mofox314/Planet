using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Ladder : MonoBehaviour
{
    private Building building;

    public float walkSpeed;
    public float climbSpeed;
    private void Awake()
    {
        building = GetComponent<Building>();
        building.SetBuildingEvent.AddListener(SetBuilding);
        building.OnDestoryEvent.AddListener(RemoveConnections);
    }
    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    public void SetBuilding()
    {
        UpdateConnections(true);
    }
    private void RemoveConnections()
    {
        UpdateConnections(false);
    }
    private void UpdateConnections(bool add)
    {
        foreach (Dot d in building.standDots)
        {
            int radiusIdx = d.y + building.cell.radiusIdx, angleIdx = -d.x + building.cell.angleIdx, layerIdx = -d.z + building.cell.layerIdx;
            if (radiusIdx >= building.cell.planet.innerRadius && radiusIdx < building.cell.planet.outerRadius)
            {
                int temp = Mathf.RoundToInt(360f / building.cell.planet.cellIntervalAngle);
                if (angleIdx < 0) angleIdx += temp;
                if (angleIdx >= temp) angleIdx -= temp;
                Cell processingCell = building.cell.planet.grid[radiusIdx, angleIdx, layerIdx];
                Cell aboveCell = processingCell.neighbourCellNodes[0].cell;
                if (aboveCell == null) continue;
                if (add)
                {
                    processingCell.AddAboveNeighbour(climbSpeed);
                    aboveCell.AddBelowNeighbour(climbSpeed);
                }
                else
                {
                    processingCell.RemoveAboveNeighbour(climbSpeed);
                    aboveCell.RemoveBelowNeighbour(climbSpeed);
                }
            }
        }

    }
}
