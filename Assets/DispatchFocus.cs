using UnityEngine;

public partial class Dispatch
{
    const float FocusBudget=8f;
    static readonly Rect FocusRect=new Rect(610,14,202,39);
    float focusLeft;
    bool focusActive;
    bool FocusAvailable => running && !FirstDispatchPractice && !finished;

    void ToggleFocus()
    {
        if(FocusAvailable && focusLeft>0) focusActive=!focusActive;
    }

    float ShiftDelta(float realSeconds)
    {
        if(!focusActive) return realSeconds;
        float slowed=Mathf.Min(realSeconds,focusLeft);
        focusLeft-=slowed;
        if(focusLeft<=0) focusActive=false;
        return realSeconds-slowed+slowed*.35f;
    }

    void FocusControl()
    {
        GUI.enabled=focusLeft>0;
        string action=focusActive?"Resume 1× [F]":"Focus 0.35× [F]";
        if(GUI.Button(FocusRect,$"{action}   ·   {Mathf.CeilToInt(focusLeft)}s")) ToggleFocus();
        GUI.enabled=true;
        Paint(new Rect(FocusRect.x+6,FocusRect.yMax-5,(FocusRect.width-12)*focusLeft/FocusBudget,3),Moss);
    }
}
