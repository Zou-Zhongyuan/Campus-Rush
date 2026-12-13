using System;
using System.Linq;
using static DispatchSimulation;

// UI supplies the order of intersections. The simulation owns capacity,
// redirection at junctions and the final route commitment.
internal sealed class Slingshot
{
    readonly DispatchSimulation sim;
    readonly bool automatic;
    int ranked;
    internal Slingshot(DispatchSimulation sim,int rider=-1)
    {
        this.sim=sim;
        automatic=rider<0;
        if(!automatic) sim.riderIndex=rider;
        sim.selected.Clear();
        sim.reversed=sim.southRoad=false;
    }

    internal bool Collect(Order order)
    {
        if(order.state!=0 || order.release>sim.clock || sim.selected.Contains(order)) return false;
        var rider=sim.riders[sim.riderIndex];
        bool Fits(Rider r) => sim.CanAssign(r) && r.Load+sim.selected.Count<r.EffectiveCapacity;
        if(automatic?!sim.riders.Any(Fits):!Fits(rider)) return false;
        sim.selected.Add(order);
        if(automatic)
        {
            sim.AutoSelectBestRider();
            if(sim.reversed && ranked==0) sim.selected.Reverse();
            sim.reversed=false;
        }
        return true;
    }

    internal void Visit(int node)
    {
        int index=sim.selected.FindIndex(ranked,o=>o.drop==node);
        if(index<0) return;
        var order=sim.selected[index];
        sim.selected.RemoveAt(index);
        sim.selected.Insert(ranked++,order);
    }

    internal bool Launch()
    {
        if(sim.selected.Count==0) return false;
        var rider=sim.riders[sim.riderIndex];
        sim.Confirm(rider,sim.Plan(rider));
        return sim.selected.Count==0;
    }
}
