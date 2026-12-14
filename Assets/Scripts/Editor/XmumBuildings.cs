using System;
using UnityEngine;

internal static partial class XmumPixelArchitect
{
    const int Clay=0xE88854, TileSun=0xFFAC70, Umber=0xA64D2C, TileShade=0xCC6240,
        Ochre=0xD1AC85, Glass=0x4C7378, Garden=0x7A9F4D;

    // Integer scanlines allow the same projected wall, roof and gable
    // primitives to follow the orientation of each wing in the plan.
    static void Face(Canvas a,int fill,int edge,params int[] xy)
    {
        int count=xy.Length/2;
        int lo=a.h,hi=0;
        for(int i=1;i<xy.Length;i+=2) { lo=Math.Min(lo,xy[i]); hi=Math.Max(hi,xy[i]); }
        var cuts=new int[count];
        for(int y=lo;y<=hi;y++)
        {
            int n=0;
            for(int i=0;i<count;i++)
            {
                int j=(i+1)%count;
                int u=xy[2*i],v=xy[2*i+1],x=xy[2*j],h=xy[2*j+1];
                if((v>y)!=(h>y)) cuts[n++]=Mathf.RoundToInt(u+(y-v)*(x-u)/(float)(h-v));
            }
            Array.Sort(cuts,0,n);
            for(int m=0;m<n-1;m+=2) a.Box(cuts[m],y,cuts[m+1]-cuts[m]+1,1,fill);
        }
        for(int i=0;i<count;i++)
        {
            int j=(i+1)%count;
            a.Line(xy[2*i],xy[2*i+1],xy[2*j],xy[2*j+1],edge);
        }
    }

    static void Wall(Canvas a,int x0,int y0,int x1,int y1,int height,int floors,bool night,bool shadow=false)
    {
        if(x0>x1) { (x0,x1)=(x1,x0); (y0,y1)=(y1,y0); }
        int width=x1-x0;
        int Step(int x) => y0+Mathf.RoundToInt((x-x0)*(y1-y0)/(float)Math.Max(1,width));
        for(int x=x0;x<=x1;x++)
        {
            int y=Step(x);
            a.Box(x,y,1,height,Ink);
            if(x==x0 || x==x1) continue;
            a.Box(x,y+1,1,height-2,shadow?Ochre:Cream);
            a.Box(x,y+1,1,2,Shade);
            a.Box(x,y+height-4,1,3,shadow?Shade:Stone);
            a.Dot(x,y+height-2,White);
        }
        int bays=Math.Max(1,(width-2)/7);
        if(width<5) return;
        int step=(height-6)/floors;
        for(int i=0;i<bays;i++)
        {
            int x=x0+(2*i+1)*width/(2*bays),y=Step(x)+4;
            for(int j=0;j<floors;j++)
            {
                int v=y+j*step,h=Math.Max(3,step-3);
                bool lit=night && (i+2*j)%4!=1;
                a.Box(x-2,v,4,h,Deep);
                a.Box(x-1,v+1,2,h-1,lit?Gold:shadow?0x576263:Glass);
                a.Box(x-2,v-1,5,1,shadow?Shade:Ochre);
                if(h>=6) a.Dot(x-1,v+h-2,lit?White:0x92B7AE);
            }
        }
    }

    // A projecting tower with a hipped cap. The long and short visible
    // elevations have different values so its footprint reads at map scale.
    static void Tower(Canvas a,int x,int y,int r,int z,int floors,bool night)
    {
        int k=r/2;
        Wall(a,x-r,y+k,x,y,z,floors,night,true);
        Wall(a,x,y,x+r,y+k,z,floors,night);
        y+=z;
        Face(a,Clay,Ink,x-r-1,y+k,x,y+r+6,x+r+1,y+k,x,y-1);
        Face(a,TileSun,Umber,x,y+r+5,x+r,y+k,x,y);
        a.Line(x,y,x,y+r+5,White);
        a.Line(x-r-1,y+k-1,x,y-2,White);
        a.Line(x,y-2,x+r+1,y+k-1,White);
        a.Dot(x,y+r+6,Ink);
    }

    static Canvas Lanyuan(bool night)
    {
        var a=new Canvas(5,5);
        a.Oval(39,12,37,10,0x688447);
        Wall(a,6,21,44,25,30,3,night,true);
        Face(a,Clay,Ink,3,50,16,68,49,70,42,52);
        a.Line(5,50,40,52,White);
        Tower(a,48,16,23,32,3,night);
        Tower(a,51,2,16,32,3,night);
        a.Frame(46,2,10,9,Ink,Deep);
        a.Box(43,10,16,3,White);
        return a;
    }

    // Low residence arms are seen from above. Build them back to front
    // around a taller projecting stair tower, varying the axes for D1–D5.
    static void Wing(Canvas a,int x,int y,int u,int v,int r,int h,bool night)
    {
        Vector2 d=new Vector2(u-x,v-y).normalized;
        int dx=Mathf.RoundToInt(-d.y*r),dy=Mathf.RoundToInt(d.x*r);
        if(dy<0) { dx=-dx; dy=-dy; }
        Wall(a,x-dx,y-dy,u-dx,v-dy,h,2,night,u<x);
        Wall(a,u-dx,v-dy,u+dx,v+dy,h,2,night,true);
        y+=h; v+=h;
        Face(a,Clay,Ink,x-dx,y-dy,u-dx,v-dy,u+dx,v+dy,x+dx,y+dy);
        int q=u-Mathf.RoundToInt(d.x*5),t=v-Mathf.RoundToInt(d.y*5);
        Face(a,TileSun,Umber,x,y,q,t,u+dx,v+dy,x+dx,y+dy);
        Face(a,TileShade,Umber,u-dx,v-dy,q,t,u+dx,v+dy);
        a.Line(x,y,q,t,White);
        a.Line(x-dx,y-dy-1,u-dx,v-dy-1,White);
    }

    static Canvas Residence(int n,bool night)
    {
        int w=n==5?8:n==3?6:7,h=n==3 || n==4?5:4;
        var a=new Canvas(w,h);
        int x=a.w/2+(n==1?7:n==5?-7:0),y=a.h/2-5;
        int slope=n==4?13:n==5?4:8;
        a.Oval(x,y-4,Math.Min(x,a.w-x)-2,9,0x677F40);
        Wing(a,x,y,x-8,a.h-22,9,17,night);
        Wing(a,x,y,6,y+(n==4?slope:-slope),9,17,night);
        Wing(a,x,y,a.w-7,y+(n==5?-5:slope),9,17,night);
        Tower(a,x,y-6,12,22,2,night);
        Wing(a,x,y,x+(n==4 || n==5?-10:10),5,10,16,night);
        a.Box(x+(n==4 || n==5?-12:6),5,6,7,Deep);
        return a;
    }

    static void Pediment(Canvas a,int x,int y,int r,bool clock=false)
    {
        int peak=y+Mathf.RoundToInt(r*.7f);
        Face(a,Stone,Ink,x-r,y,x,peak,x+r,y);
        a.Line(x-r,y+1,x,peak+1,White);
        a.Line(x,peak+1,x+r,y+1,White);
        a.Line(x-r,y+2,x,peak+2,Red);
        a.Line(x,peak+2,x+r,y+2,Red);
        a.Box(x-r+1,y+1,r*2-1,2,White);
        int cy=y+(clock?8:5);
        a.Oval(x,cy,clock?6:3,clock?6:3,Deep);
        if(!clock) { a.Dot(x-1,cy+1,White); return; }
        a.Oval(x,cy,5,5,White);
        a.Line(x,cy,x-3,cy+2,Ink);
        a.Line(x,cy,x+2,cy+3,Ink);
    }

    static void Portico(Canvas a,int x,int y,int r,bool night)
    {
        a.Frame(x-r,y,2*r+1,20,Ink,Stone);
        for(int i=-1;i<=1;i++)
        {
            int u=x+i*(r*2/3);
            a.Oval(u,y+12,4,4,Deep);
            a.Box(u-4,y+1,9,11,Deep);
            a.Box(u-3,y+2,2,10,night?Gold:Glass);
            a.Box(u+1,y+2,2,10,night?Gold:Glass);
            a.Box(u-5,y+1,1,13,White);
        }
        a.Box(x-r-1,y+17,2*r+3,2,White);
        a.Box(x-r-2,y-2,2*r+5,3,Shade);
        a.Box(x-r-2,y,2*r+5,1,White);
    }

    static Canvas Academic(int n,bool night)
    {
        var a=new Canvas(6,6);
        int x=48,y=9;
        a.Oval(48,12,44,10,0x819D53);
        Wall(a,9,y+32,12,y,29,2,night,true);
        Wall(a,12,y,84,y,29,2,night);
        Wall(a,84,y,85,y+32,29,2,night,true);
        Face(a,Clay,Ink,8,y+29,87,y+29,86,77,9,77);
        Face(a,TileSun,Umber,9,77,86,77,68,69,27,68);
        // Four pitched wings outline the diamond skylight of the satellites.
        Face(a,TileShade,Umber,8,38,30,56,48,45,68,56,87,38);
        Face(a,Clay,Umber,30,62,44,85,56,85,70,62);
        Face(a,Deep,White,x-20,59,x,74,x+20,59,x,44);
        Face(a,Glass,Stone,x-18,59,x,72,x+18,59,x,46);
        a.Line(x-17,59,x+17,59,0x94B7B6);
        a.Line(x,46,x,73,White);
        for(int side=-1;side<=1;side+=2)
        {
            int u=48+side*32,v=9;
            Wall(a,u-9,v-2,u+9,v-1,30,2,night);
            Face(a,Clay,Ink,u-11,v+29,u-3,v+44,u+11,v+37,u+11,v+29);
            a.Box(u-10,v+28,22,2,White);
        }
        Wall(a,28,6,68,6,31,2,night);
        Portico(a,48,4,16,night);
        Pediment(a,48,35,22);
        // Turn each whole wing along the arc, including the portico,
        // so the masonry and the roof use exactly the same axes.
        float slope=n==1?.21f:n==2?.105f:n==4?-.065f:-.17f;
        var wing=new Canvas(6,6);
        for(int j=0;j<96;j++)
        for(int i=0;i<96;i++)
        {
            int u=i+Mathf.RoundToInt((j-48)*slope);
            int v=j-Mathf.RoundToInt((u-48)*slope);
            if(u>=0 && u<96 && v>=0 && v<96)
                wing.pixels[j*96+i]=a.pixels[v*96+u];
        }
        return wing;
    }

    static void CourtRoof(Canvas a,int x,int y,int w,int h,int insetX,int insetY)
    {
        int left=x+insetX,right=x+w-insetX,low=y+insetY,high=y+h-insetY;
        int l=x+insetX/2,r=x+w-insetX/2,b=y+insetY/2,t=y+h-insetY/2;
        a.Frame(x,y,w,h,Ink,Clay);
        Face(a,TileSun,Umber,x+1,y+h-2,x+w-2,y+h-2,r,t,l,t);
        Face(a,TileShade,Umber,x+w-2,y+1,r,b,r,t,x+w-2,y+h-2);
        Face(a,Light,Umber,x+1,y+1,l,b,r,b,x+w-2,y+1);
        Face(a,TileShade,Umber,l,b,left,low,left,high,l,t);
        Face(a,TileSun,Umber,r,b,right,low,right,high,r,t);
        Face(a,Light,Umber,l,t,left,high,right,high,r,t);
        a.Line(l,b,r,b,0xFFD298);
        a.Line(l,b,l,t,0xFFD298);
        a.Line(l,t,r,t,0xFFD298);
        a.Line(r,b,r,t,0xFFD298);
        a.Frame(left,low,right-left,high-low,White,Deep);
        a.Box(left+2,low+2,right-left-4,high-low-10,Garden);
        a.Box(left+2,high-8,right-left-4,1,Ochre);
        for(int i=left+4;i<right-2;i+=7) a.Box(i,high-7,2,5,Stone);
        a.Box(x+1,y-2,w-2,2,White);
        a.Frame(x+w/2-12,y+h-5,24,5,Shade,Stone);
        for(int i=-10;i<=10;i+=3) a.Box(x+w/2+i,y+h-4,1,3,White);
    }

    static Canvas LibraryCourt(bool night)
    {
        var a=new Canvas(9,7);
        a.Oval(71,7,70,7,0x748D49);
        Wall(a,7,6,136,6,38,3,night);
        for(int x=10;x<135;x+=12)
        {
            a.Box(x,7,2,34,White);
            a.Box(x-1,38,4,2,Stone);
        }
        CourtRoof(a,4,43,136,65,46,15);
        for(int i=0;i<3;i++) a.Box(45-i*3,5-i*2,55+i*6,2,i==1?White:Stone);
        Portico(a,72,7,21,night);
        Pediment(a,72,26,26,true);
        return a;
    }

    static Canvas LanyuanCentre(bool night)
    {
        var a=new Canvas(5,9);
        a.Frame(2,1,76,142,Shade,Stone);
        a.Frame(7,103,66,32,White,Garden);
        for(int j=0;j<4;j++) a.Box(5,5+j*5,70,2,Ochre);
        Wall(a,7,28,72,28,26,2,night);
        CourtRoof(a,5,53,70,54,21,12);
        a.Frame(18,26,44,12,Ink,Deep);
        for(int i=0;i<10;i++) a.Box(15+5*i,36,5,6,i%2==0?Red:White);
        for(int i=0;i<5;i++) a.Box(9+i*15,20,3,9,Dark);
        a.Box(9,27,63,2,Umber);
        return a;
    }

    static Canvas Conference(bool night)
    {
        var a=new Canvas(10,5);
        int[] xs={5,30,67,103,132,154}, ys={3,8,16,22,32,43};
        for(int i=0;i<5;i++)
        {
            int u=xs[i],v=ys[i],x=xs[i+1],y=ys[i+1];
            Wall(a,u,v,x,y,23,2,night);
            Face(a,i%2==1?Clay:TileShade,Ink,u-1,v+23,x,y+23,x-6,y+36,Math.Max(u-6,1),v+36);
            a.Line(u,v+22,x,y+22,White);
            a.Line(u,v+35,x-6,y+35,TileSun);
            for(int k=0;k<2;k++) a.Line(u+2,v+6+k*8,x-2,y+6+k*8,night?Gold:Glass);
        }
        Tower(a,21,3,15,22,2,night);
        return a;
    }

    static Canvas Rotunda(bool night)
    {
        var a=new Canvas(7,6);
        a.Oval(56,27,53,25,Ink);
        a.Oval(56,28,52,24,Stone);
        a.Oval(56,30,49,23,Cream);
        for(int i=-49;i<=49;i++)
        {
            int y=31-Mathf.RoundToInt(22*Mathf.Sqrt(1-i*i/2500f));
            a.Box(56+i,y,1,55-y,Deep);
            a.Box(56+i,y+1,1,4,Stone);
        }
        for(int i=-8;i<=8;i++)
        {
            float t=i*.189f;
            int x=56+Mathf.RoundToInt(48*Mathf.Sin(t)),y=31-Mathf.RoundToInt(22*Mathf.Cos(t));
            a.Box(x-2,y,5,26,Ochre);
            a.Box(x-2,y+1,3,25,Cream);
            if(i<7 && i>-7) a.Box(x+3,y+5,3,14,night?Gold:Glass);
            a.Box(x-3,y,7,3,White);
        }
        a.Oval(56,54,53,31,Ink);
        a.Oval(56,55,52,30,White);
        a.Oval(56,58,51,30,Umber);
        a.Oval(56,59,50,29,Clay);
        for(int i=0;i<72;i++)
        {
            float t=i*Mathf.PI/36;
            int x=56+Mathf.RoundToInt(49*Mathf.Sin(t)),y=59+Mathf.RoundToInt(28*Mathf.Cos(t));
            a.Line(x,y,56,67,i%2==0?TileSun:TileShade);
        }
        a.Oval(56,67,6,3,Umber);
        a.Oval(56,68,5,2,TileSun);
        a.Frame(42,5,29,16,Ink,Deep);
        for(int i=0;i<6;i++) a.Box(41+5*i,18,5,5,i%2==0?Red:White);
        a.Box(55,6,2,12,Gold);
        return a;
    }

    static Canvas B1(bool night)
    {
        var a=new Canvas(12,4);
        Wall(a,5,4,186,4,21,2,night);
        a.Frame(6,25,180,32,Shade,Stone);
        a.Frame(26,8,139,54,Ink,Cream);
        a.Frame(41,19,109,39,Ochre,White);
        for(int k=44;k<148;k+=5) a.Box(k,21,1,35,Stone);
        foreach(int x in new[]{26,152})
        {
            a.Frame(x,9,14,49,Ink,0x91A9AD);
            for(int y=11;y<56;y+=3) a.Box(x+2,y,10,1,Glass);
        }
        a.Frame(168,15,21,44,Shade,Cream);
        a.Frame(48,4,98,13,Ochre,Deep);
        for(int k=50;k<144;k+=7) a.Box(k,6,5,9,night?Gold:Glass);
        a.Box(79,12,34,5,Light);
        return a;
    }
}
