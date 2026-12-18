using System;
using System.Collections.Generic;
using UnityEngine;

// Display geometry measured in the original illustration, from the upper left.
// The simulation has already priced the graph when these paths are bound.
public static class CampusGridMapper
{
    public static Vector2 Plan(float x,float y) => new Vector2((x-720)/18,(546-y)/21);
    public readonly struct Site
    {
        public readonly string art;
        public readonly Vector2 pad;
        public Site(string art,float x,float y)
        {
            this.art=art;
            pad=Plan(x,y);
        }
    }

    public static readonly Site[] Sites={
        new Site("b1",1186,551), new Site(null,991,379),
        new Site("ly3",576,313), new Site("ly2",472,324), new Site("ly5",817,322),
        new Site("a1",390,867), new Site("a2",520,833),
        new Site("ly1",357,349), new Site("ly4",704,319),
        new Site("ly6",352,207), new Site("ly7",463,207),
        new Site("ly8",702,206), new Site("ly9",847,206),
        new Site("d1",1191,255), new Site("d2",1244,440),
        new Site("d3",1092,440), new Site("d4",884,297), new Site("d5",979,241),
        new Site("d6",1114,298), new Site("a3",654,817), new Site("a4",790,820),
        new Site("a5",903,841), new Site("acc",196,867)
    };
    static readonly int[] Dorm={18,1,13,17}, Academic={22,5,6,19};
    public static int Master(int level,int node) => level==0?Dorm[node]:level==1?Academic[node]:node;

    public static readonly Vector2 Pavilion=Plan(222,574);
    static readonly Vector2 Fork=Plan(1168,270);

    static Vector2[] Lane(params float[] xy)
    {
        for(int i=0;i<xy.Length;i+=2)
        {
            Vector2 p=Plan(xy[i],xy[i+1]);
            xy[i]=p.x; xy[i+1]=p.y;
        }
        return Curve(xy);
    }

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
    public static readonly Vector2[] Bridge=Lane(652,527,667,514,694,487,730,462,769,447,803,440,812,429);
    public static readonly Vector2[][] Walks={
        Bridge,
        Lane(433,448,426,417,434,385,458,356,486,347,510,350,546,364,580,372,612,370,643,349),
        Lane(395,518,430,539,479,555,520,570,546,594,558,626,612,629,657,623,706,623,765,631),
        Lane(812,429,825,410,840,400,889,404,940,412,969,428,986,457,986,495,1007,517),
        Lane(1031,540,1041,570,1042,603,1033,627,1004,641,962,634,918,617,868,626,841,620)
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

    static readonly Vector2[] South=Lane(196,867,232,887,284,912,308,928,340,896,
        390,867,450,847,520,833,586,824,654,817,715,814,790,820,846,827,903,841,964,859,1018,886);
    static readonly Vector2[] East=Lane(1186,551,1119,551,1068,551,1059,498,1043,441,1020,413,991,379);
    static readonly Vector2[] North=Lane(991,379,950,356,886,332,817,322,749,319,704,319,634,315,576,313);
    static readonly Vector2[] West=Lane(576,313,532,320,503,326,472,324,429,325,386,335,357,349);
    static readonly Vector2[] Dining=Lane(1114,298,1146,291,1168,270,1176,249,1171,222,
        1156,201,1124,186,1083,193,1061,211,1049,240,979,241);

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
        var turn=Lane(1168,270,1176,259,1191,255);
        if(level==0)
        {
            Path(0,1,Along(Dining,Pad(0),Fork));
            Path(1,2,turn);
            Path(1,3,Along(Dining,Fork,Pad(3)));
        }
        else if(level==1)
        {
            Crescent(0,1); Crescent(0,2); Crescent(0,3); Crescent(1,2); Crescent(2,3);
            result[201]=Lane(520,833,530,866,473,880,407,906,390,867);
        }
        else
        {
            Path(0,1,East); Path(1,2,North);
            Path(2,3,Along(West,Pad(2),Pad(3)));
            Path(2,4,Along(North,Pad(2),Pad(4)));
            Path(0,6,Along(East,Pad(0),Plan(1068,551)),
                Lane(1068,551,1069,617,1059,692,1044,786,1032,860,1018,886),
                Along(South,Plan(1018,886),Pad(6)));
            Crescent(5,6);
            Path(2,7,West);
            Path(2,8,Along(North,Pad(2),Pad(8)));
            Path(7,9,Lane(357,349,336,343,323,316,307,284,304,237,310,207,352,207));
            Path(3,10,Lane(472,324,424,324,406,305,406,247,419,208,463,207));
            Path(8,11,Lane(704,319,650,314,637,301,630,223,636,206,702,206));
            Path(8,12,Lane(704,319,740,317,749,300,749,221,762,206,847,206));
            Path(18,13,Along(Dining,Pad(18),Fork),turn);
            Path(15,14,Lane(1092,440,1162,440,1244,440));
            Path(1,15,Along(East,Pad(1),Plan(1043,441)),Lane(1043,441,1064,440,1092,440));
            Path(1,16,Along(North,Pad(1),Plan(886,332)),Lane(886,332,872,320,884,297));
            Path(16,17,Lane(884,297,894,252,914,242,979,241));
            Path(1,18,Lane(991,379,1023,340,1068,285,1090,294,1114,298));
            Crescent(6,19); Crescent(19,20); Crescent(20,21); Crescent(5,22);
            Path(22,2,Lane(196,867,216,831,256,798,300,771,303,732,360,701,432,665,519,639,
                559,626,615,629,659,621,657,598,628,583,623,562,631,541,652,527),Bridge,
                Lane(812,429,837,391,864,337,845,327,817,322),Along(North,Pad(4),Pad(2)));
        }
        return result;
    }

    internal static void Apply(DispatchSimulation sim)
    {
        for(int i=0;i<sim.positions.Length;i++) sim.positions[i]=Sites[Master(sim.level,i)].pad;
        // The dorm tutorial uses the rotunda fork. The campus junction is at
        // the south-west entrance to D district, as in the original graph.
        if(sim.level==0) sim.positions[1]=Fork;
        sim.campusRoutes.Clear();
        foreach(var pair in Routes(sim.level)) sim.campusRoutes.Add(pair.Key,pair.Value);
        for(int a=0;a<sim.positions.Length;a++)
        for(int b=0;b<sim.positions.Length;b++)
            if(sim.roads[a,b]>0 && !sim.campusRoutes.ContainsKey(a*100+b))
                throw new InvalidOperationException($"Unmapped road {a} to {b}");
    }
}
