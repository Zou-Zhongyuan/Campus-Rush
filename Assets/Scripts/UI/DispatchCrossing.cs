using static DispatchSimulation;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    static readonly Rect CrossingRect=new Rect(342,102,434,71);
    void CrossingPanel()
    {
        var rider=simulation.riders[simulation.riderIndex];
        if(!simulation.CrossingChoice(rider)) { simulation.southRoad=false; return; }
        GUI.Box(CrossingRect,GUIContent.none);
        GUI.Label(new Rect(353,106,410,23),T("Lake crossing   ·   Choose a route"),orderTitle);
        for(int i=0;i<2;i++)
        {
            bool south=i==1;
            var plan=simulation.Plan(rider,south);
            float eta=simulation.Estimates(rider,plan).Last().eta;
            var rect=new Rect(353+i*209,134,202,31);
            if(GUI.Button(rect,F($"{(south?"South road":"Bridge")}   ·   ETA {eta:0.0}s"))) simulation.southRoad=south;
            if(simulation.southRoad==south) Paint(new Rect(rect.x+5,rect.yMax-4,rect.width-10,3),Moss);
        }
    }
}
