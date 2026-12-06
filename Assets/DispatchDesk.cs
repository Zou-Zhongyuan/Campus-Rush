using UnityEngine;

public partial class Dispatch
{
    const float RushStart=55, RushEnd=75, BridgeSpeed=.35f;
    string BestKey => challenge?ChallengeKey(level):CareerBestKey(level);
    bool watchingFirst, reviewing, dragging, addedByDrag;
    Order guidedOrder, pressedOrder, hoverOrder;
    Rider guidedRider;
    float guidedReceiptUntil;
    int riderBeforeDrag;
    bool reversedBeforeDrag;
    string dropMessage;
    float dropMessageUntil;
    Vector2 pressPoint;

    bool IsBridge(int a,int b) => level==2 && ((a==2 && b==22)||(a==22 && b==2));

    // Integrate the distance covered before, during and after the slow period.
    float EdgeArrival(int a,int b,float speed,float start)
    {
        float seconds=roads[a,b]/speed;
        if(!IsBridge(a,b) || start>=RushEnd) return start+seconds;
        float clear=Mathf.Max(0,RushStart-start);
        if(seconds<=clear) return start+seconds;
        float slowed=Mathf.Min((seconds-clear)/BridgeSpeed,RushEnd-(start+clear));
        return start+seconds+slowed*(1-BridgeSpeed);
    }
    float EdgeProgress(int a,int b,float speed,float start)
    {
        float duration=Mathf.Max(0,clock-start);
        if(IsBridge(a,b)) duration-=(1-BridgeSpeed)*Mathf.Max(0,Mathf.Min(clock,RushEnd)-Mathf.Max(start,RushStart));
        return Mathf.Clamp01(duration*speed/roads[a,b]);
    }
    float Arrival(int node,int target,float speed,float start)
    {
        while(node!=target)
        {
            int following=next[node,target];
            start=EdgeArrival(node,following,speed,start);
            node=following;
        }
        return start;
    }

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
            (selected.Contains(pressedOrder)||selected.Count<2))
        {
            riderBeforeDrag=riderIndex; reversedBeforeDrag=reversed;
            dragging=true; addedByDrag=!selected.Contains(pressedOrder);
            if(addedByDrag) { selected.Add(pressedOrder); reversed=false; }
            GUIUtility.hotControl=0;
        }
    }
    void ReadRiderPointer(Rect rect,int index)
    {
        var e=Event.current;
        if(!dragging || !rect.Contains(e.mousePosition)) return;
        riderIndex=index;
        if(e.rawType==EventType.MouseUp)
        {
            var rider=riders[index];
            if(!CanAssign(rider) || rider.Load+selected.Count>rider.capacity)
            {
                dropMessage=!CanAssign(rider)?rider.name+" is busy":rider.name+" has too few slots";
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
            if(addedByDrag) selected.Remove(pressedOrder);
            riderIndex=riderBeforeDrag;
            reversed=reversedBeforeDrag;
        }
        pressedOrder=null; dragging=addedByDrag=false;
    }

    void DrawDrag()
    {
        var e=Event.current;
        if(dragging) GUI.Box(new Rect(e.mousePosition.x+12,e.mousePosition.y-29,155,25),"Drop on a rider",mapLabel);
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
        GUI.Label(new Rect(739,236,249,30),"Dispatch crew",sectionLabel);
        string[] arts={"swift","cargo","cruise"};
        string[] crew={"Naiwa","Lulu","Feidudu"};
        string[] roles={"Express   /   1 parcel","Cargo   /   2 parcels","Dinner relief   /   2 parcels"};
        for(int i=0;i<3;i++)
        {
            float y=280+85*i;
            Paint(new Rect(739,y,249,1),new Color32(217,207,177,255));
            Sprite(arts[i],new Rect(738,y+11,62,62));
            GUI.Label(new Rect(815,y+13,172,28),crew[i],orderTitle);
            GUI.Label(new Rect(815,y+40,177,24),roles[i],orderDetails);
        }
    }

    void DrawAtmosphere()
    {
        Color sky=level==0?new Color32(255,225,156,27):level==1?new Color32(255,249,204,14):new Color32(104,71,119,48);
        Paint(MapView,sky);
        var focus=pressedOrder??hoverOrder;
        if(focus!=null && running && !finished)
        {
            Pin(focus.pickup,"PICK UP",Moss);
            Pin(focus.drop,"DELIVER",new Color32(161,73,42,255));
        }
        if(Event.current.type==EventType.Repaint) hoverOrder=null;
        if(Event.current.type==EventType.Repaint && running)
        {
            foreach(int node in canteens)
            {
                int count=0;
                float latest=-1;
                foreach(var o in orders)
                {
                    if(o.pickup!=node || o.pickedAt<0 || clock-o.pickedAt>1) continue;
                    count++; latest=Mathf.Max(latest,o.pickedAt);
                }
                if(count>0) Pin(node,count==1?"COLLECTED":$"PICKED UP ×{count}",Moss,reducedMotion?0:(clock-latest)*16);
            }
        }
        if(level==2)
        {
            var pts=campusRoutes[2202];
            bool active=clock>=RushStart && clock<RushEnd;
            if(active) for(int i=1;i<pts.Length;i++)
                Line(MapToScreen(pts[i-1]),MapToScreen(pts[i]),new Color32(193,95,49,175),4);
            var p=MapToScreen(pts[5]);
            string status=active?$"BRIDGE  ·  slow for {Mathf.CeilToInt(RushEnd-clock)}s":
                clock<RushStart?$"BRIDGE  ·  rush in {Mathf.CeilToInt(RushStart-clock)}s":"BRIDGE  ·  clear";
            GUI.Box(new Rect(p.x-76,p.y-27,152,24),status,mapLabel);
        }
    }
    void Pin(int node,string text,Color color,float rise=0)
    {
        var p=MapToScreen(positions[node]);
        var rect=new Rect(p.x-53,p.y-38-rise,106,23);
        GUI.Box(rect,text,mapLabel);
        Paint(new Rect(rect.x,rect.yMax-3,rect.width,3),color);
        Line(new Vector2(p.x,rect.yMax),p,color,2);
    }
}
