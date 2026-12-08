using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    bool reloadWorld;
    int returnBadge=-1;
    readonly List<Vector2> leg=new List<Vector2>();
    CampusWorld world;
    void LateUpdate()
    {
        if(screen==View.Endless) return;
        bool game=screen==View.Game || (screen==View.Settings && settingsReturn==View.Game)
            || (screen==View.HowTo && helpReturn==View.Game);
        var session=GameSession.Instance;
        bool reload=reloadWorld && game;
        reloadWorld=false;
        if(session.ChangeScene(game ? (simulation.endless!=null?4:simulation.level+1) : 0,reload)) return;
        if(!game) return;
        if(!world) world=Camera.main.GetComponent<CampusWorld>();
        world.BeginFrame(simulation.level,overview,reducedMotion);
        returnBadge=-1;
        bool planning=simulation.selected.Count>0;
        for(int i=0;i<simulation.riders.Length;i++)
        {
            var rider=simulation.riders[i];
            var position=MapLogical(simulation.Marker(rider));
            if(rider.route.Count==0) position.x+=rider.displayOffset;
            float stride=!reducedMotion && rider.route.Count>0 ? Mathf.Sin(simulation.clock*20*rider.speed) : 0;
            world.ShowRider(i,rider.art,position,rider.facesLeft,stride);
            if(rider.route.Count>0 && !(planning && i==simulation.riderIndex))
                Navigation(rider,rider.route,RiderColors[i]);
        }
        var current=simulation.riders[simulation.riderIndex];
        if(simulation.running && simulation.selected.Count>0 && simulation.CanAssign(current) && current.Load+simulation.selected.Count<=current.capacity)
        {
            var route=simulation.Plan(current);
            var home=new Stop{waypoint=simulation.NearestCanteen(route.Last().Node)};
            route.Add(home);
            Navigation(current,route,new Color32(236,168,44,255),home);
            if(home.Node!=simulation.selected[0].pickup) returnBadge=home.Node;
        }
        if(simulation.running && !simulation.finished)
        {
            for(int node=0;node<simulation.positions.Length;node++)
            {
                Order earliest=null;
                foreach(var order in simulation.orders)
                {
                    if(order.release>simulation.clock || order.state>=2) continue;
                    bool pickup=order.pickup==node && order.pickedAt<0;
                    bool urgent=order.drop==node && order.due-simulation.clock<=8;
                    if((pickup || urgent) && (earliest==null || earliest.due>order.due)) earliest=order;
                }
                if(earliest==null) continue;
                float left=earliest.due-simulation.clock;
                world.Ring(MapLogical(simulation.positions[node]),Mathf.Clamp01(left/Mathf.Max(1,earliest.due-earliest.release)),left<=8);
            }
            if(HazardActive)
            {
                leg.Clear();
                if(simulation.level==1)
                {
                    foreach(int edge in CrowdEdges)
                        foreach(var point in simulation.campusRoutes[edge])
                            if(leg.Count==0 || leg[leg.Count-1]!=MapLogical(point)) leg.Add(MapLogical(point));
                }
                else foreach(var point in simulation.campusRoutes[2202]) leg.Add(MapLogical(point));
                world.Polyline(leg,new Color32(200,100,48,180),5,1);
            }
            if(HazardActive && !reducedMotion && !paused && screen==View.Game && simulation.clock>=nextHazardPulse)
            {
                nextHazardPulse=simulation.clock+.7f;
                if(simulation.level==1)
                    foreach(int edge in CrowdEdges) HazardPulse(edge);
                else HazardPulse(2202);
            }
        }
        world.EndFrame();
    }
    float nextHazardPulse;
    bool HazardActive => simulation.level==1 && !simulation.challenge && simulation.clock>=CrowdStart && simulation.clock<CrowdEnd
        || simulation.level==2 && simulation.clock>=RushStart && simulation.clock<RushEnd;

    void HazardPulse(int edge)
    {
        var path=simulation.campusRoutes[edge];
        float progress=.2f+.6f*Mathf.Repeat(simulation.clock*.35f,1);
        var point=simulation.RoadPosition(path,progress,out int segment);
        if(simulation.level==1)
            world.CrowdPulse(MapLogical(point),(path[segment]-path[segment-1]).normalized);
        else world.Burst(MapLogical(point),6,new Color32(239,122,47,235),.32f);
    }

    void Navigation(Rider rider,List<Stop> route,Color color,Stop returnPreview=null)
    {
        int node=rider.node;
        float traveled=0;
        float phase=reducedMotion ? 0 : -simulation.clock*2;
        if(rider.route.Count>0)
        {
            var anchor=simulation.NextRoadNode(rider);
            node=anchor.from;
            if(anchor.node!=node) traveled=simulation.roads[node,anchor.node]*simulation.EdgeProgress(node,anchor.node,rider.legSpeed,anchor.departure,rider);
        }
        foreach(var stop in route)
        {
            leg.Clear();
            while(node!=stop.Node)
            {
                int following=simulation.next[node,stop.Node];
                float cost=simulation.roads[node,following];
                if(traveled<cost)
                {
                    var points=simulation.campusRoutes[node*100+following];
                    Vector2 from=simulation.RoadPosition(points,traveled/cost,out int segment);
                    if(leg.Count==0) leg.Add(MapLogical(from));
                    for(int i=segment;i<points.Length;i++)
                    {
                        var point=MapLogical(points[i]);
                        if(point!=leg[leg.Count-1]) leg.Add(point);
                    }
                }
                traveled=Mathf.Max(0,traveled-cost);
                node=following;
            }
            bool preview=returnPreview!=null;
            bool empty=preview ? stop==returnPreview : rider.Returning;
            bool dim=!preview && simulation.selected.Count>0;
            bool same=preview && empty && stop.Node==simulation.selected[0].pickup;
            float offset=preview ? (empty ? 5.2f : -2.2f) : (empty ? 4.2f : -2f);
            // Reverse dotted geometry so its lane uses the same frame as the outbound trip.
            if(empty) leg.Reverse();
            float width=preview ? (empty ? (same ? 2.5f : 3f) : 5.5f) :
                dim ? 3.2f : empty ? 3f : 4.5f;
            Color core=color;
            if(preview && empty) core=new Color32(122,102,168,(byte)(same ? 120 : 175));
            if(!preview) core.a=dim ? .42f : empty ? .65f : 1f;
            if(!empty && !dim)
                world.Polyline(leg,new Color32(255,251,232,235),preview ? 8.5f : 6f,
                    preview ? 4 : 2,null,offset);
            world.Polyline(leg,core,width,preview ? (empty ? 3 : 5) : dim ? 2 : 3,
                empty ? -phase : phase,offset,!empty);
        }
    }
}
