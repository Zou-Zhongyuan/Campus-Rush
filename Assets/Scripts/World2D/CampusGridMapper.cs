using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Replace only the display polylines, after Setup has priced every original road.
// Integer coordinates denote cell centers (the Grid has a half-cell offset).
internal static class CampusGridMapper
{
    static readonly int[][] Sites = {
        new[]{-11,-4, 0,-4, 11,-4, 0,4},
        new[]{-14,-3, -5,3, 5,-3, 14,3},
        new[]{21,-4, 16,2, -10,2, -17,9, 4,2, -12,-10, -5,-10,
              -21,2, -3,2, -24,9, -10,9, -3,9, 4,9, 25,9, 24,2, 11,2, 11,9,
              18,9, 18,2, 2,-10, 9,-10, 16,-10, -20,-10}
    };

    internal static void Apply(DispatchSimulation sim)
    {
        var sites=Sites[sim.level];
        var points=sim.positions;
        for(int i=0;i<points.Length;i++) points[i]=new Vector2(sites[i*2],sites[2*i+1]);
        sim.campusRoutes.Clear();
        void Path(int a,int b,params int[] bends)
        {
            var path=new List<Vector2>{points[a]};
            for(int i=0;i<bends.Length;i+=2) path.Add(new Vector2(bends[i],bends[i+1]));
            path.Add(points[b]);
            sim.campusRoutes[a*100+b]=path.ToArray();
            path.Reverse();
            sim.campusRoutes[b*100+a]=path.ToArray();
        }
        if(sim.level==0)
        {
            Path(0,1); Path(1,2); Path(1,3);
        }
        else if(sim.level==1)
        {
            Path(0,1,-10,-3,-10,3); Path(0,2); Path(0,3,10,-3,10,3);
            Path(1,2,0,3,0,-3); Path(2,3,10,-3,10,3);
            sim.campusRoutes[201]=new[]{points[2],new Vector2(-10,-3),new Vector2(-10,3),points[1]};
        }
        else
        {
            Path(0,1,16,-4); Path(1,2); Path(2,3,-14,2,-14,9); Path(2,4);
            Path(0,6,21,-10); Path(5,6); Path(2,7); Path(2,8);
            Path(7,9,-25,2,-25,9); Path(3,10); Path(8,11,-7,2,-7,9);
            Path(8,12,1,2,1,9); Path(18,13,22,2,22,9); Path(15,14);
            Path(1,15); Path(1,16,14,2,14,9); Path(16,17); Path(1,18);
            Path(6,19); Path(19,20); Path(20,21); Path(5,22); Path(22,2,-10,-10);
        }
        for(int a=0;a<points.Length;a++)
        for(int b=0;b<points.Length;b++)
            if(sim.roads[a,b]>0 && !sim.campusRoutes.ContainsKey(a*100+b))
                throw new System.InvalidOperationException($"Unmapped road {a} to {b}");
    }
}
