using static DispatchSimulation;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    Rect reorderPin;

    Rect StopPinRect(Vector2 point,Rect previous,string titleText)
    {
        const float h=45;
        float w=Mathf.Max(186f,orderTitle.CalcSize(new GUIContent(titleText)).x+26f);
        float maxY=DispatchPanelRect.y-h-8;
        Rect best=default;
        float bestArea=float.PositiveInfinity;
        bool Try(float x,float y)
        {
            var candidate=new Rect(Mathf.Clamp(x,10,1110-w),Mathf.Clamp(y,108,maxY),w,h);
            float area=0;
            foreach(var obstacle in occupiedMapRects)
                area+=Mathf.Max(0,Mathf.Min(candidate.xMax,obstacle.xMax)-Mathf.Max(candidate.x,obstacle.x))
                    *Mathf.Max(0,Mathf.Min(candidate.yMax,obstacle.yMax)-Mathf.Max(candidate.y,obstacle.y));
            if(area<bestArea) { bestArea=area; best=candidate; }
            return area==0;
        }
        float left=point.x-w/2;
        if(Try(left,point.y-73) || Try(left,point.y-124) ||
            Try(point.x+12,point.y-h/2) || Try(point.x-w-12,point.y-h/2) ||
            Try(point.x+12,point.y+12) || Try(point.x-w-12,point.y+12) ||
            (previous.width>0 && (Try(previous.x,previous.yMax+6) || Try(previous.x,previous.y-h-6)))) return best;
        for(float y=108;y<=maxY;y+=24)
            for(float x=10;x<=1110-w;x+=36)
                if(Try(x,y)) return best;
        return best;
    }

    bool DrawItinerary(Rider rider,List<Stop> plan)
    {
        if(openStop>=0) occupiedMapRects.Add(StopPanelRect);
        if(ShowUrgentOrders) occupiedMapRects.Add(UrgentOrdersRect);
        if(ShowDispatchHint) occupiedMapRects.Add(HintRect);
        if(simulation.CrossingChoice(rider)) occupiedMapRects.Add(CrossingRect);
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
            string titleText=F($"{rank}   {BuildingCode(node)}   ·   {first.eta:0.0}s");
            var rect=StopPinRect(point,previous,titleText);
            occupiedMapRects.Add(rect);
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
                titleText,orderTitle);
            string detail=canSwap?T("Click to deliver first"):parcels>1?F($"{parcels} parcels together"):F($"Order #{System.Array.IndexOf(simulation.orders,first.order)+1}");
            GUI.Label(new Rect(rect.x+8,rect.y+22,rect.width-12,19),detail,orderDetails);
            i=end; rank++;
        }
        return onPin;
    }
}
