#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public partial class Dispatch
{
    [DllImport("__Internal")] static extern int CampusTouchPoll();
    [DllImport("__Internal")] static extern void CampusTouchExpand();
    [DllImport("__Internal")] static extern void CampusTouchShow(string json);
    [DllImport("__Internal")] static extern int CampusTouchPoint(out float x,out float y);

    [Serializable] sealed class TouchItem
    {
        public int id;
        public string group,text,detail;
        public bool disabled,active,primary;
    }

    [Serializable] sealed class TouchFrame
    {
        public int revision;
        public string view,title,note;
        public bool chinese;
        public int musicVolume,effectsVolume;
        public List<TouchItem> items=new List<TouchItem>();
    }

    readonly Dictionary<int,Action> touchActions=new Dictionary<int,Action>();
    bool touchEnabled;
    RectTransform touchPage;
    int touchRevision;
    float nextTouchUpdate;
    string lastTouchState;

    void TouchControl(TouchFrame frame,int id,string group,string label,Action action,
        string detail="",bool enabled=true,bool active=false,bool primary=false)
    {
        frame.items.Add(new TouchItem {id=id,group=group,text=label,detail=detail,
            disabled=!enabled,active=active,primary=primary});
        if(enabled) touchActions.Add(id,action);
    }

    bool ReadTouchControls()
    {
        int command=CampusTouchPoll();
        touchEnabled=command>=0;
        if(!touchEnabled) { lastTouchState=null; return false; }
        // Only accept commands issued for the visible page. A second tap during
        // a menu transition must never activate a button on the next screen.
        if(command<=0 || command/1000!=touchRevision || !touchPage || touchPage!=page ||
            !page.gameObject.activeSelf || currentLayout==null || stroke!=null) return false;
        int id=command%1000;
        if(screen==View.Settings && (id>=500 && id<=600 || id>=700 && id<=800))
        {
            var sliders=page.GetComponentsInChildren<Slider>();
            if(sliders.Length==2)
            {
                if(id<=600) sliders[0].value=(id-500)/100f;
                else sliders[1].value=(id-700)/100f;
            }
        }
        else if(touchActions.TryGetValue(id,out var action)) action();
        else return false;
        nextTouchUpdate=0;
        return screen!=View.Game || !simulation.running || paused || currentLayout==null;
    }

    void RenderTouchControls()
    {
        if(!touchEnabled) return;
        if(touchPage!=page)
        {
            touchPage=page;
            touchRevision=touchRevision%1000000+1;
            nextTouchUpdate=0;
        }
        if(Time.unscaledTime<nextTouchUpdate) return;
        bool play=screen==View.Game && simulation.running && !paused && !simulation.finished && !PresentedDraft;
        nextTouchUpdate=Time.unscaledTime+(play ? .15f : .5f);
        var frame=new TouchFrame {revision=touchRevision,chinese=Localization.Chinese,view=screen.ToString(),note=""};
        touchActions.Clear();
        if(play) TouchDispatch(frame);
        else TouchMenu(frame);
        string state=JsonUtility.ToJson(frame);
        if(state==lastTouchState) return;
        CampusTouchShow(state);
        lastTouchState=state;
    }

    void TouchDispatch(TouchFrame f)
    {
        f.view="Run";
        f.title=$"{Mathf.CeilToInt(simulation.limits[simulation.level]-simulation.clock)}s   ·   RM {simulation.TotalRevenue:0.#}";
        int count=simulation.selected.Count;
        int pending=0;
        for(int i=0;i<simulation.orders.Length;i++)
        {
            var o=simulation.orders[i];
            if(!Pending(o)) continue;
            pending++;
            bool chosen=simulation.selected.Contains(o);
            TouchControl(f,i+1,"orders",$"#{i+1}  {Code(o.drop)}",()=>{if(Pending(o)) ToggleOrder(o);},
                $"RM{o.fee} · {Mathf.CeilToInt(o.due-simulation.clock)}s",chosen || count<2,chosen);
        }
        for(int i=0;i<simulation.riders.Length;i++)
        {
            int index=i;
            var r=simulation.riders[i];
            string state=r.route.Count==0?L("Ready","就绪"):r.Returning?L("Return","返回"):Code(r.route[0].Node);
            TouchControl(f,101+i,"riders",T(r.name),()=>simulation.riderIndex=index,
                $"{state} · {r.Load}/{r.capacity}",active:r==Current);
        }
        var next=simulation.orders.FirstOrDefault(o=>o.release>simulation.clock);
        f.note=count>0?Timing():
            GuideStep==0?L("Tap D5 on the map, or choose #3 and send.","点地图上的 D5 气泡，或选第 3 单再发车。"):
            pending>0?L("Select up to two orders, then send.","可选两单拼送，选好后点发车。"):
            next!=null?L("Next order in ","下一单  ")+Mathf.CeilToInt(next.release-simulation.clock)+"s":
            L("On the way","配送中");
        TouchControl(f,201,"dispatch",L("Send","发车")+(count>0?" · "+count:""),Send,enabled:CanSend,primary:true);
        float left=Current.readyAt-simulation.clock;
        TouchControl(f,202,"dispatch",left>0?$"{Mathf.CeilToInt(left)}s":L("Dash","冲刺"),
            ()=>Dash(simulation.riderIndex),enabled:Current.route.Count>0 && left<=0);
        TouchControl(f,203,"dispatch",L("Swap","换序"),()=>simulation.reversed=!simulation.reversed,
            enabled:count==2 || count>0 && Current.Load>0 && simulation.level==2);
        TouchControl(f,204,"tools",L("Focus","专注"),simulation.ToggleFocus,
            enabled:simulation.focusLeft>0,active:simulation.focusActive);
        TouchControl(f,205,"tools",L("Map","地图"),()=>overview=!overview,active:overview);
        TouchControl(f,206,"tools",L("Pause","暂停"),()=>SetPaused(true));
        if(simulation.CrossingChoice(Current))
            TouchControl(f,207,"route",simulation.southRoad?L("Bridge","湖桥"):L("South road","南路"),
                ()=>simulation.southRoad=!simulation.southRoad);
        if(count==0 && simulation.level==2 && Current.route.Count==0)
        {
            int stop=Current.node==0?2:0;
            TouchControl(f,208,"route",L("Stage at ","调往 ")+Code(stop),()=>simulation.StageRider(Current,stop));
        }
    }

    // Reuse the actual Unity buttons so unlocks, settings and navigation stay
    // identical to the canvas, including confirmed reset and demo mode.
    void TouchMenu(TouchFrame f)
    {
        bool game=screen==View.Game;
        if(game) f.view=simulation.finished?"Results":paused?"Pause":PresentedDraft?"Perks":"Brief";
        f.title=screen==View.Title?L("Choose a mode","选择模式"):page.GetComponentInChildren<TMP_Text>().text;
        if(f.view=="Brief") f.note=GuideStep==0?L("Send #3 to D5 first. The clock waits for you.","先送第 3 单到 D5，首次发车后才计时。"):
            simulation.challenge?T(ChallengeBriefs[simulation.level]):T(ContractDetails[simulation.level]);
        if(f.view=="Results") f.note=$"RM {simulation.TotalRevenue:0.#}";
        if(screen==View.HowTo) f.note=L("Tap a bubble to send. Drag through two bubbles to batch. Tap a rider, then Dash to boost.",
            "点气泡自动派单，划过两个气泡后松手拼单。选中骑手，再点冲刺加速。");
        if(screen==View.Endless) f.note=T("Seed")+"  "+seedText;
        if(screen==View.Settings)
        {
            f.musicVolume=Mathf.RoundToInt(musicLevel*100);
            f.effectsVolume=Mathf.RoundToInt(audioSource.volume*100);
        }
        int i=0;
        foreach(var button in page.GetComponentsInChildren<Button>())
        {
            var label=button.GetComponentInChildren<TMP_Text>();
            if(!label) continue;
            string text=label.text, detail="";
            if(f.view=="Results" && text.StartsWith("#")) continue;
            if(f.view=="Perks") (text,detail)=PerkInfo(Arcade.Choices[i]);
            if(screen==View.Logbook && i<3) text=T(simulation.titles[i]);
            if(screen==View.Challenges && i<2) text=T(challengeTitles[i]);
            if(f.view=="Brief" || f.view=="Pause") text=text.Split('/')[0].Trim();
            if(screen==View.Title && i==0) f.note=L("Tap a mode below or play directly on the map.","可在下方选模式，也可直接点游戏画面。");
            bool primary=button.GetComponent<Image>().color==Gold;
            TouchControl(f,301+i,"menu",text,()=>{
                if(button && button.isActiveAndEnabled && button.interactable) button.onClick.Invoke();
            },detail,button.interactable,primary:primary);
            i++;
        }
        if(screen==View.Title)
            TouchControl(f,400,"language",Localization.Chinese?"English":"简体中文",
                ()=>Localization.SetChinese(!Localization.Chinese,true));
    }
}
#endif
