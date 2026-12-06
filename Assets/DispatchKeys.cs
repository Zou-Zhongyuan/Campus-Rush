using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    readonly HashSet<KeyCode> heldDispatchKeys=new HashSet<KeyCode>();

    void ToggleOrder(Order order)
    {
        if(!selected.Remove(order))
        {
            if(selected.Count>=2) return;
            selected.Add(order);
        }
        reversed=false; guideRiderPicked=false;
        Play("select",.7f);
    }

    bool CanReorder(Rider rider) => CanAssign(rider) && rider.Load+selected.Count<=rider.capacity &&
        (selected.Count==2 || selected.Count==1 && rider.Load>0 && level==2);

    void DispatchKeys()
    {
        var e=Event.current;
        if(e.type!=EventType.KeyDown || !running || finished || dragging || e.alt || e.command || e.control) return;
        var key=e.keyCode;
        bool number=key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9;
        if(!number && key!=KeyCode.Q && key!=KeyCode.Tab && key!=KeyCode.R && key!=KeyCode.Space) return;
        e.Use();
        if(!heldDispatchKeys.Add(key)) return;
        if(key==KeyCode.Q)
        {
            var stops=orders.Where(o=>o.state==0 && o.release<=clock).Select(o=>o.pickup).Distinct().ToArray();
            if(stops.Length==0) return;
            openStop=stops[(Array.IndexOf(stops,openStop)+1)%stops.Length];
            orderScroll=Vector2.zero;
        }
        else if(number)
        {
            int index=key==KeyCode.Alpha0?9:(int)key-(int)KeyCode.Alpha1;
            if(index>=orders.Length) return;
            var order=orders[index];
            if(order.release<=clock && order.state==0)
            { openStop=order.pickup; ToggleOrder(order); }
        }
        else if(selected.Count>0)
        {
            var rider=riders[riderIndex];
            if(key==KeyCode.Tab)
            {
                riderIndex=(riderIndex+1)%riders.Length; guideRiderPicked=true;
                Play("click",.55f);
            }
            else if(key==KeyCode.R && CanReorder(rider)) reversed=!reversed;
            else if(key==KeyCode.Space && CanAssign(rider) && rider.Load+selected.Count<=rider.capacity)
            { Confirm(rider,Plan(rider)); Play("send",.75f); }
        }
    }
}
