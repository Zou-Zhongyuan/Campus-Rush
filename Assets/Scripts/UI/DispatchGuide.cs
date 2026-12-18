using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DispatchSimulation;

public partial class Dispatch
{
    const float GuideWidth=350, GuideHeight=166;
    RectTransform guideCard;
    bool Guiding => guideEnabled && simulation.level==0 && !simulation.challenge;
    bool BothDormOrdersPending => Pending(simulation.orders[0]) && Pending(simulation.orders[1]);
    int GuideStep
    {
        get
        {
            if(!Guiding) return -1;
            if(!simulation.running) return 0;
            if(!simulation.firstDispatchDone) return simulation.selected.Contains(simulation.orders[2])?2:1;
            return BothDormOrdersPending && simulation.selected.Contains(simulation.orders[0]) &&
                simulation.selected.Contains(simulation.orders[1]) ? 4 : 3;
        }
    }

    // Confirm is shared by Send, keyboard dispatch, and both swipe directions.
    void OnDispatched(int count)
    {
        manualRiderChoice=false;
        if(Guiding && (count==2 || simulation.orders.Take(3).All(o=>o.state!=0))) CloseTutorial();
    }

    void RestartGuide()
    {
        Setup(0);
        guideEnabled=true;
        screen=View.Game;
    }

    void SkipGuide()
    {
        CloseTutorial();
        if(!simulation.running) StartShift();
    }

    string SkipText => L("Skip guide","跳过引导");
    string ReplayText => L("Restart Level 1 guide","重开第 1 关引导");

    void GuideIntro()
    {
        var p=Modal(DisplayShiftName,680,474);
        Label(p,32,94,616,37,L("The clock waits for your first dispatch.","首次发车前，计时暂停。"),22,Mint,false,true);
        void Row(int i,string text)
        {
            float y=145+i*75;
            var number=Panel(p,32,y+8,42,42,Gold,"pill");
            Label(number,0,0,42,42,(i+1).ToString(),21,Ink,true,true);
            Label(p,92,y,554,58,text,21,Cream,false,true);
        }
        Row(0,L("Click one or two bubbles to select orders. Click again to deselect. Nothing leaves yet.",
            "点气泡选 1–2 单，再点一次取消。选单不会自动发车。"));
        Row(1,L("Choose a rider below. Check the gold route, ETA and time left before the deadline.",
            "点底部骑手卡，核对金色路线、预计送达时间和余量。"));
        Row(2,L("Click Send or press Space to dispatch your rider.",
            "点「发车」或按空格，一次送出选中的订单。"));
        ButtonAt(p,32,387,165,55,T("Back to title"),Home);
        ButtonAt(p,207,387,158,55,SkipText,SkipGuide);
        ButtonAt(p,375,387,273,55,L("Start guide   /   Space","开始引导   /   空格"),StartShift,true,20);
        foreach(var label in p.GetComponentsInChildren<TMP_Text>()) label.enableWordWrapping=true;
    }

    bool GuideTarget(Order order)
    {
        if(GuideStep==1) return order==simulation.orders[2];
        return GuideStep==3 && !simulation.selected.Contains(order) &&
            (order==simulation.orders[0] || order==simulation.orders[1] || order==simulation.orders[2]);
    }

    // The rim sits inside the target's bounds and never intercepts a click.
    Image GuideRim(RectTransform target)
    {
        var rim=ImageAt(target,0,0,target.rect.width,target.rect.height,Gold,"rim");
        var rect=rim.rectTransform;
        rect.anchorMin=Vector2.zero;
        rect.anchorMax=Vector2.one;
        rect.offsetMin=-Vector2.one*2;
        rect.offsetMax=Vector2.one*2;
        rim.pixelsPerUnitMultiplier=.75f;
        return rim;
    }

    (string title,string text) GuideCopy(int step)
    {
        switch(step)
        {
            case 1:
                return (L("Pick D5","先选 D5"),simulation.selected.Count==2 ?
                    L("Clear the pair, then click #3 > D5. It is farthest away and due first. The clock is paused.",
                      "先清空两单，再点 #3 > D5。\n它最远，也最先截止。\n选单不会自动发车，计时仍暂停。") :
                    L("Click #3 > D5. It is farthest away and due first. A click only selects the order. The clock is paused.",
                      "点击 #3 > D5 气泡选单。\n它最远，也最先截止。\n选单不会自动发车，计时仍暂停。"));
            case 2:
                return (L("Send Naiwa","奶娃发车"),simulation.selected.Count>1 ?
                    L("Click the D1 bubble again to keep only D5. Naiwa is fastest and carries one. Check the route, then press Space.",
                      "再点已选的 D1，只保留 D5。\n选奶娃，载 1 单、速度最快。\n核对路线与余量后按空格发车。") :
                    L("Pick Naiwa, the fastest rider with one slot. Check the gold route and spare time. Click Send or press Space.",
                      "奶娃载 1 单，速度最快。\n点奶娃卡片，核对金色路线与余量。\n点「发车」或按空格派出。"));
            case 3:
                if(!BothDormOrdersPending)
                    return (L("Finish the wave","派完首波"),L("Select the remaining highlighted orders. Choose a free rider and click Send or press Space.",
                        "选中金框里的剩余订单。\n点有空位的骑手卡片，\n点「发车」或按空格派完首波。"));
                if(!simulation.riders.Any(r=>Fits(r,2)))
                    return (L("Wait for Lulu","等噜噜返程"),L("Lulu is on a delivery. Once she starts returning, select both D1 bubbles and send them together.",
                        "噜噜正在送餐。等噜噜开始返程，\n再点两个 D1 气泡一起派出。"));
                return (L("Pair two orders","同站拼单"),L("Click both D1 bubbles, then select Lulu. Both on time at one stop earn +RM2. Feidudu also has two slots in Level 3.",
                    "依次点两个 D1，再选 2 格的噜噜。\n同站双单准时额外 +RM2。\n第 3 关的肥嘟嘟也能带两单。"));
            default:
                return (L("Send the pair","双单发车"),L("Choose Lulu. Click Send or press Space to send both orders together. For a shortcut, drag a rider through bubbles and release.",
                    "选噜噜，点「发车」或按空格，\n一次送出两单。也可按住骑手\n划过多个气泡，松手发车。"));
        }
    }

    void GuidePanel()
    {
        guideCard=Panel(page,0,0,GuideWidth,GuideHeight,Ink);
        guideCard.name="Interactive guide";
        guideCard.GetComponent<Image>().raycastTarget=true;
        var title=Label(guideCard,16,9,196,41,"",19,Gold,false,true);
        var skip=ButtonAt(guideCard,217,10,121,38,SkipText,SkipGuide,false,16);
        skip.GetComponentInChildren<TMP_Text>().enableWordWrapping=true;
        skip.GetComponentInChildren<TMP_Text>().color=Mint;
        var body=Label(guideCard,16,54,GuideWidth-32,GuideHeight-65,"",18,Cream,false,true);
        string previous=null;
        Bind(()=>{
            int step=GuideStep;
            guideCard.gameObject.SetActive(step>0);
            if(step<=0) return;
            var copy=GuideCopy(step);
            if(previous==copy.text) return;
            previous=copy.text;
            title.text=$"{step}/4   {copy.title}";
            body.text=copy.text;
        });
    }
}
