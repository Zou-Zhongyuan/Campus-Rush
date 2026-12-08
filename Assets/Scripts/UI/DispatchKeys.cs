using static DispatchSimulation;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    readonly HashSet<KeyCode> heldDispatchKeys=new HashSet<KeyCode>();

    void ToggleOrder(Order order)
    {
        if(!simulation.selected.Remove(order))
        {
            if(simulation.selected.Count>=2) return;
            simulation.selected.Add(order);
        }
        simulation.reversed=false; guideRiderPicked=false;
        if(simulation.selected.Count>0) simulation.AutoSelectBestRider();
        Play("select",.7f);
    }

    bool CanReorder(Rider rider) => simulation.CanAssign(rider) && rider.Load+simulation.selected.Count<=rider.capacity &&
        (simulation.selected.Count==2 || simulation.selected.Count==1 && rider.Load>0 && simulation.level==2);

    void DispatchKeys()
    {
        var e=Event.current;
        if(e.type!=EventType.KeyDown || !simulation.running || simulation.finished || dragging || e.alt || e.command || e.control) return;
        var key=e.keyCode;
        bool number=key>=KeyCode.Alpha0 && key<=KeyCode.Alpha9;
        if(!number && key!=KeyCode.Q && key!=KeyCode.Tab && key!=KeyCode.R && key!=KeyCode.Space) return;
        e.Use();
        if(!heldDispatchKeys.Add(key)) return;
        if(key==KeyCode.Q)
        {
            var stops=simulation.orders.Where(o=>o.state==0 && o.release<=simulation.clock).Select(o=>o.pickup).Distinct().ToArray();
            if(stops.Length==0) return;
            openStop=stops[(Array.IndexOf(stops,openStop)+1)%stops.Length];
            orderScroll=Vector2.zero;
        }
        else if(number)
        {
            int index=key==KeyCode.Alpha0?9:(int)key-(int)KeyCode.Alpha1;
            if(index>=simulation.orders.Length) return;
            var order=simulation.orders[index];
            if(order.release<=simulation.clock && order.state==0)
            { openStop=order.pickup; ToggleOrder(order); }
        }
        else if(simulation.selected.Count>0)
        {
            var rider=simulation.riders[simulation.riderIndex];
            if(key==KeyCode.Tab)
            {
                simulation.riderIndex=(simulation.riderIndex+1)%simulation.riders.Length; guideRiderPicked=true;
                Play("click",.55f);
            }
            else if(key==KeyCode.R && CanReorder(rider)) simulation.reversed=!simulation.reversed;
            else if(key==KeyCode.Space && simulation.CanAssign(rider) && rider.Load+simulation.selected.Count<=rider.capacity)
            { simulation.Confirm(rider,simulation.Plan(rider)); Play("send",.75f); }
        }
    }
}
