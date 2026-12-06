using static DispatchSimulation;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    Rect reorderPin;

    Rect StopPinRect(Vector2 point,Rect previous)
    {
        const float w=168, h=45;
        float x=Mathf.Clamp(point.x-w*.5f,10,1120-w-10);
        float y=Mathf.Clamp(point.y-73,154,DispatchPanelRect.y-h-9);
        var rect=new Rect(x,y,w,h);
        if(openStop>=0 && rect.Overlaps(StopPanelRect))
            rect.x=StopPanelRect.xMax+8;
        if(rect.Overlaps(previous)) rect.y=rect.y>=211?previous.y-h-6:previous.yMax+6;
        return rect;
    }

    bool DrawItinerary(Rider rider,List<Stop> plan)
    {
        var stops=simulation.Estimates(rider,plan).ToArray();
        bool onPin=false;
        int rank=1;
        Rect previous=default;
        for(int i=0;i<stops.Length;)
        {
            var first=stops[i];
            int node=first.order.drop;
            int end=i+1;
            while(end<stops.Length && stops[end].order.drop==node && Mathf.Abs(stops[end].eta-first.eta)<.01f) end++;
            int parcels=end-i;
            var point=MapToScreen(simulation.positions[node]);
            var rect=StopPinRect(point,previous);
            previous=rect;
            bool canSwap=rank==2 && stops.Length==2 && simulation.selected.Count==2 && rider.Load==0 && !dragging;
            if(canSwap) reorderPin=rect;
            onPin|=rect.Contains(Event.current.mousePosition);
            Line(new Vector2(Mathf.Clamp(point.x,rect.x+6,rect.xMax-6),rect.yMax),point,Moss,2);
            if(canSwap)
            {
                if(GUI.Button(rect,GUIContent.none))
                { simulation.reversed=!simulation.reversed; Play("select",.65f); }
            }
            else GUI.Box(rect,GUIContent.none);
            GUI.Label(new Rect(rect.x+8,rect.y+1,rect.width-12,22),
                F($"{rank}   {BuildingCode(node)}   ·   {first.eta:0.0}s"),orderTitle);
            string detail=canSwap?T("Click to deliver first"):parcels>1?F($"{parcels} parcels together"):F($"Order #{System.Array.IndexOf(simulation.orders,first.order)+1}");
            GUI.Label(new Rect(rect.x+8,rect.y+22,rect.width-12,19),detail,orderDetails);
            i=end; rank++;
        }
        return onPin;
    }
}
