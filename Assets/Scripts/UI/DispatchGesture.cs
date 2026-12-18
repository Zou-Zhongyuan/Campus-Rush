using System;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    Slingshot stroke;
    Vector2 press,lastPointer,pointer;
    int originRider;
    bool dragged;
    const float DragThreshold=10f;
    Order pendingBubble;
    int pendingRider=-1;
    RectTransform previewPill;
    TMPro.TextMeshProUGUI previewText;

    void StartStroke(int rider,Order bubble,Vector2 point)
    {
        pendingBubble=null;
        pendingRider=-1;
        manualRiderChoice=false;
        originRider=rider;
        press=lastPointer=pointer=point;
        dragged=false;
        stroke=new Slingshot(simulation,rider);
        if(bubble!=null) stroke.Collect(bubble);
    }

    void CancelStroke()
    {
        if(stroke!=null) ClearSelection();
        pendingBubble=null;
        pendingRider=-1;
        stroke=null;
        dragged=false;
    }

    void GestureInput()
    {
        if(currentLayout==null || !world || !page || !page.gameObject.activeSelf || docks.Count!=simulation.riders.Length) return;
        Vector2 mouse=UiPoint(Input.mousePosition);
        if(Input.GetMouseButtonDown(1)) { CancelStroke(); ClearSelection(); return; }
        if(Input.GetMouseButtonDown(0)) PointerDown(mouse);
        if(Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)) TrackPointer(mouse,Input.GetMouseButtonUp(0));
    }

    // Keep the existing preview until a press actually becomes a swipe.
    void PointerDown(Vector2 mouse)
    {
        var pixel=new Vector2(mouse.x/W*Screen.width,(1-mouse.y/H)*Screen.height);
        press=mouse;
        dragged=false;
        foreach(var entry in bubbles)
            if(Pending(entry.Key) && RectTransformUtility.RectangleContainsScreenPoint(entry.Value,pixel))
            {
                pendingBubble=entry.Key;
                return;
            }
        for(int i=0;i<docks.Count;i++)
        {
            if(!RectTransformUtility.RectangleContainsScreenPoint(docks[i],pixel)) continue;
            if(mouse.x>docks[i].anchoredPosition.x+90) return; // DASH handles its own click.
            ChooseRider(i);
            if(simulation.CanAssign(Current)) pendingRider=i;
            return;
        }
        bool Over(RectTransform rect) => rect && rect.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(rect,pixel);
        if(mouse.y<110 || mouse.y>H-121 || Over(guideCard) || Over(dispatchStrip) || Over(detourButton)) return;

        // On the overview, the hit circles of two parked riders can intersect.
        int nearest=-1;
        float distance=30;
        for(int i=0;i<docks.Count;i++)
        {
            float d=Vector2.Distance(mouse,Map(RiderPoint(i)+Vector2.up*CampusWorld.RiderLift));
            if(d<distance) { distance=d; nearest=i; }
        }
        if(nearest<0) return;
        if(!Fits(simulation.riders[nearest],1)) { Dash(nearest); return; }
        ChooseRider(nearest);
        pendingRider=nearest;
    }

    void TrackPointer(Vector2 mouse,bool released)
    {
        if(stroke==null)
        {
            if(pendingBubble==null && pendingRider<0) return;
            if(Vector2.Distance(press,mouse)<DragThreshold)
            {
                if(released)
                {
                    if(pendingBubble!=null) ToggleOrder(pendingBubble);
                    pendingBubble=null;
                    pendingRider=-1;
                }
                return;
            }
            StartStroke(pendingRider,pendingBubble,press);
        }
        Sweep(mouse);
        if(!released) return;
        if(dragged && stroke.Launch())
        {
            Play("slingshot_send",.85f);
            if(!reducedMotion) world.Burst(simulation.Marker(Current),18,Mint,4);
            flashUntil=Time.unscaledTime+.34f;
        }
        stroke=null;
    }

    // Sample the whole pointer segment so a fast swipe still collects small targets.
    void Sweep(Vector2 to)
    {
        pointer=to;
        if(!dragged && Vector2.Distance(press,to)<DragThreshold) return;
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
