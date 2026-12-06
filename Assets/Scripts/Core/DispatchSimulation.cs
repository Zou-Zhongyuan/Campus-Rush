using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public sealed class DispatchSimulation
{
    internal class Order
    {
        public int pickup, drop, release, due, fee, state;
        public float payout, deliveredAt, sentAt=-1, pickedAt=-1;
        public string courier;
        public Order(int p,int d,int r,int t,int f)
        { pickup=p; drop=d; release=r; due=t; fee=f; }
    }
    internal class Stop
    {
        public Order order;
        public bool pickup;
        public int waypoint=-1;
        public int Node => waypoint>=0 ? waypoint : pickup ? order.pickup : order.drop;
    }
    internal class Rider
    {
        public string name, art;
        public int capacity, node;
        public bool facesLeft, repositioning;
        public float speed, arrival, departure, displayOffset, previousMapX;
        public bool Returning => route.Count>0 && Load==0;
        public List<Stop> route = new List<Stop>();
        public Rider(string n,int c,float s,int start)
        { art=n; name=n=="swift"?"Naiwa":n=="cargo"?"Lulu":"Feidudu"; capacity=c; speed=s; node=start; }
        public int Load => route.Count(s=>s.order!=null && !s.pickup);
    }
    internal string[] names;
    internal Vector2[] positions;
    internal float[,] roads, distance;
    internal int[,] next;
    internal int[] canteens;
    internal Order[] orders;
    internal Rider[] riders;
    internal readonly List<Order> selected = new List<Order>();
    internal readonly string[] titles={"Dormitory Run","Lunch Rush","Dinner Peak"};
    internal readonly int[] limits={86,88,135};
    internal readonly int[,] stars={{43,47,50},{61,69,76},{65,73,80}};
    internal int level, riderIndex;
    internal float clock, income;
    internal bool running, finished, reversed;
    internal bool IsBridge(int a,int b) => level==2 && ((a==2 && b==22)||(a==22 && b==2));

    // Integrate the distance covered before, during and after the slow period.
    internal float EdgeArrival(int a,int b,float speed,float start)
    {
        float seconds=roads[a,b]/speed;
        if(!IsBridge(a,b) || start>=RushEnd) return start+seconds;
        float clear=Mathf.Max(0,RushStart-start);
        if(seconds<=clear) return start+seconds;
        float slowed=Mathf.Min((seconds-clear)/BridgeSpeed,RushEnd-(start+clear));
        return start+seconds+slowed*(1-BridgeSpeed);
    }
    internal float EdgeProgress(int a,int b,float speed,float start)
    {
        float duration=Mathf.Max(0,clock-start);
        if(IsBridge(a,b)) duration-=(1-BridgeSpeed)*Mathf.Max(0,Mathf.Min(clock,RushEnd)-Mathf.Max(start,RushStart));
        return Mathf.Clamp01(duration*speed/roads[a,b]);
    }
    internal float Arrival(int node,int target,float speed,float start)
    {
        while(node!=target)
        {
            int following=next[node,target];
            start=EdgeArrival(node,following,speed,start);
            node=following;
        }
        return start;
    }

    internal Order[] ChallengeManifest(int index)
    {
        if(index==0) return new[]{
            new Order(0,3,0,16,9),new Order(0,2,0,16,6),new Order(0,2,0,16,6),
            new Order(0,3,44,62,9),new Order(0,2,44,60,7),new Order(0,3,44,81,7)
        };
        return new[]{
            new Order(0,3,0,21,10),new Order(0,1,0,28,6),new Order(0,2,0,16,6),
            new Order(0,3,48,69,10),new Order(0,2,48,70,6),new Order(0,1,48,61,6)
        };
    }

    internal void ToggleFocus()
    {
        if(running && !finished && (challenge || level!=0 || firstDispatchDone) && focusLeft>0) focusActive=!focusActive;
    }

    internal float ShiftDelta(float realSeconds)
    {
        if(!focusActive) return realSeconds;
        float slowed=Mathf.Min(realSeconds,focusLeft);
        focusLeft-=slowed;
        if(focusLeft<=0) focusActive=false;
        return realSeconds-slowed+slowed*.35f;
    }

    internal void RecordReceipt(Order order)
    {
        int position=receipts.FindIndex(other=>other.deliveredAt<order.deliveredAt);
        if(position<0) receipts.Add(order);
        else receipts.Insert(position,order);
    }

    internal bool CrossingChoice(Rider rider) => level==2 && running && selected.Count==1 &&
        selected[0].pickup==2 && selected[0].drop==22 && rider.Load==0;

    internal void Road(int a,int b,float cost,bool both=true)
    {
        roads[a,b]=cost;
        if(both) roads[b,a]=cost;
    }
    internal void Setup(int index,bool special=false)
    {
        southRoad=false; receipts.Clear(); challenge=special; focusActive=false; focusLeft=FocusBudget;
        contractEarned=false; contractOrders.Clear(); level=index; firstDispatchDone=false;
        clock=income=0; running=finished=reversed=false; selected.Clear(); riderIndex=0;
        if(index==0)
        {
            names=new[]{"D6 Dining","Junction","D1 Hostel","D5 Hostel"};
            roads=new float[4,4]; Road(0,1,3); Road(1,2,6); Road(1,3,15);
            orders=new[]{new Order(0,2,0,23,5),new Order(0,2,0,23,5),new Order(0,3,0,17,10),
                new Order(0,2,22,39,4),new Order(0,2,22,39,4),
                new Order(0,2,43,77,8),new Order(0,3,43,73,7),new Order(0,3,43,73,7)};
        }
        else if(index==1)
        {
            names=new[]{"Academic Conference Centre","A1 Block","A2 Block","A3 Block"};
            roads=new float[4,4]; Road(0,1,6); Road(0,2,9); Road(1,2,9,false);
            Road(2,1,12,false); Road(0,3,24);
            orders=new[]{new Order(0,1,0,26,10),new Order(0,1,0,26,10),new Order(0,3,0,23,18),
                new Order(0,1,23,55,5),new Order(0,2,23,41,5),
                new Order(0,1,49,82,10),new Order(0,3,49,71,18)};
        }
        else
        {
            names=new[]{"B1 Canteen","Junction","LY3 Dining","LY2 Hostel","LY4 Hostel","A1 Block","A2 Block"};
            roads=new float[7,7]; Road(0,1,4); Road(1,2,4); Road(2,3,4);
            Road(2,4,8); Road(0,6,8); Road(5,6,6);
            orders=new[]{new Order(2,3,0,35,8),new Order(0,4,10,30,10),new Order(2,4,20,56,6),
                new Order(0,5,32,71,8),new Order(2,3,36,71,7),new Order(0,5,44,67,10),
                new Order(0,6,46,109,9),new Order(2,22,52,90,4),new Order(0,4,65,99,10),
                new Order(2,3,78,123,8)};
        }
        if(challenge) orders=ChallengeManifest(index);
        waveTimes=orders.Select(o=>o.release).Distinct().OrderBy(t=>t).ToArray();
        AlignCampus();
        int count=names.Length;
        // Retain the scenario's timed core roads. Price added campus links by their drawn length.
        if(index==2)
            for(int a=0;a<count;a++)
            for(int b=0;b<count;b++)
                if((a>=7 || b>=7) && roads[a,b]>0 && !((a==22 && b==2) || (a==2 && b==22)))
                    roads[a,b]=Mathf.Max(1f,RoadLength(campusRoutes[a*100+b])/12f);
        distance=new float[count,count]; next=new int[count,count];
        for(int i=0;i<count;i++)
        for(int j=0;j<count;j++)
        {
            distance[i,j]=i==j?0:roads[i,j]>0?roads[i,j]:float.PositiveInfinity;
            next[i,j]=i==j || roads[i,j]>0?j:-1;
        }
        for(int k=0;k<count;k++)
        for(int i=0;i<count;i++)
        for(int j=0;j<count;j++)
            if(distance[i,k]+distance[k,j]<distance[i,j])
            { distance[i,j]=distance[i,k]+distance[k,j]; next[i,j]=next[i,k]; }
        canteens=Enumerable.Range(0,count).Where(node=>
            names[node].EndsWith("Dining") || names[node].EndsWith("Canteen")
            || names[node]=="Academic Conference Centre").ToArray();
        riders=index==2
            ? new[]{new Rider("swift",1,1.8f,0),new Rider("cargo",2,1,0),new Rider("cruise",2,1.25f,2)}
            : new[]{new Rider("swift",1,1.8f,0),new Rider("cargo",2,1,0)};
    }
    internal void StageRider(Rider rider,int target)
    {
        if(!running || level!=2 || rider.route.Count!=0 || rider.node==target) return;
        rider.repositioning=true;
        rider.route.Add(new Stop{waypoint=target});
        rider.departure=clock;
        rider.arrival=Arrival(rider.node,target,rider.speed,clock);
        Sound?.Invoke("send",.55f);
    }

    internal int NearestCanteen(int node) => canteens.OrderBy(stop=>distance[node,stop]).First();

    internal float Fee(Order order,float time)
    { return time>limits[level]?0:time<=order.due?order.fee:order.fee*.5f; }

    internal bool CanAssign(Rider rider) => rider.route.Count==0 || rider.Returning || level==2;

    internal void Advance(float time)
    {
        if(finished) return;
        int previousStars=EarnedStars();
        int previousReceipts=receipts.Count;
        float lastDelivery=0;
        float beforeAdvance=clock;
        clock=Mathf.Min(time,limits[level]);
        foreach(var rider in riders)
        {
            while(rider.route.Count>0 && rider.arrival<=clock)
            {
                Stop stop=rider.route[0];
                rider.node=stop.Node;
                if(stop.order!=null && !stop.pickup)
                {
                    stop.order.deliveredAt=rider.arrival;
                    stop.order.state=2;
                    stop.order.payout=Fee(stop.order,rider.arrival);
                    income+=stop.order.payout;
                    if(contractOrders.Contains(stop.order) && contractOrders.All(o=>o.state==2 && o.payout==o.fee))
                        contractEarned=true;
                    lastDelivery=Mathf.Max(lastDelivery,rider.arrival);
                    RecordReceipt(stop.order);
                    Delivered?.Invoke(stop.order);
                }
                if(stop.pickup) stop.order.pickedAt=rider.arrival;
                rider.route.RemoveAt(0);
                if(rider.route.Count==0 && stop.order!=null && !stop.pickup)
                    rider.route.Add(new Stop{waypoint=NearestCanteen(rider.node)});
                if(rider.route.Count>0)
                {
                    rider.departure=rider.arrival;
                    rider.arrival=Arrival(rider.node,rider.route[0].Node,rider.speed,rider.departure);
                }
            }
        }
        if(clock<limits[level])
        {
            foreach(int release in waveTimes)
                if(beforeAdvance<release && release<=clock) { Sound?.Invoke("incoming",.7f); break; }
        }
        if(receipts.Count>previousReceipts) Sound?.Invoke("deliver",.55f);
        if(EarnedStars()>previousStars) { StarEarned?.Invoke(); Sound?.Invoke("star",.7f); }
        bool allDelivered=orders.All(order=>order.state==2);
        if(allDelivered) clock=lastDelivery;
        if(allDelivered || clock>=limits[level])
        {
            running=false; finished=true;
            Settled?.Invoke();
            Sound?.Invoke(EarnedStars()>0?"win":"late",.8f);
        }
    }
    internal (int node,float eta,int from,float departure) NextRoadNode(Rider rider)
    {
        int goal=rider.route[0].Node;
        int node=rider.node;
        float eta=rider.departure;
        while(node!=goal)
        {
            int following=next[node,goal];
            float departure=eta;
            eta=EdgeArrival(node,following,rider.speed,eta);
            if(eta>=clock) return (following,eta,node,departure);
            node=following;
        }
        return (goal,clock,goal,clock);
    }
    internal List<Stop> Plan(Rider rider) => Plan(rider,southRoad);

    internal List<Stop> Plan(Rider rider,bool takeSouthRoad)
    {
        var route=new List<Stop>(rider.route);
        var batch=selected.ToList();
        if(reversed) batch.Reverse();
        if(rider.Returning)
        {
            route.Clear();
            route.Add(new Stop{waypoint=NextRoadNode(rider).node});
        }
        if(rider.Load>0 && batch.Count==1 && !reversed && level==2)
        {
            var anchor=NextRoadNode(rider);
            if(route[0].Node!=anchor.node) route.Insert(0,new Stop{waypoint=anchor.node});
            route.Insert(1,new Stop{order=batch[0],pickup=true});
            route.Add(new Stop{order=batch[0],pickup=false});
            return route;
        }
        foreach(var order in batch) route.Add(new Stop{order=order,pickup=true});
        if(takeSouthRoad && CrossingChoice(rider))
        {
            route.Add(new Stop{waypoint=0});
            route.Add(new Stop{waypoint=5});
        }
        foreach(var order in batch) route.Add(new Stop{order=order,pickup=false});
        return route;
    }
    internal IEnumerable<(Order order,float eta)> Estimates(Rider rider,List<Stop> route)
    {
        float time=clock;
        int node=rider.node;
        for(int i=0;i<route.Count;i++)
        {
            var stop=route[i];
            if(i==0 && rider.route.Count>0)
                time=stop==rider.route[0]?rider.arrival:NextRoadNode(rider).eta;
            else
                time=Arrival(node,stop.Node,rider.speed,time);
            node=stop.Node;
            if(stop.order!=null && !stop.pickup) yield return (stop.order,time);
        }
    }
    internal string DispatchTiming(Rider rider)
    {
        if(!CanAssign(rider)) return "Unavailable · busy";
        if(rider.Load+selected.Count>rider.capacity) return "Over capacity";
        float slack=Estimates(rider,Plan(rider)).Min(item=>item.order.due-item.eta);
        if(slack<0) return "Late · at least one order";
        if(rider.Returning)
        {
            float untilTurn=Mathf.Max(0,NextRoadNode(rider).eta-clock);
            return $"Redirect in ≤ {untilTurn:0.0}s";
        }
        if(rider.route.Count>0)
        {
            float untilUpdate=Mathf.Max(0,NextRoadNode(rider).eta-clock);
            return $"On time · recheck in {untilUpdate:0.0}s";
        }
        float safeWait=Mathf.Floor(slack*10)/10;
        if(slack<3) return $"Tight · send in ≤ {safeWait:0.0}s";
        return $"On time · send in ≤ {safeWait:0.0}s";
    }

    internal void Confirm(Rider rider,List<Stop> route)
    {
        if(!running || selected.Count==0 || rider.Load+selected.Count>rider.capacity
            || !CanAssign(rider)) return;
        if(!contractEarned && (contractOrders.Count==0 || contractOrders.All(o=>o.state==2)))
        {
            if(level==0 && selected.Count==2 && selected[0].drop==selected[1].drop ||
               level==1 && selected.Count==2 && selected[0].drop!=selected[1].drop)
            { contractOrders.Clear(); contractOrders.AddRange(selected); }
            if(level==2 && selected.Any(o=>o.drop==22))
            { contractOrders.Clear(); contractOrders.Add(selected.First(o=>o.drop==22)); }
        }
        foreach(var order in selected)
        { order.state=1; order.sentAt=clock; order.courier=rider.name; }
        if(rider.route.Count==0)
        {
            rider.departure=clock;
            rider.arrival=Arrival(rider.node,route[0].Node,rider.speed,clock);
        }
        else if(route[0]!=rider.route[0])
        {
            var anchor=NextRoadNode(rider);
            rider.node=anchor.from;
            rider.departure=anchor.departure;
            rider.arrival=anchor.eta;
        }
        if(!firstDispatchDone) FirstDispatch?.Invoke(selected[0],rider);
        rider.repositioning=false; rider.route=route; selected.Clear(); southRoad=false; reversed=false; firstDispatchDone=true;

    }
#if UNITY_EDITOR || CAMPUS_CAPTURE
    internal void ReferenceDispatch(float time,int riderIndex,bool reverse,params int[] orderIndices)
    {
        Advance(time);
        selected.AddRange(orderIndices.Select(i=>orders[i-1]));
        if(selected.Any(o=>o.state!=0 || o.release+5>clock))
            throw new InvalidOperationException("Invalid reference order selection.");
        reversed=reverse;
        var rider=riders[riderIndex];
        Confirm(rider,Plan(rider));
        if(selected.Count!=0) throw new InvalidOperationException("Reference dispatch rejected.");
    }
    public void VerifyReferenceShifts()
    {
        Setup(0); running=true;
        ReferenceDispatch(5,0,false,3);
        Advance(21);
        var redirecting=riders[0];
        if(!redirecting.Returning) throw new InvalidOperationException("Expected a returning rider.");
        var beforeRedirect=Marker(redirecting);
        selected.Add(orders[0]);
        var redirect=Plan(redirecting);
        if(redirect[0].Node!=1) throw new InvalidOperationException("Redirect skipped the next junction.");
        float expectedArrival=Estimates(redirecting,redirect).Single().eta;
        Confirm(redirecting,redirect);
        if(Vector2.Distance(beforeRedirect,Marker(redirecting))>0.01f)
            throw new InvalidOperationException("Redirect moved the rider off the current road.");
        Advance(expectedArrival+0.01f);
        if(orders[0].state!=2 || orders[0].payout!=2.5f)
            throw new InvalidOperationException("Redirect ETA or late payout is incorrect.");

        Setup(0); running=true;
        ReferenceDispatch(5,0,false,3); ReferenceDispatch(6,1,false,1,2);
        ReferenceDispatch(27,1,false,4,5);
        ReferenceDispatch(48,0,false,6); ReferenceDispatch(49,1,false,7,8);
        VerifyResult();

        Setup(1); running=true;
        ReferenceDispatch(5,0,false,3); ReferenceDispatch(6,1,false,1,2);
        Advance(28);
        selected.AddRange(new[]{orders[3],orders[4]});
        if(!DispatchTiming(riders[1]).StartsWith("Late") || DispatchTiming(riders[0])!="Over capacity")
            throw new InvalidOperationException("Lunch Rush should flag the late sequence and naiwa’s capacity.");
        reversed=true;
        if(!DispatchTiming(riders[1]).StartsWith("On time"))
            throw new InvalidOperationException("Lunch Rush should flag the reversed sequence as on time.");
        selected.Clear();
        ReferenceDispatch(28,1,true,4,5);
        ReferenceDispatch(54,0,false,7); ReferenceDispatch(56,1,false,6);
        VerifyResult();

        for(int variant=0;variant<2;variant++)
        {
            Setup(variant,true); running=true;
            ReferenceDispatch(5,0,false,1);
            ReferenceDispatch(5,1,variant==1,2,3);
            float wave=variant==0?49:53;
            ReferenceDispatch(wave,0,false,4);
            ReferenceDispatch(wave,1,variant==1,5,6);
            VerifyResult();
        }
        Setup(2); running=true;
        foreach(float start in new[]{30f,50f,55f,68f,75f,82f})
        {
            float eta=EdgeArrival(22,2,1,start);
            clock=eta-.01f;
            if(EdgeProgress(22,2,1,start)>=1) throw new InvalidOperationException("Early bridge arrival.");
            clock=eta;
            if(Mathf.Abs(EdgeProgress(22,2,1,start)-1)>.0001f) throw new InvalidOperationException("Bridge movement disagrees with ETA.");
        }
        clock=0;
        // Compare both choices from the same dispatch, then drive the detour to its predicted arrival.
        Advance(55); selected.Add(orders[7]);
        var crossRider=riders[2];
        float bridgeEta=Estimates(crossRider,Plan(crossRider,false)).Single().eta;
        var bypass=Plan(crossRider,true);
        float bypassEta=Estimates(crossRider,bypass).Single().eta;
        Debug.Log($"Lake crossing at 55s: bridge {bridgeEta:0.00}s, south road {bypassEta:0.00}s.");
        if(bypassEta>=bridgeEta || Arrival(2,22,crossRider.speed,75)>=
            Arrival(5,22,crossRider.speed,Arrival(0,5,crossRider.speed,Arrival(2,0,crossRider.speed,75))))
            throw new InvalidOperationException("Crossing choices should favor different roads during and after rush.");
        int roadNode=2;
        foreach(var stop in bypass)
        {
            while(roadNode!=stop.Node)
            {
                int following=next[roadNode,stop.Node];
                if(IsBridge(roadNode,following)) throw new InvalidOperationException("South road preview uses the bridge.");
                roadNode=following;
            }
        }
        Confirm(crossRider,bypass); Advance(bypassEta-.01f);
        if(orders[7].state!=1) throw new InvalidOperationException("Detour arrived early.");
        Advance(bypassEta+.01f);
        if(orders[7].state!=2 || Mathf.Abs(orders[7].deliveredAt-bypassEta)>.001f)
            throw new InvalidOperationException("Detour arrival differs from preview.");
        Setup(2); running=true;
        var scout=riders[0];
        StageRider(scout,2);
        float stageEta=scout.arrival;
        Advance(stageEta-.01f);
        if(!scout.Returning || scout.Load!=0) throw new InvalidOperationException("Staging lost its route.");
        Advance(stageEta+.01f);
        if(scout.node!=2 || scout.route.Count!=0 || orders.Any(o=>o.state!=0) || income!=0)
            throw new InvalidOperationException("Staging changed orders or failed to park at LY3.");
        Setup(2); running=true;
        ToggleFocus();
        if(!Mathf.Approximately(ShiftDelta(2),.7f) || focusLeft!=6)
            throw new InvalidOperationException("Focus rate or consumption is incorrect.");
        ToggleFocus();
        if(ShiftDelta(1)!=1 || focusLeft!=6) throw new InvalidOperationException("Focus consumed while off.");
        ToggleFocus();
        if(!Mathf.Approximately(ShiftDelta(8),4.1f) || focusActive || focusLeft!=0)
            throw new InvalidOperationException("Focus failed to return to real time.");
        Setup(2); running=true;
        if(next[0,5]!=6 || next[0,6]!=6 || next[22,2]!=2 || next[22,3]!=2)
            throw new InvalidOperationException("B1 should use the south road and Conference should use the lake bridge to LY.");
        ReferenceDispatch(5,2,false,1); ReferenceDispatch(15,0,false,2);
        Advance(25);
        if(!riders[0].Returning || riders[0].route[0].Node!=2)
            throw new InvalidOperationException("naiwa should return from LY5 to LY3 after collecting at B1.");
        ReferenceDispatch(25,2,false,3); ReferenceDispatch(37,1,false,4);
        ReferenceDispatch(41,2,false,5); ReferenceDispatch(49,0,false,6);
        ReferenceDispatch(57,2,false,8); ReferenceDispatch(60,1,false,7);
        ReferenceDispatch(70,0,false,9); ReferenceDispatch(91,2,false,10);
        VerifyResult();
    }
    internal void VerifyResult()
    {
        float finalArrival=riders.SelectMany(rider=>Estimates(rider,rider.route)).Max(item=>item.eta);
        Advance(finalArrival-.01f);
        if(finished) throw new InvalidOperationException("Shift ended before the final delivery.");
        Advance(finalArrival+.01f);
        if(orders.Any(o=>string.IsNullOrEmpty(o.courier) || o.sentAt<o.release || o.pickedAt<o.sentAt || o.deliveredAt<o.pickedAt))
            throw new InvalidOperationException("Dispatch history has a missing rider or invalid timestamps.");
        if(receipts.Count!=orders.Length || receipts.Distinct().Count()!=orders.Length ||
            !receipts.SequenceEqual(receipts.OrderByDescending(o=>o.deliveredAt)) || receipts.Sum(o=>o.payout)!=income)
            throw new InvalidOperationException("Delivery receipts do not reconcile with the shift.");
        int expected=orders.Sum(o=>o.fee);
        if(!contractEarned || orders.Any(o=>o.state!=2) || income!=expected || income<StarTarget(2)
            || !finished || running || Mathf.Abs(clock-finalArrival)>.001f || clock>=limits[level])
            throw new InvalidOperationException($"{titles[level]} expected full payout RM{expected} and immediate settlement; earned RM{income}.");
        Debug.Log($"Campus Rush reference shift: {ShiftName} delivered all {orders.Length} orders on time, earned RM{income}, and settled immediately at {clock:0.0}s.");
    }
#endif
    internal static float RoadLength(Vector2[] points)
    {
        float length=0;
        for(int i=1;i<points.Length;i++) length+=Vector2.Distance(points[i-1],points[i]);
        return length;
    }
    internal Vector2 RoadPosition(Vector2[] points,float progress,out int nextPoint)
    {
        float remaining=RoadLength(points)*Mathf.Clamp01(progress);
        for(nextPoint=1;nextPoint<points.Length;nextPoint++)
        {
            float segment=Vector2.Distance(points[nextPoint-1],points[nextPoint]);
            if(segment>0 && remaining<=segment)
                return Vector2.Lerp(points[nextPoint-1],points[nextPoint],remaining/segment);
            remaining-=segment;
        }
        return points[points.Length-1];
    }
    internal Vector2 Marker(Rider rider)
    {
        if(rider.route.Count==0) return positions[rider.node];
        var edge=NextRoadNode(rider);
        if(edge.from==edge.node) return positions[edge.node];
        return RoadPosition(campusRoutes[edge.from*100+edge.node],EdgeProgress(edge.from,edge.node,rider.speed,edge.departure),out _);
    }
    internal static readonly Rect CampusRect=new Rect(20,94,660,495);
    internal readonly Dictionary<int,Vector2[]> campusRoutes=new Dictionary<int,Vector2[]>();
    internal static Vector2 MapPoint(float x,float y)
    {
        return new Vector2(CampusRect.x+x/1448f*CampusRect.width,
            CampusRect.y+y/1086f*CampusRect.height);
    }
    internal void Path(int a,int b,params int[] bends)
    {
        var points=new List<Vector2>{positions[a]};
        for(int i=0;i<bends.Length;i+=2) points.Add(MapPoint(bends[i],bends[i+1]));
        points.Add(positions[b]);
        campusRoutes[a*100+b]=points.ToArray();
        points.Reverse();
        campusRoutes[b*100+a]=points.ToArray();
    }
    internal void AlignCampus()
    {
        campusRoutes.Clear();
        if(level==0)
        {
            positions=new[]{MapPoint(1114,278),MapPoint(1114,293),MapPoint(1188,259),MapPoint(1000,139)};
            Path(0,1); Path(1,2,1150,280,1168,254);
            Path(1,3,1077,280,1050,248,1051,216,1058,180,1002,158);
        }
        else if(level==1)
        {
            positions=new[]{MapPoint(190,850),MapPoint(392,873),MapPoint(520,834),MapPoint(650,820)};
            Path(0,1,198,877,307,920,345,899);
            Path(0,2,198,877,307,920,392,873,455,849);
            Path(1,2,455,849);
            var direct=campusRoutes[102];
            Path(2,1,526,860,460,878,409,906,392,895);
            campusRoutes[102]=direct;
            Path(0,3,198,877,307,920,392,873,455,849,520,834,587,824);
        }
        else
        {
            positions=new[]{MapPoint(1190,550),MapPoint(971,390),MapPoint(577,323),
                MapPoint(418,212),MapPoint(865,324),MapPoint(392,873),MapPoint(520,834)};
            Path(0,1,1064,550,1054,477,1021,439);
            Path(1,2,872,334,760,321,631,323);
            Path(2,3,525,326,418,336,414,255);
            Path(2,4,631,323,760,321);
            AddCampusStops();
            Path(0,6,1125,550,1064,550,1050,695,1028,885,958,861,900,847,790,820,655,820);
            Path(5,6,455,849);
        }
    }
    internal void AddCampusStops()
    {
        string[] extra={"LY1 Hostel","LY4 Hostel","LY6 Hostel","LY7 Hostel","LY8 Hostel","LY9 Hostel",
            "D1 Hostel","D2 Hostel","D3 Hostel","D4 Hostel","D5 Hostel","D6 Dining",
            "A3 Block","A4 Block","A5 Block","Academic Conference Centre"};
        names[4]="LY5 Hostel";
        names=names.Concat(extra).ToArray();
        positions=positions.Concat(new[]{
            MapPoint(312,320),MapPoint(744,319),MapPoint(304,206),MapPoint(414,205),
            MapPoint(638,204),MapPoint(756,205),MapPoint(1188,259),MapPoint(1245,441),
            MapPoint(1085,435),MapPoint(900,244),MapPoint(1000,139),MapPoint(1114,291),
            MapPoint(650,820),MapPoint(790,820),MapPoint(903,846),MapPoint(190,850)
        }).ToArray();
        var original=roads;
        roads=new float[names.Length,names.Length];
        for(int i=0;i<7;i++)
        for(int j=0;j<7;j++) roads[i,j]=original[i,j];

        Road(2,7,8); Path(2,7,526,325,418,336,343,353);
        Road(2,8,5); Path(2,8,631,323);
        Road(7,9,4); Path(7,9,292,269);
        Road(3,10,4); Path(3,10);
        Road(8,11,5); Path(8,11,633,321,633,207);
        Road(8,12,5); Path(8,12,751,278,753,235);
        Road(18,13,6); Path(18,13,1161,282,1168,254);
        Road(15,14,6); Path(15,14,1150,442,1200,442);
        Road(1,15,5); Path(1,15,1002,421,1033,442);
        Road(1,16,7); Path(1,16,873,336,883,278);
        Road(16,17,6); Path(16,17,1043,241,1051,183,1002,158);
        Road(1,18,6); Path(1,18,1041,321,1077,280);
        Road(6,19,4); Path(6,19,573,825,615,821);
        Road(19,20,4); Path(19,20,700,818,753,819);
        Road(20,21,4); Path(20,21,827,827,865,835);
        Road(5,22,8); Path(5,22,307,920,198,877);
        Road(22,2,18);
        Path(22,2,218,820,300,777,390,726,460,683,550,650,620,590,653,551,
            676,530,708,502,744,475,781,455,806,445,823,414,840,384,809,349,
            760,321,631,323);

    }
    internal int EarnedStars() => Enumerable.Range(0,3).Count(i=>income>=StarTarget(i));
    internal readonly List<Order> contractOrders=new List<Order>();
    internal bool contractEarned;
    internal const float FocusBudget=8f;
    internal float focusLeft;
    internal bool focusActive;
    internal readonly List<Order> receipts=new List<Order>();
    internal int[] waveTimes;
    internal bool challenge;
    internal static readonly string[] ChallengeNames={"Hostel move-in","Exam lunch"};
    internal string ShiftName => challenge?ChallengeNames[level]:titles[level];
    internal int StarTarget(int tier) => challenge?(tier==0?30:tier==1?37:44):stars[level,tier];
    internal bool southRoad;
    internal const float RushStart=55, RushEnd=75, BridgeSpeed=.35f;
    internal bool firstDispatchDone;
    public Action<string,float> Sound;
    internal Action<Order> Delivered;
    internal Action<Order,Rider> FirstDispatch;
    public Action Settled, StarEarned;
}
