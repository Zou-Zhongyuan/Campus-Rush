using System;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    Slingshot stroke;
    Vector2 press,lastPointer,pointer;
    int originRider;
    bool dragged;
    Order originBubble;
    RectTransform previewPill;
    TMPro.TextMeshProUGUI previewText;

    void StartStroke(int rider,Order bubble,Vector2 point)
    {
        originBubble=bubble;
        originRider=rider;
        press=lastPointer=pointer=point;
        dragged=false;
        stroke=new Slingshot(simulation,rider);
        if(bubble!=null) stroke.Collect(bubble);
    }

    void CancelStroke()
    {
        if(stroke!=null) simulation.selected.Clear();
        stroke=null;
    }

    void GestureInput()
    {
        if(currentLayout==null || !world || !page || !page.gameObject.activeSelf || docks.Count!=simulation.riders.Length) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        // The browser can deliver a complete tap between two Unity frames.
        // Consume the ordered pointer stream instead of also firing emulated mouse events.
        if(touchEnabled && ReadMapTouches()) return;
#endif
        if(Input.GetMouseButtonDown(1)) { CancelStroke(); simulation.selected.Clear(); return; }
        if(Input.GetMouseButtonDown(0)) BeginPointer(Input.mousePosition);
        if(stroke==null) return;
        if(Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)) Sweep(UiPoint(Input.mousePosition));
        if(Input.GetMouseButtonUp(0)) ReleasePointer();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    bool ReadMapTouches()
    {
        bool handled=false;
        while(true)
        {
            int phase=CampusTouchPoint(out float x,out float y);
            if(phase<=0) return handled || phase==0;
            handled=true;
            if(phase==4) { CancelStroke(); continue; }
            var pixel=new Vector2(x*Screen.width,(1-y)*Screen.height);
            if(phase==1) BeginPointer(pixel);
            else if(stroke!=null)
            {
                Sweep(UiPoint(pixel));
                if(phase==3) ReleasePointer();
            }
        }
    }
#endif

    void BeginPointer(Vector2 pixel)
    {
        Vector2 mouse=UiPoint(pixel);
        foreach(var entry in bubbles)
            if(Pending(entry.Key) && RectTransformUtility.RectangleContainsScreenPoint(entry.Value,pixel))
            {
                StartStroke(-1,entry.Key,mouse);
                return;
            }
        for(int i=0;i<docks.Count;i++)
        {
            var r=simulation.riders[i];
            bool dock=RectTransformUtility.RectangleContainsScreenPoint(docks[i],pixel);
            if(dock && mouse.x>docks[i].anchoredPosition.x+90) return;
            bool onMap=Vector2.Distance(mouse,Map(RiderPoint(i)+Vector2.up*.4f))<26;
            if(!dock && !onMap) continue;
            if(onMap && r.route.Count>0 && !r.Returning) { Dash(i); return; }
            simulation.riderIndex=i;
            if(simulation.selected.Count==0 && simulation.CanAssign(r)) StartStroke(i,null,mouse);
            return;
        }
    }

    void ReleasePointer()
    {
        if(!dragged && originBubble==null)
        {
            if(originRider>=0 && simulation.riders[originRider].Returning) Dash(originRider);
        }
        else if(stroke.Launch())
        {
            Play("slingshot_send",.85f);
            if(!reducedMotion) world.Burst(simulation.Marker(Current),18,Mint,4);
            flashUntil=Time.unscaledTime+.34f;
        }
        else if(originBubble!=null && Pending(originBubble))
        {
            simulation.selected.Clear();
            ToggleOrder(originBubble);
        }
        stroke=null;
    }

    // Sample the whole pointer segment so a fast swipe still collects small targets.
    void Sweep(Vector2 to)
    {
        pointer=to;
        if(!dragged && Vector2.Distance(press,to)<8) return;
        dragged=true;
        int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(lastPointer,to)/9));
        for(int i=1;i<=steps;i++)
        {
            var p=Vector2.Lerp(lastPointer,to,(float)i/steps);
            foreach(var pair in bubbles)
            {
                var center=pair.Value.anchoredPosition;
                center.y=-center.y;
                if(Vector2.Distance(p,center)<45 && Pending(pair.Key) && stroke.Collect(pair.Key))
                    Play("select",.7f);
            }
            if(originRider<0)
                for(int j=0;j<docks.Count;j++)
                    if(RectTransformUtility.RectangleContainsScreenPoint(docks[j],new Vector2(p.x/W*Screen.width,(1-p.y/H)*Screen.height)))
                        simulation.riderIndex=j;
            for(int node=0;node<simulation.positions.Length;node++)
            {
                if(simulation.names[node]=="Junction") continue;
                var roof=RoofPoint(node);
                var bounds=world.terrain.Footprint(node);
                var topLeft=Map(new Vector2(bounds.xMin,bounds.yMax));
                var bottomRight=Map(new Vector2(bounds.xMax,bounds.yMin));
                if((Math.Abs(roof.x-p.x)<31 && Math.Abs(roof.y-p.y)<17) ||
                    (p.x>topLeft.x && p.x<bottomRight.x && p.y>topLeft.y && p.y<bottomRight.y))
                    stroke.Visit(node);
            }
        }
        lastPointer=to;
    }

    void DrawStroke()
    {
        if(stroke==null || !dragged || !world || screen!=View.Game || paused) return;
        Vector2 World(Vector2 p) => world.GetComponent<Camera>().ScreenToWorldPoint(
            new Vector3(p.x/W*Screen.width,(1-p.y/H)*Screen.height,10));
        Vector2 a=World(press),b=World(pointer);
        var path=new Vector2[14];
        for(int i=0;i<path.Length;i++)
        {
            float t=i/13f;
            path[i]=Vector2.Lerp(a,b,t)+Vector2.down*(Mathf.Sin(t*Mathf.PI)*.45f);
        }
        world.Polyline(path,new Color(1,.76f,.21f,.5f),10,13);
        world.Polyline(path,Cream,4,14);
    }

    void GesturePreview()
    {
        previewPill=Panel(page,0,0,344,44,Ink,"pill");
        previewText=Label(previewPill,10,1,324,42,"",17,Mint,true);
        Bind(()=>{
            bool visible=stroke!=null && dragged;
            previewPill.gameObject.SetActive(visible);
            if(!visible) return;
            var center=FreeCenter(pointer+Vector2.down*61,350,50);
            Reserve(center,350,50);
            Move(previewPill,center.x,center.y);
            previewText.text=simulation.selected.Count==0?L("Swipe through a bubble","划过订单气泡"):Timing();
            previewText.color=CanSend?Mint:Coral;
        });
    }
}
