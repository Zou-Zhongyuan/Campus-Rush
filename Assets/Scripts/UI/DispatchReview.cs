using System;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    void Stars(RectTransform parent,float x,float y,int count,bool live)
    {
        for(int i=0;i<3;i++)
        {
            int tier=i;
            var star=ImageAt(parent,x+38*i,y,32,32,i<count?Gold:Fog,"star");
            float start=Time.unscaledTime+i*.12f;
            Bind(()=>{
                bool earned=tier<(live?simulation.EarnedStars():count);
                star.color=earned?Gold:new Color32(96,126,115,255);
                if(!reducedMotion && earned && !live)
                {
                    float t=Mathf.Clamp01((Time.unscaledTime-start)*4);
                    star.transform.localScale=Vector3.one*(t+.3f*Mathf.Sin(t*Mathf.PI));
                }
            });
        }
    }

    void Results()
    {
        var run=simulation.endless;
        int stars=simulation.EarnedStars();
        var p=Modal(DisplayShiftName+"     /     "+(run!=null?L("Run complete","本轮结束"):
            stars>0?L("Shift cleared","班次完成"):L("Shift closed","班次结束")),1080,650);
        if(run==null) Stars(p,35,113,stars,false);
        else Label(p,35,110,325,40,L("Waves cleared   ","通过波次   ")+(run.Wave-1),23,Mint);
        Label(p,32,159,312,80,$"RM {simulation.TotalRevenue:0.#}",52,Gold);
        Label(p,35,251,315,36,L("Base fees    ","基础收入    ")+$"RM {simulation.baseRevenue:0.#}",22,Cream);
        Label(p,35,297,315,36,L("Combo + arcade    ","连击和奖励    ")+$"RM {simulation.comboTips:0.#}",20,Mint);
        int onTime=simulation.orders.Count(o=>o.state==2 && o.payout==o.fee);
        int late=simulation.receipts.Count-onTime;
        if(run!=null) Label(p,35,345,315,32,L("Final wave","末波统计"),19,Gold);
        Label(p,35,365,315,128,L($"On time    {onTime}\nLate    {late}\nMissed    {simulation.orders.Length-onTime-late}",
            $"准时    {onTime}\n迟到    {late}\n未送达    {simulation.orders.Length-onTime-late}"),21,Fog,false,true);
        if(simulation.contractEarned) Label(p,35,494,316,30,L("Contract complete","合同达成"),19,Gold);
        ButtonAt(p,32,562,198,56,T("Back to title"),Home);
        ButtonAt(p,240,562,198,56,L("Replay","重玩"),Restart);
        if(!simulation.challenge && run==null)
            ButtonAt(p,765,562,282,56,stars>0 && simulation.level<2?L("Next shift","下一班次"):T("Campaign logbook"),
                ()=>{ if(stars>0 && simulation.level<2) Setup(simulation.level+1); else screen=View.Logbook; },true);
        Timeline(p);
    }

    void Timeline(RectTransform p)
    {
        string title=simulation.endless==null?L("Review","复盘"):L("Final wave","末波");
        Label(p,370,100,670,36,title+L("     /     Wait   ·   Pickup   ·   Delivery   |   Deadline","     /     等待   ·   取餐   ·   配送   |   截止"),20,Fog);
        float unit=500f/simulation.limits[simulation.level];
        for(int i=0;i<simulation.orders.Length;i++)
        {
            int number=i;
            var order=simulation.orders[i];
            var row=Panel(p,370,145+27*i,672,25,Slate);
            Click(row,()=>reviewOrder=number);
            Bind(()=>row.GetComponent<UnityEngine.UI.Image>().color=reviewOrder==number?Slate:Ink);
            Label(row,12,0,132,25,$"#{i+1}    {Code(order.drop)}",16,Cream);
            float end=order.state==2?order.deliveredAt:simulation.clock;
            float sent=order.sentAt<0?end:order.sentAt;
            float pickup=order.pickedAt<0?end:order.pickedAt;
            void Bar(float a,float b,Color color)
            {
                if(b>a) Panel(row,149+a*unit,8,(b-a)*unit,9,color,"solid");
            }
            Bar(order.release,sent,Gold);
            Bar(sent,pickup,Fog);
            Bar(pickup,end,order.payout==order.fee?Mint:Coral);
            Panel(row,149+order.due*unit,3,2,19,Cream,"solid");
        }
        var detail=Label(p,370,474,678,68,"",17,Cream,false,true);
        Bind(()=>{
            var o=simulation.orders[reviewOrder];
            string split=simulation.endless==null && previousFinish.Length>reviewOrder && previousFinish[reviewOrder]>=0 && o.state==2 ?
                L("   vs best  ","   对比最佳  ")+(o.deliveredAt-previousFinish[reviewOrder]).ToString("+0.0;-0.0;0")+"s":"";
            float end=o.state==2?o.deliveredAt:simulation.clock;
            float sent=o.sentAt<0?end:o.sentAt;
            float picked=o.pickedAt<0?end:o.pickedAt;
            string stamp=o.state==2?L("Delivered   ","送达   ")+$"{o.deliveredAt:0.0}s":L("Missed","未送达");
            detail.text=$"#{reviewOrder+1}    {Code(o.pickup)} > {Code(o.drop)}     {T(o.courier??"No rider")}     RM{o.payout:0.#} / {o.fee}     +RM{o.tips}\n"+
                stamp+L("    Due   ","    截止   ")+o.due+"s"+split+"\n"+
                L("Wait  ","等待  ")+$"{Mathf.Max(0,sent-o.release):0.0}s     "+L("Pickup  ","取餐  ")+$"{picked-sent:0.0}s     "+
                L("Route  ","配送  ")+$"{end-picked:0.0}s";
        });
    }
}
