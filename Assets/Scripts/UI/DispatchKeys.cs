using static DispatchSimulation;
using System;
using System.Linq;
using UnityEngine;

public partial class Dispatch
{
    int pickupIndex=-1;
    bool Pending(Order o) => o.release<=simulation.clock && o.state==0;
    void ToggleOrder(Order order)
    {
        if(!simulation.selected.Remove(order) && simulation.selected.Count<2) simulation.selected.Add(order);
        simulation.southRoad=simulation.reversed=false;
        simulation.AutoSelectBestRider();
        Play("select",.65f);
    }
    void Send()
    {
        if(!CanSend) return;
        simulation.Confirm(Current,simulation.Plan(Current));
        Play("send",.8f);
    }
    void DispatchKeys()
    {
        if(Input.GetKeyDown(KeyCode.LeftShift))
        {
            int moving=Array.FindIndex(simulation.riders,r=>r.route.Count>0 && r.readyAt<=simulation.clock);
            Dash(Current.route.Count>0 && Current.readyAt<=simulation.clock || moving<0?simulation.riderIndex:moving);
        }
        if(Input.GetKeyDown(KeyCode.M)) overview=!overview;
        if(Input.GetKeyDown(KeyCode.F)) simulation.ToggleFocus();
        if(Input.GetKeyDown(KeyCode.Tab)) simulation.riderIndex=(simulation.riderIndex+1)%simulation.riders.Length;
        if(Input.GetKeyDown(KeyCode.Q))
        {
            var stops=simulation.orders.Where(Pending).Select(o=>o.pickup).Distinct().ToArray();
            if(stops.Length>0) pickupIndex=stops[(Array.IndexOf(stops,pickupIndex)+1)%stops.Length];
        }
        for(int i=0;i<Math.Min(10,simulation.orders.Length);i++)
            if(Input.GetKeyDown(i==9?KeyCode.Alpha0:KeyCode.Alpha1+i) && Pending(simulation.orders[i]))
                ToggleOrder(simulation.orders[i]);
        if(Input.GetKeyDown(KeyCode.R) && (simulation.selected.Count==2 || Current.Load>0 && simulation.level==2))
            simulation.reversed=!simulation.reversed;
        if(Input.GetKeyDown(KeyCode.Space)) Send();
    }
}
