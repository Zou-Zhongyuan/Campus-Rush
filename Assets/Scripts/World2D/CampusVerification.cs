#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using static CampusGridMapper;

// Exercise the same polylines and distance parameterization used by the player.
public static class CampusVerification
{
    public static void Run()
    {
        var sim=new DispatchSimulation();
        for(int level=0;level<3;level++)
        {
            sim.Setup(level);
            var before=(float[,])sim.roads.Clone();
            Apply(sim);
            for(int a=0;a<sim.names.Length;a++)
            for(int b=0;b<sim.names.Length;b++)
            {
                if(sim.roads[a,b]!=before[a,b]) throw new InvalidOperationException("Changed edge price");
                if(before[a,b]<=0) continue;
                var path=sim.campusRoutes[a*100+b];
                if(path.First()!=sim.positions[a] || path.Last()!=sim.positions[b])
                    throw new InvalidOperationException($"Wrong route endpoint {level}/{a}/{b}");
                CheckPath(path,false);
            }
        }
        var bridgeRoute=sim.campusRoutes[2202];
        int start=Array.IndexOf(bridgeRoute,Bridge[0]);
        if(start<0 || !bridgeRoute.Skip(start).Take(Bridge.Length).SequenceEqual(Bridge))
            throw new InvalidOperationException("Bridge route differs from deck");
        foreach(var path in Walks) CheckPath(path,true);
        Debug.Log("Verified original edge times, all XMUM routes, bridge alignment and dry walker paths.");
    }

    static void CheckPath(Vector2[] path,bool walker)
    {
        for(int i=1;i<path.Length;i++)
        {
            Vector2 a=path[i-1],b=path[i];
            int k=Array.IndexOf(Bridge,a);
            if(k>=0 && (k>0 && b==Bridge[k-1] || k+1<Bridge.Length && b==Bridge[k+1])) continue;
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*32);
            if(steps==0) throw new InvalidOperationException("Zero length segment");
            for(int n=0;n<=steps;n++)
            {
                var point=Vector2.Lerp(a,b,(float)n/steps);
                if(Bank(point)<(walker?.35f:0))
                    throw new InvalidOperationException($"Wet path {a} to {b} at {point}");
            }
        }
    }
}
#endif
