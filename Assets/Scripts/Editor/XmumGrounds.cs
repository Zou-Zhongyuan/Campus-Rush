using System;
using UnityEngine;
using static CampusGridMapper;

internal static partial class XmumPixelArchitect
{
    const int Grass=0xB9CC76, Water=0x54B6B0, Paving=0xEBDAB1, Asphalt=0xAAA296;
    static void Grounds(AtlasBuilder atlas)
    {
        for(int n=0;n<4;n++)
        {
            var a=new Canvas(1,1);
            a.Box(0,0,16,16,n==1?0xB4C571:Grass);
            if(n==2)
            {
                a.Dot(8,6,0x8BAD57); a.Dot(7,7,0x8BAD57);
                a.Dot(10,7,0x8BAD57); a.Dot(4,13,0xB9DF7A);
            }
            if(n==3)
            {
                a.Box(4,6,3,1,0x599F53); a.Box(8,8,2,1,0x599F53);
                a.Box(5,7,2,2,White); a.Box(8,9,2,2,Gold);
            }
            atlas.Add("lawn"+n,a);
        }
        // Keep the quiet parchment margins from the original campus map.
        var paper=new Canvas(2,2);
        var random=new System.Random(1086);
        int Grain() => random.Next(22)==0?0xF8E9CD:random.Next(22)==0?0xEDDBB9:0xF4E3C4;
        for(int j=0;j<paper.pixels.Length;j++) paper.pixels[j]=RGB(Grain());
        atlas.Add("margin",paper);
        var rim=new Canvas(3,3);
        for(int j=0;j<48;j++)
        for(int i=0;i<48;i++)
        {
            float dx=Mathf.Max(0,Mathf.Abs(i-23.5f)-7.5f);
            float dy=Mathf.Max(0,Mathf.Abs(j-23.5f)-7.5f);
            float d=Mathf.Sqrt(dx*dx+dy*dy)+random.Next(-1,2);
            rim.Dot(i,j,d<2?Grass:d<4?0xC9D284:d<6?0xDEDB9C:d<8?0xECE1B2:Grain());
        }
        atlas.Add("rim",rim);
        var lake=new Canvas(1,1);
        lake.Box(0,0,16,16,Water);
        atlas.Add("water",lake);
        for(int frame=0;frame<2;frame++)
        {
            var a=new Canvas(1,1);
            a.Box(0,0,16,16,Water);
            a.Box(3+frame*3,7,7,1,0x78DFD7);
            a.Box(4+frame*3,6,4,1,0x29ACBE);
            a.Box(1+frame*2,12,3,1,0xA4E9DC);
            atlas.Add("lake"+frame,a);
        }
        var pad=new Canvas(1,1);
        // Road markers belong to active shifts. Back each marker with
        // asphalt because it replaces one whole tile of the street layer.
        pad.Box(0,0,16,16,Asphalt);
        pad.Oval(8,7,8,7,Ink);
        pad.Oval(8,8,7,6,Gold);
        pad.Oval(8,8,5,4,Deep);
        atlas.Add("pad",pad);
        var wash=new Canvas(1,1);
        wash.Box(0,0,16,16,0xFFFFFF);
        atlas.Add("wash",wash);
        var lamp=new Canvas(1,2);
        lamp.Frame(5,1,7,4,Ink,Deep);
        lamp.Box(7,4,3,17,Ink);
        lamp.Box(8,4,1,17,Shade);
        lamp.Frame(5,20,7,8,Ink,Gold);
        lamp.Box(6,23,3,4,White);
        lamp.Box(4,27,9,2,Ink);
        lamp.Box(7,29,3,2,Ink);
        atlas.Add("lamp",lamp);
        atlas.Add("shore",Shore());
        atlas.Add("streets",StreetPlan());
    }

    static Vector2 WorldPixel(int x,int y,Vector2Int origin) =>
        (Vector2)origin+new Vector2((x-7.5f)/16,(y-7.5f)/16);
    static int Stonework(int x,int y) =>
        y%6==0 || (x+y/6*6)%12==0 ? 0xC8B999 : y%6==5?0xF7E4C3:Paving;

    static Canvas Shore()
    {
        var a=new Canvas(38,18);
        for(int y=0;y<a.h;y++)
        for(int x=0;x<a.w;x++)
        {
            float d=Bank(WorldPixel(x,y,LakeOrigin))*16;
            if(d>8) continue;
            int c=d < -6 ? Water : d < -3 ? 0x70C7B9 : d < -1 ? 0x9BDBC6 :
                d<0?0x327E86 : d<1.5f?0x998173 : d<3?Stone : d<4?White : d<5?0x919758:0xA9BB69;
            a.Dot(x,y,c);
        }
        FillGrassEdges(a);
        return a;
    }

    // Partial ground tiles replace the lawn and must be opaque.
    static void FillGrassEdges(Canvas a)
    {
        for(int j=0;j<a.h;j+=16)
        for(int i=0;i<a.w;i+=16)
        {
            bool used=false;
            for(int y=j;y<j+16;y++)
            for(int x=i;x<i+16;x++) used|=a.pixels[y*a.w+x].a>0;
            if(!used) continue;
            for(int y=j;y<j+16;y++)
            for(int x=i;x<i+16;x++) if(a.pixels[y*a.w+x].a==0) a.Dot(x,y,Grass);
        }
    }

    // Rasterize the union of round-ended strokes, then shade the boundaries
    // once. Shared edges cannot leave kerbs running through junctions.
    static Canvas StreetPlan()
    {
        var a=new Canvas(85,53);
        var nearest=new float[a.w*a.h];
        var stripe=new bool[nearest.Length];
        Vector2 Pixel(Vector2 point)=>(point-RoadOrigin)*16+Vector2.one*7.5f;
        void Stroke(Vector2[] path,bool walk)
        {
            float run=0;
            for(int i=1;i<path.Length;i++)
            {
                if(walk && Array.IndexOf(Bridge,path[i-1])>=0 && Array.IndexOf(Bridge,path[i])>=0) continue;
                Vector2 start=Pixel(path[i-1]),end=Pixel(path[i]);
                Vector2 unit=(end-start).normalized;
                float len=(end-start).magnitude;
                bool arterial=path[i].y<=-22 || path[i-1].x>=36;
                for(int y=Math.Max(0,(int)Math.Min(start.y,end.y)-16);y<=Math.Min(a.h-1,Math.Max(start.y,end.y)+16);y++)
                for(int x=Math.Max(0,(int)Math.Min(start.x,end.x)-16);x<=Math.Min(a.w-1,Math.Max(start.x,end.x)+16);x++)
                {
                    Vector2 pixel=new Vector2(x,y)-start;
                    float t=Mathf.Clamp(Vector2.Dot(pixel,unit),0,len);
                    float d=(pixel-unit*t).magnitude;
                    int p=y*a.w+x;
                    if(walk)
                    {
                        if(d<6 && (d<5 || a.pixels[p].a==0))
                            a.Dot(x,y,d<4.5f?0xF8E7BA:0xD2BA8B);
                    }
                    else
                    {
                        float depth=(arterial?14:9)-d;
                        if(depth>nearest[p]) nearest[p]=depth;
                        if(arterial && d<.8f && (run+t)%24<11) stripe[p]=true;
                    }
                }
                run+=len;
            }
        }
        foreach(var path in Trails()) Stroke(path,true);
        foreach(var path in Streets()) Stroke(path,false);
        for(int p=0;p<nearest.Length;p++)
        {
            float depth=nearest[p];
            if(depth>0) a.Dot(p%a.w,p/a.w,depth<1?0x91866D:depth<2.5f?White:
                depth<3.5f?0x938978:stripe[p]?0xEBD8AA:Asphalt);
        }

        // The roundabout, paved front lawns and the paired arcades joining A1–A5.
        var center=Vector2Int.RoundToInt(Pixel(Sites[18].center));
        for(int y=-57;y<=57;y++)
        for(int x=-65;x<=65;x++)
        {
            float r=new Vector2(x,y*1.14f).magnitude;
            int u=center.x+x,v=center.y+y;
            if(r<64 && nearest[v*a.w+u]==0)
                a.Dot(u,v,r>61?Shade:r>58?White:Stonework(u,v));
        }
        int[] crescent={5,6,19,20,21};
        for(int n=0;n<crescent.Length;n++)
        {
            var site=Sites[crescent[n]];
            var pad=Vector2Int.RoundToInt(Pixel(site.pad));
            var roof=Vector2Int.RoundToInt(Pixel(site.center));
            int span=n==2?22:14;
            for(int y=pad.y+8;y<roof.y;y++)
            for(int x=pad.x-span;x<=pad.x+span;x++) a.Dot(x,y,Stonework(x,y));
            if(n==0) continue;
            var west=Vector2Int.RoundToInt(Pixel(Sites[crescent[n-1]].center));
            for(int j=-15;j<=3;j++)
                a.Line(west.x,west.y+j,roof.x,roof.y+j,j==-15 || j==3?Ink:
                    j< -11?Cream:j< -6?Deep:j< -4?White:j==1?Light:Red);
        }
        foreach(int dir in new[]{-1,1})
        {
            var p=Vector2Int.RoundToInt(Pixel(dir==1?new Vector2(-15,-14.95f):new Vector2(-15,-16.4f)));
            a.Box(p.x-4,p.y-1,8,3,White);
            for(int j=0;j<4;j++) a.Box(p.x+dir*(4-j),p.y-j,1,2*j+1,White);
        }
        // The two lanes share one paved apron under the gate and lead to
        // the library portico on the same axis.
        var gate=Vector2Int.RoundToInt(Pixel((Vector2)CampusGridMapper.Gate+new Vector2(2,1)));
        for(int v=gate.y-24;v<=gate.y+100;v++)
        for(int u=gate.x-8;u<=gate.x+8;u++)
            a.Dot(u,v,v>gate.y+24 && v<gate.y+87 && Math.Abs(u-gate.x)<3?0x96AF53:
                Math.Abs(u-gate.x)==6?White:Asphalt);
        ArchBridge(a);
        PlantBeds(a);
        return a;
    }

    static void PlantBeds(Canvas a)
    {
        var random=new System.Random(149);
        var paths=(Color32[])a.pixels.Clone();
        void Group(int x,int y,int count,int size)
        {
            var p=WorldPixel(x,y,RoadOrigin);
            if(Bank(p)<1.1f || p.x>=19 && p.x<=32 && p.y<=0 && p.y>=-20) return;
            for(int v=y-7;v<=y+7;v+=2)
            for(int u=x-7;u<=x+7;u+=2)
                if(a.pixels[v*a.w+u].a!=0) return;
            a.Oval(x,y-4,size+6,6,0x8C9E4B);
            for(int j=0;j<count;j++)
            {
                int i=x+random.Next(-8,9),k=y+random.Next(-4,6);
                Canopy(a,i,k,random.Next(size-3,size+1),random.Next(4));
            }
        }
        // Broadleaf planting under the rear wings and along lake paths.
        for(int i=0;i<640;i++)
        {
            int x=random.Next(355,1205),y=random.Next(216,770);
            Group(x,y,random.Next(2,5),random.Next(9,14));
        }
        for(int x=288;x<1260;x+=random.Next(16,33)) Group(x,799,4,12);
        for(int y=85;y<752;y+=random.Next(23,37)) Group(1189,y,3,10);
        for(int i=0;i<paths.Length;i++)
            if(paths[i].a>0) a.pixels[i]=paths[i];
    }

    static void ArchBridge(Canvas a)
    {
        // Draw a vertical section of the arch at every pixel column. The
        // centerline comes directly from the sampled ACC–LY3 navigation path.
        Vector2 Pixel(Vector2 p)=>(p-RoadOrigin)*16+Vector2.one*7.5f;
        int first=Mathf.RoundToInt(Pixel(Bridge[0]).x);
        int last=Mathf.RoundToInt(Pixel(Bridge[Bridge.Length-1]).x);
        int index=1;
        for(int x=first;x<=last;x++)
        {
            while(index<Bridge.Length-1 && x>Pixel(Bridge[index]).x) index++;
            var from=Pixel(Bridge[index-1]); var to=Pixel(Bridge[index]);
            int y=Mathf.RoundToInt(Mathf.Lerp(from.y,to.y,Mathf.InverseLerp(from.x,to.x,x)));
            float t=(float)(x-first)/(last-first);
            float k=Mathf.Repeat(t*5,1)*2-1;
            int rise=Mathf.RoundToInt(13*Mathf.Sqrt(Mathf.Max(0,1-k*k)));
            int baseY=y-31+rise;
            a.Box(x,baseY,1,y-baseY,Ink);
            a.Box(x,baseY+1,1,y-baseY-1,Dark);
            a.Box(x,baseY+2,1,2,0xE48354);
            a.Box(x,y-13,1,29,Ink);
            a.Box(x,y-11,1,25,(x-first)%6==0?0xC89C7F:0xF2D1A0);
            foreach(int side in new[]{-1,1})
            {
                int v=y+side*13;
                a.Box(x,v-2,1,4,Dark);
                a.Box(x,v,1,2,Light);
                a.Box(x,v+2,1,1,Ink);
                a.Box(x,v+6,1,3,Red);
                a.Dot(x,v+8,Light);
                if((x-first)%7<2) a.Box(x,v+2,1,5,Dark);
                if((x-first)%16==0 || x==last)
                {
                    a.Box(x,v,1,13,Ink);
                    a.Box(x,v+10,1,3,Gold);
                }
            }
        }
        for(int i=0;i<Bridge.Length;i+=4)
        foreach(int side in new[]{-1,1})
        {
            var p=Vector2Int.RoundToInt(Pixel(Bridge[i]));
            int y=p.y+side*13;
            a.Frame(p.x-2,y-2,5,14,Ink,Red);
            a.Frame(p.x-2,y+9,5,5,Ink,Gold);
            a.Dot(p.x-1,y+12,White);
        }
    }
}
