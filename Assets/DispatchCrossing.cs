using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    bool southRoad;
    static readonly Rect CrossingRect=new Rect(342,102,434,71);
    bool CrossingChoice(Rider rider) => level==2 && running && selected.Count==1 &&
        selected[0].pickup==2 && selected[0].drop==22 && rider.Load==0;

    void CrossingPanel()
    {
        var rider=riders[riderIndex];
        if(!CrossingChoice(rider)) { southRoad=false; return; }
        GUI.Box(CrossingRect,GUIContent.none);
        GUI.Label(new Rect(353,106,410,23),"Lake crossing   ·   Choose a route",orderTitle);
        for(int i=0;i<2;i++)
        {
            bool south=i==1;
            var plan=Plan(rider,south);
            float eta=Estimates(rider,plan).Last().eta;
            var rect=new Rect(353+i*209,134,202,31);
            if(GUI.Button(rect,$"{(south?"South road":"Bridge")}   ·   ETA {eta:0.0}s")) southRoad=south;
            if(southRoad==south) Paint(new Rect(rect.x+5,rect.yMax-4,rect.width-10,3),Moss);
        }
    }
}
