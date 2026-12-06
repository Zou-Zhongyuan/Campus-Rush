using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    bool reloadWorld;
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
        for(int i=0;i<simulation.riders.Length;i++)
        {
            var rider=simulation.riders[i];
            var position=MapLogical(simulation.Marker(rider));
            if(rider.route.Count==0) position.x+=rider.displayOffset;
            float stride=!reducedMotion && rider.route.Count>0 ? Mathf.Sin(simulation.clock*20*rider.speed) : 0;
            world.ShowRider(i,rider.art,position,rider.facesLeft,stride);
            if(rider.route.Count>0) Navigation(rider,rider.route,RiderColors[i],i==inspectedRider?6:4);
        }
        var current=simulation.riders[simulation.riderIndex];
        if(simulation.running && simulation.selected.Count>0 && simulation.CanAssign(current) && current.Load+simulation.selected.Count<=current.capacity)
        {
            var route=simulation.Plan(current);
            var home=new Stop{waypoint=simulation.NearestCanteen(route.Last().Node)};
            route.Add(home);
            Navigation(current,route,new Color32(224,161,55,255),3,home);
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

    void Navigation(Rider rider,List<Stop> route,Color color,float width,Stop returnPreview=null)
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
            while(node!=stop.Node)
            {
                int following=simulation.next[node,stop.Node];
                float cost=simulation.roads[node,following];
                if(traveled<cost)
                {
                    var points=simulation.campusRoutes[node*100+following];
                    Vector2 from=simulation.RoadPosition(points,traveled/cost,out int segment);
                    for(int i=segment;i<points.Length;i++)
                    {
                        Vector2 start=MapLogical(from), end=MapLogical(points[i]);
                        if(stop!=returnPreview)
                            world.Segment(start,end,new Color32(255,250,221,220),width+2,2);
                        world.Segment(start,end,stop==returnPreview?ReturnPreviewColor:color,width,
                            returnPreview==null?3:4,phase);
                        phase+=Vector2.Distance(start,end)*.07f;
                        from=points[i];
                    }
                }
                traveled=Mathf.Max(0,traveled-cost);
                node=following;
            }
        }
    }
}
