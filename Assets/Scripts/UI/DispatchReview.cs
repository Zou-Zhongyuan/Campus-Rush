using static DispatchSimulation;
using UnityEngine;

public partial class Dispatch
{
    int reviewOrder=-1;
    static readonly Color WaitingColor=new Color32(215,166,66,255);
    static readonly Color PickupColor=new Color32(87,139,166,255);
    static readonly Color DeliveryColor=new Color32(65,126,92,255);

    void DeliveryReview()
    {
        if(reviewOrder<0)
        {
            reviewOrder=0;
            for(int i=1;i<simulation.orders.Length;i++)
            {
                var current=simulation.orders[i]; var chosen=simulation.orders[reviewOrder];
                float loss=current.fee-current.payout, chosenLoss=chosen.fee-chosen.payout;
                if(loss>chosenLoss || loss==chosenLoss && current.state==2 && chosen.state==2 &&
                    current.due-current.deliveredAt<chosen.due-chosen.deliveredAt) reviewOrder=i;
            }
        }
        GUI.Box(new Rect(522,162,494,483),GUIContent.none);
        GUI.Label(new Rect(540,174,454,30),T("Delivery review"),sectionLabel);
        ReviewLegend(543,T("Waiting"),WaitingColor);
        ReviewLegend(645,T("To pickup"),PickupColor);
        ReviewLegend(761,T("To drop-off"),DeliveryColor);
        ReviewLegend(894,T("Deadline"),Ink);
        for(int i=0;i<simulation.orders.Length;i++)
        {
            var o=simulation.orders[i];
            float y=239+i*28;
            Rect row=new Rect(538,y,460,26);
            if(i==reviewOrder) Paint(row,new Color32(223,231,201,255));
            if(GUI.Button(row,GUIContent.none,GUIStyle.none)) reviewOrder=i;
            GUI.Label(new Rect(544,y,127,24),F($"#{i+1}  {BuildingCode(o.drop)}"),orderDetails);
            float end=o.state==2?o.deliveredAt:simulation.clock;
            float sent=o.sentAt<0?end:o.sentAt;
            float picked=o.pickedAt<0?end:o.pickedAt;
            Paint(new Rect(669,y+11,315,3),new Color32(221,213,193,255));
            ReviewBar(o.release,sent,y,WaitingColor);
            ReviewBar(sent,picked,y,PickupColor);
            ReviewBar(picked,end,y,DeliveryColor);
            Paint(new Rect(669+315f*o.due/simulation.limits[simulation.level],y+4,2,18),Ink);
        }
        float axisY=238+simulation.orders.Length*28;
        GUI.Label(new Rect(665,axisY,48,19),T("0s"),orderDetails);
        GUI.Label(new Rect(953,axisY,45,19),simulation.limits[simulation.level]+T("s"),orderDetails);
        var item=simulation.orders[reviewOrder];
        string status=item.state==2?(item.deliveredAt<=item.due?T("On time"):T("Late")):item.sentAt<0?T("Unassigned"):T("In transit");
        float until=item.state==2?item.deliveredAt:simulation.clock;
        string details=F($"Waiting  {(item.sentAt<0?until:item.sentAt)-item.release:0.0}s");
        if(item.sentAt>=0) details+=F($"   ·   To pickup  {(item.pickedAt<0?until:item.pickedAt)-item.sentAt:0.0}s");
        if(item.pickedAt>=0) details+=F($"   ·   To drop-off  {until-item.pickedAt:0.0}s");
        GUI.Label(new Rect(542,534,453,27),F($"#{reviewOrder+1}  {BuildingCode(item.pickup)} → {BuildingCode(item.drop)}   ·   {status}"),orderTitle);
        GUI.Label(new Rect(542,567,453,25),details,orderDetails);
        string comparison="";
        if(item.state==2 && previousFinish[reviewOrder]>=0)
        {
            float gain=previousFinish[reviewOrder]-item.deliveredAt;
            comparison=Mathf.Abs(gain)<.05f?T("   ·   Matched best run"):F($"   ·   {Mathf.Abs(gain):0.0}s {(gain>0?"ahead of":"behind")} best run");
        }
        GUI.Label(new Rect(542,600,453,25),F($"{item.courier??"No rider"}   ·   RM{item.payout:0.##} / RM{item.fee}   ·   Due {item.due}s{comparison}"),orderDetails);
    }

    void ReviewLegend(float x,string name,Color color)
    {
        Paint(new Rect(x,216,9,9),color);
        GUI.Label(new Rect(x+13,208,91,24),name,orderDetails);
    }

    void ReviewBar(float start,float end,float y,Color color)
    {
        if(end>start) Paint(new Rect(669+315*start/simulation.limits[simulation.level],y+8,315*(end-start)/simulation.limits[simulation.level],10),color);
    }
}
