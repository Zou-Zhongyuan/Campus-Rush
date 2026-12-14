using System;
using System.Collections.Generic;
using UnityEngine;

// Reference positions are measured on the 1448 x 1086 v2 campus plan, from
// the upper left. The slightly wider tiles keep neighbouring labels apart.
// The plan itself is never loaded by either the baker or the game.
public static class CampusGridMapper
{
    public static Vector2 Plan(float x,float y) => new Vector2((x-720)/18,(546-y)/21);
    public readonly struct Site
    {
        public readonly string art;
        public readonly Vector2Int pad,origin;
        public readonly Vector2 center;
        public Site(string art,int x,int y,int u,int v,int width,int height)
        {
            this.art=art;
            pad=new Vector2Int(x,y);
            center=Plan(u,v);
            origin=Vector2Int.RoundToInt(center-new Vector2(width-1,height-1)*.5f);
        }
    }

    // Door on the delivery graph, then the roof center on the v2 plan and
    // the stamp dimensions. Building positions do not depend on the roads.
    public static readonly Site[] Sites={
        new Site("b1",26,0,1187,499,12,4), new Site(null,15,8,990,378,1,1),
        new Site("ly3",-8,10,575,212,5,9), new Site("ly",-14,10,470,266,5,5),
        new Site("ly",5,10,817,266,5,5),
        new Site("a1",-18,-16,385,763,6,6), new Site("a2",-11,-14,506,733,6,6),
        new Site("ly",-20,10,365,265,5,5), new Site("ly",-1,10,700,265,5,5),
        new Site("ly",-21,16,345,149,5,5), new Site("ly",-14,16,464,148,5,5),
        new Site("ly",-1,16,697,148,5,5), new Site("ly",7,16,848,148,5,5),
        new Site("d1",28,10,1233,283,7,4), new Site("d2",29,5,1233,385,7,4),
        new Site("d3",21,5,1107,369,6,5), new Site("d4",10,14,972,304,7,5),
        new Site("d5",15,15,979,184,8,4), new Site("d6",22,11,1114,239,7,6),
        new Site("a3",-4,-13,648,708,9,7), new Site("a4",4,-13,787,712,6,6),
        new Site("a5",11,-14,906,730,6,6), new Site("acc",-29,-16,128,833,10,5)
    };
    static readonly int[] Dorm={18,1,13,17}, Academic={22,5,6,19};
    public static int Master(int level,int node) => level==0?Dorm[node]:level==1?Academic[node]:node;

    public static readonly Vector2Int Gate=new Vector2Int(Sites[19].pad.x-2,-21);
    public static readonly Vector2Int Cafe=new Vector2Int(-14,4);
    public static readonly Vector2Int Pavilion=new Vector2Int(-27,-1);
    public static readonly Vector2Int Sports=new Vector2Int(20,-19);
    public static readonly Vector2Int Duck=new Vector2Int(-7,-3);
    public static readonly Vector2Int LakeOrigin=new Vector2Int(-18,-7);
    public static readonly Vector2Int RoadOrigin=new Vector2Int(-42,-26);

    static Vector2[] Points(params float[] xy)
    {
        var path=new Vector2[xy.Length/2];
        for(int i=0;i<path.Length;i++) path[i]=new Vector2(xy[2*i],xy[2*i+1]);
        return path;
    }

    // Interpolate short spans to keep the path and the painted railings on
    // exactly the same curve, even on the steep approach to the bridge.
    public static Vector2[] Curve(params float[] xy)
    {
        var knots=Points(xy);
        var path=new List<Vector2>();
        for(int i=0;i<knots.Length-1;i++)
        {
            var a=knots[Math.Max(0,i-1)]; var b=knots[i];
            var c=knots[i+1]; var d=knots[Math.Min(i+2,knots.Length-1)];
            for(int j=0;j<6;j++)
            {
                float t=j/6f;
                path.Add(b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a))));
            }
        }
        path.Add(knots[knots.Length-1]);
        return path.ToArray();
    }
    public static readonly Vector2[] Bridge=Curve(-3.6f,.8f,-2,2.1f,.4f,3.4f,3,4.35f,5.4f,4.9f);
    public static readonly Vector2[][] Walks={
        Bridge,
        Curve(-19,5,-17,7.5f,-14,9,-10,9.3f,-6,8.3f,-4,8.7f),
        Curve(-15,1,-13,-.15f,-10,-.45f,-7,-.1f,-5,.1f,-3.6f,.8f),
        Curve(5.4f,4.9f,6.6f,6.8f,10,6.6f,13.7f,5.6f,15.5f,3.7f),
        Curve(17.8f,1.2f,18.4f,-1.5f,17.1f,-4.4f,13,-4.4f,9,-4.05f,5.7f,-4.15f)
    };

    // The west lobe sits higher than the stadium-side bay. Keep the two
    // peninsulas at the ends of the bridge and the cove at the cafe.
    static Vector2[] Shoreline()
    {
        float[] xy={464,449,483,434,512,441,551,443,590,426,630,426,
            668,405,697,382,733,376,769,390,789,414,796,446,820,454,
            860,460,896,446,928,451,947,469,946,500,985,524,1008,549,
            1014,585,997,611,956,615,913,604,870,616,815,601,738,613,
            688,602,671,582,677,551,675,519,627,507,568,513,520,522,
            488,503,466,481,464,449};
        for(int i=0;i<xy.Length;i+=2)
        {
            Vector2 p=Plan(xy[i],xy[i+1]);
            xy[i]=p.x; xy[i+1]=p.y;
        }
        return Curve(xy);
    }
    static readonly Vector2[] shore=Shoreline();
    public static float Bank(Vector2 p)
    {
        if(p.x< -17 || p.x>19 || p.y< -6 || p.y>10) return 10;
        bool wet=false;
        float sq=1000;
        for(int i=1;i<shore.Length;i++)
        {
            var a=shore[i-1]; var v=shore[i]-a; var delta=p-a;
            if((a.y>p.y)!=(shore[i].y>p.y) && delta.x<v.x*delta.y/v.y) wet=!wet;
            float t=Mathf.Clamp01(Vector2.Dot(delta,v)/v.sqrMagnitude);
            sq=Mathf.Min(sq,(delta-t*v).sqrMagnitude);
        }
        return (wet?-1:1)*Mathf.Sqrt(sq);
    }

    static readonly Vector2[] Circle=Curve(22,11,24.6f,11.6f,25.7f,13.3f,25.8f,15.6f,
        24.7f,17.3f,22,18.1f,19.6f,17.4f,18.6f,16.4f,18.3f,15);
    static readonly Vector2[] South=Curve(-29,-16,-26,-16.9f,-23,-17.9f,-20,-16.9f,-18,-16,
        -14,-14.7f,-11,-14,-7,-13.3f,-4,-13,0,-12.85f,4,-13,8,-13.4f,11,-14,15,-15.5f,17,-17);
    static readonly Vector2[] East=Curve(26,0,21,0,19,0,18,3.6f,17,5.3f,15,8);
    static readonly Vector2[] North=Curve(15,8,11.6f,9.35f,8,10,5,10,2,10,-1,10,-4.5f,10,-8,10);
    static readonly Vector2[] SouthReturn=Curve(-11,-14,-12,-15.6f,-15,-16.4f,-17.5f,-16.95f,-18,-16);

    // Extract a continuous stretch of an avenue, in either direction.
    static Vector2[] Along(Vector2[] path,Vector2 from,Vector2 to)
    {
        int a=Array.FindIndex(path,p=>p==from),b=Array.FindIndex(path,p=>p==to);
        if(a<0 || b<0) throw new InvalidOperationException($"Missing stop {from} to {to}");
        var result=new Vector2[Math.Abs(a-b)+1];
        for(int i=0;i<result.Length;i++) result[i]=path[a+i*Math.Sign(b-a)];
        return result;
    }
    static Vector2[] Join(params Vector2[][] sections)
    {
        var result=new List<Vector2>();
        foreach(var section in sections)
        foreach(var p in section)
            if(result.Count==0 || result[result.Count-1]!=p) result.Add(p);
        return result.ToArray();
    }

    // Only replace geometry after DispatchSimulation has priced its edges.
    static Dictionary<int,Vector2[]> Routes(int level)
    {
        var result=new Dictionary<int,Vector2[]>();
        Vector2 Pad(int node) => Sites[Master(level,node)].pad;
        void Path(int a,int b,params Vector2[][] parts)
        {
            var points=Join(parts);
            result[a*100+b]=points;
            var reversed=(Vector2[])points.Clone();
            Array.Reverse(reversed);
            result[b*100+a]=reversed;
        }
        void Crescent(int a,int b) => Path(a,b,Along(South,Pad(a),Pad(b)));
        var turn=Curve(24.6f,11.6f,26,10,28,10);
        var dormLink=Curve(18.3f,15,17,15,15,15);
        if(level==0)
        {
            Path(0,1,Along(Circle,Pad(0),new Vector2(24.6f,11.6f)));
            Path(1,2,turn);
            Path(1,3,Along(Circle,turn[0],dormLink[0]),dormLink);
        }
        else if(level==1)
        {
            Crescent(0,1); Crescent(0,2); Crescent(0,3); Crescent(1,2); Crescent(2,3);
            result[201]=SouthReturn;
        }
        else
        {
            Path(0,1,East); Path(1,2,North);
            Path(2,3,Curve(-8,10,-11,10,-14,10));
            Path(2,4,Along(North,Pad(2),Pad(4)));
            Path(0,6,Along(East,Pad(0),new Vector2(19,0)),
                Curve(19,0,19,-4.4f,18.2f,-8,17.4f,-13,17,-17),
                Along(South,new Vector2(17,-17),Pad(6)));
            Crescent(5,6);
            Path(2,7,Curve(-8,10,-14,10,-17,10,-20,10));
            Path(2,8,Along(North,Pad(2),Pad(8)));
            Path(7,9,Curve(-20,10,-23.6f,10.5f,-24.4f,14,-24,16,-21,16));
            Path(3,10,Curve(-14,10,-16.9f,10.6f,-17,13,-17,15.7f,-14,16));
            Path(8,11,Curve(-1,10,-4.55f,10.5f,-4.55f,15.5f,-1,16));
            Path(8,12,Curve(-1,10,2,10.4f,2.4f,15.6f,7,16));
            Path(18,13,Along(Circle,Pad(18),turn[0]),turn);
            Path(15,14,Curve(21,5,25,5,29,5));
            Path(1,15,Along(East,Pad(1),new Vector2(17,5.3f)),Curve(17,5.3f,19,5,21,5));
            Path(1,16,Along(North,Pad(1),new Vector2(8,10)),Curve(8,10,9.25f,11,10,14));
            Path(16,17,Curve(10,14,11,15,15,15));
            Path(1,18,Curve(15,8,17,10,19.5f,11.5f,22,11));
            Crescent(6,19); Crescent(19,20); Crescent(20,21); Crescent(5,22);
            Path(22,2,Curve(-29,-16,-26.8f,-13.8f,-23,-10,-19,-7.4f,-13.8f,-5.2f,
                -8,-4,-3.1f,-3.3f,-4.3f,-1.2f,-3.6f,.8f),Bridge,
                Curve(5.4f,4.9f,5.75f,6.3f,4.6f,8.45f,1.8f,9.4f,-4,9.8f,-8,10));
        }
        return result;
    }

    public static IEnumerable<Vector2[]> Streets()
    {
        foreach(var pair in Routes(2)) if(pair.Key/100<pair.Key%100 && pair.Key!=222) yield return pair.Value;
        yield return Circle;
        yield return Curve(18.3f,15,18.6f,13,19.5f,11.5f,22,11);
        yield return Routes(0)[103];
        yield return SouthReturn;
        yield return Curve(-24,16,-24.5f,20,-23.5f,22,-12,22,-1,22,10,22,21,22,33,22,37,22);
        yield return Points(-24,16,-11,16,-11,22);
        yield return Points(-4.6f,22,-4.6f,16,10,16,10,22);
        yield return Curve(10,20.5f,18,20.5f,23,19.5f,29,17,33.5f,14);
        yield return Curve(16,22,23,21.2f,29,19.2f,34,15.8f,33.5f,14);
        yield return Curve(25.8f,15.6f,30.4f,18.2f,34,20.7f,37,22);
        yield return Curve(28,10,31,10,33.7f,9.2f);
        yield return Curve(24.7f,17.3f,27,19.6f,31,22);
        yield return Curve(25.8f,15.6f,29,16,33.5f,14,33.7f,5,33.7f,-17,31,-20.6f,
            20,-20.6f,17,-19.4f,17,-17);
        yield return Points(17,5.3f,21,5,29,5,37,5);
        yield return Points(19,0,26,0,33.7f,0);
        yield return Points(37,24,37,-24);
        yield return Points(-39,-22.5f,39,-22.5f);
        yield return Curve(-23,-17.9f,-21,-20.7f,-10,-20.7f,-4,-19.8f,2,-20.7f,17,-20.7f);
        yield return Points(-5,-22.5f,-5,-13);
        yield return Points(-3,-22.5f,-3,-13);
    }

    public static IEnumerable<Vector2[]> Trails()
    {
        for(int i=1;i<Walks.Length;i++) yield return Walks[i];
        yield return Routes(2)[2202];
        yield return Curve(-13.8f,-5.2f,-19,-3,-21.7f,1,-21.2f,6,-19,9,-17,10);
        yield return Curve(-21.7f,1,-23,-1,-26,-1.8f,-32,-1,-35,-4,-32,-8,-27,-10,-26.8f,-13.8f);
        yield return Curve(-26,-1.8f,-28,-4,-24,-6.5f,-23,-10);
        yield return Curve(-32,-1,-31,2,-29,5);
        yield return Curve(-26.8f,-13.8f,-24,-15,-23,-17.9f,-26.5f,-21.8f);
        yield return Curve(-21,-20.7f,-17.5f,-18.1f,-12,-16.5f,-4,-15,4,-15.2f,12,-16.3f,17,-18.8f);
        yield return Curve(-3.1f,-3.3f,2,-4,7,-4.25f,12,-4.9f,18.2f,-7);
        yield return Curve(-19,5,-18,2,-15,1);
        yield return Curve(-4,8.7f,-2.8f,9.2f,-1,10);
        yield return Curve(15.5f,3.7f,17,2.9f,17.8f,1.2f);
        yield return Curve(-17,7.5f,-15,6.45f,-13,6.1f);
        yield return Curve(6.6f,6.8f,10,8.75f,11.6f,9.35f);
    }

    internal static void Apply(DispatchSimulation sim)
    {
        for(int i=0;i<sim.positions.Length;i++) sim.positions[i]=Sites[Master(sim.level,i)].pad;
        // The dorm tutorial uses the rotunda fork. The campus junction is at
        // the south-west entrance to D district, as in the original graph.
        if(sim.level==0) sim.positions[1]=new Vector2(24.6f,11.6f);
        sim.campusRoutes.Clear();
        foreach(var pair in Routes(sim.level)) sim.campusRoutes.Add(pair.Key,pair.Value);
        for(int a=0;a<sim.positions.Length;a++)
        for(int b=0;b<sim.positions.Length;b++)
            if(sim.roads[a,b]>0 && !sim.campusRoutes.ContainsKey(a*100+b))
                throw new InvalidOperationException($"Unmapped road {a} to {b}");
    }
}
