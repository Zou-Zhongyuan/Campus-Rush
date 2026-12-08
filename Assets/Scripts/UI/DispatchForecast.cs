using static DispatchSimulation;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    static readonly Rect ForecastRect=new Rect(12,596,220,206);
    int forecastOffset;
    int forecastBase=-1;
    bool ForecastVisible => simulation.running && !simulation.finished && !FirstDispatchPractice;

    void Forecast()
    {
        GUI.Box(ForecastRect,GUIContent.none);
        DeskHeader(new Rect(15,599,214,33),T("PICKUP FORECAST"));
        int first=System.Array.FindIndex(simulation.waveTimes,t=>t>simulation.clock);
        if(first!=forecastBase) { forecastOffset=0; forecastBase=first; }
        if(first<0)
        {
            GUI.Label(new Rect(24,657,183,45),T("All orders released"),orderTitle);
            GUI.Label(new Rect(24,708,182,60),T("Check the pickup badges for outstanding orders."),orderDetails);
            return;
        }
        int index=first+forecastOffset;
        int release=simulation.waveTimes[index];
        var batch=simulation.orders.Where(o=>o.release==release).ToArray();
        GUI.Label(new Rect(24,650,184,24),F($"{BuildingCode(batch[0].pickup)}   ·   in {Mathf.CeilToInt(release-simulation.clock)}s"),orderTitle);
        GUI.Label(new Rect(24,677,184,22),F($"{batch.Length} {(batch.Length==1?"order":"orders")}   ·   RM{batch.Sum(o=>o.fee)}"),orderDetails);
        GUI.Label(new Rect(24,702,184,32),T("To ")+string.Join(", ",batch.Select(o=>T(BuildingCode(o.drop))).Distinct()),orderDetails);
        GUI.enabled=index>first;
        if(GUI.Button(new Rect(22,750,30,36),"‹")) forecastOffset--;
        GUI.enabled=true;
        if(GUI.Button(new Rect(56,750,130,36),T("Locate pickup")))
        { openStop=batch[0].pickup; orderScroll=Vector2.zero; Play("click",.55f); }
        GUI.enabled=index+1<simulation.waveTimes.Length;
        if(GUI.Button(new Rect(190,750,30,36),"›")) forecastOffset++;
        GUI.enabled=true;
    }
}
