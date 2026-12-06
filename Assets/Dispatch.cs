using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public partial class Dispatch : MonoBehaviour
{
    class Order
    {
        public int pickup, drop, release, due, fee, state;
        public float payout, deliveredAt, sentAt=-1, pickedAt=-1;
        public string courier;
        public Order(int p,int d,int r,int t,int f)
        { pickup=p; drop=d; release=r; due=t; fee=f; }
    }
    class Stop
    {
        public Order order;
        public bool pickup;
        public int waypoint=-1;
        public int Node => waypoint>=0 ? waypoint : pickup ? order.pickup : order.drop;
    }
    class Rider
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
    string[] names;
    Vector2[] positions;
    float[,] roads, distance;
    int[,] next;
    int[] canteens;
    Order[] orders;
    Rider[] riders;
    readonly List<Order> selected = new List<Order>();
    readonly string[] titles={"Dormitory Run","Lunch Rush","Dinner Peak"};
    readonly int[] limits={86,88,135};
    readonly int[,] stars={{43,47,50},{61,69,76},{65,73,80}};
    int level, riderIndex, unlocked;
    float clock, income;
    bool running, finished, reversed;
    Vector2 orderScroll;
    enum View { Title, HowTo, Game, Logbook, Challenges, Settings, Finale }
    View screen=View.Title;
    View helpReturn=View.Title;
    AudioSource audioSource;
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    readonly int[] bestStars=new int[3];
    GUIStyle heading, titleStyle, subtitleStyle, menuButton, timerStyle, stopTitle;
    GUISkin campusSkin;
    GUIStyle mapLabel, orderTitle, orderDetails, sectionLabel;
    Texture2D selectedCard, urgentCard, normalCard;
    readonly Dictionary<string,Texture2D> campusArt = new Dictionary<string,Texture2D>();
    static Color Ink => new Color32(47,66,61,255);
    static Color Cream => new Color32(255,249,229,255);
    static Color Moss => new Color32(64,113,83,255);

    Texture2D Art(string name)
    {
        if(!campusArt.TryGetValue(name,out var texture))
        {
            texture=Resources.Load<Texture2D>("CampusArt/"+name);
            if(texture!=null) texture.filterMode=FilterMode.Trilinear;
            campusArt[name]=texture;
        }
        return texture;
    }
    void Sprite(string name,Rect rect,bool facesLeft=false)
    {
        var texture=Art(name);
        if(texture==null) return;
        if(facesLeft) GUI.DrawTextureWithTexCoords(rect,texture,new Rect(1,0,-1,1));
        else GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit);
    }
    static void Paint(Rect rect,Color color)
    {
        Color original=GUI.color;
        GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=original;
    }
    static Texture2D Panel(Color fill,Color border)
    {
        const int size=64;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            const float radius=8;
            float dx=Mathf.Max(Mathf.Abs(x-31.5f)-22,0);
            float dy=Mathf.Max(Mathf.Abs(y-32.5f)-21,0);
            float edge=Mathf.Sqrt(dx*dx+dy*dy)-radius;
            Color face=Color.Lerp(fill,Color.white,.075f*y/(size-1));
            Color col=Color.Lerp(face,border,Mathf.Clamp01(edge+1.15f));
            float opacity=Mathf.Clamp01(.5f-edge);
            Color shadow=new Color(.035f,.12f,.10f,.25f*Mathf.Clamp01(3-edge));
            col=Color.Lerp(shadow,col,opacity);
            texture.SetPixel(x,y,col);
        }
        texture.Apply();
        return texture;
    }
    void Theme()
    {
        if(campusSkin!=null) { GUI.skin=campusSkin; return; }
        campusSkin=Instantiate(GUI.skin);
        campusSkin.font=Font.CreateDynamicFontFromOSFont(
            new[]{"Avenir Next","Segoe UI","PingFang SC","Arial"},16);
        campusSkin.label.normal.textColor=Ink;
        campusSkin.label.fontSize=15;
        campusSkin.label.wordWrap=true;
        var rim=new Color32(169,163,132,255);
        var button=campusSkin.button;
        button.normal.background=Panel(new Color32(229,235,214,255),new Color32(135,158,139,255));
        button.hover.background=Panel(new Color32(244,223,166,255),rim);
        button.active.background=Panel(new Color32(211,232,182,255),Moss);
        button.normal.textColor=button.hover.textColor=button.active.textColor=Ink;
        button.border=new RectOffset(13,13,13,13);
        button.padding=new RectOffset(9,9,6,6);
        button.fontSize=13; button.fontStyle=FontStyle.Bold;
        campusSkin.box.normal.background=Panel(Cream,rim);
        campusSkin.box.normal.textColor=Ink;
        campusSkin.box.border=new RectOffset(13,13,13,13);
        campusSkin.box.padding=new RectOffset(10,10,8,8);
        GUI.skin=campusSkin;
        heading=new GUIStyle(campusSkin.label){fontSize=27,fontStyle=FontStyle.Bold};
        mapLabel=new GUIStyle(campusSkin.box){fontSize=13,fontStyle=FontStyle.Bold,
            alignment=TextAnchor.MiddleCenter,padding=new RectOffset(7,7,2,2)};
        orderTitle=new GUIStyle(campusSkin.label){fontSize=15,fontStyle=FontStyle.Bold};
        orderDetails=new GUIStyle(campusSkin.label){fontSize=13,padding=new RectOffset(2,2,0,0),alignment=TextAnchor.MiddleLeft};
        sectionLabel=new GUIStyle(campusSkin.label){fontSize=20,fontStyle=FontStyle.Bold};
        titleStyle=new GUIStyle(campusSkin.label){fontSize=94,fontStyle=FontStyle.Bold};
        subtitleStyle=new GUIStyle(campusSkin.label){fontSize=22};
        menuButton=new GUIStyle(campusSkin.button){fontSize=19,fontStyle=FontStyle.Bold,
            alignment=TextAnchor.MiddleCenter};
        InitPosterStyles();
        timerStyle=new GUIStyle(campusSkin.label){fontSize=22,fontStyle=FontStyle.Bold};
        stopTitle=new GUIStyle(sectionLabel){fontSize=15};
        normalCard=Panel(new Color32(255,246,222,255),rim);
        selectedCard=Panel(new Color32(224,242,201,255),Moss);
        urgentCard=Panel(new Color32(255,224,205,255),new Color32(202,137,114,255));
    }
    const string TutorialKey="CampusRush.ArrowGuide.v3";
    bool guideEnabled, guideRiderPicked;
    int GuideStep => challenge || !guideEnabled || level!=0 || finished || firstDispatchDone ? -1
        : !running ? 0 : selected.Count>0 ? (guideRiderPicked ? 4 : 3) : openStop==0 ? 2 : 1;

    void Awake()
    {
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false;
        audioSource.volume=.55f;
#if CAMPUS_CAPTURE
        var qaSlot=System.Environment.GetEnvironmentVariable("CAMPUS_QA_SLOT");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-campusCapture")>=0 && Guid.TryParse(qaSlot,out var slot))
            careerPrefix="qa."+slot.ToString("N")+".";
#endif
        RestoreCareer();
        Setup(0);
        guideEnabled=!PlayerPrefs.HasKey(TutorialKey);
        screen=View.Title;
        Application.targetFrameRate = 60;
        InitialiseMusic();
#if CAMPUS_CAPTURE
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-campusCapture") >= 0)
            StartCoroutine(CaptureReview());
#endif
    }
    void Play(string name,float volume=1f)
    {
        if(!clips.TryGetValue(name,out var clip))
        {
            clip=Resources.Load<AudioClip>("Audio/"+name);
            clips[name]=clip;
        }
        if(clip==null || audioSource==null) return;
        if(!muted && audioSource.volume>0 && (name=="incoming" || name=="deliver" || name=="star" || name=="win" || name=="send"))
            cueUntil=Mathf.Max(cueUntil,Time.unscaledTime+Mathf.Clamp(clip.length,.18f,.7f));
        audioSource.PlayOneShot(clip,volume);
    }
    void CloseTutorial()
    {
        guideEnabled=false;
        if(reviewing) return;
        PlayerPrefs.SetInt(TutorialKey,1);
        PlayerPrefs.Save();
    }
    void GuideArrow(Rect target)
    {
        if(Event.current.type!=EventType.Repaint) return;
        float pulse=reducedMotion?0:2*Mathf.Sin(Time.unscaledTime*7);
        Vector2 tip=new Vector2(target.xMax-30,target.center.y);
        Vector2 start=tip+new Vector2(24+pulse,0);
        var gold=new Color32(255,195,63,255);
        Line(start,tip,gold,5);
        Line(tip+new Vector2(9,-7),tip,gold,5);
        Line(tip+new Vector2(9,7),tip,gold,5);
    }
    void Road(int a,int b,float cost,bool both=true)
    {
        roads[a,b]=cost;
        if(both) roads[b,a]=cost;
    }
    void Setup(int index,bool special=false)
    {
        southRoad=false; heldDispatchKeys.Clear(); receipts.Clear(); challenge=special; focusActive=false; focusLeft=FocusBudget; ResetDesk(); contractEarned=false; contractOrders.Clear(); level=index; firstDispatchDone=false; guideRiderPicked=false; clock=0; income=0; running=false; finished=false;
        reviewOrder=-1; selected.Clear(); reversed=false; riderIndex=0; openStop=-1; inspectedRider=-1; starBurstUntil=0; startBannerUntil=0; orderScroll=Vector2.zero;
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
        forecastBase=-1; forecastOffset=0;
        LoadSplits();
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
    void StageRider(Rider rider,int target)
    {
        if(!running || level!=2 || rider.route.Count!=0 || rider.node==target) return;
        rider.repositioning=true;
        rider.route.Add(new Stop{waypoint=target});
        rider.departure=clock;
        rider.arrival=Arrival(rider.node,target,rider.speed,clock);
        Play("send",.55f);
    }

    int NearestCanteen(int node) => canteens.OrderBy(stop=>distance[node,stop]).First();

    float Fee(Order order,float time)
    { return time>limits[level]?0:time<=order.due?order.fee:order.fee*.5f; }

    void Update()
    {
        UpdateMusicMix();
        if(riders==null) return;
        if(screen==View.Settings && Input.GetKeyDown(KeyCode.Escape)) { CloseSettings(); return; }
        if(screen!=View.Game) return;
        if(Input.GetKeyDown(KeyCode.Escape) && !finished)
        {
            if(replacementShift>=0) KeepShift();
            else SetPaused(!paused);
            return;
        }
        if (paused) return;
#if CAMPUS_CAPTURE
        if (captureActive) return;
#endif
        for(int i=0;i<riders.Length;i++)
        {
            var rider=riders[i];
            float target=0;
            if(rider.route.Count==0)
            {
                for(int j=0;j<riders.Length;j++)
                    if(i!=j && riders[j].route.Count==0 && riders[j].node==rider.node)
                        target+=j<i?17:-17;
            }
            rider.displayOffset=Mathf.MoveTowards(rider.displayOffset,target,Time.unscaledDeltaTime*125);
        }
        if(!running || FirstDispatchPractice) return;
        if(Input.GetKeyDown(KeyCode.F)) ToggleFocus();
        foreach(var rider in riders) rider.previousMapX=Marker(rider).x;
        Advance(clock+ShiftDelta(Time.unscaledDeltaTime));
        for(int i=0;i<riders.Length;i++)
        {
            float delta=Marker(riders[i]).x-riders[i].previousMapX;
            if(Mathf.Abs(delta)>.001f) riders[i].facesLeft=delta<0;
        }
    }

    bool CanAssign(Rider rider) => rider.route.Count==0 || rider.Returning || level==2;

    void Advance(float time)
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
                    if(watchingFirst && stop.order==guidedOrder)
                    {
                        watchingFirst=false; guidedReceiptUntil=clock+4;
                        CloseTutorial();
                    }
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
                if(beforeAdvance<release && release<=clock) { Play("incoming",.7f); break; }
        }
        if(receipts.Count>previousReceipts) Play("deliver",.55f);
        if(EarnedStars()>previousStars) { starBurstUntil=Time.unscaledTime+1.5f; Play("star",.7f); }
        bool allDelivered=orders.All(order=>order.state==2);
        if(allDelivered) clock=lastDelivery;
        if(allDelivered || clock>=limits[level])
        {
            running=false; finished=true;
            SaveCareer();
            if(!challenge) bestStars[level]=Mathf.Max(bestStars[level],EarnedStars());
            if(!challenge && income>=StarTarget(0)) unlocked=Math.Max(unlocked,Math.Min(2,level+1));
            Play(EarnedStars()>0?"win":"late",.8f);
        }
    }
    (int node,float eta,int from,float departure) NextRoadNode(Rider rider)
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
    List<Stop> Plan(Rider rider) => Plan(rider,southRoad);

    List<Stop> Plan(Rider rider,bool takeSouthRoad)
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
    IEnumerable<(Order order,float eta)> Estimates(Rider rider,List<Stop> route)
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
    string DispatchTiming(Rider rider)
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

    void Confirm(Rider rider,List<Stop> route)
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
        if(!challenge && level==0 && guideEnabled && !firstDispatchDone)
        {
            watchingFirst=true; guidedOrder=selected[0]; guidedRider=rider;
        }
        rider.repositioning=false; rider.route=route; selected.Clear(); southRoad=false; reversed=false; firstDispatchDone=true;

    }
#if UNITY_EDITOR || CAMPUS_CAPTURE
    void ReferenceDispatch(float time,int riderIndex,bool reverse,params int[] orderIndices)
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
        reviewing=true; guideEnabled=false;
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
            Setup(variant,true); StartShift();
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
    void VerifyResult()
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
    static void Line(Vector2 a,Vector2 b,Color color,float width)
    {
        var matrix=GUI.matrix; var previous=GUI.color;
        GUI.color=color;
        GUI.matrix=matrix * Matrix4x4.Translate(a) * Matrix4x4.Rotate(Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,b-a))) * Matrix4x4.Translate(-a);
        GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,(b-a).magnitude,width),Texture2D.whiteTexture);
        GUI.matrix=matrix; GUI.color=previous;
    }
    static float RoadLength(Vector2[] points)
    {
        float length=0;
        for(int i=1;i<points.Length;i++) length+=Vector2.Distance(points[i-1],points[i]);
        return length;
    }
    Vector2 RoadPosition(Vector2[] points,float progress,out int nextPoint)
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
    Vector2 Marker(Rider rider)
    {
        if(rider.route.Count==0) return positions[rider.node];
        var edge=NextRoadNode(rider);
        if(edge.from==edge.node) return positions[edge.node];
        return RoadPosition(campusRoutes[edge.from*100+edge.node],EdgeProgress(edge.from,edge.node,rider.speed,edge.departure),out _);
    }
    void Navigation(Rider rider,List<Stop> route,Color color,float width,Stop returnPreview=null)
    {
        int node=rider.node;
        float traveled=0;
        if(rider.route.Count>0)
        {
            var anchor=NextRoadNode(rider);
            node=anchor.from;
            if(anchor.node!=node) traveled=roads[node,anchor.node]*EdgeProgress(node,anchor.node,rider.speed,anchor.departure);
        }
        foreach(var stop in route)
        {
            while(node!=stop.Node)
            {
                int following=next[node,stop.Node];
                float cost=roads[node,following];
                if(traveled<cost)
                {
                    var points=campusRoutes[node*100+following];
                    Vector2 from=RoadPosition(points,traveled/cost,out int segment);
                    for(int i=segment;i<points.Length;i++)
                    {
                        Vector2 start=MapToScreen(from), end=MapToScreen(points[i]);
                        if(stop==returnPreview)
                        {
                            float length=Vector2.Distance(start,end);
                            for(float dash=0;dash<length;dash+=14)
                                Line(Vector2.Lerp(start,end,dash/length),
                                    Vector2.Lerp(start,end,Mathf.Min(dash+7,length)/length),ReturnPreviewColor,width);
                        }
                        else
                        {
                            Line(start,end,new Color32(255,250,221,220),width+3);
                            Line(start,end,color,width);
                        }
                        from=points[i];
                    }
                }
                traveled=Mathf.Max(0,traveled-cost);
                node=following;
            }
        }
    }
    bool CardButton(Rect rect,string title,string detail,string icon,Texture2D background)
    {
        if(Event.current.type==EventType.Repaint)
        {
            var previous=GUI.color;
            if(GUI.enabled && rect.Contains(Event.current.mousePosition))
                GUI.color=new Color(.95f,.97f,.90f);
            CardFace(rect,background);
            GUI.color=previous;
        }
        bool pressed=GUI.Button(rect,GUIContent.none,GUIStyle.none);
        if(icon!=null) Sprite(icon,new Rect(rect.x+8,rect.y+8,32,32));
        int inset=icon==null?11:46;
        GUI.Label(new Rect(rect.x+inset,rect.y+4,rect.width-inset-8,28),title,orderTitle);
        GUI.Label(new Rect(rect.x+inset,rect.y+31,rect.width-inset-8,rect.height-33),detail,orderDetails);
        return pressed;
    }
    bool RiderCard(Rect rect, Rider rider, int index, bool selected)
    {
        if(Event.current.type==EventType.Repaint)
        {
            var previous=GUI.color;
            if(GUI.enabled && rect.Contains(Event.current.mousePosition))
                GUI.color=new Color(.95f,.97f,.90f);
            CardFace(rect,selected?selectedCard:normalCard);
            GUI.color=previous;
        }
        bool pressed=GUI.Button(rect,GUIContent.none,GUIStyle.none);
        Paint(new Rect(rect.x+5,rect.y+9,3,42),RiderColors[index]);
        Sprite(rider.art,new Rect(rect.x+8,rect.y+6,42,44));
        GUI.Label(new Rect(rect.x+52,rect.y+3,rect.width-58,22),
            $"{rider.name} · {rider.Load}/{rider.capacity}",orderTitle);
        GUI.Label(new Rect(rect.x+52,rect.y+24,rect.width-58,18),RiderStatus(rider),
            new GUIStyle(orderDetails){fontSize=12});
        GUI.Label(new Rect(rect.x+52,rect.y+40,44,16),$"{rider.speed:0.##}×",orderDetails);
        Paint(new Rect(rect.x+52,rect.y+55,30,2),RiderColors[index]);
        if(timingLabel==null) timingLabel=new GUIStyle(orderDetails){fontSize=12,
            fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        string timing=DispatchTiming(rider);
        timingLabel.normal.textColor=timing.StartsWith("On time")?Moss:
            (timing.StartsWith("Tight") || timing.StartsWith("Redirect"))?new Color32(128,80,20,255):
            timing.StartsWith("Late")?new Color32(148,53,39,255):Ink;
        GUI.Label(new Rect(rect.x+8,rect.y+58,rect.width-16,18),timing,timingLabel);
        return pressed;
    }

    static readonly Rect CampusRect=new Rect(20,94,660,495);
    readonly Dictionary<int,Vector2[]> campusRoutes=new Dictionary<int,Vector2[]>();
    static Vector2 MapPoint(float x,float y)
    {
        return new Vector2(CampusRect.x+x/1448f*CampusRect.width,
            CampusRect.y+y/1086f*CampusRect.height);
    }
    void Path(int a,int b,params int[] bends)
    {
        var points=new List<Vector2>{positions[a]};
        for(int i=0;i<bends.Length;i+=2) points.Add(MapPoint(bends[i],bends[i+1]));
        points.Add(positions[b]);
        campusRoutes[a*100+b]=points.ToArray();
        points.Reverse();
        campusRoutes[b*100+a]=points.ToArray();
    }
    void AlignCampus()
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
    void AddCampusStops()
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
    int openStop=-1;
    bool firstDispatchDone;
    bool FirstDispatchPractice => !challenge && level==0 && running && !firstDispatchDone;
    static readonly Rect HintRect=new Rect(12,101,220,83);

    static readonly string[] GuideTitles={"Start the shift","Open D6 orders","Pick the urgent D5 order","Choose a rider","Send the rider"};
    static readonly string[] GuideDetails={
        "The clock waits until your first dispatch.",
        "Click the gold D6 badge.",
        "D5 is farther away and due first. Select order #3.",
        "Check capacity and the on-time estimate.",
        "Follow the gold route, then press Send."
    };
    bool ShowDispatchHint => GuideStep>=0;

    void DispatchHint()
    {
        int step=GuideStep;
        if(step<0) return;
        GUI.Box(HintRect,GUIContent.none);
        GUI.Label(new Rect(23,105,190,19),$"FIRST SHIFT   {step+1}/5",orderDetails);
        GUI.Label(new Rect(23,122,198,23),GuideTitles[step],orderTitle);
        string detail=step==3?(selected.Count>1?"Lulu has two parcel slots. Choose her card.":"Naiwa is fastest. Choose the express rider."):
            step==4?$"Check the stop and ETA, then send {riders[riderIndex].name}.":GuideDetails[step];
        GUI.Label(new Rect(23,147,198,32),detail,orderDetails);
    }

    static readonly Rect MapView=new Rect(0,0,1120,810);
    Vector2 MapToScreen(Vector2 point)
    {
        var view=MapView;
        return new Vector2(
            view.x+(point.x-CampusRect.x)/CampusRect.width*view.width,
            view.y+(point.y-CampusRect.y)/CampusRect.height*view.height);
    }
    static readonly Rect StopPanelRect=new Rect(12,180,240,300);
    static readonly Rect UrgentOrdersRect=new Rect(813,53,295,95);
    bool ShowUrgentOrders => level==2 && running && !finished;

    void UrgentOrders()
    {
        var pending=orders.Where(order=>order.state==0 && order.release<=clock)
            .OrderBy(order=>order.due<clock).ThenBy(order=>order.due).Take(3).ToArray();
        GUI.Box(UrgentOrdersRect,GUIContent.none);
        DeskHeader(new Rect(816,55,289,25),"URGENT ORDERS");
        if(pending.Length==0)
            GUI.Label(new Rect(826,78,272,20),"No orders waiting",orderDetails);
        for(int i=0;i<pending.Length;i++)
        {
            var order=pending[i];
            float remaining=order.due-clock;
            string timing=remaining<0?"Late":$"{Mathf.CeilToInt(remaining)}s left";
            string label=$"#{Array.IndexOf(orders,order)+1}  {BuildingCode(order.pickup)} → {BuildingCode(order.drop)}  ·  {timing}";
            if(compactButton==null) compactButton=new GUIStyle(GUI.skin.button){padding=new RectOffset(4,4,0,0)};
            if(GUI.Button(new Rect(826,81+21*i,269,20),label,compactButton))
            {
                openStop=order.pickup;
                orderScroll=Vector2.zero;
            }
        }
    }

    static readonly Rect DispatchPanelRect=new Rect(230,604,570,201);

    static readonly (string label,int x,int y)[] RoofLabels={
        ("B1",1187,501),("LY3",573,207),("LY2",463,254),("LY5",816,252),
        ("A1",384,752),("A2",501,710),("LY1",350,250),("LY4",699,247),
        ("LY6",346,142),("LY7",459,137),("LY8",701,140),("LY9",818,139),
        ("D1",1224,287),("D2",1229,383),("D3",1085,351),("D4",970,275),
        ("D5",988,173),("D6",1114,227),("A3",647,679),("A4",785,695),
        ("A5",903,721),("Conference",135,825)
    };
    GUIStyle roofLabel, pickupBadge, riderTag, speedLabel, timingLabel, compactButton;
    Texture2D stopDot;
    Texture2D pickupHalo;

    string BuildingCode(int node) => names[node]=="Academic Conference Centre"
        ? "Conference" : names[node].Split(' ')[0];

    string RiderStatus(Rider rider)
    {
        if(rider.route.Count==0) return $"Ready at {BuildingCode(rider.node)}";
        var stop=rider.route[0];
        string action=rider.Returning?(rider.repositioning?"Repositioning":"Returning"):stop.pickup?"Picking up":"Delivering";
        int target=stop.Node;
        if(!rider.Returning && stop.order==null)
        {
            var nextOrderStop=rider.route.Find(candidate=>candidate.order!=null);
            if(nextOrderStop!=null)
            {
                target=nextOrderStop.Node;
                action=nextOrderStop.pickup?"Picking up":"Delivering";
            }
        }
        return $"{action} · {BuildingCode(target)}";
    }

    static readonly Color ReturnPreviewColor=new Color32(129,93,162,255);

    void Map()
    {
        var map=Art("full-campus");
        Paint(new Rect(0,0,1120,810),new Color32(236,229,203,255));
        var view=MapView;
        if(map!=null) GUI.DrawTexture(view,map,ScaleMode.StretchToFill);
        DrawAtmosphere();
        for(int i=0;i<riders.Length;i++)
            if(riders[i].route.Count>0)
                Navigation(riders[i],riders[i].route,RiderColors[i],i==inspectedRider?6:4);
        if(roofLabel==null)
            roofLabel=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                fontStyle=FontStyle.Bold,fontSize=17};
        foreach(var roof in RoofLabels)
        {
            Vector2 center=MapToScreen(MapPoint(roof.x,roof.y));
            if(!view.Contains(center) || center.x<view.x+25 || center.x>view.xMax-25
                || center.y<view.y+14 || center.y>view.yMax-14) continue;
            Rect label=new Rect(center.x-53,center.y-13,106,26);
            roofLabel.normal.textColor=new Color32(69,43,30,255);
            GUI.Label(new Rect(label.x+1,label.y+1,label.width,label.height),roof.label,roofLabel);
            roofLabel.normal.textColor=new Color32(255,247,208,255);
            GUI.Label(label,roof.label,roofLabel);
        }
        bool overItinerary=false; reorderPin=default;
        var rider=riders[riderIndex];
        if(running && selected.Count>0 && rider.Load+selected.Count<=rider.capacity && CanAssign(rider))
        {
            var plan=Plan(rider);
            var returnPreview=new Stop{waypoint=NearestCanteen(plan.Last().Node)};
            plan.Add(returnPreview);
            Navigation(rider,plan,new Color32(224,161,55,255),3,returnPreview);
            overItinerary=DrawItinerary(rider,plan);
        }
        Vector2 mouse=Event.current.mousePosition;
        bool covered=(CrossingChoice(rider) && CrossingRect.Contains(mouse)) || overItinerary || (ShowReceipts && ReceiptRect.Contains(mouse)) || (FocusAvailable && FocusRect.Contains(mouse)) || (ForecastVisible && ForecastRect.Contains(mouse)) || (ShowUrgentOrders && UrgentOrdersRect.Contains(mouse)) || (ShowDispatchHint && HintRect.Contains(mouse)) || new Rect(12,12,590,82).Contains(mouse)
            || (openStop>=0 && StopPanelRect.Contains(mouse))
            || (inspectedRider>=0 && RiderPanelRect.Contains(mouse))
            || finished
            || ((finished || (running && selected.Count>0)) && DispatchPanelRect.Contains(mouse));
        GUI.enabled=!covered;
        string hovered=null;
        for(int i=0;i<names.Length;i++)
        {
            if(names[i]=="Junction") continue;
            Vector2 point=MapToScreen(positions[i]);
            int pending=running?orders.Count(o=>o.release<=clock && o.state==0 && o.pickup==i):0;
            var hit=new Rect(point.x-13,point.y-13,26,26);
            string marker="·";
            var style=GUI.skin.button;
            if(orders.Any(o=>o.pickup==i))
            {
                string code=BuildingCode(i);
                var roof=Array.Find(RoofLabels,label=>label.label==code);
                Vector2 center=MapToScreen(MapPoint(roof.x,roof.y));
                hit=new Rect(center.x+code.Length*4+5,center.y-12,25,24);
                if(pending>0)
                {
                    hit=new Rect(center.x-46,center.y-13,92,26);
                    if(pickupBadge==null)
                    {
                        pickupBadge=new GUIStyle(GUI.skin.button){fontStyle=FontStyle.Bold};
                        var amber=Panel(new Color32(255,219,121,255),new Color32(124,75,36,255));
                        pickupBadge.normal.background=pickupBadge.hover.background=amber;
                        pickupHalo=Panel(new Color32(255,216,105,70),new Color32(255,243,181,255));
                    }
                    GUI.DrawTexture(new Rect(hit.x-4,hit.y-4,hit.width+8,hit.height+8),pickupHalo);
                    marker=$"{code} · {pending}";
                    int fresh=orders.Count(o=>o.pickup==i && o.state==0 && o.release>0 &&
                        o.release<=clock && clock-o.release<3);
                    if(fresh>0)
                    {
                        var flag=new Rect(hit.xMax-42,hit.y-20,76,20);
                        GUI.Box(flag,$"{fresh} new",mapLabel);
                    }
                    style=pickupBadge;
                }
            }
            if(marker=="·")
            {
                if(stopDot==null)
                {
                    stopDot=new Texture2D(24,24,TextureFormat.RGBA32,false);
                    for(int y=0;y<24;y++)
                    for(int x=0;x<24;x++)
                    {
                        float radius=Vector2.Distance(new Vector2(x,y),new Vector2(11.5f,11.5f));
                        Color ink=radius<7?Moss:Cream;
                        ink.a=Mathf.Clamp01(11.5f-radius);
                        stopDot.SetPixel(x,y,ink);
                    }
                    stopDot.Apply();
                }
                float size=openStop==i || (!covered && hit.Contains(mouse))?16:9;
                GUI.DrawTexture(new Rect(hit.center.x-size/2,hit.center.y-size/2,size,size),stopDot);
                style=GUIStyle.none; marker="";
            }
            if(GUI.Button(hit,marker,style))
            {
                openStop=openStop==i?-1:i;
                orderScroll=Vector2.zero;
            }
            if(GuideStep==1 && i==0) GuideArrow(hit);
            if(!covered && hit.Contains(mouse))
            hovered=names[i];
        }
        for(int i=0;i<riders.Length;i++)
        {
            var item=riders[i];
            Vector2 point=MapToScreen(Marker(item));
            if(item.route.Count==0) point.x+=item.displayOffset;
            var hit=new Rect(point.x-18,point.y-27,36,32);
            bool focused=i==inspectedRider || (selected.Count>0 && i==riderIndex);
            if(GUI.Button(hit,GUIContent.none,GUIStyle.none))
            {
                inspectedRider=inspectedRider==i?-1:i;
                if(running && selected.Count>0) { riderIndex=i; guideRiderPicked=true; }
            }
            float stride=!reducedMotion && item.route.Count>0?Mathf.Sin(clock*20*item.speed):0;
            GUI.DrawTexture(new Rect(point.x-19,point.y-5,38,10),contactShadow);
            Sprite(item.art,new Rect(hit.x-2,hit.y-8-Mathf.Abs(stride)*5,40+stride*2,40-stride*2),item.facesLeft);
            if(focused)
            {
                if(riderTag==null) riderTag=new GUIStyle(mapLabel){fontSize=11};
                var tag=new Rect(point.x-35,hit.y-19,70,19);
                GUI.Box(tag,item.name,riderTag);
                Paint(new Rect(tag.x+12,tag.yMax-2,46,2),RiderColors[i]);
            }
            if(!covered && hit.Contains(mouse))
            hovered=$"{item.name} · {RiderStatus(item)}";
        }
        GUI.enabled=true;
        DeliveryMarkers();
        if(hovered!=null)
            GUI.Box(new Rect(12,482,227,26),hovered,mapLabel);
    }
    static readonly Color[] RiderColors={new Color32(204,75,56,255),
        new Color32(32,126,98,255),new Color32(56,108,183,255)};
    static readonly Rect RiderPanelRect=new Rect(806,610,302,188);
    int inspectedRider=-1;
    float starBurstUntil, startBannerUntil;
    Texture2D starIcon, emptyStarIcon;

    int EarnedStars() => Enumerable.Range(0,3).Count(i=>income>=StarTarget(i));

    void RiderPanel()
    {
        var rider=riders[inspectedRider];
        GUILayout.BeginArea(RiderPanelRect,GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label(rider.name,sectionLabel);
        if(GUILayout.Button("×",GUILayout.Width(28))) inspectedRider=-1;
        GUILayout.EndHorizontal();
        GUILayout.Label($"Capacity  {rider.Load} / {rider.capacity}   ·   Speed {rider.speed:0.##}×");
        if(rider.route.Count==0)
        {
            GUILayout.Label($"Ready at {names[rider.node]}");
            if(level==2 && running)
            {
                int target=rider.node==0?2:0;
                float eta=Arrival(rider.node,target,rider.speed,clock)-clock;
                if(GUILayout.Button($"Stage at {BuildingCode(target)}  ·  {eta:0.0}s"))
                    StageRider(rider,target);
                var wave=orders.Where(o=>o.pickup==target && o.release>clock).OrderBy(o=>o.release).FirstOrDefault();
                GUILayout.Label(wave==null?"No more scheduled pickups there.":
                    $"Next {BuildingCode(target)} order in {wave.release-clock:0}s",orderDetails);
            }
        }
        else if(rider.Returning)
            GUILayout.Label($"{(rider.repositioning?"Repositioning":"Returning")} to {names[rider.route[0].Node]} · {Mathf.Max(0,rider.arrival-clock):0.0}s");
        else
        {
            var arrivals=Estimates(rider,rider.route).ToArray();
            GUILayout.Label($"Destination  {names[arrivals.Last().order.drop]}");
            GUILayout.Label($"Next stop  {names[rider.route[0].Node]} · {Mathf.Max(0,rider.arrival-clock):0.0}s");
            GUILayout.Label("Deliveries  "+string.Join(" → ",arrivals.Select(a=>names[a.order.drop])));
            GUILayout.Label($"Route time left  {Mathf.Max(0,arrivals.Last().eta-clock):0.0}s");
        }
        GUILayout.EndArea();
    }
    void Star(Rect rect, bool earned)
    {
        if(starIcon==null)
        {
            const int size=64;
            starIcon=new Texture2D(size,size,TextureFormat.RGBA32,false);
            emptyStarIcon=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var polygon=new Vector2[10];
            for(int i=0;i<10;i++)
            {
                float angle=(90+i*36)*Mathf.Deg2Rad;
                polygon[i]=new Vector2(32,32)+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(i%2==0?30:14);
            }
            var pixels=new Color32[size*size];
            var outline=new Color32[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                bool inside=false;
                for(int i=0,j=9;i<10;j=i++)
                    if((polygon[i].y>y)!=(polygon[j].y>y) &&
                        x<(polygon[j].x-polygon[i].x)*(y-polygon[i].y)/(polygon[j].y-polygon[i].y)+polygon[i].x)
                        inside=!inside;
                if(!inside) continue;
                pixels[y*size+x]=new Color32(255,206,77,255);
                var point=new Vector2(x,y);
                for(int i=0;i<polygon.Length;i++)
                {
                    var edge=polygon[(i+1)%polygon.Length]-polygon[i];
                    var closest=polygon[i]+edge*Mathf.Clamp01(Vector2.Dot(point-polygon[i],edge)/edge.sqrMagnitude);
                    if((point-closest).sqrMagnitude>15) continue;
                    outline[y*size+x]=new Color32(124,103,65,255); break;
                }
            }
            starIcon.SetPixels32(pixels); starIcon.Apply();
            emptyStarIcon.SetPixels32(outline); emptyStarIcon.Apply();
        }
        GUI.DrawTexture(rect,earned?starIcon:emptyStarIcon,ScaleMode.ScaleToFit);
    }
    void MenuBackground()
    {
        DrawPoster(false);
    }

    void TitleScreen()
    {
        DrawPoster(true);
        CoverRider("cruise","肥嘟嘟",985,598,142);
        CoverRider("cargo","噜噜",837,634,149);
        CoverRider("swift","奶娃",683,677,164);
        Paint(new Rect(103,136,82,6),Honey);
        GUI.Label(new Rect(99,158,516,111),"CAMPUS",titleStyle);
        GUI.Label(new Rect(99,239,516,111),"RUSH",titleStyle);
        GUI.Label(new Rect(108,359,460,42),"DELIVERY DISPATCH",subtitleStyle);
        if(GUI.Button(new Rect(108,432,286,56),(unlocked>0?"Continue campaign":"Start campaign"),goldButton))
        {
            Play("click");
            screen=View.Game;
            Setup(unlocked);
        }
        if(GUI.Button(new Rect(108,500,286,50),"How to play",menuButton))
        {
            Play("click");
            helpReturn=View.Title;
            screen=View.HowTo;
        }
        if(GUI.Button(new Rect(108,562,286,44),"Campaign logbook",menuButton)) { Play("click"); screen=View.Logbook; }
        if(GUI.Button(new Rect(108,618,286,44),"Special dispatches",menuButton)) { screen=View.Challenges; Play("click"); }
        if(GUI.Button(new Rect(108,674,140,44),"Settings",menuButton)) OpenSettings();
        if(GUI.Button(new Rect(254,674,140,44),"Quit",menuButton)) Application.Quit();
        Paint(new Rect(0,736,1120,74),new Color32(16,42,40,225));
        GUI.Label(new Rect(108,754,420,30),$"CAMPAIGN   {bestStars.Sum()} / 9 stars",lightDetails);
        GUI.Label(new Rect(760,744,330,24),"Zou Zhongyuan  ·  SWE2409076",new GUIStyle(orderDetails){
            fontSize=13,alignment=TextAnchor.MiddleRight,normal={textColor=new Color32(247,239,218,255)}});
        GUI.Label(new Rect(760,764,330,22),"Xiamen University Malaysia  ·  2026",new GUIStyle(orderDetails){
            fontSize=11,alignment=TextAnchor.MiddleRight,normal={textColor=new Color32(217,196,151,255)}});
    }

    void HowToScreen()
    {
        Paint(new Rect(0,0,1120,810),new Color32(247,240,221,255));
        Paint(new Rect(0,0,1120,7),new Color32(64,113,83,255));
        var kicker=new GUIStyle(orderDetails){fontSize=13,fontStyle=FontStyle.Bold};
        kicker.normal.textColor=Moss;
        GUI.Label(new Rect(64,44,600,22),"CAMPUS RUSH  /  FIELD GUIDE",kicker);
        SectionBanner(new Rect(62,65,966,55),"How to run a shift");
        var intro=new GUIStyle(orderDetails){fontSize=16};
        GUI.Label(new Rect(64,122,920,50),
            "You are the dispatcher, not a rider. Read the board, match orders to riders, and commit before the clock eats your margin.",intro);
        string[] titles={"1  Pick the orders","2  Pick the rider","3  Send, then adjust"};
        string[] bodies={
            "Open a gold pickup badge. Hover over an order to locate both stops. Drag it onto a rider, or click the order and then a rider. Click a selected order again to remove it.",
            "Naiwa carries one order at 1.8x speed. Lulu carries two at 1.0x. Feidudu joins Dinner Peak with two slots at 1.25x. The preview compares arrival time with the deadline before you commit.",
            "Compare stop order and check the seconds to spare before sending. Gold shows deliveries and purple dashes show the return. From 55s to 75s the lake bridge slows to 35% speed. On a solo Conference order, compare its ETA with the south road."
        };
        for(int i=0;i<3;i++)
        {
            var card=new Rect(64+i*332,190,308,330);
            GUI.Box(card,GUIContent.none);
            Paint(new Rect(card.x,card.y,card.width,5),new Color32(217,154,43,255));
            GUI.Label(new Rect(card.x+18,card.y+22,272,30),titles[i],new GUIStyle(sectionLabel){fontSize=21});
            GUI.Label(new Rect(card.x+18,card.y+64,272,240),bodies[i],new GUIStyle(orderDetails){fontSize=15});
        }
        GUI.Box(new Rect(64,548,964,104),GUIContent.none);
        var legend=new GUIStyle(orderDetails){fontSize=15,fontStyle=FontStyle.Bold};
        GUI.Label(new Rect(84,562,920,24),"PAYOUT RULES",legend);
        GUI.Label(new Rect(84,588,920,50),
            "On time: full fee.   Late: half fee.   Undelivered: RM0.\nOne star clears the shift. Three stars is the target; the result screen shows exactly where the money went.",
            new GUIStyle(orderDetails){fontSize=15});
        GUI.Label(new Rect(64,746,990,35),"Q  Pickup     1–9  Order number     0  Order #10     Tab  Next rider     R  Swap stops     Space  Send",legend);
        if(GUI.Button(new Rect(64,678,240,50),helpReturn==View.Game?"Back to shift":"Back to title",menuButton))
        {
            Play("click");
            screen=helpReturn;
        }
        if(GUI.Button(new Rect(320,678,240,50),"Start shift",menuButton))
        {
            Play("click");
            screen=View.Game;
            if(helpReturn!=View.Game) Setup(unlocked);
        }
    }

    void ShiftEffects()
    {
        int count=EarnedStars();
        for(int i=0;i<3;i++) Star(new Rect(829+i*33,14,30,30),i<count);
        float burst=starBurstUntil-Time.unscaledTime;
        if(burst>0 && !reducedMotion)
        {
            float progress=1-burst/1.5f;
            float size=52+Mathf.Sin(progress*Mathf.PI)*25;
            Star(new Rect(690-size*.5f,720-progress*70,size,size),true);
        }
        if(startBannerUntil>Time.unscaledTime)
        {
            GUI.Box(new Rect(612,64,183,36),GUIContent.none);
            GUI.Label(new Rect(622,65,166,30),"Shift started!",sectionLabel);
        }
    }
    void ShiftResult()
    {
        Paint(new Rect(0,0,1120,810),new Color(.12f,.20f,.16f,.56f));
        GUI.Box(new Rect(82,143,956,524),GUIContent.none);
        int rating=EarnedStars();
        bool allClear=bestStars.All(value=>value>0);
        string resultTitle=rating==0?"Try the shift again":
            (level==2&&allClear?"All three shifts cleared!":"Shift cleared!");
        SectionBanner(new Rect(90,152,421,65),resultTitle);
        for(int i=0;i<3;i++) Star(new Rect(111+i*65,226,53,53),i<rating);
        GUI.Label(new Rect(108,305,410,30),$"Earned RM{income:0.##}  ·  {rating}/3 stars",sectionLabel);
        int delivered=orders.Count(order=>order.state==2);
        int late=orders.Count(order=>order.state==2 && order.payout<order.fee);
        GUI.Label(new Rect(108,346,410,24),
            $"On time {delivered-late}   ·   Late {late}   ·   Undelivered {orders.Length-delivered}");
        string nextStar=rating<3
            ? $"RM{StarTarget(rating)-income:0.##} short of {(rating==0?"clearing the shift":"the next star")}."
            : "All three stars earned.";
        GUI.Label(new Rect(108,377,410,24),nextStar);
        var closest=orders.Where(o=>o.state==2 && o.deliveredAt<=o.due).OrderBy(o=>o.due-o.deliveredAt).FirstOrDefault();
        string margin=closest==null?"No on-time delivery":$"Closest: #{Array.IndexOf(orders,closest)+1} · {closest.due-closest.deliveredAt:0.0}s to spare";
        GUI.Label(new Rect(108,411,410,22),$"{margin}     /     Personal best RM{PlayerPrefs.GetFloat(BestKey):0.##}",orderDetails);

        GUI.Label(new Rect(108,470,405,28),contractEarned?"Contract earned  ·  "+ContractTitles[level]:"Contract  ·  "+ContractTitles[level],orderTitle);
        GUI.Label(new Rect(108,502,390,54),ContractDetails[level],orderDetails);
        DeliveryReview();
        if(GUI.Button(new Rect(108,588,182,44),"Retry shift"))
        { Setup(level,challenge); StartShift(); }
        if(!challenge && rating>0 && level<2 && GUI.Button(new Rect(300,588,197,44),"Next level")) { Play("click"); Setup(level+1); }
        bool campaignEnding=!challenge && level==2 && rating>0 && allClear;
        if(campaignEnding && GUI.Button(new Rect(300,588,197,44),"Campaign summary")) { Play("win",.4f); screen=View.Finale; }
        if(!campaignEnding && (challenge || rating==0 || level==2) && GUI.Button(new Rect(300,588,197,44),challenge?"Special dispatches":"Back to title"))
        { Play("click"); screen=challenge?View.Challenges:View.Title; Setup(0); }
    }
    void StartShift()
    {
        startBannerUntil=Time.unscaledTime+1.6f;
        running=true;
    }
    void OnGUI()
    {
        if(riders==null) return;
        if(Event.current.type==EventType.KeyUp) heldDispatchKeys.Remove(Event.current.keyCode);
        var original=GUI.matrix;
        Paint(new Rect(0,0,Screen.width,Screen.height),new Color32(25,41,36,255));
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
        var offset=new Vector3((Screen.width-1120*scale)/2,(Screen.height-810*scale)/2,0);
        GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        Theme();
        if(screen==View.Settings) { SettingsMenu(); GUI.matrix=original; return; }
        if (paused) { PauseMenu(); GUI.matrix=original; return; }
        if(screen==View.Title) { TitleScreen(); GUI.matrix=original; return; }
        if(screen==View.Challenges) { ChallengeBoard(); GUI.matrix=original; return; }
        if(screen==View.Finale) { CampaignFinale(); GUI.matrix=original; return; }
        if(screen==View.Logbook) { CampaignBook(); GUI.matrix=original; return; }
        if(screen==View.HowTo) { HowToScreen(); GUI.matrix=original; return; }
        DispatchKeys();
        TrackDrag();
        Map();
        if(finished)
        {
            ShiftResult();
            GUI.matrix=original;
            return;
        }
        GUI.Box(new Rect(12,12,590,82),GUIContent.none);
        GUI.Box(new Rect(13,12,588,41),GUIContent.none,inkPanel);
        GUI.Label(new Rect(22,17,335,30),ShiftName,lightHeading);
        Paint(new Rect(22,50,568,3),new Color32(217,210,182,255));
        Paint(new Rect(22,50,568*(1-clock/limits[level]),3),RiderColors[level]);
        float remaining=limits[level]-clock;
        timerStyle.normal.textColor=remaining<=5?new Color32(255,146,111,255):
            remaining<=15?Honey:Cream;
        GUI.Label(new Rect(354,18,60,26),$"{remaining:0}s",timerStyle);
        GUI.Label(new Rect(416,15,178,22),$"RM{income:0.##} / RM{StarTarget(0)} to clear",lightDetails);
        GUI.Label(new Rect(416,34,178,18),$"3-star target: RM{StarTarget(2)}",lightDetails);
        if(challenge) GUI.Label(new Rect(22,54,418,27),"Special dispatch   ·   Two waves   ·   Full payout RM44",orderDetails);
        else for(int i=0;i<3;i++)
        {
            GUI.enabled=i<=unlocked;
            if(GUI.Button(new Rect(22+i*141,53,134,30),titles[i])) { Play("click"); RequestDeparture(i); }
        }
        GUI.enabled=true;
        if(!running && GUI.Button(new Rect(449,53,143,30),"Start shift")) { Play("click"); StartShift(); }
        if(running && GUI.Button(new Rect(449,53,143,30),"Reset shift")) { Play("click"); RequestDeparture(level); }
        if(GuideStep==0) GuideArrow(new Rect(449,53,143,30));
        if(!challenge && level==0 && !firstDispatchDone &&
            GUI.Button(new Rect(610,15,118,32),guideEnabled?"Skip guide":"How to play"))
        {
            if(guideEnabled) CloseTutorial();
            else guideEnabled=true;
        }
        if(!finished && GUI.Button(new Rect(946,15,32,30),"?"))
        {
            Play("click");
            helpReturn=View.Game;
            screen=View.HowTo;
        }
        if (GUI.Button(new Rect(986,14,122,34),"Pause [Esc]")) SetPaused(true);
        if(!running)
        {
            GUI.Box(new Rect(284,620,552,117),GUIContent.none);
            GUI.Label(new Rect(305,632,510,26),challenge?ShiftName:ContractTitles[level],sectionLabel);
            GUI.Label(new Rect(305,666,510,50),challenge?ChallengeBriefs[level]:ContractDetails[level],orderDetails);
        }
        DispatchHint();
        if(watchingFirst && running)
            GUI.Box(new Rect(12,101,325,36),$"{guidedRider.name} → {BuildingCode(guidedOrder.drop)}   ·   Due at {guidedOrder.due}s",mapLabel);
        else if(running && guidedOrder!=null && clock<guidedReceiptUntil)
            GUI.Box(new Rect(12,101,325,36),$"First delivery   ·   {BuildingCode(guidedOrder.drop)}   ·   +RM{guidedOrder.payout:0.##}",mapLabel);
        if(ShowUrgentOrders) UrgentOrders();
        if(FocusAvailable) FocusControl();
        CrossingPanel();
        if(ForecastVisible) Forecast();
        if(inspectedRider>=0 && !finished) RiderPanel();
        else if(ShowReceipts) ReceiptPanel();
        if(openStop>=0)
        {
        GUILayout.BeginArea(StopPanelRect,GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label(names[openStop],stopTitle,GUILayout.Width(170));
        bool close=GUILayout.Button("×",GUILayout.Width(28));
        GUILayout.EndHorizontal();
        if(!running) GUILayout.Label("Start the shift to see incoming orders.");
        else if(!orders.Any(o=>o.release<=clock && o.state==0 && o.pickup==openStop))
            GUILayout.Label("No orders to pick up here.");
        orderScroll=GUILayout.BeginScrollView(orderScroll);
        if(running)
        foreach(var order in orders.Where(o=>o.release<=clock && o.state==0 && o.pickup==openStop))
        {
            bool picked=selected.Contains(order);
            string title=$"#{Array.IndexOf(orders,order)+1}  {names[order.drop]}";
            string timing=clock>order.due?$"! {Mathf.CeilToInt(clock-order.due)}s late":order.due-clock<=6?$"! {Mathf.CeilToInt(order.due-clock)}s left":$"{Mathf.CeilToInt(order.due-clock)}s left";
            string detail=$"From {names[order.pickup]}  •  RM{order.fee}\n{timing}";
            var card=GUILayoutUtility.GetRect(170,73,GUILayout.ExpandWidth(true));
            ReadOrderPointer(card,order);
            bool clicked=CardButton(card,title,detail,"parcel",
                picked?selectedCard:order.due-clock<=6?urgentCard:normalCard);
            if(GuideStep==2 && order==orders[2]) GuideArrow(card);
            GUILayout.Space(4);
            if(clicked) ToggleOrder(order);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if(close) openStop=-1;
        }
        if(running && selected.Count>0)
        {
        GUILayout.BeginArea(DispatchPanelRect,GUI.skin.box);
            GUILayout.BeginHorizontal();
            for(int i=0;i<riders.Length;i++)
            {
                var candidate=riders[i];
                var card=GUILayoutUtility.GetRect(165,82,GUILayout.ExpandWidth(true));
                ReadRiderPointer(card,i);
                if(RiderCard(card,candidate,i,i==riderIndex))
                {
                    Play("click",.6f);
                    riderIndex=i;
                    guideRiderPicked=true;
                }
                if(GuideStep==3 && i==(selected.Count>1?1:0)) GuideArrow(card);
            }
            GUILayout.EndHorizontal();

            var rider=riders[riderIndex];
            var plan=Plan(rider);
            bool fits=rider.Load+selected.Count<=rider.capacity;
            bool available=CanAssign(rider);
            if(!fits || !available)
                GUILayout.Label(!fits?"Not enough space for these orders.":"Rider is busy. Choose an idle rider.");
            var preview=Estimates(rider,plan).ToArray();
            if(fits && available)
                GUILayout.Label(string.Join("   |   ",preview.Select(e=>
                    $"#{Array.IndexOf(orders,e.order)+1} ETA {e.eta:0.0}s ({e.order.due-e.eta:+0.0;-0.0;0}s)")),orderDetails,GUILayout.Height(21));
            var before=Estimates(rider,rider.route).Sum(e=>Fee(e.order,e.eta));
            var after=preview.Sum(e=>Fee(e.order,e.eta));
            if(fits && available)
            {
                string returnCode=BuildingCode(NearestCanteen(plan.Last().Node));
                GUILayout.Label($"Gold delivery · Purple return ({returnCode}) · RM{before:0.##}→RM{after:0.##}",orderDetails,GUILayout.Height(21));
            }
            GUI.enabled=CanReorder(rider);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Swap stops [R]",GUILayout.Height(28))) reversed=!reversed;
            GUI.enabled=true;
            if(GUILayout.Button("Clear",GUILayout.Width(64),GUILayout.Height(28))) { selected.Clear(); reversed=false; }
            GUI.enabled=fits && available && selected.Count>0;
            var previous=GUI.backgroundColor;
            GUI.backgroundColor=new Color32(185,222,159,255);
            var send=GUILayoutUtility.GetRect(150,28,GUILayout.ExpandWidth(true));
            if(GUI.Button(send,$"{(rider.Returning?"Redirect":"Send")} {rider.name} [Space]")) { Play("send",.75f); Confirm(rider,Plan(rider)); }
            if(GuideStep==4 && fits && available) GuideArrow(send);
            GUI.backgroundColor=previous;
            GUI.enabled=true;
            GUILayout.EndHorizontal();
        GUILayout.EndArea();
        }
        DrawDrag();
        ShiftEffects();
        GUI.matrix=original;
    }
}
