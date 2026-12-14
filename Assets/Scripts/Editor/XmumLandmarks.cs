using System;
using UnityEngine;

internal static partial class XmumPixelArchitect
{
    static Canvas CafeTerrace(bool night)
    {
        var a=new Canvas(8,5);
        // Fan of steps descending from the wooded north-west bank.
        for(int i=0;i<6;i++)
        {
            a.Oval(62,34,61-i*6,34-i*3,Shade);
            a.Oval(63,33,60-i*6,33-i*3,White);
            a.Oval(64,32,59-i*6,32-i*3,Ochre);
        }
        a.Oval(78,21,49,21,Ink);
        a.Oval(78,22,48,20,Umber);
        a.Oval(78,25,48,20,Cream);
        a.Oval(78,25,46,18,0xE5BA81);
        // The shell is ivory. Only its south-facing half is glazed.
        a.Oval(64,36,34,17,Ink);
        a.Oval(64,38,33,17,Stone);
        for(int x=-33;x<=33;x++)
        {
            float q=Mathf.Sqrt(1-x*x/1089f);
            int bottom=36-(int)(12*q),top=36+(int)(41*q);
            a.Box(64+x,bottom,1,top-bottom+1,Ink);
            a.Box(64+x,bottom+1,1,Math.Max(0,top-bottom-2),
                x< -18?Ochre:x< -6?Stone:White);
        }
        for(int i=-3;i<=3;i++)
            for(int y=36;y<76;y++)
            {
                float t=(y-36)/40f;
                int x=64+Mathf.RoundToInt(i*10*Mathf.Sqrt(1-t*t));
                a.Dot(x,y,Shade); a.Dot(x+1,y,White);
            }
        a.Oval(72,38,24,16,Umber);
        a.Oval(72,37,22,15,Deep);
        for(int i=-3;i<=3;i++)
        {
            int h=15-i*i;
            a.Box(69+6*i,29,5,h+7,night && i%2==0?Gold:Glass);
            a.Box(71+6*i,29,2,h+7,night?White:0x87C0C0);
            a.Box(74+6*i,27,1,h+9,Ochre);
        }
        a.Box(51,42,43,1,Stone);
        a.Frame(64,25,15,15,White,Deep);
        foreach(var p in new[]{new Vector2Int(54,14),new Vector2Int(92,15),new Vector2Int(112,26)})
        {
            a.Oval(p.x,p.y,7,3,Shade);
            a.Box(p.x-1,p.y,3,9,Ink);
            a.Oval(p.x,p.y+8,8,4,Umber);
            a.Oval(p.x,p.y+9,8,4,White);
            a.Box(p.x,p.y+10,2,3,TileSun);
            a.Box(p.x-9,p.y-1,4,4,Dark);
            a.Box(p.x+6,p.y+1,4,4,Dark);
        }
        return a;
    }

    static Canvas Pavilion()
    {
        var a=new Canvas(3,3);
        a.Oval(24,6,22,6,Shade);
        a.Oval(24,7,21,5,Stone);
        for(int i=0;i<4;i++)
        {
            int x=7+i*11;
            a.Box(x-1,6,4,21,Ink);
            a.Box(x,6,2,21,Red);
            a.Box(x-1,6,4,2,Gold);
        }
        Face(a,Dark,Ink,1,28,11,28,24,42,36,28,46,28,35,22,13,22);
        Face(a,Red,Umber,10,26,24,41,36,26,26,24);
        a.Line(24,41,16,24,Light);
        a.Line(24,41,32,24,Light);
        a.Box(23,41,3,6,Ink);
        a.Dot(24,45,Gold);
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
        Face(a,TileShade,Ink,0,32,11,35,23,43,56,43,68,35,79,32,69,29,10,29);
        Face(a,Clay,Umber,10,32,23,42,56,42,69,32);
        a.Line(20,43,59,43,White);
        a.Line(7,31,72,31,White);
        for(int x=19;x<64;x+=5) a.Line(x,33,x+(40-x)/4,41,TileSun);
        a.Frame(24,20,32,11,Ink,Deep);
        string[] letters={"10101/01010/00100/01010/10101","10001/11011/10101/10001/10001",
            "10001/10001/10001/10001/01110","10001/11011/10101/10001/10001"};
        for(int i=0;i<4;i++)
            for(int n=0;n<letters[i].Length;n++)
                if(letters[i][n]=='1') a.Dot(27+i*7+n%6,27-n/6,Gold);
        return a;
    }

    static void Canopy(Canvas a,int x,int y,int r,int variant)
    {
        int[] dark={0x45643A,0x486837,0x3F6146,0x638035};
        int[] mid={0x678A42,0x73933D,0x527F48,0x86A541};
        int[] sun={0x96B34A,0xAAC04F,0x88AC4F,0xB1C653};
        a.Oval(x,y,r,r-1,0x354D36);
        a.Oval(x,y+1,r-1,r-2,dark[variant]);
        a.Oval(x-1,y+3,r-3,r-3,mid[variant]);
        if(r>8)
        {
            // Stagger the leaf clusters around each crown so the hillside
            // reads as woodland even when the map is zoomed out.
            int k=r/2;
            for(int j=0;j<5;j++)
            {
                float t=(j+.19f*variant)*1.256637f;
                int u=x+Mathf.RoundToInt(Mathf.Cos(t)*(k+1));
                int v=y+Mathf.RoundToInt(Mathf.Sin(t)*k);
                a.Oval(u,v,k+1,k+1,dark[variant]);
                a.Oval(u-1,v+1,k,k-1,j==3?dark[variant]:mid[variant]);
                if(j<3)
                {
                    a.Oval(u-2,v+3,k/2,Math.Max(1,k/3),sun[variant]);
                    a.Box(u+1,v+1,2,2,sun[variant]);
                }
            }
        }
        else a.Oval(x-r/3,y+r/2,r/3,Math.Max(1,r/4),sun[variant]);
        a.Box(x+2,y+3,2,2,sun[variant]);
    }

    // Irregular wooded hillside on the west edge, thinning to a ring
    // around the paths to the pavilion and the conference centre.
    static Canvas Woodland()
    {
        var a=new Canvas(21,46);
        var random=new System.Random(305);
        for(int y=15;y<a.h-10;y+=16)
        for(int x=14;x<a.w-12;x+=14)
        {
            float u=x/16f,v=y/16f;
            float edge=v>24?14.5f:v>21?17.6f:v>18?9: v>12?3.5f:6;
            bool pocket=(u-16)*(u-16)+3*(v-16)*(v-16)<12;
            if(u>edge+1.2f*Mathf.Sin(v*.87f) && !pocket) continue;
            int i=x+random.Next(-6,7),j=y+random.Next(-9,10);
            int r=random.Next(13,21);
            Canopy(a,i,j,r,random.Next(3));
            Canopy(a,i+r/2,j-4,random.Next(8,14),random.Next(4));
            Canopy(a,i-r/2,j-5,random.Next(7,11),random.Next(3));
        }
        FillGrassEdges(a);
        return a;
    }

    static Canvas Shrub()
    {
        var a=new Canvas(1,1);
        a.Oval(8,4,7,3,0x849549);
        Canopy(a,6,7,6,1);
        Canopy(a,11,6,5,3);
        return a;
    }

    static Canvas Sports()
    {
        var a=new Canvas(12,19);
        // Two rows of two courts above the north-south oval.
        for(int i=0;i<4;i++)
        {
            int x=10+(i%2)*92,y=211+i/2*48;
            a.Frame(x,y,79,44,0x42655A,0x719D78);
            int c=i<2?0x397F9A:0x548C7C;
            a.Frame(x+6,y+4,67,36,Cream,c);
            if(i<2)
            {
                a.Frame(x+6,y+8,67,28,Cream,c);
                a.Frame(x+15,y+8,49,28,Cream,c);
                a.Box(x+15,y+22,49,1,Cream);
                a.Box(x+38,y+2,3,40,Deep);
                a.Box(x+39,y+3,1,38,White);
            }
            else
            {
                a.Oval(x+39,y+22,6,6,Cream);
                a.Oval(x+39,y+22,5,5,c);
                a.Box(x+39,y+4,1,36,White);
                foreach(int side in new[]{-1,1})
                {
                    int v=x+39+side*25;
                    a.Oval(v,y+22,13,14,Cream);
                    a.Oval(v,y+22,12,13,c);
                    a.Frame(v-7,y+16,15,13,White,0x34788F);
                    a.Box(v+2*side,y+19,2,7,White);
                    a.Oval(v,y+22,2,2,Light);
                }
            }
        }
        // A slight lean matches the stadium axis and the east grandstand.
        for(int y=0;y<205;y++)
        for(int x=0;x<192;x++)
        {
            int u=x-(y-102)/10-80,v=y-102;
            float d=new Vector2(u,Mathf.Max(0,Mathf.Abs(v)-36)).magnitude;
            if(d<=66)
            {
                int c=d>65?Ink:d<45?0x729B4A:d<46 || d>64?White:
                    ((int)d-46)%4==3?0xFFB07B:0xC35640;
                if(Math.Abs(u)<=38 && Math.Abs(v)<=66)
                {
                    c=(v+66)/13%2==0?0x6DAD50:0x5FA14B;
                    int dv=66-Math.Abs(v),du=Math.Abs(u);
                    if(du==38 || dv==0 || v==0 || Mathf.Abs(new Vector2(u,v).magnitude-12)<.65f ||
                        (du==22 && dv<20 || du<=22 && dv==20) ||
                        (du==10 && dv<8 || du<=10 && dv==8) ||
                        (dv>=20 && Mathf.Abs(new Vector2(u,dv-16).magnitude-9)<.6f)) c=White;
                }
                if(Math.Abs(u)<=8 && Math.Abs(v)>66 && Math.Abs(v)<=71) c=White;
                a.Dot(x,y,c);
            }
            if(Math.Abs(v)<66 && u>=71 && u<93)
                a.Dot(x,y,u==71 || u==92?Ink:u<80?u%3==0?Shade:Stone:u<89?White:Ochre);
        }
        return a;
    }
}
