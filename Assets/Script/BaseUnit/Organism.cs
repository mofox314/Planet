using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Organism : BaseUnit
{
    private void Start()
    {
        QtreeManager.instance.baseUnits.Add(this);
    }


}
