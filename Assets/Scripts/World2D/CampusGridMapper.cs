using System;
using System.Collections.Generic;
using UnityEngine;

// Integer world positions are dispatch pads. The building footprint can be
// asymmetric about its pad (in particular the rotunda has an east entrance).
public static class CampusGridMapper
{
    public readonly struct Site
    {
        public readonly string art;
        public readonly Vector2Int pad, origin;
        public Site(string art,int x,int y,int left=-2,int bottom=1)
        {
            this.art=art;
            pad=new Vector2Int(x,y);
            origin=pad+new Vector2Int(left,bottom);
        }
    }
    public static readonly Site[] Sites={
        new Site("b1",21,-5,-3), new Site(null,18,10),
        new Site("ly3",-11,5,-3), new Site("dorm",-18,6), new Site("dorm",3,6,-3),
        new Site("tk",-17,-13), new Site("tk",-10,-11),
        new Site("dorm",-25,5), new Site("dorm",-3,6,-3),
        new Site("dorm",-24,12), new Site("dorm",-16,12),
        new Site("dorm",-8,12), new Site("dorm",0,12),
        new Site("dorm",25,8), new Site("dorm",24,1), new Site("dorm",13,1),
        new Site("dorm",9,6,-3), new Site("dorm",10,13),
        new Site("d6",17,7,-6,1), new Site("a3",-2,-12,-4,1),
        new Site("tk",6,-11), new Site("tk",13,-13), new Site("acc",-26,-11,-3)
    };
    static readonly int[] Dorm={18,1,13,17}, Academic={22,5,6,19};
    public static int Master(int level,int node) => level==0?Dorm[node]:level==1?Academic[node]:node;

    static Vector2[] Points(params float[] xy)
    {
        var path=new Vector2[xy.Length/2];
        for(int i=0;i<path.Length;i++) path[i]=new Vector2(xy[2*i],xy[2*i+1]);
        return path;
    }
    public static readonly Vector2Int LakeOrigin=new Vector2Int(-26,-9);
    public static readonly Vector2Int RoadOrigin=new Vector2Int(-34,-32);
    public static readonly Vector2[] Bridge=Points(-13.9f,-6.65f,-5.5f,4.25f);
    public static readonly Vector2[][] Walks={
        Bridge,
        Points(-24,3.5f,-22,4,-19,4.5f,-15,4.5f,-11,4),
        Points(-23,-3,-21,-5,-18,-6.6f,-15,-6.7f,Bridge[0].x,Bridge[0].y),
        Points(-5.5f,4.25f,-3,4.9f,2,5,6,4.5f,9,3.5f),
        Points(10.8f,2.5f,11,-1,10.5f,-3,9,-4.8f)
    };

    // Signed distance in world units. Clip back the south bank for the LINC lawn.
    public static float Bank(Vector2 p)
    {
        float Bay(float x,float y,float rx,float ry) =>
            (new Vector2((p.x-x)/rx,(p.y-y)/ry).magnitude-1)*ry;
        float Union(float a,float b)
        {
            float t=Mathf.Clamp01(.5f+.5f*(b-a)/1.15f);
            return Mathf.Lerp(b,a,t)-1.15f*t*(1-t);
        }
        float d=Union(Bay(-15.6f,-1,6.9f,5),Bay(.8f,-.75f,9.2f,5));
        d=Union(d,Bay(-8.7f,-.55f,6.2f,2.65f));
        float lawn=-Bay(-2.1f,-6.45f,5.2f,4.45f);
        return -Union(-d,-lawn);
    }

    // A single source for the rasterizer and all three display graphs. Setup()
    // has already calculated the original time matrix and next-hop table.
    static Dictionary<int,Vector2[]> Routes(int level)
    {
        var result=new Dictionary<int,Vector2[]>();
        Vector2 Pad(int node) => Sites[Master(level,node)].pad;
        void Path(int a,int b,params float[] xy)
        {
            var path=new List<Vector2>{Pad(a)};
            path.AddRange(Points(xy));
            path.Add(Pad(b));
            result[a*100+b]=path.ToArray();
            path.Reverse();
            result[b*100+a]=path.ToArray();
        }
        if(level==0)
        {
            Path(0,1,18,7.75f); Path(1,2,20,8); Path(1,3,18,13.5f,17,14.5f,13.5f,14.5f,12.5f,13);
        }
        else if(level==1)
        {
            Path(0,1,-22,-11,-20,-13);
            Path(0,2,-22,-11,-20,-13,-17,-13,-14,-13,-12,-11);
            Path(0,3,-22,-11,-20,-13,-17,-13,-14,-13,-12,-11,-10,-11,-6,-12);
            Path(1,2,-14,-13,-12,-11);
            Path(2,3,-6,-12);
            result[201]=Points(-10,-11,-11,-13.75f,-12.5f,-14.5f,-16,-14.5f,-17,-13);
        }
        else
        {
            Path(0,1,17,-5,16.5f,-4,16.5f,1,18,2.5f,18,7.75f);
            Path(1,2,18,7.75f,17,7,16,7,11,7,10,6,3,6,-3,6,-6,5);
            Path(2,3,-14,5,-16,6);
            Path(2,4,-6,5,-3,6);
            Path(0,6,17,-5,16.5f,-6,16.5f,-12,15,-13,13,-13,10,-13,8,-11,6,-11,2,-12,-2,-12,-6,-12);
            Path(5,6,-14,-13,-12,-11);
            Path(2,7,-14,5,-16,6,-18,6,-21,6);
            Path(2,8,-6,5);
            Path(7,9,-28,5,-29,6,-29,11,-28,12);
            Path(3,10,-16,6,-15,7,-15,11);
            Path(8,11,-6,5,-7.5f,6,-7.5f,11);
            Path(8,12,-1,6,-1,11);
            Path(18,13,18,7.75f,20,8);
            Path(15,14);
            Path(1,15,18,7.75f,18,2.5f,16.5f,1);
            Path(1,16,18,7.75f,17,7,16,7,11,7,10,6);
            Path(16,17,6,6,5,7,5,12,6,13);
            Path(1,18,18,7.75f);
            Path(6,19,-6,-12);
            Path(19,20,2,-12);
            Path(20,21,8,-11,10,-13);
            Path(5,22,-20,-13,-22,-11);
            Path(22,2,-22,-11,-21,-10,-21,-8,-20,-7,-15,-7,
                Bridge[0].x,Bridge[0].y,Bridge[1].x,Bridge[1].y,-6,5);
        }
        return result;
    }

    public static IEnumerable<Vector2[]> Streets()
    {
        foreach(var pair in Routes(2)) if(pair.Key/100<pair.Key%100) yield return pair.Value;
        yield return Routes(0)[103];
        yield return Routes(1)[201];
        yield return Points(-32,12,-28,12,-16,12,0,12,5,12);
        yield return Points(-32,-11,-26,-11);
        yield return Points(18,13,21,13,22,14,22,17,23,18,31,18);
        yield return Points(25,8,31,8);
        yield return Points(24,1,31,1);
        yield return Points(21,-5,31,-5);
        yield return Points(-32,-32,-32,32);
        yield return Points(-32,-19,-31,-20,30,-20,31,-19);
        yield return Points(30,-32,30,32);
        yield return Points(32,-32,32,32);
    }

    internal static void Apply(DispatchSimulation sim)
    {
        for(int i=0;i<sim.positions.Length;i++) sim.positions[i]=Sites[Master(sim.level,i)].pad;
        sim.campusRoutes.Clear();
        foreach(var pair in Routes(sim.level)) sim.campusRoutes.Add(pair.Key,pair.Value);
        for(int a=0;a<sim.positions.Length;a++)
        for(int b=0;b<sim.positions.Length;b++)
            if(sim.roads[a,b]>0 && !sim.campusRoutes.ContainsKey(a*100+b))
                throw new InvalidOperationException($"Unmapped road {a} to {b}");
    }
}
