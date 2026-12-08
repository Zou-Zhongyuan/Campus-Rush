using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    string BestKey => simulation.challenge?ChallengeKey(simulation.level):CareerBestKey(simulation.level);
    bool watchingFirst, reviewing, dragging, addedByDrag;
    Order guidedOrder, pressedOrder, hoverOrder;
    Rider guidedRider;
    float guidedReceiptUntil;
    int riderBeforeDrag;
    bool reversedBeforeDrag;
    string dropMessage;
    float dropMessageUntil;
    Vector2 pressPoint;

    void ResetDesk()
    {
        guidedOrder=null; guidedRider=null; guidedReceiptUntil=0; dropMessage=null; watchingFirst=false; pressedOrder=hoverOrder=null; dragging=addedByDrag=false;
    }
    void ReadOrderPointer(Rect rect,Order order)
    {
        var e=Event.current;
        if(!rect.Contains(e.mousePosition)) return;
        if(e.type==EventType.Repaint) hoverOrder=order;
        if(e.type==EventType.MouseDown && e.button==0)
        { pressedOrder=order; pressPoint=GUIUtility.GUIToScreenPoint(e.mousePosition); }
    }
    void TrackDrag()
    {
        var e=Event.current;
        if(e.type==EventType.MouseDrag && pressedOrder!=null && !dragging &&
            Vector2.Distance(pressPoint,GUIUtility.GUIToScreenPoint(e.mousePosition))>5 &&
            (simulation.selected.Contains(pressedOrder)||simulation.selected.Count<2))
        {
            riderBeforeDrag=simulation.riderIndex; reversedBeforeDrag=simulation.reversed;
            dragging=true; addedByDrag=!simulation.selected.Contains(pressedOrder);
            if(addedByDrag) { simulation.selected.Add(pressedOrder); simulation.reversed=false; }
            GUIUtility.hotControl=0;
        }
    }
    void ReadRiderPointer(Rect rect,int index)
    {
        var e=Event.current;
        if(!dragging || !rect.Contains(e.mousePosition)) return;
        simulation.riderIndex=index;
        if(e.rawType==EventType.MouseUp)
        {
            var rider=simulation.riders[index];
            if(!simulation.CanAssign(rider) || rider.Load+simulation.selected.Count>rider.capacity)
            {
                dropMessage=!simulation.CanAssign(rider)?T(rider.name)+T(" is busy"):T(rider.name)+T(" has too few slots");
                dropMessageUntil=Time.unscaledTime+2;
                EndDrag(false);
            }
            else
            {
                guideRiderPicked=true; EndDrag(true); Play("select",.7f);
            }
            e.Use();
        }
    }
    void EndDrag(bool accepted)
    {
        if(dragging && !accepted)
        {
            if(addedByDrag) simulation.selected.Remove(pressedOrder);
            simulation.riderIndex=riderBeforeDrag;
            simulation.reversed=reversedBeforeDrag;
        }
        pressedOrder=null; dragging=addedByDrag=false;
    }

    void DrawDrag()
    {
        var e=Event.current;
        if(dragging) GUI.Box(new Rect(e.mousePosition.x+12,e.mousePosition.y-29,155,25),T("Drop on a rider"),mapLabel);
        if(dropMessage!=null && Time.unscaledTime<dropMessageUntil)
            GUI.Box(new Rect(390,567,290,29),dropMessage,mapLabel);
        if(e.rawType==EventType.MouseUp) EndDrag(false);
    }
    void DrawRoster()
    {
        var panel=new Rect(717,211,294,353);
        Paint(new Rect(panel.x+6,panel.y+8,panel.width,panel.height),new Color32(16,30,25,112));
        GUI.Box(panel,GUIContent.none);
        Paint(new Rect(panel.x+1,panel.y+1,panel.width-2,7),Moss);
        GUI.Label(new Rect(739,236,249,30),T("Dispatch crew"),sectionLabel);
        string[] arts={"swift","cargo","cruise"};
        string[] crew={T("Naiwa"),T("Lulu"),T("Feidudu")};
        string[] roles={T("Express   /   1 parcel"),T("Cargo   /   2 parcels"),T("Dinner relief   /   2 parcels")};
        for(int i=0;i<3;i++)
        {
            float y=280+85*i;
            Paint(new Rect(739,y,249,1),new Color32(217,207,177,255));
            Sprite(arts[i],new Rect(738,y+11,62,62));
            GUI.Label(new Rect(815,y+13,172,28),crew[i],orderTitle);
            GUI.Label(new Rect(815,y+40,177,24),roles[i],orderDetails);
        }
    }

    static readonly int[] CrowdEdges={102,203};
    void DrawAtmosphere()
    {
        Color sky=simulation.level==0?new Color32(255,225,156,27):simulation.level==1?new Color32(255,249,204,14):new Color32(104,71,119,48);
        Paint(MapView,sky);
        var focus=pressedOrder??hoverOrder;
        if(focus!=null && simulation.running && !simulation.finished)
        {
            Pin(focus.pickup,T("PICK UP"),Moss);
            Pin(focus.drop,T("DELIVER"),new Color32(161,73,42,255));
        }
        if(Event.current.type==EventType.Repaint) hoverOrder=null;
        if(Event.current.type==EventType.Repaint && simulation.running)
        {
            foreach(int node in simulation.canteens)
            {
                int count=0;
                float latest=-1;
                foreach(var o in simulation.orders)
                {
                    if(o.pickup!=node || o.pickedAt<0 || simulation.clock-o.pickedAt>1) continue;
                    count++; latest=Mathf.Max(latest,o.pickedAt);
                }
                if(count>0) Pin(node,count==1?T("COLLECTED"):F($"PICKED UP ×{count}"),Moss,reducedMotion?0:(simulation.clock-latest)*16);
            }
        }
        if(simulation.level==1 && !simulation.challenge && simulation.clock>=CrowdStart && simulation.clock<CrowdEnd)
        {
            Pin(2,F($"Crowd · {Mathf.CeilToInt(CrowdEnd-simulation.clock)}s"),Ink);
        }
        if(simulation.level==2)
        {
            var pts=simulation.campusRoutes[2202];
            bool active=simulation.clock>=RushStart && simulation.clock<RushEnd;
            var p=MapToScreen(pts[5]);
            string status=active?F($"BRIDGE  ·  slow for {Mathf.CeilToInt(RushEnd-simulation.clock)}s"):
                simulation.clock<RushStart?F($"BRIDGE  ·  rush in {Mathf.CeilToInt(RushStart-simulation.clock)}s"):T("BRIDGE  ·  clear");
            float w=Mathf.Max(192f,mapLabel.CalcSize(new GUIContent(status)).x+24f);
            var rect=new Rect(Mathf.Clamp(p.x-w/2,8,1120-w-8),p.y-27,w,24);
            occupiedMapRects.Add(rect);
            GUI.Box(rect,status,mapLabel);
        }
    }
    void Pin(int node,string text,Color color,float rise=0)
    {
        var p=MapToScreen(simulation.positions[node]);
        float w=Mathf.Max(112f,mapLabel.CalcSize(new GUIContent(text)).x+20f);
        float maxY=ForecastRect.y-28f;
        float y=Mathf.Clamp(p.y-38-rise,108f,maxY);
        var rect=new Rect(Mathf.Clamp(p.x-w/2,8,1120-w-8),y,w,23);
        foreach(var other in occupiedMapRects)
        {
            if(rect.Overlaps(other))
            {
                var above=new Rect(rect.x,Mathf.Max(108f,other.y-27f),rect.width,rect.height);
                if(!above.Overlaps(other)) { rect=above; break; }
            }
        }
        occupiedMapRects.Add(rect);
        GUI.Box(rect,text,mapLabel);
        Paint(new Rect(rect.x,rect.yMax-3,rect.width,3),color);
        Line(new Vector2(Mathf.Clamp(p.x,rect.x+8,rect.xMax-8),rect.yMax),p,color,2);
    }
}
