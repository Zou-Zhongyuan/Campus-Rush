using System;
using UnityEngine;

internal static partial class XmumPixelArchitect
{
    // Hip roof, with raised finials, shaded end planes and curved white fascia.
    static void Roof(Canvas a,int x,int y,int w,int rise,bool dorm=false)
    {
        int hip=Math.Min(w/3,rise+2);
        for(int i=0;i<w;i++)
        {
            int d=Math.Min(i,w-i-1);
            int curl=d<10?(10-d)*(10-d)/16:0;
            int top=5+Math.Min(hip,d)*(rise-5)/hip+curl;
            int baseY=y+curl;
            int main=dorm?Coral:Red, rib=dorm?0xCB5944:Dark;
            a.Box(x+i,baseY,1,top-curl+1,Ink);
            a.Box(x+i,baseY+1,1,2,White);
            a.Dot(x+i,baseY+3,rib);
            for(int j=curl+4;j<top;j++)
            {
                int seam=d-2-(j-5)*hip/Math.Max(1,rise-5);
                int c=seam<0 ? (i<w/2?Red:rib) : main;
                if(seam==0 || (i+j/8)%5==2) c=rib;
                if(seam==1 || (i+j/8)%5==1 && seam>1) c=dorm?0xFFAE76:Light;
                if(j==top-1 || j==curl+4) c=dorm?0xFFB586:Light;
                a.Dot(x+i,y+j,c);
            }
            if(d<3) a.Box(x+i,y+top,1,3-d,Ink);
        }
        a.Frame(x+hip-2,y+rise-1,w-hip*2+4,4,Ink,Light);
        foreach(int end in new[]{x+hip-2,x+w-hip+1})
        {
            a.Box(end-1,y+rise,3,4,Ink);
            a.Box(end,y+rise+1,1,2,Gold);
        }
    }

    static void Gable(Canvas a,int x,int y,int r,bool clock=false)
    {
        for(int i=-r;i<=r;i++)
        {
            int h=(r-Math.Abs(i))*4/5;
            a.Box(x+i,y,1,h+5,Ink);
            a.Box(x+i,y+1,1,h+1,Stone);
            a.Box(x+i,y+h+1,1,2,White);
            a.Dot(x+i,y+h+3,Red);
        }
        a.Box(x-r,y+1,2*r+1,2,White);
        int size=clock?7:3,cy=y+(clock?10:6);
        a.Oval(x,cy,size,size,Ink);
        a.Oval(x,cy,size-1,size-1,clock?Gold:Deep);
        if(!clock) { a.Dot(x-1,cy+1,White); return; }
        a.Oval(x,cy,5,5,White);
        for(int i=-1;i<=1;i+=2) { a.Dot(x+i*5,cy,Dark); a.Dot(x,cy+i*5,Dark); }
        a.Line(x,cy,x-3,cy+2,Ink);
        a.Line(x,cy,x+2,cy+3,Ink);
    }

    static void Arch(Canvas a,int x,int y,int height,bool lit)
    {
        int glass=lit?Gold:Deep;
        a.Box(x-4,y,9,height-2,Shade);
        a.Box(x-3,y,7,height-1,glass);
        a.Box(x-2,y,5,height,glass);
        a.Box(x-2,y+1,1,height-3,lit?White:Teal);
        a.Box(x-3,y+height-5,7,1,lit?Shade:Ink);
        a.Box(x,y,1,height-4,lit?Dark:Stone);
        a.Box(x-4,y-1,9,1,White);
    }

    static void Colonnade(Canvas a,int x,int y,int w,int floors,bool night)
    {
        int h=floors*16+6;
        a.Frame(x,y,w,h,Ink,Shade);
        a.Box(x+2,y+3,w-4,h-6,Cream);
        for(int j=0;j<floors;j++)
        {
            int floor=y+j*16+3;
            a.Box(x+1,floor-1,w-2,1,Stone);
            a.Box(x+1,floor+13,w-2,2,Shade);
            a.Box(x+1,floor+14,w-2,1,White);
            int count=(w-3)/12;
            for(int i=0;i<count;i++)
            {
                int u=x+2+i*(w-4)/count;
                a.Box(u,floor,3,13,Stone);
                a.Box(u,floor,1,13,White);
                a.Box(u-1,floor+11,5,2,White);
                Arch(a,u+(w-4)/count/2+1,floor+1,12,night && (i+j*2)%4!=1);
            }
        }
        a.Box(x+1,y+h-4,w-2,3,Shade);
        a.Box(x+1,y+1,w-2,1,Stone);
    }

    static void Awning(Canvas a,int x,int y,int w)
    {
        a.Frame(x-w/2,y-11,w,14,Ink,Deep);
        for(int i=3;i<w;i+=6) a.Box(x-w/2+i,y-10,2,8,Gold);
        a.Frame(x-w/2-2,y-2,w+4,8,Ink,Dark);
        for(int i=0;i<w+2;i++)
        {
            int u=x-w/2-1+i;
            bool red=i/4%2==0;
            a.Box(u,y-1,1,6,red?Red:Stone);
            a.Box(u,y+2,1,3,red?Light:White);
            if(i%4==1 || i%4==2) a.Dot(u,y-2,Ink);
        }
    }

    static Canvas Academic(int width,bool night,bool shop)
    {
        var a=new Canvas(width,5);
        int w=a.w,m=w/2;
        if(width==6)
        {
            a.Frame(2,0,w-4,12,Ink,Shade);
            for(int i=2;i<11;i+=3) a.Box(3,i,w-6,1,0x925441);
        }
        int y=width==6?8:2;
        Colonnade(a,4,y,w-8,2,night);
        Roof(a,0,y+35,w,23);
        Gable(a,m,y+34,width==7?21:15);
        // A projecting portico sits below the triangular frontispiece.
        a.Frame(m-17,y,35,22,Ink,Stone);
        for(int i=-1;i<=1;i++) Arch(a,m+i*11,y+3,15,night);
        a.Frame(m-19,y+18,39,5,Ink,White);
        if(shop) Awning(a,m,y+11,width==6?46:26);
        else a.Frame(m-12,0,25,4,Shade,Cream);
        if(width==6)
            for(int side=0;side<2;side++)
            {
                int x=side==0?3:w-28;
                for(int i=0;i<25;i+=4) a.Box(x+i,1,2,7,Ink);
                a.Box(x,7,25,2,Dark);
            }
        return a;
    }

    static Canvas Hostel(bool night)
    {
        var a=new Canvas(5,5);
        a.Frame(4,1,72,55,Ink,0xBB5A43);
        a.Box(7,3,66,51,0xEC966C);
        for(int j=0;j<4;j++)
        {
            int y=j*13+3;
            for(int bay=0;bay<4;bay++)
            {
                int x=8+bay*16;
                a.Frame(x,y,15,12,Shade,Stone);
                a.Box(x+2,y+2,11,9,Deep);
                for(int k=0;k<2;k++)
                    a.Box(x+3+k*5,y+3,4,7,night && (bay+j*3+k)%3!=0?Gold:Teal);
                a.Box(x+1,y+1,13,2,Cream);
                for(int k=1;k<15;k+=3) a.Box(x+k,y+2,1,4,White);
                a.Box(x,y+5,15,1,Cream);
                if((bay+j)%3==0) a.Frame(x+10,y+1,5,4,Shade,White);
            }
            a.Box(5,y-1,70,1,Dark);
        }
        a.Frame(34,1,12,13,Ink,Deep);
        a.Frame(30,12,20,5,Ink,Coral);
        a.Box(32,1,16,2,Stone);
        Roof(a,1,51,78,21,true);
        return a;
    }

    static Canvas LibraryCourt(bool night)
    {
        var a=new Canvas(9,7);
        a.Frame(5,0,134,46,Shade,Stone);
        for(int i=0;i<7;i++) a.Box(25+i*3,2+i*4,94-i*6,2,Cream);
        Colonnade(a,7,31,130,2,night);
        Roof(a,3,65,138,22);
        Colonnade(a,45,27,54,3,night);
        Roof(a,40,73,64,26);
        Roof(a,37,54,70,14);
        Gable(a,72,75,29,true);
        for(int i=-2;i<=2;i++) Arch(a,72+i*10,31,18,night);
        for(int side=0;side<2;side++)
        {
            int x=side==0?1:105;
            Colonnade(a,x+3,6,32,2,night);
            Roof(a,x,40,38,19);
            Gable(a,x+19,40,12);
            a.Frame(x+2,2,34,5,Shade,White);
            int u=side==0?40:96;
            a.Frame(u,9,8,17,Shade,0x498259);
            a.Box(u+1,12,4,12,0x86B85B);
            for(int i=0;i<3;i++) a.Box(u+3,12+i*4,2,2,0xED6C50);
        }
        for(int i=0;i<4;i++) a.Box(56+i*2,20+2*i,32-i*4,1,Shade);
        a.Oval(72,12,10,4,Shade);
        a.Oval(72,13,9,4,White);
        a.Oval(72,13,7,3,0x52BECD);
        a.Box(71,13,3,6,White);
        return a;
    }

    static Canvas Rotunda(bool night)
    {
        var a=new Canvas(7,6);
        a.Oval(56,26,54,24,Ink);
        a.Oval(56,27,53,24,Stone);
        a.Oval(56,29,49,22,Shade);
        a.Box(6,26,101,25,Ink);
        for(int x=-49;x<=49;x++)
        {
            int bottom=29-Mathf.RoundToInt(20*Mathf.Sqrt(1-x*x/2500f));
            a.Box(56+x,bottom,1,51-bottom,Cream);
            a.Box(56+x,bottom+3,1,18,Deep);
            a.Dot(56+x,bottom+1,Shade);
        }
        for(int i=-7;i<=7;i++)
        {
            float t=i*.207f;
            int x=56+Mathf.RoundToInt(49*Mathf.Sin(t)),y=29-Mathf.RoundToInt(20*Mathf.Cos(t));
            if(Math.Abs(i)<6) Arch(a,x,y+3,17,night);
            a.Box(x-1,y,3,23,Stone);
            a.Box(x-1,y+1,1,22,White);
            a.Box(x-2,y+1,5,2,White);
        }
        void Tier(int y,int rx,int ry)
        {
            a.Oval(56,y-4,rx,ry,Ink);
            a.Oval(56,y-3,rx-1,ry-1,White);
            a.Oval(56,y,rx,ry,Ink);
            a.Oval(56,y,rx-1,ry-1,Dark);
            for(int j=0;j<=10;j++)
                a.Oval(56,y+j,rx-2-j*2,ry-2-j, j%3==0?Light:Red);
            for(int i=0;i<20;i++)
            {
                float angle=i*Mathf.PI/10;
                int x=56+Mathf.RoundToInt((rx-2)*Mathf.Sin(angle));
                int v=y+Mathf.RoundToInt((ry-2)*Mathf.Cos(angle));
                a.Line(x,v,56,y+12,Dark);
                a.Line(x+1,v+1,57,y+13,Light);
            }
        }
        Tier(49,54,23);
        a.Oval(56,63,32,14,Ink);
        a.Oval(56,64,31,14,White);
        a.Oval(56,65,29,13,Deep);
        for(int x=-24;x<=24;x+=6)
            a.Box(55+x,52+x*x/100,3,9,night?Gold:Cream);
        Tier(72,35,16);
        a.Oval(56,83,12,5,Ink);
        a.Oval(56,84,11,4,Light);
        a.Oval(56,86,7,3,Dark);
        a.Box(55,87,3,7,Ink);
        a.Oval(56,92,2,2,Gold);
        Awning(a,56,16,30);
        return a;
    }

    static Canvas B1(bool night)
    {
        var a=new Canvas(6,5);
        for(int i=0;i<3;i++)
        {
            int x=i==0?16:i==1?2:62,y=i==0?17:2,w=i==0?64:32;
            a.Frame(x,y,w,59,Ink,0xC6CACC);
            for(int j=0;j<3;j++)
            {
                a.Box(x+2,y+5+16*j,w-4,10,Deep);
                for(int k=4;k<w-4;k+=6)
                    a.Box(x+k,y+6+16*j,4,8,night && (k+j)%4!=0?Gold:Teal);
                a.Box(x+1,y+15+16*j,w-2,3,Cream);
            }
            a.Frame(x,y+51,w,8,Ink,White);
            a.Box(x+3,y+54,w-6,3,0x74999E);
        }
        Awning(a,48,17,27);
        return a;
    }
}
