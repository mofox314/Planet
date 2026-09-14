using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public enum ActionType
{
    CutTree,
    CancelCutTree,
    MineStone,
    CancelMineStone,
    Build,
    CancelBuild,
    Research,
    CancelResearch,
    Demolish,
    CancelDemolish,
}
public class ActionButton : MonoBehaviour
{

    [HideInInspector] public ActionType actionType;

    public void PressButton()
    {
        MouseManager.instance.baseUnit.GetActionEvent(actionType).Invoke();
    }
}
