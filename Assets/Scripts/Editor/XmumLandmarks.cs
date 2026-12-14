using System;
using UnityEngine;

internal static partial class XmumPixelArchitect
{
    static Canvas Dome(bool night)
    {
        var a=new Canvas(4,4);
        a.Oval(32,16,31,14,Ink);
        a.Oval(32,17,30,13,Shade);
        for(int i=0;i<5;i++) a.Oval(32,19+i*2,29-i,12-i,i%2==0?Cream:Shade);
        a.Oval(32,28,28,12,Deep);
        for(int x=-28;x<=28;x++)
        {
            float k=Mathf.Sqrt(1-x*x/784f);
            int y=27-(int)(11*k), top=27+(int)(31*k);
            for(int j=y;j<=top;j++)
            {
                int b=(x+j*2+256)%17;
                a.Dot(32+x,j,j==top || j==y?Ink:j<y+3?Teal:
                    b==3 || b==4 ? 0xAAF4ED : j>44 ? 0x81DFDF :
                    night?0x35ABB9:0x479EB6);
            }
        }
        for(int rib=-4;rib<=4;rib++)
        {
            float f=rib/4f;
            int start=28-Mathf.RoundToInt(11*Mathf.Sqrt(1-f*f));
            for(int y=start;y<59;y++)
            {
                float t=(y-start)/(59f-start);
                int x=32+Mathf.RoundToInt(28*f*Mathf.Sqrt(1-t*t));
                a.Box(x-1,y,2,1,Deep);
                a.Dot(x,y,Gold);
            }
        }
        a.Oval(32,58,6,2,Ink);
        a.Oval(32,59,5,1,Gold);
        a.Frame(22,10,21,10,Ink,night?Gold:Teal);
        a.Box(32,10,1,9,White);
        a.Box(20,19,25,2,White);
        return a;
    }

    static Canvas Pavilion()
    {
        var a=new Canvas(2,2);
        a.Oval(16,4,14,4,Ink);
        a.Oval(16,5,13,4,Stone);
        for(int i=0;i<4;i++)
        {
            int x=5+i*7;
            a.Box(x-1,5,3,12,Ink);
            a.Box(x,5,1,12,Red);
            a.Box(x-1,5,3,2,Gold);
        }
        a.Box(5,9,22,2,Red);
        Roof(a,0,14,32,11);
        a.Line(3,19,15,26,Light);
        a.Line(28,19,16,26,Dark);
        a.Box(15,26,2,5,Ink);
        a.Dot(16,30,Gold);
        return a;
    }

    static Canvas Duck()
    {
        var a=new Canvas(2,2);
        a.Oval(16,4,14,4,0x528E62);
        a.Oval(16,5,11,3,0x75AD54);
        for(int d=1;d>=0;d--)
        {
            int c=d==1?Ink:0xFFBF18;
            a.Oval(15,12,12+d,7+d,c);
            a.Oval(21,21,8+d,8+d,c);
            for(int i=0;i<=6;i++) a.Box(1+i,18-i,2+i,1+d,c);
        }
        a.Oval(15,13,11,6,0xFFE02D);
        a.Oval(21,22,7,7,0xFFE02D);
        a.Oval(24,23,2,2,Ink);
        a.Dot(25,24,White);
        a.Box(17,27,5,1,White);
        a.Oval(28,19,4,2,Ink);
        a.Oval(28,19,3,1,Light);
        a.Oval(12,12,6,3,0xE99317);
        a.Oval(12,13,6,3,Gold);
        a.Box(9,14,5,1,White);
        return a;
    }

    static Canvas Palm()
    {
        var a=new Canvas(1,2);
        a.Oval(8,2,7,2,0x538C57);
        for(int y=2;y<23;y++)
        {
            int x=6+y/10;
            a.Box(x-1,y,4,1,Ink);
            a.Box(x,y,2,1,y%4==0?Shade:0xC28B54);
            a.Dot(x,y,y%4==0?0x9F674E:Stone);
        }
        for(int k=0;k<3;k++)
        for(int side=-1;side<=1;side+=2)
        {
            int n=k==0?6:k==1?8:5;
            for(int j=0;j<n;j++)
            {
                int y=23+(k==0?3*j-j*j/3:k==1?j-j*j/4:-j*j/2);
                int x=(side==1?8:7)+side*j;
                a.Box(x,y-2,1,5,Ink);
                a.Box(x,y-1,1,3,k==2?0x287453:0x379256);
                if(j%3!=0) a.Dot(x,y-2,0x19514A);
                a.Dot(x,y+1,k==2?0x64B85B:0xA7D650);
            }
        }
        a.Box(6,20,2,2,Shade);
        a.Box(9,21,2,2,0xA45E37);
        return a;
    }

    static Canvas RainTree()
    {
        var a=new Canvas(2,2);
        a.Oval(15,3,13,3,0x568F52);
        for(int i=-1;i<=1;i++)
        for(int j=-2;j<=2;j++)
        {
            a.Line(15+j,3,15+j,11,Math.Abs(j)==2?Ink:0x97523B);
            a.Line(15+j,11,15+j+i*8,18,Math.Abs(j)==2?Ink:Shade);
        }
        int[] X={9,22,7,24,15},Y={17,17,21,22,25};
        for(int k=0;k<X.Length;k++)
        {
            int x=X[k],y=Y[k],r=k==4?9:7;
            a.Oval(x,y,r,6,Ink);
            a.Oval(x,y,r-1,5,0x286450);
            a.Oval(x-1,y+2,r-2,4,k<2?0x438B52:0x5BA947);
            a.Box(x-4,y+3,4,2,0x92CB4B);
            a.Dot(x+3,y+1,0xB9DD63);
        }
        return a;
    }

    static Canvas Gate()
    {
        var a=new Canvas(5,3);
        for(int side=0;side<2;side++)
        {
            int x=6+side*56;
            a.Frame(x,0,12,31,Ink,Stone);
            a.Box(x+2,2,3,25,White);
            a.Frame(x-3,0,18,6,Ink,Shade);
            a.Frame(x-2,25,16,5,Ink,Cream);
        }
        a.Frame(12,21,56,10,Ink,Cream);
        Roof(a,0,29,80,13);
        a.Frame(24,20,32,11,Ink,Deep);
        string[] letters={"10101/01010/00100/01010/10101","10001/11011/10101/10001/10001",
            "10001/10001/10001/10001/01110","10001/11011/10101/10001/10001"};
        for(int i=0;i<4;i++)
            for(int n=0;n<letters[i].Length;n++)
                if(letters[i][n]=='1') a.Dot(27+i*7+n%6,27-n/6,Gold);
        return a;
    }

    static Canvas Sports()
    {
        var a=new Canvas(13,10);
        // Two tennis and two basketball courts, each with its own boundary.
        for(int i=0;i<4;i++)
        {
            int x=i*52,y=103;
            a.Frame(x,y,51,56,Ink,0x378873);
            int c=i<2?0x398EC0:0x3CAF99;
            a.Frame(x+6,y+5,39,46,Cream,c);
            if(i<2)
            {
                a.Frame(x+11,y+5,29,46,Cream,c);
                a.Frame(x+11,y+12,29,32,Cream,c);
                a.Box(x+25,y+12,1,32,Cream);
                a.Box(x+3,y+27,45,3,Deep);
                a.Box(x+4,y+29,43,1,White);
                for(int n=4;n<46;n+=3) a.Dot(x+n,y+27,Stone);
            }
            else
            {
                a.Oval(x+25,y+28,6,6,Cream);
                a.Oval(x+25,y+28,5,5,c);
                a.Box(x+6,y+28,39,1,White);
                for(int j=-1;j<=1;j+=2)
                {
                    int v=y+28+j*17;
                    a.Oval(x+25,v,14,13,Cream);
                    a.Oval(x+25,v,13,12,c);
                    a.Frame(x+19,v-6,13,12,White,0x3674AC);
                    a.Box(x+22,v+2*j,7,2,White);
                    a.Oval(x+25,v,2,2,Light);
                }
            }
        }
        // Capsule distance produces uninterrupted curved lane markings.
        for(int y=0;y<100;y++)
        for(int x=0;x<208;x++)
        {
            float d=new Vector2(Mathf.Max(0,Mathf.Abs(x-103.5f)-53),y-49.5f).magnitude;
            if(d>49) continue;
            a.Dot(x,y,d>48?Ink:d<32?0x489457:d<33 || d>47?White:
                ((int)d-33)%4==3?0xFFB597:0xCA3942);
        }
        a.Frame(38,19,132,62,White,0x4EA859);
        for(int j=0;j<10;j+=2) a.Box(39+13*j,20,13,60,0x67BD57);
        for(int i=0;i<360;i++)
        {
            float angle=Mathf.Deg2Rad*i;
            a.Dot(104+Mathf.RoundToInt(11*Mathf.Cos(angle)),50+Mathf.RoundToInt(11*Mathf.Sin(angle)),White);
        }
        a.Box(103,20,1,60,White);
        for(int side=0;side<=1;side++)
        {
            int x=side==0?38:169,dir=side==0?1:-1;
            a.Frame(x-(side==0?5:0),42,6,16,White,Deep);
            for(int n=0;n<2;n++)
            {
                int d=n==0?8:21,h=n==0?11:20;
                a.Line(x,50-h,x+dir*d,50-h,White);
                a.Line(x,50+h,x+dir*d,50+h,White);
                a.Box(x+dir*d,50-h,1,2*h,White);
            }
            for(int dy=-7;dy<=7;dy++)
                a.Dot(x+dir*(21+Mathf.RoundToInt(Mathf.Sqrt(49-dy*dy))),50+dy,White);
            a.Dot(x+dir*15,50,White);
        }
        a.Box(144,2,2,15,White);
        return a;
    }
}
