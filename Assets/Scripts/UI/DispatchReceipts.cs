using static DispatchSimulation;
using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Dispatch
{
    static readonly Rect ReceiptRect=new Rect(806,610,302,188);
    bool ShowReceipts => simulation.running && !simulation.finished && inspectedRider<0 && simulation.receipts.Count>0;

    void ReceiptPanel()
    {
        GUI.Box(ReceiptRect,GUIContent.none);
        DeskHeader(new Rect(809,613,296,33),T("RECENT DELIVERIES"));
        for(int i=0;i<Math.Min(3,simulation.receipts.Count);i++)
        {
            var order=simulation.receipts[i];
            float y=655+i*44;
            var row=new Rect(818,y,278,40);
            bool late=order.deliveredAt>order.due;
            if(GUI.Button(row,GUIContent.none,GUIStyle.none))
            {
                inspectedRider=Array.FindIndex(simulation.riders,r=>r.name==order.courier);
                Play("click",.55f);
            }
            Paint(new Rect(row.x,y+3,3,34),late?WaitingColor:Moss);
            GUI.Label(new Rect(831,y,190,20),F($"#{Array.IndexOf(simulation.orders,order)+1}   {BuildingCode(order.drop)}   ·   {order.courier}"),orderTitle);
            GUI.Label(new Rect(1020,y,75,20),F($"+RM{order.payout+order.tips:0.##}"),orderTitle);
            float margin=Mathf.Abs(order.due-order.deliveredAt);
            string tip=order.tips>0?F($" · tip RM{order.tips}"):"";
            GUI.Label(new Rect(831,y+20,250,19),F($"{order.deliveredAt:0.0}s   ·   {margin:0.0}s {(late?"late":"to spare")}{tip}"),orderDetails);
        }
    }

    void DeliveryMarkers()
    {
        if(Event.current.type!=EventType.Repaint || simulation.finished) return;
        for(int i=0;i<simulation.receipts.Count;i++)
        {
            var order=simulation.receipts[i];
            float elapsed=simulation.clock-order.deliveredAt;
            if(elapsed>2) break;
            bool drawn=false;
            for(int j=0;j<i;j++) if(simulation.receipts[j].drop==order.drop) { drawn=true; break; }
            if(drawn) continue;
            float payout=0;
            int count=0;
            for(int j=i;j<simulation.receipts.Count && simulation.clock-simulation.receipts[j].deliveredAt<=2;j++)
            {
                if(simulation.receipts[j].drop!=order.drop) continue;
                payout+=simulation.receipts[j].payout+simulation.receipts[j].tips; count++;
            }
            var point=MapToScreen(simulation.positions[order.drop]);
            var box=new Rect(Mathf.Clamp(point.x-69,8,974),Mathf.Max(8,point.y-71-(reducedMotion?0:elapsed*7)),138,25);
            var previous=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01((2-elapsed)*3));
            GUI.Box(box,count==1?F($"+RM{payout:0.##}"):F($"{count} parcels  +RM{payout:0.##}"),mapLabel);
            GUI.color=previous;
        }
    }
}
