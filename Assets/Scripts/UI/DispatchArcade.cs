using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

public partial class Dispatch
{
    ArcadeDirector Arcade => simulation.arcade;
    float hitUntil,punchUntil,flashUntil,cashBounce;
    bool PresentedDraft => Arcade!=null && Arcade.Choices!=null && !simulation.finished;
    readonly Dictionary<int,float> pulses=new Dictionary<int,float>();
    readonly List<Action<float>> fxUpdates=new List<Action<float>>();

    void Dash(int index)
    {
        var rider=simulation.riders[index];
        if(Arcade.Dash(rider) && !reducedMotion)
        {
            world.Burst(simulation.Marker(rider),20,Arcade.Fever?Gold:Color.cyan,4);
            punchUntil=Time.unscaledTime+.12f;
        }
    }

    RectTransform clearReward;
    void OnRoadContact(Vector2 point,int tip)
    {
        // Several bodies can overlap one Dash. Keep the newest bell readable.
        if(clearReward) Destroy(clearReward.gameObject);
        clearReward=Popup(point,tip==0?L("ESPRESSO!","咖啡补给！"):L($"+RM{tip} CLEAR!", $"+RM{tip} 开路！"),Gold);
        if(reducedMotion) return;
        if(tip>0 && clearReward)
        {
            var exclamation=Panel(clearReward,-35,2,32,32,Coral,"pill");
            Label(exclamation,0,0,32,32,"!",21,Ink,true);
        }
        world.Burst(point,18,Gold,4);
        punchUntil=Time.unscaledTime+.16f;
    }

    readonly Dictionary<int,RectTransform> receipts=new Dictionary<int,RectTransform>();
    void OnDelivery(Order order)
    {
        if(!world || !InGame || world.terrain.sector!=simulation.level) return;
        var pos=simulation.positions[order.drop];
        bool clutch=order.due-order.deliveredAt<3 && order.payout==order.fee;
        string message=clutch?L("CLUTCH! ","压哨！ "):order.batchMate?.state==2?L("BATCH ","拼单 "):"";
        if(receipts.TryGetValue(order.drop,out var previous) && previous) Destroy(previous.gameObject);
        float credited=order.payout+order.tips;
        if(order.batchMate?.state==2) credited+=order.batchMate.payout+order.batchMate.tips;
        receipts[order.drop]=Popup(pos,message+$"+RM{credited:0.#}  x{simulation.streak}",order.payout==order.fee?Gold:Coral);
        if(reducedMotion) return;
        world.Burst(pos,18,Gold,4);
        pulses[order.drop]=Time.unscaledTime;
        hitUntil=Time.unscaledTime+.025f;
        punchUntil=Time.unscaledTime+.14f;
        FlyCoins(pos,3+simulation.streak%3);
    }

    void AnimateUi(RectTransform item,float duration,Action<float> animate)
    {
        float start=Time.unscaledTime;
        Action<float> update=null;
        update=now=>{
            float t=(now-start)/duration;
            if(item && t<1) animate(t);
            else
            {
                if(item) Destroy(item.gameObject);
                fxUpdates.Remove(update);
            }
        };
        fxUpdates.Add(update);
        animate(0);
    }

    readonly List<RectTransform> livePopups=new List<RectTransform>();

    // Run after the roof badges, order cards and rider markers have reserved
    // their current screen rectangles, including during a camera transition.
    void PlacePopups()
    {
        livePopups.RemoveAll(rect=>!rect);
        foreach(var rect in livePopups)
        {
            float extra=rect==clearReward?36:0;
            float width=rect.rect.width+extra+6;
            var position=rect.anchoredPosition;
            position.y=-position.y;
            position.x-=extra/2;
            var center=FreeCenter(position,width,42);
            Reserve(center,width,42);
            Move(rect,center.x+extra/2,center.y);
        }
    }

    RectTransform Popup(Vector2 point,string text,Color tint)
    {
        if(!page || screen!=View.Game) return null;
        float width=text=="!"?32:Mathf.Min(212,text.Length*11+28);
        var bubble=Panel(page,0,0,width,36,Ink,"pill");
        Label(bubble,4,0,width-8,36,text,18,tint,true);
        livePopups.Add(bubble);
        AnimateUi(bubble,.88f,t=>{
            var origin=Map(point);
            Move(bubble,origin.x,origin.y-60-(reducedMotion?0:28*t));
        });
        return bubble;
    }

    void FlyCoins(Vector2 point,int count)
    {
        if(!coinLayer || !cash) return;
        Vector2 start=Map(point),end=new Vector2(W/2-184,47);
        for(int i=0;i<count;i++)
        {
            int n=i;
            var coin=Panel(coinLayer,0,0,30,30,Color.white,"coin");
            AnimateUi(coin,.54f+n*.065f,t=>{
                Vector2 pos=Vector2.Lerp(start,end,t*t)+new Vector2((n-2)*38,-112-n*10)*(4*t*(1-t));
                Move(coin,pos.x,pos.y);
                coin.localRotation=Quaternion.Euler(0,t*720,0);
                if(t>.94f) cashBounce=Time.unscaledTime;
            });
        }
        Play("coin_pop",.32f);
    }

    void Feedback()
    {
        float now=Time.unscaledTime;
        for(int i=fxUpdates.Count-1;i>=0;i--) fxUpdates[i](now);
        foreach(var pair in pulses.ToArray())
        {
            float t=(now-pair.Value)/.39f;
            float scale=t<.25f?Mathf.Lerp(1,1.24f,t*4):t<.6f?Mathf.Lerp(1.24f,.95f,(t-.25f)/.35f):
                Mathf.Lerp(.95f,1,(t-.6f)*2.5f);
            world.terrain.Pulse(pair.Key,reducedMotion?1:scale);
            if(t>=1 || reducedMotion) pulses.Remove(pair.Key);
        }
        if(!reducedMotion && now<punchUntil)
            world.transform.position+=new Vector3(Mathf.Sin(now*98),Mathf.Cos(now*121),0)*(punchUntil-now);
        if(cash) cash.transform.localScale=Vector3.one*(1+(reducedMotion?0:Mathf.Max(0,.18f-(now-cashBounce))));
    }

    void FeverFrame()
    {
        var rim=ImageAt(page,0,0,W,H,Gold,"rim");
        var banner=Panel(page,W/2-171,114,342,38,Gold,"pill");
        var text=Label(banner,6,0,330,38,"",17,Ink,true);
        Bind(()=>{
            rim.enabled=Arcade.Fever;
            banner.gameObject.SetActive(Arcade.Fever);
            if(!Arcade.Fever) return;
            // Keep the lake visible by using the heat readout in wide views.
            float width=FullMap?188:342;
            banner.sizeDelta=new Vector2(width,FullMap?34:38);
            Move(banner,FullMap?W/2+76:W/2,FullMap?43:133);
            text.rectTransform.sizeDelta=new Vector2(width-8,34);
            Move(text.rectTransform,width/2,FullMap?17:19);
            text.text=L("GOLDEN FEVER RUSH","黄金狂热")+ $"    {Arcade.FeverEnd-simulation.clock:0.0}s";
        });
    }

    void PerkMenu()
    {
        var panel=Modal(L("Campus supply drop","社团补给"),1014,460);
        Label(panel,32,98,950,38,L("Pick one upgrade     /     Time slows to 8%","选择一项强化    /    时间减速至 8%"),19,Fog);
        for(int i=0;i<3;i++)
        {
            int slot=i;
            Perk perk=Arcade.Choices[i];
            var card=Panel(panel,30+i*322,154,306,274,Slate);
            Click(card,()=>ChoosePerk(slot));
            var key=Panel(card,20,19,48,44,RiderColors[i]);
            Label(key,0,0,48,44,"ZXC"[i].ToString(),24,Ink,true);
            string[] icons={"bolt","burger","ring","coffee","coin","star"};
            ImageAt(card,229,13,56,56,Color.white,icons[(int)perk]);
            var (name,detail)=PerkInfo(perk);
            Label(card,18,81,270,43,name,23,RiderColors[i]);
            Label(card,18,135,270,114,detail,19,Cream,false,true);
        }
    }
    void ChoosePerk(int slot)
    {
        Arcade.Choose(slot);
        Refresh();
    }
    (string,string) PerkInfo(Perk perk)
    {
        switch(perk)
        {
            case Perk.Motor: return (L("Overclocked Motor","涡轮电机"),L("All riders move 22% faster. Dash lasts 0.6s longer.","全员速度提升 22%，冲刺延长 0.6 秒。"));
            case Perk.Thermal: return (L("Double Thermal Box","双层保温箱"),L("Naiwa carries two. Active orders gain 4s on their deadline.","奶娃容量增至两单，场上订单时限延长 4 秒。"));
            case Perk.Airhorn: return (L("Sonic Airhorn","声波电铃"),Arcade.Has(perk)?L("Reset every Dash cooldown.","全员冲刺冷却清零。"):
                L("Dash cooldown drops 40%. Each clear now earns RM2.","冲刺冷却缩短 40%，每次开路奖励 RM2。"));
            case Perk.Espresso: return (L("Espresso Airdrop","冰美式空投"),L("Drop three coffees. Each resets Dash and gives 30% Fever.","空投三杯咖啡，每杯重置冲刺并增加 30% 狂热。"));
            case Perk.Vip: return (L("VIP Tip Jar","超级打赏箱"),L("Double combo and batch tips. Clutch saves restore 3s of Focus.","连击和拼单小费翻倍，压哨额外恢复 3 秒专注。"));
            default: return (L("Campus Shortcut Pass","校园通行证"),L("Reduce traffic penalties by 75%. Return 40% faster.","拥堵惩罚降低 75%，返程速度提升 40%。"));
        }
    }
}
