using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    static readonly Rect FocusRect=new Rect(610,14,202,39);
    bool FocusAvailable => simulation.running && !FirstDispatchPractice && !simulation.finished;

    void FocusControl()
    {
        GUI.enabled=simulation.focusLeft>0;
        string action=simulation.focusActive?T("Resume 1× [F]"):T("Focus 0.35× [F]");
        if(GUI.Button(FocusRect,F($"{action}   ·   {Mathf.CeilToInt(simulation.focusLeft)}/{FocusBudget:0}s"))) simulation.ToggleFocus();
        GUI.enabled=true;
        Paint(new Rect(FocusRect.x+6,FocusRect.yMax-5,(FocusRect.width-12)*simulation.focusLeft/FocusBudget,3),Moss);
    }
}
