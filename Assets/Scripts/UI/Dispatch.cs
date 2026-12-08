using static DispatchSimulation;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

public partial class Dispatch : MonoBehaviour
{
    readonly DispatchSimulation simulation = new DispatchSimulation();
    int unlocked;
    void Setup(int index,bool special=false)
    {
        nextHazardPulse=0;
        overview=false;
        if(demoRun && !demoMode) guideEnabled=!PlayerPrefs.HasKey(TutorialKey);
        demoRun=demoMode || (demoRun && !special && index>unlocked);
        simulation.Setup(index,special);
        heldDispatchKeys.Clear(); ResetDesk(); guideRiderPicked=false;
        reviewOrder=openStop=inspectedRider=-1; starBurstUntil=startBannerUntil=0;
        orderScroll=Vector2.zero; forecastBase=-1; forecastOffset=0; LoadSplits();
        reloadWorld=true;
    }
    Vector2 orderScroll;
    enum View { Title, HowTo, Game, Logbook, Challenges, Settings, Finale, Endless, Credits }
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
    // GUIStyle keeps native texture references that scene unloading does not track.
    readonly List<Texture2D> panelTextures = new List<Texture2D>();

    void OnDestroy()
    {
        foreach(var texture in panelTextures) Destroy(texture);
    }

    Texture2D Panel(Color fill,Color border)
    {
        const int size=64;
        var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
        texture.hideFlags=HideFlags.DontUnloadUnusedAsset;
        panelTextures.Add(texture);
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
    GUIStyle riderStatusStyle, payoutStyle, guideKicker, guideIntro, guideHeading, guideBody, guideLegend, authorStyle, universityStyle;

    void Theme()
    {
        if(campusSkin!=null) { GUI.skin=campusSkin; return; }
        campusSkin=Instantiate(GUI.skin);
        campusSkin.font=Font.CreateDynamicFontFromOSFont(
            new[] { "Avenir Next", "Segoe UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Arial" },16);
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
        timerStyle=new GUIStyle(campusSkin.label){alignment=TextAnchor.MiddleRight,fontSize=22,fontStyle=FontStyle.Bold};
        stopTitle=new GUIStyle(sectionLabel){fontSize=15};
        normalCard=Panel(new Color32(255,246,222,255),rim);
        selectedCard=Panel(new Color32(224,242,201,255),Moss);
        riderStatusStyle=new GUIStyle(orderDetails){fontSize=11,wordWrap=false,clipping=TextClipping.Clip,alignment=TextAnchor.MiddleLeft};
        payoutStyle=new GUIStyle(lightDetails){fontSize=11,alignment=TextAnchor.MiddleLeft};
        guideKicker=new GUIStyle(orderDetails){fontSize=13,fontStyle=FontStyle.Bold};
        guideKicker.normal.textColor=Moss;
        guideIntro=new GUIStyle(orderDetails){fontSize=16};
        guideHeading=new GUIStyle(sectionLabel){fontSize=21};
        guideBody=new GUIStyle(orderDetails){fontSize=15};
        guideLegend=new GUIStyle(orderDetails){fontSize=15,fontStyle=FontStyle.Bold};
        authorStyle=new GUIStyle(orderDetails){
            fontSize=13,alignment=TextAnchor.MiddleRight,normal={textColor=new Color32(247,239,218,255)}};
        universityStyle=new GUIStyle(orderDetails){
            fontSize=11,alignment=TextAnchor.MiddleRight,normal={textColor=new Color32(217,196,151,255)}};
        roofLabel=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                fontStyle=FontStyle.Bold,fontSize=17};
        timingLabel=new GUIStyle(orderDetails){fontSize=12,
            fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        compactButton=new GUIStyle(GUI.skin.button){padding=new RectOffset(4,4,0,0)};
        riderTag=new GUIStyle(mapLabel){fontSize=11};
        pickupBadge=new GUIStyle(GUI.skin.button){fontStyle=FontStyle.Bold};
        var amber=Panel(new Color32(255,219,121,255),new Color32(124,75,36,255));
        pickupBadge.normal.background=pickupBadge.hover.background=amber;
        pickupHalo=Panel(new Color32(255,216,105,70),new Color32(255,243,181,255));
        urgentCard=Panel(new Color32(255,224,205,255),new Color32(202,137,114,255));
    }
    string TutorialKey => SettingKey("CampusRush.ArrowGuide.v3");
    bool guideEnabled, guideRiderPicked;
    int GuideStep => simulation.challenge || !guideEnabled || simulation.level!=0 || simulation.finished || simulation.firstDispatchDone ? -1
        : !simulation.running ? 0 : simulation.selected.Count>0 ? (guideRiderPicked ? 4 : 3) : openStop==0 ? 2 : 1;

    void Awake()
    {
        audioSource=gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake=false;
        audioSource.volume=.55f;
#if CAMPUS_CAPTURE
        var qaSlot=System.Environment.GetEnvironmentVariable("CAMPUS_QA_SLOT");
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-campusCapture")>=0)
        {
            if (!Guid.TryParse(qaSlot, out var slot)) slot = Guid.NewGuid();
            careerPrefix="qa."+slot.ToString("N")+".";
        }
#endif
        simulation.Sound=Play;
        simulation.StarEarned=()=>{
            starBurstUntil=Time.unscaledTime+1.5f;
            if(world && !reducedMotion) world.Burst(lastDrop,28,new Color32(255,239,132,255),1.65f);
        };
        simulation.FirstDispatch=(order,rider)=>{
            if(!simulation.challenge && simulation.level==0 && guideEnabled) { watchingFirst=true; guidedOrder=order; guidedRider=rider; }
        };
        simulation.Delivered=order=>{
            lastDrop=MapLogical(simulation.positions[order.drop]);
            if(world && !reducedMotion) world.Burst(lastDrop,14,new Color32(255,185,46,255),.85f);
            if(watchingFirst && guidedOrder==order) { watchingFirst=false; guidedReceiptUntil=simulation.clock+4; CloseTutorial(); }
        };
        simulation.Settled=SettleRun;
        for(int i=0;i<2;i++)
        {
            simulation.Setup(i,true);
            challengeTitles[i]=simulation.ShiftName;
            challengeCounts[i]=simulation.orders.Length;
        }
        for(int i=0;i<3;i++) simulation.Setup(i);
        RestoreCareer();
        var sceneName=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        int initialLevel=Array.IndexOf(GameSession.Scenes,sceneName)-1;
        Setup(Mathf.Clamp(initialLevel,0,2));
        guideEnabled=!PlayerPrefs.HasKey(TutorialKey);
        screen=initialLevel==3 ? View.Endless : initialLevel>=0 ? View.Game : View.Title;
        reloadWorld=false;
        Application.targetFrameRate = 60;
        InitialiseMusic();
#if CAMPUS_CAPTURE
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-campusCapture") >= 0)
            StartCoroutine(CaptureReview());
#endif
    }
    void SettleRun()
    {
        if(demoRun) return;
        if(simulation.endless!=null) { SaveEndless(); return; }
        SaveCareer();
        if(!simulation.challenge) bestStars[simulation.level]=Math.Max(bestStars[simulation.level],simulation.EarnedStars());
        if(!simulation.challenge && simulation.baseRevenue>=simulation.StarTarget(0)) unlocked=Math.Max(unlocked,Math.Min(2,simulation.level+1));
    }

    void CloseTutorial()
    {
        guideEnabled=false;
        if(reviewing || demoRun) return;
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
    void Update()
    {
        UpdateMusicMix();
        if(simulation.riders==null) return;
        if(screen==View.Settings && Input.GetKeyDown(KeyCode.Escape)) { CloseSettings(); return; }
        if(screen!=View.Game) return;
        if(Input.GetKeyDown(KeyCode.Escape) && !simulation.finished)
        {
            if(replacementShift>=0) KeepShift();
            else SetPaused(!paused);
            return;
        }
        if (paused) return;
        if(simulation.level<2 && Input.GetKeyDown(KeyCode.M)) overview=!overview;
#if CAMPUS_CAPTURE
        if (captureActive) return;
#endif
        for(int i=0;i<simulation.riders.Length;i++)
        {
            var rider=simulation.riders[i];
            float target=0;
            if(rider.route.Count==0)
            {
                for(int j=0;j<simulation.riders.Length;j++)
                    if(i!=j && simulation.riders[j].route.Count==0 && simulation.riders[j].node==rider.node)
                        target+=j<i?17:-17;
            }
            rider.displayOffset=Mathf.MoveTowards(rider.displayOffset,target,Time.unscaledDeltaTime*125);
        }
        if(!simulation.running || FirstDispatchPractice) return;
        if(Input.GetKeyDown(KeyCode.F)) simulation.ToggleFocus();
        foreach(var rider in simulation.riders) rider.previousMapX=simulation.Marker(rider).x;
        int wave=simulation.endless?.Wave??0;
        simulation.Advance(simulation.clock+simulation.ShiftDelta(Time.unscaledDeltaTime));
        if(wave!=(simulation.endless?.Wave??0)) { nextHazardPulse=0; ResetDesk(); forecastBase=-1; forecastOffset=0; openStop=-1; }
        for(int i=0;i<simulation.riders.Length;i++)
        {
            float delta=simulation.Marker(simulation.riders[i]).x-simulation.riders[i].previousMapX;
            if(Mathf.Abs(delta)>.001f) simulation.riders[i].facesLeft=delta<0;
        }
    }

    static void Line(Vector2 a,Vector2 b,Color color,float width)
    {
        var matrix=GUI.matrix; var previous=GUI.color;
        GUI.color=color;
        GUI.matrix=matrix * Matrix4x4.Translate(a) * Matrix4x4.Rotate(Quaternion.Euler(0,0,Vector2.SignedAngle(Vector2.right,b-a))) * Matrix4x4.Translate(-a);
        GUI.DrawTexture(new Rect(a.x,a.y-width*.5f,(b-a).magnitude,width),Texture2D.whiteTexture);
        GUI.matrix=matrix; GUI.color=previous;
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
            F($"{rider.name} · {rider.Load}/{rider.capacity}"),orderTitle);
        GUI.Label(new Rect(rect.x+52,rect.y+23,rect.width-56,18),RiderStatus(rider),
            riderStatusStyle);
        GUI.Label(new Rect(rect.x+88,rect.y+40,44,16),F($"{rider.speed:0.##}×"),orderDetails);
        Paint(new Rect(rect.x+52,rect.y+48,30,2),RiderColors[index]);

        var message=simulation.TimingMessage(rider);
        string timing=message.Format;
        timingLabel.normal.textColor=timing.StartsWith("On time")?Moss:
            (timing.StartsWith("Tight") || timing.StartsWith("Redirect"))?new Color32(128,80,20,255):
            timing.StartsWith("Late")?new Color32(148,53,39,255):Ink;
        GUI.Label(new Rect(rect.x+8,rect.y+58,rect.width-16,18),F(message),timingLabel);
        return pressed;
    }

    int openStop=-1;
    bool FirstDispatchPractice => !simulation.challenge && simulation.level==0 && simulation.running && !simulation.firstDispatchDone;
    static readonly Rect HintRect=new Rect(12,112,240,108);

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
        GUI.Label(new Rect(23,116,218,19),F($"FIRST SHIFT   {step+1}/5"),orderDetails);
        GUI.Label(new Rect(23,136,218,23),T(GuideTitles[step]),orderTitle);
        string detail=step==3?(simulation.selected.Count>1?T("Lulu has two parcel slots. Choose her card."):T("Naiwa is fastest. Choose the express rider.")):
            step==4?F($"Check the stop and ETA, then send {simulation.riders[simulation.riderIndex].name}."):T(GuideDetails[step]);
        GUI.Label(new Rect(23,160,218,52),detail,orderDetails);
    }

    static readonly Rect MapView=new Rect(0,0,1120,810);
    static readonly Rect OverviewRect=new Rect(989,152,119,34);
    bool overview;
    Vector2 MapToScreen(Vector2 point) => world ? world.Project(MapLogical(point)) : MapLogical(point);
    static Vector2 MapLogical(Vector2 point)
    {
        var view=MapView;
        return new Vector2(
            view.x+(point.x-CampusRect.x)/CampusRect.width*view.width,
            view.y+(point.y-CampusRect.y)/CampusRect.height*view.height);
    }
    static readonly Rect StopPanelRect=new Rect(12,180,240,300);
    static readonly Rect UrgentOrdersRect=new Rect(813,53,295,95);
    bool ShowUrgentOrders => simulation.running && !simulation.finished;

    static readonly Rect StageStrip=new Rect(240,734,558,68);
    bool ShowStageStrip => simulation.level==2 && simulation.running && !simulation.finished && simulation.selected.Count==0;

    void QuickStage()
    {
        GUI.Box(StageStrip,GUIContent.none);
        for(int i=0;i<simulation.riders.Length;i++)
        {
            var rider=simulation.riders[i];
            float x=StageStrip.x+5+184*i;
            GUI.Label(new Rect(x,738,180,24),T(rider.name)+" · "+BuildingCode(rider.node),orderTitle);
            var action=new Rect(x,766,176,28);
            if(rider.route.Count>0) GUI.Label(action,RiderStatus(rider),orderDetails);
            else
            {
                int target=rider.node==0?2:0;
                float eta=simulation.Arrival(rider.node,target,rider.EmptySpeed,simulation.clock,rider)-simulation.clock;
                string stage=T(target==2?"Stage → LY3":"Stage → B1");
                if(GUI.Button(action,F($"{stage}   ·   ETA {eta:0.0}s"),compactButton))
                    simulation.StageRider(rider,target);
            }
        }
    }

    void UrgentOrders()
    {
        var pending=simulation.orders.Where(order=>order.state==0 && order.release<=simulation.clock)
            .OrderBy(order=>order.due<simulation.clock).ThenBy(order=>order.due).Take(3).ToArray();
        GUI.Box(UrgentOrdersRect,GUIContent.none);
        DeskHeader(new Rect(816,55,289,25),T("URGENT ORDERS"));
        if(pending.Length==0)
            GUI.Label(new Rect(826,78,272,20),T("No orders waiting"),orderDetails);
        for(int i=0;i<pending.Length;i++)
        {
            var order=pending[i];
            float remaining=order.due-simulation.clock;
            string timing=remaining<0?T("Late"):F($"{Mathf.CeilToInt(remaining)}s left");
            string label=F($"#{Array.IndexOf(simulation.orders,order)+1}  {BuildingCode(order.pickup)} → {BuildingCode(order.drop)}  ·  {timing}");

            if(GUI.Button(new Rect(826,81+21*i,269,20),label,compactButton))
            {
                openStop=order.pickup;
                if(!simulation.selected.Contains(order))
                {
                    if(simulation.selected.Count!=1 || simulation.selected[0].pickup!=order.pickup)
                        simulation.selected.Clear();
                    simulation.selected.Add(order);
                }
                guideRiderPicked=false;
                simulation.AutoSelectBestRider();
                Play("select",.7f);
                orderScroll=Vector2.zero;
            }
        }
    }

    static readonly Rect DispatchPanelRect=new Rect(240,596,558,206);

    static readonly (string label,int x,int y)[] RoofLabels={
        ("B1",1187,501),("LY3",573,207),("LY2",463,254),("LY5",816,252),
        ("A1",384,752),("A2",501,710),("LY1",350,250),("LY4",699,247),
        ("LY6",346,142),("LY7",459,137),("LY8",701,140),("LY9",818,139),
        ("D1",1224,287),("D2",1229,383),("D3",1085,351),("D4",970,275),
        ("D5",988,173),("D6",1114,227),("A3",647,679),("A4",785,695),
        ("A5",903,721),("Conference",135,825)
    };
    GUIStyle roofLabel, pickupBadge, riderTag, timingLabel, compactButton;
    Texture2D stopDot;
    Texture2D pickupHalo;

    string BuildingCode(int node) => simulation.names[node]=="Academic Conference Centre"
        ? "Conference" : simulation.names[node].Split(' ')[0];

    string RiderStatus(Rider rider)
    {
        if(rider.route.Count==0) return F($"Ready at {BuildingCode(rider.node)}");
        var stop=rider.route[0];
        string action=rider.Returning?(rider.repositioning?T("Repositioning"):T("Returning")):stop.pickup?T("Picking up"):T("Delivering");
        int target=stop.Node;
        if(!rider.Returning && stop.order==null)
        {
            var nextOrderStop=rider.route.Find(candidate=>candidate.order!=null);
            if(nextOrderStop!=null)
            {
                target=nextOrderStop.Node;
                action=nextOrderStop.pickup?T("Picking up"):T("Delivering");
            }
        }
        return F($"{action} · {BuildingCode(target)}");
    }

    static readonly Color ReturnPreviewColor=new Color32(129,93,162,255);

    readonly List<Rect> occupiedMapRects=new List<Rect>();

    void Map()
    {
        var view=MapView;
        occupiedMapRects.Clear();
        DrawAtmosphere();
        foreach(var roof in RoofLabels)
        {
            Vector2 center=MapToScreen(MapPoint(roof.x,roof.y));
            if(!view.Contains(center) || center.x<view.x+25 || center.x>view.xMax-25
                || center.y<view.y+14 || center.y>view.yMax-14) continue;
            Rect label=new Rect(center.x-53,center.y-13,106,26);
            roofLabel.normal.textColor=new Color32(69,43,30,255);
            GUI.Label(new Rect(label.x+1,label.y+1,label.width,label.height),T(roof.label),roofLabel);
            roofLabel.normal.textColor=new Color32(255,247,208,255);
            GUI.Label(label,T(roof.label),roofLabel);
        }
        bool overItinerary=false; reorderPin=default;
        var rider=simulation.riders[simulation.riderIndex];
        Vector2 mouse=Event.current.mousePosition;
        bool covered=(ShowStageStrip && StageStrip.Contains(mouse)) || (simulation.level<2 && OverviewRect.Contains(mouse)) || (simulation.CrossingChoice(rider) && CrossingRect.Contains(mouse)) ||  (ShowReceipts && ReceiptRect.Contains(mouse)) || (FocusAvailable && FocusRect.Contains(mouse)) || (ForecastVisible && ForecastRect.Contains(mouse)) || (ShowUrgentOrders && UrgentOrdersRect.Contains(mouse)) || (ShowDispatchHint && HintRect.Contains(mouse)) || new Rect(12,12,590,92).Contains(mouse)
            || (openStop>=0 && StopPanelRect.Contains(mouse))
            || (inspectedRider>=0 && RiderPanelRect.Contains(mouse))
            || simulation.finished
            || ((simulation.finished || (simulation.running && simulation.selected.Count>0)) && DispatchPanelRect.Contains(mouse));
        GUI.enabled=!covered;
        string hovered=null;
        for(int i=0;i<simulation.names.Length;i++)
        {
            if(simulation.names[i]=="Junction") continue;
            Vector2 point=MapToScreen(simulation.positions[i]);
            int pending=simulation.running?simulation.orders.Count(o=>o.release<=simulation.clock && o.state==0 && o.pickup==i):0;
            var hit=new Rect(point.x-13,point.y-13,26,26);
            string marker="·";
            var style=GUI.skin.button;
            if(simulation.orders.Any(o=>o.pickup==i))
            {
                string code=BuildingCode(i);
                var roof=Array.Find(RoofLabels,label=>label.label==code);
                Vector2 center=MapToScreen(MapPoint(roof.x,roof.y));
                hit=new Rect(center.x+code.Length*4+5,center.y-12,25,24);
                if(pending>0)
                {
                    marker=F($"{code} · {pending}");
                    float w=Mathf.Max(96f,pickupBadge.CalcSize(new GUIContent(marker)).x+22f);
                    hit=new Rect(Mathf.Clamp(center.x-w/2,8,1120-w-8),center.y-13,w,26);
                    occupiedMapRects.Add(hit);
                    GUI.DrawTexture(new Rect(hit.x-4,hit.y-4,hit.width+8,hit.height+8),pickupHalo);
                    int fresh=simulation.orders.Count(o=>o.pickup==i && o.state==0 && o.release>0 &&
                        o.release<=simulation.clock && simulation.clock-o.release<3);
                    if(fresh>0)
                    {
                        var flag=new Rect(hit.xMax-42,hit.y-20,76,20);
                        occupiedMapRects.Add(flag);
                        GUI.Box(flag,F($"{fresh} new"),mapLabel);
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
            hovered=T(simulation.names[i]);
        }
        for(int i=0;i<simulation.riders.Length;i++)
        {
            var item=simulation.riders[i];
            if(!world) continue;
            Rect hit=world.RiderHitbox(i);
            Vector2 point=hit.center;
            int carried=item.route.Count(stop=>stop.order!=null && !stop.pickup && stop.order.pickedAt>=0);
            var loadRect=new Rect(hit.xMax-3,hit.yMax-7,37,19);
            occupiedMapRects.Add(hit);
            occupiedMapRects.Add(loadRect);
            GUI.Box(loadRect,F($"{carried}/{item.capacity}"),riderTag);
            bool focused=i==inspectedRider || (simulation.selected.Count>0 && i==simulation.riderIndex);
            if(GUI.Button(hit,GUIContent.none,GUIStyle.none))
            {
                inspectedRider=inspectedRider==i?-1:i;
                if(simulation.running && simulation.selected.Count>0) { simulation.riderIndex=i; guideRiderPicked=true; }
            }
            if(focused)
            {
                var tag=new Rect(Mathf.Clamp(point.x-35,8,1120-78),Mathf.Max(108,hit.y-21),70,19);
                if(occupiedMapRects.Any(r=>r!=hit && r.Overlaps(tag)))
                {
                    var below=new Rect(tag.x,Mathf.Min(DispatchPanelRect.y-22,hit.yMax+3),tag.width,tag.height);
                    var higher=new Rect(tag.x,Mathf.Max(108,tag.y-24),tag.width,tag.height);
                    if(!occupiedMapRects.Any(r=>r!=hit && r.Overlaps(higher))) tag=higher;
                    else if(!occupiedMapRects.Any(r=>r!=hit && r.Overlaps(below))) tag=below;
                }
                occupiedMapRects.Add(tag);
                GUI.Box(tag,T(item.name),riderTag);
                Paint(new Rect(tag.x+12,tag.yMax-2,46,2),RiderColors[i]);
            }
            if(!covered && hit.Contains(mouse))
            hovered=F($"{item.name} · {RiderStatus(item)}");
        }
        GUI.enabled=true;
        if(simulation.running && simulation.selected.Count>0 && rider.Load+simulation.selected.Count<=rider.capacity && simulation.CanAssign(rider))
        {
            var plan=simulation.Plan(rider);
            var returnPreview=new Stop{waypoint=simulation.NearestCanteen(plan.Last().Node)};
            plan.Add(returnPreview);
            overItinerary=DrawItinerary(rider,plan);
        }
        if(returnBadge>=0 && simulation.running && simulation.selected.Count>0)
            Pin(returnBadge,"↩ "+BuildingCode(returnBadge),ReturnPreviewColor,14);
        DeliveryMarkers();
        if(!overItinerary && hovered!=null)
            GUI.Box(new Rect(12,482,227,26),hovered,mapLabel);
    }
    static readonly Color[] RiderColors={new Color32(204,75,56,255),
        new Color32(32,126,98,255),new Color32(56,108,183,255)};
    static readonly Rect RiderPanelRect=new Rect(806,596,302,206);
    int inspectedRider=-1;
    Vector2 lastDrop;
    float starBurstUntil, startBannerUntil;
    Texture2D starIcon, emptyStarIcon;


    void RiderPanel()
    {
        var rider=simulation.riders[inspectedRider];
        GUILayout.BeginArea(RiderPanelRect,GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label(T(rider.name),sectionLabel);
        if(GUILayout.Button("×",GUILayout.Width(28))) inspectedRider=-1;
        GUILayout.EndHorizontal();
        GUILayout.Label(rider.art=="swift"?T("Express · reduced crowd delay"):rider.art=="cargo"?T("Batch · RM2 for paired on-time drops"):T("Relief · +25% empty speed, steadier crossings"),orderDetails);
        GUILayout.Label(F($"Capacity  {rider.Load} / {rider.capacity}   ·   Speed {rider.speed:0.##}×"));
        if(rider.route.Count==0)
        {
            GUILayout.Label(F($"Ready at {simulation.names[rider.node]}"));
            if(simulation.level==2 && simulation.running)
            {
                int target=rider.node==0?2:0;
                float eta=simulation.Arrival(rider.node,target,rider.EmptySpeed,simulation.clock,rider)-simulation.clock;
                if(GUILayout.Button(F($"Stage at {BuildingCode(target)}  ·  {eta:0.0}s")))
                    simulation.StageRider(rider,target);
                var wave=simulation.orders.Where(o=>o.pickup==target && o.release>simulation.clock).OrderBy(o=>o.release).FirstOrDefault();
                GUILayout.Label(wave==null?T("No more scheduled pickups there."):
                    F($"Next {BuildingCode(target)} order in {wave.release-simulation.clock:0}s"),orderDetails);
            }
        }
        else if(rider.Returning)
            GUILayout.Label(F($"{(rider.repositioning?"Repositioning":"Returning")} to {simulation.names[rider.route[0].Node]} · {Mathf.Max(0,rider.arrival-simulation.clock):0.0}s"));
        else
        {
            var arrivals=simulation.Estimates(rider,rider.route).ToArray();
            GUILayout.Label(F($"Destination  {simulation.names[arrivals.Last().order.drop]}"));
            GUILayout.Label(F($"Next stop  {simulation.names[rider.route[0].Node]} · {Mathf.Max(0,rider.arrival-simulation.clock):0.0}s"));
            GUILayout.Label(T("Deliveries  ")+string.Join(" → ",arrivals.Select(a=>T(simulation.names[a.order.drop]))));
            GUILayout.Label(F($"Route time left  {Mathf.Max(0,arrivals.Last().eta-simulation.clock):0.0}s"));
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
        CoverRider("cruise",T("Feidudu"),985,598,142);
        CoverRider("cargo",T("Lulu"),837,634,149);
        CoverRider("swift",T("Naiwa"),683,677,164);
        Paint(new Rect(103,136,82,6),Honey);
        GUI.Label(new Rect(99,158,516,111),T("CAMPUS"),titleStyle);
        GUI.Label(new Rect(99,239,516,111),T("RUSH"),titleStyle);
        GUI.Label(new Rect(108,359,460,42),T("DELIVERY DISPATCH"),subtitleStyle);
        if(GUI.Button(new Rect(108,432,286,56),(unlocked>0?T("Continue campaign"):T("Start campaign")),goldButton))
        {
            Play("click");
            screen=View.Game;
            Setup(unlocked);
        }
        if(GUI.Button(new Rect(108,500,286,50),T("How to play"),menuButton))
        {
            Play("click");
            helpReturn=View.Title;
            screen=View.HowTo;
        }
        if(GUI.Button(new Rect(108,562,286,44),T("Campaign logbook"),menuButton)) { Play("click"); screen=View.Logbook; }
        if(GUI.Button(new Rect(412,618,208,44),T("Endless Rush"),menuButton)) screen=View.Endless;
        if(GUI.Button(new Rect(108,618,286,44),T("Special dispatches"),menuButton)) { screen=View.Challenges; Play("click"); }
        if(GUI.Button(new Rect(108,674,140,44),T("Settings"),menuButton)) OpenSettings();
        if(GUI.Button(new Rect(412,674,208,44),T("Credits & Licences"),menuButton)) screen=View.Credits;
        if(GUI.Button(new Rect(254,674,140,44),T("Quit"),menuButton)) Application.Quit();
        Paint(new Rect(0,736,1120,74),new Color32(16,42,40,225));
        GUI.Label(new Rect(108,754,420,30),F($"CAMPAIGN   {bestStars.Sum()} / 9 stars"),lightDetails);
        GUI.Label(new Rect(760,744,330,24),"Zou Zhongyuan  ·  SWE2409076",authorStyle);
        GUI.Label(new Rect(760,764,330,22),T("Xiamen University Malaysia  ·  2026"),universityStyle);
    }

    void HowToScreen()
    {
        Paint(new Rect(0,0,1120,810),new Color32(247,240,221,255));
        Paint(new Rect(0,0,1120,7),new Color32(64,113,83,255));

        GUI.Label(new Rect(64,44,600,22),T("CAMPUS RUSH  /  FIELD GUIDE"),guideKicker);
        SectionBanner(new Rect(62,65,966,55),T("How to run a shift"));

        GUI.Label(new Rect(64,122,920,50),
            T("You are the dispatcher, not a rider. Read the board, match orders to riders, and commit before the clock eats your margin."),guideIntro);
        string[] titles={T("1  Pick the orders"),T("2  Pick the rider"),T("3  Send, then adjust")};
        string[] bodies={
            T("Click an Urgent Orders row to select an order in one click, or open a gold pickup badge. In Level 3, use the quick-stage buttons to position idle riders before pickups."),
            T("Smart selection suggests a rider. Click another card to change riders. Naiwa carries one parcel. Lulu and Feidudu carry two. Compare their timing before sending."),
            T("Gold chevrons point toward deliveries. A parallel lavender dotted lane marks the return. Focus [F] slows time to plan. It recharges gradually and gains 2s per on-time drop.")
        };
        for(int i=0;i<3;i++)
        {
            var card=new Rect(64+i*332,190,308,330);
            GUI.Box(card,GUIContent.none);
            Paint(new Rect(card.x,card.y,card.width,5),new Color32(217,154,43,255));
            GUI.Label(new Rect(card.x+18,card.y+22,272,30),titles[i],guideHeading);
            GUI.Label(new Rect(card.x+18,card.y+64,272,240),bodies[i],guideBody);
        }
        GUI.Box(new Rect(64,548,964,104),GUIContent.none);

        GUI.Label(new Rect(84,562,920,24),T("PAYOUT RULES"),guideLegend);
        GUI.Label(new Rect(84,586,920,62),
            T("On time: full fee.   Late: half fee.   Undelivered: RM0.\nOne star clears the shift. From the second consecutive on-time drop, earn RM1 extra each time. Late or missed orders break the streak."),
            guideBody);
        GUI.Label(new Rect(64,746,990,35),T("Q Pickup    1–9 / 0 Order    Tab Rider    R Swap stops    Space Send    F Focus    Esc Pause    M Overview"),guideLegend);
        if(GUI.Button(new Rect(64,678,240,50),helpReturn==View.Game?T("Back to shift"):T("Back to title"),menuButton))
        {
            Play("click");
            screen=helpReturn;
        }
        if(GUI.Button(new Rect(320,678,240,50),T("Start shift"),menuButton))
        {
            Play("click");
            screen=View.Game;
            if(helpReturn!=View.Game) Setup(unlocked);
        }
    }

    void ShiftEffects()
    {
        if(simulation.endless!=null) return;
        int count=simulation.EarnedStars();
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
            GUI.Label(new Rect(622,65,166,30),T("Shift started!"),sectionLabel);
        }
    }
    void ShiftResult()
    {
        Paint(new Rect(0,0,1120,810),new Color(.12f,.20f,.16f,.56f));
        GUI.Box(new Rect(82,143,956,524),GUIContent.none);
        int rating=simulation.EarnedStars();
        bool allClear=bestStars.All(value=>value>0);
        string resultTitle=rating==0?T("Try the shift again"):
            (simulation.level==2&&allClear?T("All three shifts cleared!"):T("Shift cleared!"));
        SectionBanner(new Rect(90,152,421,65),resultTitle);
        for(int i=0;i<3;i++) Star(new Rect(111+i*65,226,53,53),i<rating);
        GUI.Label(new Rect(108,305,410,30),F($"Earned RM{simulation.TotalRevenue:0.##}  ·  {rating}/3 stars"),sectionLabel);
        GUI.Label(new Rect(108,329,410,19),F($"{PayoutDetail}   ·   Combo ×{simulation.streak}"),orderDetails);
        int delivered=simulation.orders.Count(order=>order.state==2);
        int late=simulation.orders.Count(order=>order.state==2 && order.payout<order.fee);
        GUI.Label(new Rect(108,346,410,24),
            F($"On time {delivered-late}   ·   Late {late}   ·   Undelivered {simulation.orders.Length-delivered}"));
        string nextStar=rating<3
            ? F($"RM{simulation.StarTarget(rating)-simulation.baseRevenue:0.##} short of {(rating==0?"clearing the shift":"the next star")}.")
            : T("All three stars earned.");
        GUI.Label(new Rect(108,377,410,24),nextStar);
        var closest=simulation.orders.Where(o=>o.state==2 && o.deliveredAt<=o.due).OrderBy(o=>o.due-o.deliveredAt).FirstOrDefault();
        string margin=closest==null?T("No on-time delivery"):F($"Closest: #{Array.IndexOf(simulation.orders,closest)+1} · {closest.due-closest.deliveredAt:0.0}s to spare");
        GUI.Label(new Rect(108,411,410,22),F($"{margin}     /     Personal best RM{PlayerPrefs.GetFloat(BestKey):0.##}"),orderDetails);

        GUI.Label(new Rect(108,470,405,28),simulation.contractEarned?T("Contract earned  ·  ")+T(ContractTitles[simulation.level]):T("Contract  ·  ")+T(ContractTitles[simulation.level]),orderTitle);
        GUI.Label(new Rect(108,502,390,54),T(ContractDetails[simulation.level]),orderDetails);
        DeliveryReview();
        if(GUI.Button(new Rect(108,588,182,44),T("Retry shift")))
        { Setup(simulation.level,simulation.challenge); StartShift(); }
        if(!simulation.challenge && rating>0 && simulation.level<2 && GUI.Button(new Rect(300,588,197,44),T("Next level"))) { Play("click"); Setup(simulation.level+1); }
        bool campaignEnding=!simulation.challenge && simulation.level==2 && rating>0 && allClear;
        if(campaignEnding && GUI.Button(new Rect(300,588,197,44),T("Campaign summary"))) { Play("win",.4f); screen=View.Finale; }
        if(!campaignEnding && (simulation.challenge || rating==0 || simulation.level==2) && GUI.Button(new Rect(300,588,197,44),simulation.challenge?T("Special dispatches"):T("Back to title")))
        { Play("click"); screen=simulation.challenge?View.Challenges:View.Title; Setup(0); }
    }
    void StartShift()
    {
        startBannerUntil=Time.unscaledTime+1.6f;
        simulation.running=true;
    }
    void OnGUI()
    {
        if(simulation.riders==null) return;
        if(Event.current.type==EventType.KeyUp) heldDispatchKeys.Remove(Event.current.keyCode);
        var original=GUI.matrix;
        if(screen!=View.Game || paused) Paint(new Rect(0,0,Screen.width,Screen.height),new Color32(25,41,36,255));
        float scale=Mathf.Min(Screen.width/1120f,Screen.height/810f);
        var offset=new Vector3((Screen.width-1120*scale)/2,(Screen.height-810*scale)/2,0);
        GUI.matrix=Matrix4x4.TRS(offset,Quaternion.identity,new Vector3(scale,scale,1));
        Theme();
        if(screen==View.Endless)
        {
            MenuBackground();
            EndlessMenu();
            GUI.matrix=original;
            return;
        }
        if(screen==View.Credits) { CreditsScreen(); GUI.matrix=original; return; }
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
        if(simulation.finished)
        {
            if(simulation.endless!=null) EndlessResult(); else ShiftResult();
            GUI.matrix=original;
            return;
        }
        GUI.Box(new Rect(12,12,590,92),GUIContent.none);
        GUI.Box(new Rect(13,12,588,49),GUIContent.none,inkPanel);
        GUI.Label(new Rect(22,15,290,30),DisplayShiftName,lightHeading);
        Paint(new Rect(22,58,568,3),new Color32(217,210,182,255));
        Paint(new Rect(22,58,568*(1-simulation.clock/simulation.limits[simulation.level]),3),RiderColors[simulation.level]);
        float remaining=simulation.limits[simulation.level]-simulation.clock;
        timerStyle.normal.textColor=remaining<=5?new Color32(255,146,111,255):
            remaining<=15?Honey:Cream;
        GUI.Label(new Rect(316,15,72,28),F($"{remaining:0}s"),timerStyle);
        GUI.Label(new Rect(394,13,198,22),F($"RM{simulation.TotalRevenue:0.##}   ·   Combo ×{simulation.streak}"),lightDetails);
        GUI.Label(new Rect(394,34,198,18),PayoutDetail,payoutStyle);
        if(simulation.endless!=null) GUI.Label(new Rect(22,63,410,27),F($"Seed {simulation.endless.Seed}   ·   Strikes {simulation.endless.Strikes}/3"),orderTitle);
        else if(simulation.challenge) GUI.Label(new Rect(22,63,418,27),F($"Special dispatch   ·   {simulation.waveTimes.Length} waves   ·   Full payout RM{simulation.StarTarget(2)}"),orderDetails);
        else for(int i=0;i<3;i++)
        {
            GUI.enabled=CanOpenShift(i);
            if(GUI.Button(new Rect(22+i*141,63,134,27),T(simulation.titles[i]))) { Play("click"); RequestDeparture(i); }
        }
        GUI.enabled=true;
        if(!simulation.running && GUI.Button(new Rect(449,63,143,27),T("Start shift"))) { Play("click"); StartShift(); }
        if(simulation.running && GUI.Button(new Rect(449,63,143,27),T("Reset shift"))) { Play("click"); RequestDeparture(simulation.level); }
        if(GuideStep==0) GuideArrow(new Rect(449,63,143,27));
        if(!simulation.challenge && simulation.level==0 && !FocusAvailable && !simulation.firstDispatchDone &&
            GUI.Button(new Rect(610,15,118,32),guideEnabled?T("Skip guide"):T("How to play")))
        {
            if(guideEnabled) CloseTutorial();
            else guideEnabled=true;
        }
        if(simulation.level<2 && GUI.Button(OverviewRect,overview?T("Sector [M]"):T("Overview [M]"))) overview=!overview;
        if(!simulation.finished && GUI.Button(new Rect(946,15,32,30),"?"))
        {
            Play("click");
            helpReturn=View.Game;
            screen=View.HowTo;
        }
        if (GUI.Button(new Rect(986,14,122,34),T("Pause [Esc]"))) SetPaused(true);
        if(!simulation.running)
        {
            GUI.Box(new Rect(284,620,552,117),GUIContent.none);
            GUI.Label(new Rect(305,632,510,26),simulation.challenge?DisplayShiftName:T(ContractTitles[simulation.level]),sectionLabel);
            GUI.Label(new Rect(305,666,510,50),simulation.challenge?T(ChallengeBriefs[simulation.level]):T(ContractDetails[simulation.level]),orderDetails);
        }
        DispatchHint();
        if(watchingFirst && simulation.running)
            GUI.Box(new Rect(12,112,325,36),F($"{guidedRider.name} → {BuildingCode(guidedOrder.drop)}   ·   Due at {guidedOrder.due}s"),mapLabel);
        else if(simulation.running && guidedOrder!=null && simulation.clock<guidedReceiptUntil)
            GUI.Box(new Rect(12,112,325,36),F($"First delivery   ·   {BuildingCode(guidedOrder.drop)}   ·   +RM{guidedOrder.payout:0.##}"),mapLabel);
        if(ShowStageStrip) QuickStage();
        if(ShowUrgentOrders) UrgentOrders();
        if(FocusAvailable) FocusControl();
        CrossingPanel();
        if(ForecastVisible) Forecast();
        if(inspectedRider>=0 && !simulation.finished) RiderPanel();
        else if(ShowReceipts) ReceiptPanel();
        if(openStop>=0)
        {
        GUILayout.BeginArea(StopPanelRect,GUI.skin.box);
        GUILayout.BeginHorizontal();
        GUILayout.Label(T(simulation.names[openStop]),stopTitle,GUILayout.Width(170));
        bool close=GUILayout.Button("×",GUILayout.Width(28));
        GUILayout.EndHorizontal();
        if(!simulation.running) GUILayout.Label(T("Start the shift to see incoming orders."));
        else if(!simulation.orders.Any(o=>o.release<=simulation.clock && o.state==0 && o.pickup==openStop))
            GUILayout.Label(T("No orders to pick up here."));
        orderScroll=GUILayout.BeginScrollView(orderScroll);
        if(simulation.running)
        foreach(var order in simulation.orders.Where(o=>o.release<=simulation.clock && o.state==0 && o.pickup==openStop))
        {
            bool picked=simulation.selected.Contains(order);
            string title=F($"#{Array.IndexOf(simulation.orders,order)+1}  {simulation.names[order.drop]}");
            string timing=simulation.clock>order.due?F($"! {Mathf.CeilToInt(simulation.clock-order.due)}s late"):order.due-simulation.clock<=6?F($"! {Mathf.CeilToInt(order.due-simulation.clock)}s left"):F($"{Mathf.CeilToInt(order.due-simulation.clock)}s left");
            string detail=F($"From {simulation.names[order.pickup]}  •  RM{order.fee}\n{timing}");
            var card=GUILayoutUtility.GetRect(170,73,GUILayout.ExpandWidth(true));
            ReadOrderPointer(card,order);
            bool clicked=CardButton(card,title,detail,"parcel",
                picked?selectedCard:order.due-simulation.clock<=6?urgentCard:normalCard);
            if(GuideStep==2 && simulation.orders.Length>=3 && order==simulation.orders[2]) GuideArrow(card);
            GUILayout.Space(4);
            if(clicked) ToggleOrder(order);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if(close) openStop=-1;
        }
        if(simulation.running && simulation.selected.Count>0)
        {
        GUILayout.BeginArea(DispatchPanelRect,GUI.skin.box);
            GUILayout.BeginHorizontal();
            for(int i=0;i<simulation.riders.Length;i++)
            {
                var candidate=simulation.riders[i];
                var card=GUILayoutUtility.GetRect(165,82,GUILayout.ExpandWidth(true));
                ReadRiderPointer(card,i);
                if(RiderCard(card,candidate,i,i==simulation.riderIndex))
                {
                    Play("click",.6f);
                    simulation.riderIndex=i;
                    guideRiderPicked=true;
                }
                if(GuideStep==3 && i==(simulation.selected.Count>1?1:0)) GuideArrow(card);
            }
            GUILayout.EndHorizontal();

            var rider=simulation.riders[simulation.riderIndex];
            var plan=simulation.Plan(rider);
            bool fits=rider.Load+simulation.selected.Count<=rider.capacity;
            bool available=simulation.CanAssign(rider);
            if(!fits || !available)
                GUILayout.Label(!fits?T("Not enough space for these orders."):T("Rider is busy. Choose an idle rider."));
            var preview=simulation.Estimates(rider,plan).ToArray();
            if(fits && available)
                GUILayout.Label(string.Join("   |   ",preview.Select(e=>
                    F($"#{Array.IndexOf(simulation.orders,e.order)+1} ETA {e.eta:0.0}s ({e.order.due-e.eta:+0.0;-0.0;0}s)"))),orderDetails,GUILayout.Height(21));
            var before=simulation.Estimates(rider,rider.route).Sum(e=>simulation.Fee(e.order,e.eta));
            var after=preview.Sum(e=>simulation.Fee(e.order,e.eta));
            if(fits && available)
            {
                string returnCode=BuildingCode(simulation.NearestCanteen(plan.Last().Node));
                bool batchTip=rider.art=="cargo" && simulation.selected.Count==2 && simulation.selected[0].drop==simulation.selected[1].drop
                    && preview.All(e=>e.eta<=e.order.due);
                string tip=batchTip?T(" · +RM2 batch tip"):"";
                GUILayout.Label(F($"Gold delivery · Purple return ({returnCode}) · RM{before:0.##}→RM{after:0.##}{tip}"),orderDetails,GUILayout.Height(21));
            }
            GUI.enabled=CanReorder(rider);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button(T("Swap stops [R]"),GUILayout.Height(28))) simulation.reversed=!simulation.reversed;
            GUI.enabled=true;
            if(GUILayout.Button(T("Clear"),GUILayout.Width(64),GUILayout.Height(28))) { simulation.selected.Clear(); simulation.reversed=false; }
            GUI.enabled=fits && available && simulation.selected.Count>0;
            var previous=GUI.backgroundColor;
            GUI.backgroundColor=new Color32(185,222,159,255);
            var send=GUILayoutUtility.GetRect(150,28,GUILayout.ExpandWidth(true));
            if(GUI.Button(send,F($"{(rider.Returning?"Redirect":"Send")} {rider.name} [Space]"))) { Play("send",.75f); simulation.Confirm(rider,simulation.Plan(rider)); }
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
