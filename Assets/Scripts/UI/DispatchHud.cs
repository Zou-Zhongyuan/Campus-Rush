using static DispatchSimulation;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class Dispatch
{
    static readonly string[] Food={"boba","rice","burger","coffee"};
    readonly Dictionary<Order,RectTransform> bubbles=new Dictionary<Order,RectTransform>();
    readonly List<RectTransform> docks=new List<RectTransform>();
    RectTransform coinLayer;
    TextMeshProUGUI cash;
    float cashValue;

    void GamePage()
    {
        if(simulation.finished) { Results(); return; }
        if(paused) { PauseMenu(); return; }
        if(PresentedDraft) { PerkMenu(); return; }
        if(!simulation.running)
        {
            if(GuideStep==0) { GuideIntro(); return; }
            var panel=Modal(DisplayShiftName,620,400);
            Label(panel,34,104,546,50,$"{simulation.limits[simulation.level]}s    /    {simulation.orders.Length} "+L("orders","单")
                +"    /    RM "+simulation.StarTarget(0)+L(" to clear"," 过关"),22,Mint);
            Label(panel,34,162,548,108,simulation.challenge?T(ChallengeBriefs[simulation.level]):
                T(ContractDetails[simulation.level]),21,Cream,false,true);
            ButtonAt(panel,32,307,185,58,T("Back to title"),Home);
            ButtonAt(panel,230,307,358,58,L("Start shift    /    Space","开始班次    /    空格"),StartShift,true,21);
            return;
        }
        coinLayer=Box(page,0,0,W,H,"Flying coins");
        bubbles.Clear();
        docks.Clear();
        Bind(LayoutMap);
        for(int i=0;i<simulation.names.Length;i++)
            if(simulation.names[i]!="Junction") Nameplate(i);
        for(int i=0;i<simulation.orders.Length;i++) FoodBubble(simulation.orders[i],i);
        for(int i=0;i<simulation.riders.Length;i++) RiderCard(i);
        Dashboard();
        DispatchBar();
        FeverFrame();
        guideCard=null;
        if(Guiding) GuidePanel();
        GesturePreview();
        Bind(PlacePopups);
    }

    void Nameplate(int node)
    {
        // Keep the full gesture hit area while exposing more of each roof.
        string code=Code(node);
        float width=code.Length==2?35:45;
        bool canteen=simulation.canteens.Contains(node);
        int shown=0;
        var tag=ImageAt(page,0,0,width,21,Glass,"pill");
        tag.name="Roof "+code;
        tag.pixelsPerUnitMultiplier=3;
        var text=Label(tag.rectTransform,0,0,width,21,code,15,Cream,true);
        Bind(()=>{
            int count=0;
            if(FullMap && canteen)
                foreach(var order in simulation.orders)
                    if(order.pickup==node && Pending(order)) count++;
            if(count!=shown)
            {
                shown=count;
                float w=count>0?PendingWidth:width;
                tag.rectTransform.sizeDelta=new Vector2(w,21);
                text.rectTransform.sizeDelta=new Vector2(w-10,21);
                Move(text.rectTransform,w*.5f,10.5f);
                text.text=count>0?$"{code} · {count}":code;
            }
            Vector2 p=RoofPoint(node);
            Move(tag.rectTransform,p.x,p.y);
            bool selected=simulation.selected.Any(o=>o.drop==node);
            bool active=simulation.orders.Any(o=>o.drop==node && o.state==1);
            text.color=selected || active || count>0 ? Ink:Cream;
            tag.color=selected?Gold:count>0?new Color32(255,218,135,255):active?Mint:Glass;
        });
    }

    void FoodBubble(Order order,int index)
    {
        var card=Panel(page,0,0,88,94,Glass);
        bubbles.Add(order,card);
        card.GetComponent<Image>().raycastTarget=true;
        var ring=Meter(card,20,5,48,48,Mint,out var track,"ring");
        var icon=ImageAt(card,29,14,30,30,Color.white,Food[index%4]);
        var hub=Label(card,44,5,59,19,Code(order.pickup),15,Mint,true);
        var text=Label(card,2,51,84,22,"#"+(index+1)+" > "+Code(order.drop),16,Cream,true);
        var due=Label(card,2,72,84,18,"",13,Fog,true);
        var highlight=Guiding?GuideRim(card):null;
        bool? wasFull=null;
        Bind(()=>{
            card.gameObject.SetActive(Pending(order));
            if(!Pending(order)) return;
            if(wasFull!=FullMap)
            {
                wasFull=FullMap;
                hub.gameObject.SetActive(FullMap);
                card.sizeDelta=FullMap?new Vector2(110,76):new Vector2(88,94);
                void Place(RectTransform element,float x,float y,float w,float h)
                {
                    element.sizeDelta=new Vector2(w,h);
                    Move(element,x,y);
                }
                float d=FullMap?36:48,x0=FullMap?24:44,y0=FullMap?24:29;
                Place(track.rectTransform,x0,y0,d,d);
                Place(ring.rectTransform,x0,y0,d,d);
                Place(icon.rectTransform,x0,y0,d-15,d-15);
                Place(text.rectTransform,FullMap?73:44,FullMap?34:62,FullMap?59:84,22);
                Place(due.rectTransform,FullMap?55:44,FullMap?58:81,FullMap?104:84,18);
            }
            Vector2 pos=foodPositions[order];
            Move(card,pos.x,pos.y+(reducedMotion?0:Mathf.Sin(Time.time*4+index)*3));
            float left=order.due-simulation.clock;
            ring.fillAmount=Mathf.Clamp01(left/(order.due-order.release));
            ring.color=Color.Lerp(Coral,Mint,Mathf.Clamp01((left-5)/13f));
            bool chosen=simulation.selected.Contains(order);
            bool target=highlight && GuideTarget(order);
            if(highlight) highlight.enabled=target;
            if(target) ring.color=Gold;
            text.color=chosen || target?Gold:Cream;
            card.GetComponent<Image>().color=chosen?new Color32(26,99,77,255):target?new Color32(81,58,20,255):Glass;
            card.localScale=Vector3.one*(reducedMotion?1:chosen?1.04f:1);
            if(!chosen && pickupIndex==order.pickup) card.GetComponent<Image>().color=new Color32(27,94,103,255);
            due.color=left<=6?Coral:Fog;
            due.text=$"RM{order.fee}  {Mathf.CeilToInt(left)}s";
            if(stroke==null) HighlightStops(order,card);
        });
    }

    void Dashboard()
    {
        var bar=Panel(page,(W-1240)/2,17,1240,88,Glass);
        Label(bar,22,9,201,31,DisplayShiftName,21,Cream);
        var clockText=Label(bar,22,42,85,35,"",26,Gold);
        var timer=Meter(bar,109,54,101,10,Mint);
        var score=Label(bar,246,9,176,31,"",16,Fog);
        if(simulation.endless==null) Stars(bar,244,42,0,true);
        else Label(bar,246,43,173,29,"SEED  "+simulation.endless.Seed,17,Gold);
        ImageAt(bar,427,15,29,29,Color.white,"coin");
        cash=Label(bar,466,9,142,38,"",28,Cream);
        var combo=Label(bar,429,46,176,29,"",17,Gold);
        var heat=Label(bar,613,10,174,32,"",17,Gold);
        var fever=Meter(bar,613,51,166,15,Gold);
        var focus=ButtonAt(bar,800,17,142,54,"",simulation.ToggleFocus);
        var focusText=focus.GetComponentInChildren<TMP_Text>();
        ButtonAt(bar,952,17,115,54,L("Map  M","全览 M"),()=>overview=!overview);
        ButtonAt(bar,1077,17,59,54,"?",OpenHelp);
        ButtonAt(bar,1146,17,75,54,"Esc",()=>SetPaused(true));
        Bind(()=>{
            float remaining=simulation.limits[simulation.level]-simulation.clock;
            clockText.text=$"{Mathf.CeilToInt(remaining)}s";
            timer.fillAmount=remaining/simulation.limits[simulation.level];
            timer.color=remaining<=10?Coral:Mint;
            score.text=simulation.endless!=null ? L("Strikes  ","失误  ")+simulation.endless.Strikes+" / 3" :
                $"RM {simulation.baseRevenue:0.#} / {simulation.StarTarget(Mathf.Min(2,simulation.EarnedStars()))}";
            cashValue=reducedMotion||captureActive?simulation.TotalRevenue:
                Mathf.MoveTowards(cashValue,simulation.TotalRevenue,Time.unscaledDeltaTime*65);
            cash.text=$"RM {cashValue:0.#}";
            combo.text=L("COMBO  x","连击  x")+simulation.streak;
            fever.fillAmount=Arcade.Fever?(Arcade.FeverEnd-simulation.clock)/10:Arcade.Charge/100f;
            heat.text=L("FEVER   ","狂热   ")+fever.fillAmount.ToString("P0");
            focusText.color=simulation.focusActive?Ink:Cream;
            focusText.text=(simulation.focusActive?"0.35x":L("Focus","专注"))+$"  F  {simulation.focusLeft:0}s";
            focus.GetComponent<Image>().color=simulation.focusActive?Mint:Slate;
        });
    }

    void RiderCard(int index)
    {
        var r=simulation.riders[index];
        var tint=RiderColors[index];
        var card=Panel(page,W/2+(index-simulation.riders.Length*.5f)*372+9,H-114,354,96,Glass);
        docks.Add(card);
        card.GetComponent<Image>().raycastTarget=true;
        var outline=ImageAt(card,0,0,354,96,tint,"rim");
        var highlight=Guiding?GuideRim(card):null;
        var portrait=Panel(card,14,16,64,64,Color.Lerp(Cream,tint,.24f));
        var head=ImageAt(portrait,4,4,56,56,Color.white);
        head.type=Image.Type.Simple;
        head.sprite=world.RiderSprite(r.art);
        head.preserveAspect=true;
        Label(card,92,9,108,30,T(r.name),21,Cream);
        var slots=Label(card,200,9,63,30,"",17,tint);
        var status=Label(card,92,39,170,23,"",16,tint);
        Label(card,92,62,170,24,index==0?L("Crowd agility","灵活穿行"):index==1?L("Batch bonus","拼单奖励"):L("Fast return","快速返程"),14,Fog);
        var boost=Panel(card,273,12,67,72,Slate);
        Click(boost,()=>Dash(index));
        var charge=Meter(boost,14,4,39,39,tint,"ring");
        var marker=Panel(page,0,0,24,24,Ink,"pill");
        var badge=Meter(marker,1,1,22,22,tint,"ring");
        ImageAt(marker,6,6,12,12,tint,"bolt");
        ImageAt(boost,22,12,23,23,tint,"bolt");
        var boostText=Label(boost,1,44,65,22,"DASH",14,Cream,true);
        Bind(()=>{
            float left=Mathf.Max(0,r.readyAt-simulation.clock);
            charge.fillAmount=badge.fillAmount=1-Mathf.Clamp01(left/Arcade.Cooldown);
            boostText.text=left>0?$"{left:0.0}s":L("DASH","冲刺");
            Vector2 badgePos=Map(RiderPoint(index))+Vector2.down*16;
            bool visible=r.route.Count>0 && ClearSpace(badgePos,28,28);
            marker.gameObject.SetActive(visible);
            if(visible)
            {
                Move(marker,badgePos.x,badgePos.y);
                Reserve(badgePos,28,28);
            }
            outline.enabled=Current==r;
            if(highlight) highlight.enabled=index==0 && GuideStep==2 || index==1 && GuideStep>=3 && BothDormOrdersPending;
            card.GetComponent<Image>().color=Current==r?new Color32(24,76,62,250):Glass;
            slots.text=new string('●',r.Load)+new string('○',r.capacity-r.Load);
            status.text=r.route.Count==0?L("Ready","就绪")+"   /   "+Code(r.node):
                (r.Returning?L("Return","返回"):L("Next","前往"))+"   /   "+Code(r.route[0].Node);
            bool hover=RectTransformUtility.RectangleContainsScreenPoint(card,Input.mousePosition);
            float scale=reducedMotion?1:hover || stroke!=null && Current==r?1.08f:1;
            card.localScale=Vector3.Lerp(card.localScale,Vector3.one*scale,Time.unscaledDeltaTime*14);
        });
    }

    string Timing()
    {
        if(!CanSend) return L("Choose an available rider","请选择有空位的骑手");
        var estimates=simulation.Estimates(Current,simulation.Plan(Current)).ToArray();
        float slack=estimates.Min(e=>e.order.due-e.eta);
        float payout=estimates.Sum(e=>simulation.Fee(e.order,e.eta));
        return string.Join("  >  ",estimates.Select(e=>Code(e.order.drop)))+
            $"   ETA {estimates.Last().eta-simulation.clock:0.0}s   "+(slack<0?L("Late ","超时 "):L("Spare ","余量 "))+
            $"{Mathf.Abs(slack):0.0}s   RM{payout:0.#}";
    }

    RectTransform dispatchStrip,detourButton;
    const float StripWidth=828;
    void DispatchBar()
    {
        dispatchStrip=Panel(page,StripCenter-StripWidth/2,H-179,StripWidth,54,Glass);
        var caption=Label(dispatchStrip,16,0,435,54,"",17,Cream,false,true);
        var clear=ButtonAt(dispatchStrip,462,7,78,40,L("Clear","清空"),ClearSelection);
        var swap=ButtonAt(dispatchStrip,548,7,108,40,L("Swap / R","换序 / R"),()=>simulation.reversed=!simulation.reversed);
        var send=ButtonAt(dispatchStrip,664,7,155,40,L("Send / Space","发车 / Space"),Send,true);
        foreach(var button in new[]{clear,swap,send})
            button.GetComponentInChildren<TMP_Text>().enableWordWrapping=true;
        var sendButton=send.GetComponent<Button>();
        var highlight=Guiding?GuideRim(send):null;
        if(highlight) highlight.color=Cream;
        var detour=detourButton=ButtonAt(page,DetourCenter-120,H-233,240,44,"",()=>simulation.southRoad=!simulation.southRoad);
        var stage=ButtonAt(dispatchStrip,572,7,247,40,"",()=>{
            int stop=Current.node==0?2:0;
            simulation.StageRider(Current,stop);
        });
        Bind(()=>{
            bool selecting=simulation.selected.Count>0;
            swap.gameObject.SetActive(selecting && (simulation.selected.Count==2 || Current.Load>0 && simulation.level==2));
            send.gameObject.SetActive(selecting);
            clear.gameObject.SetActive(selecting);
            Move(clear,swap.gameObject.activeSelf?501:617,27);
            sendButton.interactable=CanSend;
            if(highlight) highlight.enabled=GuideStep==2 || GuideStep==4;
            bool crossing=simulation.CrossingChoice(Current);
            detour.gameObject.SetActive(crossing);
            if(crossing)
            {
                var alternate=simulation.Plan(Current,!simulation.southRoad);
                float seconds=simulation.Estimates(Current,alternate).Last().eta-simulation.clock;
                detour.GetComponentInChildren<TMP_Text>().text=(simulation.southRoad?L("Bridge","湖桥"):L("South road","南路"))+$"   /   {seconds:0.0}s";
            }
            bool parking=!selecting && simulation.level==2 && Current.route.Count==0;
            stage.gameObject.SetActive(parking);
            if(parking) stage.GetComponentInChildren<TMP_Text>().text=L("Stage at  ","调往  ")+Code(Current.node==0?2:0);
            float width=selecting?435:parking?540:StripWidth-32;
            caption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            Move(caption.rectTransform,16+width/2,27);
            caption.alignment=selecting||parking?TextAlignmentOptions.MidlineLeft:TextAlignmentOptions.Center;
            if(selecting) caption.text=Timing();
            else if(HazardActive) caption.text=simulation.level==1?L("Class dismissal   /   Dash through the crowd","下课人潮   /   冲刺开路"):L("Bridge traffic   /   Dash to clear","桥面拥堵   /   冲刺开路");
            else if(GuideStep==1) caption.text=L("Clock paused   /   Click a bubble to select an order","计时暂停   /   点击气泡选单");
            else if(GuideStep==3) caption.text=L("Click to select   /   Click again to deselect   /   Right-click to clear","点击选单   /   再点取消   /   右键清空");
            else
            {
                var next=simulation.orders.FirstOrDefault(o=>o.release>simulation.clock);
                caption.text=next==null?L("Final orders   /   Shift to dash","最后一波   /   Shift 冲刺"):
                    L("Next pickup   /   ","下次取餐   /   ")+Code(next.pickup)+$"   ·   {Mathf.CeilToInt(next.release-simulation.clock)}s";
            }
        });
    }
}
