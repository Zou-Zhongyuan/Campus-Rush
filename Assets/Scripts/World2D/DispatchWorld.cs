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
        world.EndFrame();
    }
    void Navigation(Rider rider,List<Stop> route,Color color,float width,Stop returnPreview=null)
    {
        int node=rider.node;
        float traveled=0;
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
                        if(stop==returnPreview)
                        {
                            float length=Vector2.Distance(start,end);
                            for(float dash=0;dash<length;dash+=14)
                                world.Segment(Vector2.Lerp(start,end,dash/length),
                                    Vector2.Lerp(start,end,Mathf.Min(dash+7,length)/length),ReturnPreviewColor,width,4);
                        }
                        else
                        {
                            world.Segment(start,end,new Color32(255,250,221,220),width+3,2);
                            world.Segment(start,end,color,width,returnPreview==null?3:4);
                        }
                        from=points[i];
                    }
                }
                traveled=Mathf.Max(0,traveled-cost);
                node=following;
            }
        }
    }
}
