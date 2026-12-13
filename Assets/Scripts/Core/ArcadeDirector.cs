using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static DispatchSimulation;

internal enum Perk { Motor, Thermal, Airhorn, Espresso, Vip, Shortcut }

// Timed boosts are intervals on the shift clock. Replaying the same intervals
// for position and ETA keeps a rider continuous when a boost starts mid-edge.
internal sealed class ArcadeDirector
{
    readonly DispatchSimulation sim;
    readonly Dictionary<Perk,float> acquired=new Dictionary<Perk,float>();
    readonly List<(Rider rider,float start,float end)> boosts=new List<(Rider,float,float)>();
    readonly System.Random random;
    readonly Queue<Perk[]> drafts=new Queue<Perk[]>();
    int milestones;
    internal Perk[] Choices => drafts.Count>0 ? drafts.Peek() : null;
    internal int Charge { get; private set; }
    internal float FeverEnd { get; private set; }
    internal bool Fever => FeverEnd>sim.clock;
    internal int Airdrops;
    internal bool Has(Perk perk) => acquired.ContainsKey(perk);
    internal int ClearTip => (Has(Perk.Airhorn)?2:1)*(Fever?2:1);
    internal float Cooldown => 7f*(Has(Perk.Airhorn)?.6f:1)*(Fever?.5f:1);

    internal ArcadeDirector(DispatchSimulation sim,int seed)
    {
        this.sim=sim;
        random=new System.Random(seed);
    }

    internal bool Dash(Rider rider)
    {
        if(!sim.running || rider.route.Count==0 || rider.readyAt>sim.clock || rider.dashUntil>sim.clock) return false;
        rider.dashUntil=sim.clock+1.8f+(Has(Perk.Motor)?.6f:0);
        rider.readyAt=sim.clock+Cooldown;
        boosts.Add((rider,sim.clock,rider.dashUntil));
        Recalculate();
        sim.Sound?.Invoke("dash_boost",.7f);
        return true;
    }

    internal void Coffee(Rider rider)
    {
        rider.readyAt=sim.clock;
        AddCharge(Has(Perk.Espresso)?30:25,sim.clock,null);
        sim.Sound?.Invoke("coin_pop",.8f);
    }

    internal int Scatter(Rider rider)
    {
        if(rider.dashUntil<=sim.clock || !sim.running) return 0;
        int tip=ClearTip;
        sim.comboTips+=tip;
        sim.Sound?.Invoke("bell_scatter",.75f);
        return tip;
    }

    internal void Miss()
    {
        Charge=0;
        sim.streak=0;
    }

    internal void Delivery(Order order,Rider courier)
    {
        if(order.payout!=order.fee) Miss();
        else
        {
            bool clutch=order.due-order.deliveredAt<3;
            if(Has(Perk.Vip)) order.tips*=2;
            if(clutch)
            {
                order.tips+=3;
                if(Has(Perk.Vip)) sim.focusLeft=Mathf.Min(FocusBudget,sim.focusLeft+3);
                sim.Sound?.Invoke("clutch_save",.75f);
            }
            if(order.deliveredAt<FeverEnd) order.tips*=2;
            AddCharge(clutch?30:20,order.deliveredAt,courier);
        }
        if(sim.endless==null)
            while(milestones<Mathf.Min(2,sim.EarnedStars())) { milestones++; Draft(); }
    }

    void AddCharge(int amount,float time,Rider delivering)
    {
        if(time<FeverEnd) return;
        Charge+=amount;
        if(Charge<100) return;
        Charge=0;
        FeverEnd=time+10;
        boosts.Add((null,time,FeverEnd));
        foreach(var rider in sim.riders)
            if(rider.readyAt>time) rider.readyAt=time+(rider.readyAt-time)*.5f;
        Recalculate(delivering);
        sim.Sound?.Invoke("fever_trigger",.8f);
    }

    internal void WaveCleared()
    {
        boosts.Clear();
        FeverEnd=0;
        foreach(var rider in sim.riders) rider.dashUntil=rider.readyAt=0;
        foreach(var key in acquired.Keys.ToArray()) acquired[key]=0;
        Draft();
    }

    void Draft()
    {
        var pool=Enum.GetValues(typeof(Perk)).Cast<Perk>().Where(p=>!Has(p)).OrderBy(_=>random.Next()).ToList();
        // An Endless run can outlast the permanent upgrades. Repeated cards
        // give immediate consumable benefits without infinitely stacking speed.
        if(pool.Count<3) pool.AddRange(new[]{Perk.Espresso,Perk.Thermal,Perk.Airhorn}.Except(pool));
        drafts.Enqueue(pool.Take(3).ToArray());
    }

    internal void Choose(int index)
    {
        if(Choices==null || index<0 || index>=3) return;
        Apply(drafts.Dequeue()[index]);
        sim.Sound?.Invoke("perk_pick",.75f);
    }

    internal void Apply(Perk perk)
    {
        bool fresh=!Has(perk);
        if(fresh) acquired.Add(perk,sim.clock);
        switch(perk)
        {
            case Perk.Thermal:
                if(fresh) sim.riders[0].capacity++;
                foreach(var order in sim.orders)
                    if(order.state<2 && order.release<=sim.clock) order.due+=4;
                break;
            case Perk.Airhorn:
                foreach(var r in sim.riders)
                    if(r.readyAt>sim.clock) r.readyAt=sim.clock+(fresh?.6f:0)*(r.readyAt-sim.clock);
                break;
            case Perk.Espresso: Airdrops+=3; break;
        }
        Recalculate();
    }

    void Recalculate(Rider delivering=null)
    {
        foreach(var r in sim.riders)
            if(r!=delivering && r.route.Count>0)
                r.arrival=sim.Arrival(r.node,r.route[0].Node,r.legSpeed,r.departure,r,r.emptyLeg);
    }

    // Integrate piecewise-constant speeds exactly up to an arrival or the
    // current clock. No per-frame approximation, including across hazard edges.
    internal float Travel(float cost,float speed,float start,Rider rider,bool empty,
        (float begin,float end,float factor) traffic,bool progress)
    {
        float t=start,remaining=cost;
        while(remaining>0)
        {
            float end=progress?sim.clock:float.PositiveInfinity;
            if(t>=end) break;
            void Boundary(float time) { if(time>t && time<end) end=time; }
            bool Active(Perk perk)
            {
                if(!acquired.TryGetValue(perk,out float when)) return false;
                Boundary(when);
                return when<=t;
            }
            float rate=speed;
            if(Active(Perk.Motor)) rate*=1.22f;
            if(empty && Active(Perk.Shortcut)) rate*=1.4f;
            bool dash=false;
            foreach(var boost in boosts)
            {
                if(boost.rider!=null && boost.rider!=rider) continue;
                Boundary(boost.start); Boundary(boost.end);
                if(t<boost.start || t>=boost.end) continue;
                if(boost.rider==null) rate*=1.55f;
                else { rate*=2.1f; dash=true; }
            }
            Boundary(traffic.begin); Boundary(traffic.end);
            if(!dash && t>=traffic.begin && t<traffic.end)
                rate*=Active(Perk.Shortcut)?1-(1-traffic.factor)*.25f:traffic.factor;
            if(remaining<=rate*(end-t)) return progress?1:t+remaining/rate;
            remaining-=rate*(end-t);
            t=end;
        }
        return progress?Mathf.Clamp01(1-remaining/cost):t;
    }
}
