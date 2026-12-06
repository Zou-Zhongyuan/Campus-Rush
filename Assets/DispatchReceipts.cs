using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Dispatch
{
    readonly List<Order> receipts=new List<Order>();
    static readonly Rect ReceiptRect=new Rect(806,610,302,188);
    bool ShowReceipts => running && !finished && inspectedRider<0 && receipts.Count>0;

    void RecordReceipt(Order order)
    {
        int position=receipts.FindIndex(other=>other.deliveredAt<order.deliveredAt);
        if(position<0) receipts.Add(order);
        else receipts.Insert(position,order);
    }

    void ReceiptPanel()
    {
        GUI.Box(ReceiptRect,GUIContent.none);
        DeskHeader(new Rect(809,613,296,33),"RECENT DELIVERIES");
        for(int i=0;i<Math.Min(3,receipts.Count);i++)
        {
            var order=receipts[i];
            float y=655+i*44;
            var row=new Rect(818,y,278,40);
            bool late=order.deliveredAt>order.due;
            if(GUI.Button(row,GUIContent.none,GUIStyle.none))
            {
                inspectedRider=Array.FindIndex(riders,r=>r.name==order.courier);
                Play("click",.55f);
            }
            Paint(new Rect(row.x,y+3,3,34),late?WaitingColor:Moss);
            GUI.Label(new Rect(831,y,190,20),$"#{Array.IndexOf(orders,order)+1}   {BuildingCode(order.drop)}   ·   {order.courier}",orderTitle);
            GUI.Label(new Rect(1020,y,75,20),$"+RM{order.payout:0.##}",orderTitle);
            float margin=Mathf.Abs(order.due-order.deliveredAt);
            GUI.Label(new Rect(831,y+20,250,19),$"{order.deliveredAt:0.0}s   ·   {margin:0.0}s {(late?"late":"to spare")}",orderDetails);
        }
    }

    void DeliveryMarkers()
    {
        if(Event.current.type!=EventType.Repaint || finished) return;
        for(int i=0;i<receipts.Count;i++)
        {
            var order=receipts[i];
            float elapsed=clock-order.deliveredAt;
            if(elapsed>2) break;
            bool drawn=false;
            for(int j=0;j<i;j++) if(receipts[j].drop==order.drop) { drawn=true; break; }
            if(drawn) continue;
            float payout=0;
            int count=0;
            for(int j=i;j<receipts.Count && clock-receipts[j].deliveredAt<=2;j++)
            {
                if(receipts[j].drop!=order.drop) continue;
                payout+=receipts[j].payout; count++;
            }
            var point=MapToScreen(positions[order.drop]);
            var box=new Rect(Mathf.Clamp(point.x-69,8,974),Mathf.Max(8,point.y-71-(reducedMotion?0:elapsed*7)),138,25);
            var previous=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01((2-elapsed)*3));
            GUI.Box(box,count==1?$"+RM{payout:0.##}":$"{count} parcels  +RM{payout:0.##}",mapLabel);
            GUI.color=previous;
        }
    }
}
