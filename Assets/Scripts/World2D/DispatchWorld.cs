using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    CampusWorld world;
    readonly List<Vector2> leg=new List<Vector2>();
    bool HazardActive => simulation.level==1 && !simulation.challenge && simulation.clock>=CrowdStart && simulation.clock<CrowdEnd
        || simulation.level==2 && simulation.clock>=RushStart && simulation.clock<RushEnd;

    void LateUpdate()
    {
        int scene=InGame ? simulation.endless!=null?4:simulation.level+1 : 0;
        bool restart=reloadWorld && InGame;
        reloadWorld=false;
        if(GameSession.Instance.ChangeScene(scene,restart))
        {
            if(page) page.gameObject.SetActive(false);
            Refresh();
            return;
        }
        if(!world) world=Camera.main.GetComponent<CampusWorld>();
        world.BeginFrame(InGame?simulation.level:2,InGame && overview,reducedMotion);
        if(!InGame) world.Diorama(reducedMotion);
        else
        {
            LayoutRiders();
            for(int i=0;i<simulation.riders.Length;i++)
            {
                var rider=simulation.riders[i];
                Vector2 point=RiderPoint(i);
                if(Mathf.Abs(riderPoints[i].x-rider.previousMapX)>.001f) rider.facesLeft=riderPoints[i].x<rider.previousMapX;
                rider.previousMapX=riderPoints[i].x;
                world.ShowRider(i,rider.art,point,rider.facesLeft,rider.route.Count,rider.dashUntil>simulation.clock,reducedMotion);
                if(rider.route.Count>0 && !(CanSend && Current==rider)) Navigation(rider,rider.route,Time.unscaledTime<flashUntil?Gold:RiderColors[i]);
            }
            world.Traffic(simulation,HazardActive,reducedMotion,paused || screen!=View.Game ||
                simulation.finished || !simulation.running || PresentedDraft,OnRoadContact);
            DrawStroke();
            Feedback();
            if(CanSend)
            {
                var preview=simulation.Plan(Current);
                var home=new Stop{waypoint=simulation.NearestCanteen(preview.Last().Node)};
                preview.Add(home);
                Navigation(Current,preview,Gold,home);
            }
        }
        RenderPage();
        world.EndFrame();
    }

    void HighlightStops(Order order,RectTransform card)
    {
        Vector2 cursor=Input.mousePosition;
#if CAMPUS_CAPTURE
        if(captureActive) cursor=captureHover?RectTransformUtility.WorldToScreenPoint(null,captureHover.position):Vector2.zero;
#endif
        if(!RectTransformUtility.RectangleContainsScreenPoint(card,cursor)) return;
        world.Ring(simulation.positions[order.pickup],Mint);
        world.Ring(simulation.positions[order.drop],Gold);
    }

    // Separate sprites at shared stops, including the instant a rider departs.
    // Routing, collision checks and ETA continue to use simulation.Marker.
    readonly Vector2[] riderPoints=new Vector2[RiderColors.Length];
    readonly float[] riderOffsets=new float[RiderColors.Length];
    Vector2 RiderPoint(int index) => riderPoints[index]+Vector2.right*riderOffsets[index];

    void LayoutRiders()
    {
        var riders=simulation.riders;
        for(int i=0;i<riders.Length;i++)
        {
            riderPoints[i]=simulation.Marker(riders[i]);
            riderOffsets[i]=0;
        }
        for(int i=0;i<riders.Length;i++)
        for(int j=i+1;j<riders.Length;j++)
        {
            Vector2 delta=riderPoints[j]-riderPoints[i];
            if(Mathf.Abs(delta.y)>=2 || Mathf.Abs(delta.x)>=2.5f) continue;
            // Preserve the 2.5-unit spacing between two parked riders.
            float gap=2.5f*Mathf.Clamp01(2-Mathf.Abs(delta.y));
            float shift=Mathf.Max(0,gap-Mathf.Abs(delta.x))*.5f;
            if(delta.x<0) shift=-shift;
            riderOffsets[i]-=shift;
            riderOffsets[j]+=shift;
        }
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
                    if(leg.Count==0) leg.Add(from);
                    for(int i=segment;i<points.Length;i++)
                    {
                        var point=points[i];
                        if(point!=leg[leg.Count-1]) leg.Add(point);
                    }
                }
                traveled=Mathf.Max(0,traveled-cost);
                node=following;
            }
            bool preview=returnPreview!=null;
            bool empty=preview ? stop==returnPreview : rider.Returning;
            bool dim=!preview && simulation.selected.Count>0;
            float offset=preview ? (empty ? 7.4f : -2.2f) : (empty ? 4.2f : -2f);
            // Reverse dotted geometry so its lane uses the same frame as the outbound trip.
            if(empty) leg.Reverse();
            float width=preview ? (empty ? 4.2f : 5.5f) :
                dim ? 3.2f : empty ? 3f : 4.5f;
            Color core=color;
            if(preview && empty) core=new Color32(115,65,197,245);
            if(!preview) core.a=dim ? .42f : empty ? .65f : 1f;
            if(!empty && !dim)
                world.Polyline(leg,new Color32(255,251,232,235),preview ? 8.5f : 6f,
                    4,null,offset);
            world.Polyline(leg,core,width,5,
                empty ? -phase : phase,offset,!empty);
        }
    }
}
