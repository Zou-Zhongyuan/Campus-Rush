using System.Collections.Generic;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    // All reservations are in canvas coordinates, including the maximum
    // selected scale and idle bob. Reproject each frame during camera motion.
    readonly List<Rect> occupied=new List<Rect>();
    readonly Dictionary<Order,Vector2> foodPositions=new Dictionary<Order,Vector2>();
    readonly List<Order> pickupGroup=new List<Order>();
    const float PendingWidth=58;
    bool FullMap => simulation.level==2 || overview;
    float StripCenter => W/2;
    float DetourCenter => W/2-260;
    Vector2 RoofPoint(int node) => Map(simulation.positions[node]+world.terrain.RoofOffset(node));
    Rect RoofClearance(int node)
    {
        bool canteen=FullMap && System.Array.IndexOf(simulation.canteens,node)>=0;
        return Centered(RoofPoint(node),canteen?PendingWidth+12:64,33);
    }
    static Rect Centered(Vector2 center,float w,float h) => new Rect(center.x-w/2,center.y-h/2,w,h);
    void Reserve(Vector2 center,float w,float h) => occupied.Add(Centered(center,w,h));
    bool ClearSpace(Vector2 center,float w,float h)
    {
        var proposed=Centered(center,w,h);
        if(proposed.xMin<6 || proposed.xMax>W-6 || proposed.yMin<110 || proposed.yMax>H-121) return false;
        foreach(var other in occupied) if(other.Overlaps(proposed)) return false;
        return true;
    }

    void LayoutMap()
    {
        occupied.Clear();
        foodPositions.Clear();
        Reserve(new Vector2(StripCenter,H-152),StripWidth+10,62);
        if(simulation.CrossingChoice(Current)) Reserve(new Vector2(DetourCenter,H-211),250,52);
        if(Arcade.Fever && !FullMap) Reserve(new Vector2(W/2,133),352,46);
        for(int i=0;i<simulation.names.Length;i++)
            if(simulation.names[i]!="Junction") occupied.Add(RoofClearance(i));
        if(FullMap)
        {
            PlaceColumn(true);
            PlaceColumn(false);
        }
        else PlacePickupBubbles();

        // Place the guide last, so switching steps cannot displace a click target.
        if(GuideStep>0 && guideCard)
        {
            for(int i=0;i<simulation.riders.Length;i++)
                Reserve(Map(RiderPoint(i)+Vector2.up*CampusWorld.RiderLift),80,80);
            var preferred=new Vector2((FullMap?138:20)+GuideWidth/2,118+GuideHeight/2);
            var center=FreeCenter(preferred,GuideWidth+12,GuideHeight+12);
            Reserve(center,GuideWidth+12,GuideHeight+12);
            Move(guideCard,center.x,center.y);
        }
    }

    void PlacePickupBubbles()
    {
        foreach(int pickup in simulation.canteens)
        {
            pickupGroup.Clear();
            foreach(var order in simulation.orders)
                if(order.pickup==pickup && Pending(order)) pickupGroup.Add(order);
            if(pickupGroup.Count==0) continue;
            var roof=RoofPoint(pickup);
            var site=world.terrain.Footprint(pickup);
            float top=Map(new Vector2(site.center.x,site.yMax)).y;
            var anchor=new Vector2(roof.x,Mathf.Max(166,top-58));
            int columns=Mathf.Min(pickupGroup.Count,simulation.level==1?2:3);
            if(simulation.level==0)
            {
                float eastOfD6=Map(site.max).x;
                anchor.x=eastOfD6+6+49*columns;
            }
            else if(simulation.level==1)
            {
                // Keep the western lake pavilion clear above ACC.
                float pavilion=Map((Vector2)CampusGridMapper.Pavilion-Vector2.right*.5f).x;
                anchor.x=Mathf.Max(56+49*(columns-1),pavilion-8-49*columns);
            }
            // Leave both riders at the pickup pad accessible.
            Reserve(Map(simulation.positions[pickup]+Vector2.up*CampusWorld.RiderLift),168,78);
            for(int slot=0;slot<pickupGroup.Count;slot++)
            {
                int row=slot/columns;
                int rowCount=Mathf.Min(columns,pickupGroup.Count-row*columns);
                var preferred=anchor+new Vector2((slot%columns-(rowCount-1)*.5f)*98,
                    row*(simulation.level==1?-108:108));
                var center=FreeCenter(preferred,96,106);
                Reserve(center,96,106);
                foodPositions.Add(pickupGroup[slot],center);
            }
        }
    }

    // Wide views use the side margins. Keep the same north-to-south
    // order as the pickup roofs and label each card with its origin.
    void PlaceColumn(bool west)
    {
        pickupGroup.Clear();
        foreach(int node in simulation.canteens)
        {
            if((simulation.positions[node].x<0)!=west) continue;
            int first=pickupGroup.FindIndex(o=>RoofPoint(o.pickup).y>RoofPoint(node).y);
            if(first<0) first=pickupGroup.Count;
            foreach(var order in simulation.orders)
                if(order.pickup==node && Pending(order)) pickupGroup.Insert(first++,order);
        }
        float x=west?65:W-65;
        float gap=90, next=158;
        for(int i=0;i<pickupGroup.Count;i++)
        {
            int j=i;
            var order=pickupGroup[i];
            while(j+1<pickupGroup.Count && pickupGroup[j+1].pickup==order.pickup) j++;
            float y=RoofPoint(order.pickup).y-gap*(j-i)*.5f;
            y=Mathf.Clamp(y,next,H-166-gap*(pickupGroup.Count-1-i));
            var center=new Vector2(x,y);
            Reserve(center,120,88);
            foodPositions.Add(order,center);
            next=y+gap;
        }
    }

    // Search outwards if the preferred position is occupied or near the toolbar.
    Vector2 FreeCenter(Vector2 preferred,float width,float height)
    {
        preferred.x=Mathf.Clamp(preferred.x,6+width/2,W-6-width/2);
        preferred.y=Mathf.Clamp(preferred.y,110+height/2,H-121-height/2);
        if(ClearSpace(preferred,width,height)) return preferred;
        const int step=12;
        for(int r=step;r<Mathf.Max(W,H);r+=step)
        {
            for(int i=0;i<=r;i+=step)
            for(int dx=-1;dx<=1;dx+=2)
            for(int dy=-1;dy<=1;dy+=2)
            {
                var p=preferred+new Vector2(dx*r,dy*i);
                if(ClearSpace(p,width,height)) return p;
                p=preferred+new Vector2(dx*i,dy*r);
                if(ClearSpace(p,width,height)) return p;
            }
        }
        return preferred;
    }
}
