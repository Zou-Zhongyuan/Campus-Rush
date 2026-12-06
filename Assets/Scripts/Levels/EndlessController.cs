using System;
using UnityEngine;

internal sealed class EndlessController
{
    readonly System.Random random;
    public readonly int Seed;
    public int Wave { get; private set; }
    public int Strikes;
    public EndlessController(int seed) { Seed=seed; random=new System.Random(seed); }

    public DispatchSimulation.Order[] Generate(int[] canteens,int nodes)
    {
        Wave++;
        var orders=new DispatchSimulation.Order[Mathf.Min(12,Wave+2)];
        int first=random.Next(canteens.Length);
        for(int i=0;i<orders.Length;i++)
        {
            int pickup=canteens[(first+i)%canteens.Length];
            int drop;
            do { drop=random.Next(nodes); } while(drop==pickup || drop==1);
            int release=5*(i/2);
            int due=release+Mathf.Max(30,77-3*Wave)+random.Next(9);
            orders[i]=new DispatchSimulation.Order(pickup,drop,release,due,random.Next(6,15));
        }
        return orders;
    }
}
