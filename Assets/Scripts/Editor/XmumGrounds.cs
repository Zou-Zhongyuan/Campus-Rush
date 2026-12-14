using System;
using UnityEngine;
using static CampusGridMapper;

internal static partial class XmumPixelArchitect
{
    const int Grass=0x95CE78, Water=0x40BBC6, Paving=0xE8D5AA, Asphalt=0x67747D;
    static void Grounds(AtlasBuilder atlas)
    {
        for(int n=0;n<4;n++)
        {
            var a=new Canvas(1,1);
            a.Box(0,0,16,16,n==1?0x8FC975:Grass);
            if(n==2)
            {
                a.Dot(8,6,0x65A86A); a.Dot(7,7,0x65A86A);
                a.Dot(10,7,0x65A86A); a.Dot(4,13,0xB9DF7A);
            }
            if(n==3)
            {
                a.Box(4,6,3,1,0x599F53); a.Box(8,8,2,1,0x599F53);
                a.Box(5,7,2,2,White); a.Box(8,9,2,2,Gold);
            }
            atlas.Add("lawn"+n,a);
        }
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
        pad.Oval(8,7,7,6,Ink);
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
        var a=new Canvas(40,18);
        for(int y=0;y<a.h;y++)
        for(int x=0;x<a.w;x++)
        {
            float d=Bank(WorldPixel(x,y,LakeOrigin))*16;
            if(d>15) continue;
            int c=d < -6 ? Water : d < -3 ? 0x59D1C5 : d < -1 ? 0x8FE3CD :
                d<0?0x327E86 : d<2?0x998173 : d<4?Stone : d<5?Shade :
                d<12?Stonework(x,y):d<13?0x8E9564:0x72B363;
            a.Dot(x,y,c);
        }
        // Partial shore tiles are opaque on the ground layer.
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
        return a;
    }

    // Rasterize the union of round-ended strokes, then shade the boundaries
    // once. Shared edges cannot leave kerbs running through junctions.
    static Canvas StreetPlan()
    {
        var a=new Canvas(69,64);
        var nearest=new float[a.w*a.h];
        var stripe=new bool[nearest.Length];
        void Stroke(Vector2[] path,bool walk)
        {
            for(int i=1;i<path.Length;i++)
            {
                Vector2 v=path[i]-path[i-1];
                if(path[i-1]==Bridge[0] && path[i]==Bridge[1]) continue;
                Vector2 start=(path[i-1]-RoadOrigin)*16+Vector2.one*7.5f;
                Vector2 end=start+16*v;
                Vector2 unit=v.normalized;
                float len=v.magnitude*16;
                for(int y=Math.Max(0,(int)Math.Min(start.y,end.y)-13);y<=Math.Min(a.h-1,Math.Max(start.y,end.y)+13);y++)
                for(int x=Math.Max(0,(int)Math.Min(start.x,end.x)-13);x<=Math.Min(a.w-1,Math.Max(start.x,end.x)+13);x++)
                {
                    Vector2 pixel=new Vector2(x,y)-start;
                    float t=Mathf.Clamp(Vector2.Dot(pixel,unit),0,len);
                    float d=(pixel-unit*t).magnitude;
                    int p=y*a.w+x;
                    if(walk)
                    {
                        if(d<8) a.Dot(x,y,d<7?Stonework(x,y):Shade);
                    }
                    else if(d<11)
                    {
                        if(nearest[p]==0 || d<nearest[p]) nearest[p]=d;
                        if(d<.76f && t>5 && t<len-5 && (int)t%14<7) stripe[p]=true;
                    }
                }
            }
        }
        for(int i=1;i<Walks.Length;i++) Stroke(Walks[i],true);
        foreach(var path in Streets()) Stroke(path,false);
        for(int p=0;p<nearest.Length;p++)
        {
            float d=nearest[p];
            if(d>0) a.Dot(p%a.w,p/a.w,d>10?0x63765F:d>8?Stone:d>7?0x424C59:
                stripe[p]?0xEBD8AA:Asphalt);
        }
        // The D6 ring plaza, forecourts, entry crossings and timber dome pier.
        Vector2Int Pixel(int x,int y) => (new Vector2Int(x,y)-RoadOrigin)*16+new Vector2Int(8,8);
        var center=Pixel(14,10);
        for(int y=-61;y<=58;y++)
        for(int x=-63;x<=63;x++)
        {
            float r=new Vector2(x,y*1.1f).magnitude;
            int u=center.x+x,v=center.y+y;
            if(r<62 && nearest[v*a.w+u]==0)
                a.Dot(u,v,r>60?Shade:r>57?White:Stonework(u,v));
        }
        foreach(var site in Sites)
        {
            if(site.art==null) continue;
            var pos=Pixel(site.pad.x,site.pad.y);
            for(int x=-21;x<=21;x++)
            for(int y=-11;y<=11;y++)
                if(Math.Abs(x)+Math.Abs(y)<28)
                    a.Dot(pos.x+x,pos.y+y,Math.Abs(y)==11?Shade:Stonework(pos.x+x,pos.y+y));
        }
        // Separate eastbound and westbound lanes on the A1/A2 loop.
        foreach(int dir in new[]{-1,1})
        {
            var arrow=dir==1?Pixel(-15,-13):Pixel(-14,-15)+Vector2Int.up*8;
            a.Box(arrow.x-5,arrow.y-3,11,7,Asphalt);
            a.Box(arrow.x-4,arrow.y-1,8,3,White);
            for(int j=0;j<4;j++) a.Box(arrow.x+dir*(4-j),arrow.y-j,1,2*j+1,White);
        }
        var dock=Pixel(-18,0);
        a.Frame(dock.x-10,dock.y-10,68,74,Ink,0xBE8554);
        for(int y=-8;y<64;y+=5) a.Box(dock.x-9,dock.y+y,66,1,0x936347);
        for(int x=0;x<4;x++) a.Frame(dock.x-8+x*20,dock.y-10,4,6,Ink,Gold);
        foreach(int y in new[]{-5,1,8})
        {
            var p=Pixel(29,y);
            for(int k=-6;k<=6;k+=3) a.Box(p.x-4,p.y+k,9,2,White);
        }
        ArchBridge(a);
        return a;
    }

    static void ArchBridge(Canvas a)
    {
        Vector2 start=(Bridge[0]-RoadOrigin)*16+Vector2.one*7.5f;
        Vector2 v=(Bridge[1]-Bridge[0])*16;
        float length=v.magnitude;
        Vector2 axis=v.normalized, normal=new Vector2(-axis.y,axis.x);
        for(int y=(int)start.y-32;y<start.y+v.y+32;y++)
        for(int x=(int)start.x-32;x<start.x+v.x+32;x++)
        {
            var d=new Vector2(x,y)-start;
            float t=Vector2.Dot(d,axis),side=Vector2.Dot(d,normal);
            float width=Mathf.Abs(side);
            if(t<0 || t>length || width>25) continue;
            float arch=Mathf.Repeat(t/length*5,1)*2-1;
            float edge=24-8*Mathf.Sqrt(1-arch*arch);
            if(side< -14 && width<edge)
                a.Dot(x,y,width>edge-1?Ink:width>edge-3?White:width>edge-5?Shade:Stone);
            if(width>14) continue;
            int c=width>13?Ink:width>11?0xA22C2E:width>10?0xFF7650:
                width>9?Dark:width>8?White:(int)t%7==0?0xB78969:0xF1CEA0;
            if(width>10 && (int)t%7==0) c=Ink;
            a.Dot(x,y,c);
        }
        for(int i=0;i<=5;i++)
        foreach(int side in new[]{-1,1})
        {
            var p=Vector2Int.RoundToInt(start+v*(i/5f)+normal*(side*12));
            a.Frame(p.x-2,p.y-2,5,10,Ink,Red);
            a.Frame(p.x-3,p.y+6,7,6,Ink,Gold);
            a.Box(p.x-2,p.y+9,3,2,White);
        }
    }
}
