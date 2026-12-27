using System;
using UnityEngine;
using static System.Math;

namespace DongHwa.Zone
{
    // Original 320 × 180 plates. Coordinates start in the top left. The
    // scenery is printed once; the moving ink is stamped at 24 fps.
    sealed partial class KingWoodcut
    {
        public const int W=320,H=180;
        const int Black=0x0e0914,Ink=0x1b0e1d,Wine=0x4d1124,Blood=0xb41936,
            Red=0xf23841,Coral=0xff7750,Rust=0x85402f,Brass=0xca773b,
            Gold=0xffbb55,Bone=0xffe4a5;
        readonly int[] bed=new int[W*H],print=new int[W*H],detail=new int[W*H];
        readonly int[] nodes=new int[96];
        public readonly Color32[] Pixels=new Color32[W*H];
        int[] canvas;
        bool crown,flashes;

        static int R(double v)=>(int)Round(v);
        static double Ease(double a,double b,double t)
        {
            double f=Max(0,Min(1,(t-a)/(b-a)));
            return f*f*(3-2*f);
        }
        static int Noise(int x,int y)
        {
            int h=unchecked(x*82990131+y*5103077);
            return (unchecked((h^(h>>13))*79939)>>13)&255;
        }
        void Dot(int x,int y,int c)
        {
            if ((uint)x<W && (uint)y<H) canvas[x+y*W]=c;
        }
        void Span(int x,int end,int y,int c)
        {
            if ((uint)y>=H) return;
            for(int i=Max(0,x);i<=Min(W-1,end);i++) canvas[i+y*W]=c;
        }
        void Line(int x,int y,int a,int b,int color)
        {
            int dx=Abs(a-x),dy=-Abs(b-y),sx=Sign(a-x),sy=Sign(b-y);
            int d=dx+dy;
            while(true)
            {
                Dot(x,y,color);
                if (x==a && y==b) return;
                int e=2*d;
                if (e>=dy) { d+=dy;x+=sx; }
                if (e<=dx) { d+=dx;y+=sy; }
            }
        }
        void Shape(int color,params int[] path)
        {
            int top=H,bottom=0;
            for(int i=1;i<path.Length;i+=2)
            {
                top=Min(top,path[i]);
                bottom=Max(bottom,path[i]);
            }
            for(int y=top;y<bottom;y++)
            {
                int n=0;
                for(int i=0,j=path.Length-2;i<path.Length;j=i,i+=2)
                {
                    int a=path[i+1],b=path[j+1];
                    if ((y<a)==(y<b)) continue;
                    nodes[n++]=path[i]+(y-a)*(path[j]-path[i])/(b-a);
                }
                Array.Sort(nodes,0,n);
                for(int i=0;i<n;i+=2) Span(nodes[i],nodes[i+1],y,color);
            }
        }
        void Jewel(int x,int y,int w,int h,int color)
        {
            for(int j=-h;j<=h;j++)
            {
                int half=w*(h-Abs(j))/h;
                Span(x-half,x+half,y+j,color);
            }
        }
        void Glint(int x,int y,int size)
        {
            if (size<1) return;
            int light=flashes ? Bone : Gold;
            Line(x-size,y,x+size,y,light);
            Line(x,y-size-1,x,y+size+1,light);
            if (size>3) Jewel(x,y,2,2,light);
        }
        public void Prepare(int phase,bool bright)
        {
            flashes=bright;
            crown=phase==3;
            canvas=bed;
            Sky();
            if (!crown) Throne();
            Array.Clear(detail,0,detail.Length);
            canvas=detail;
            if (crown) Diadem();
            else Wolf();
        }

        void Sky()
        {
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int dx=x-160,dy=y-71;
                double r=Sqrt(dx*dx+dy*dy);
                int grain=Noise(x/3,y/2);
                double f=r+grain*.016;
                int c=f>133 ? Black : f>100 ? Ink : f>82 ? 0x291022 :
                    f>69 ? 0x431023 : f>61 ? 0x66132a : 0x86172b;
                if (r<57)
                {
                    if (crown) c=r<53 ? 0x220e22 : r<55 ? Wine : Blood;
                    else
                    {
                        double heat=y+Noise(x/9,y/4)*.05+grain*.012;
                        c=r>55.7 ? 0xff8457 : r>54 ? 0xff483f :
                            heat<54 ? 0xff6248 : heat<82 ? 0xf83d38 : heat<102 ? 0xe12535 : Blood;
                        if (grain<21 && (y+x/4)%4==0) c=heat>78 ? Blood : Red;
                    }
                }
                if (r>57 && grain<22 && (x+y)%3==0) c=Ink;
                if (r>63 && y<100 && Noise(x,y)>253) c=Rust;
                Dot(x,y,c);
            }
            for(int i=0;i<34;i++)
            {
                int y=35+Noise(i,17)%70;
                int x=Noise(i,21)%118;
                int to=Min(x+13+Noise(i,13)%37,140);
                if (i%2==0) { x=W-1-x;to=W-1-to; }
                Line(x,y,to,y,i%3==0 ? Wine : 0x351023);
                if (i%4==0) Line(x,y+1,(x+to)/2,y+1,0x491224);
            }
            for (int layer=0;layer<2;layer++)
            for (int x=0;x<W;x+=3)
            {
                int high=104-Abs(x-160)/5+layer*12-Noise(x,layer+9)%21;
                int c=layer==0 ? 0x381123 : Ink;
                for(int y=high;y<132;y++)
                {
                    int w=Min(8,(y-high)/4);
                    int tooth=(y-high)%6;
                    Span(x-w*tooth/6,x+w*tooth/6,y,c);
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                int X(int u)=>160+side*u;
                for(int i=0;i<5;i++)
                {
                    int h=40+i*7,x=116+i*10;
                    int mid=X(x);
                    for(int y=0;y<128;y++)
                    {
                        int start=mid+side*R((h-y)*.22);
                        int w=1+y/18;
                        Span(start-w,start+w,y,Black);
                        if ((y+3*i)%23!=0) continue;
                        int dir=(y/23%2==0 ? side : -side);
                        Line(start,y,start+dir*16,y-10,Black);
                        Line(start+dir*16,y-10,start+dir*23,y-26,Black);
                        Line(start+dir*15,y-10,start+dir*27,y-13,Black);
                    }
                }
                for(int i=0;i<4;i++)
                {
                    int x=X(76+i*8),top=45+i*8+(i%2)*5;
                    Shape(Black,x,top,x-5,top+23,x-3,top+26,x-6,127,x+7,127,x+3,top+26,x+5,top+23);
                    Line(x,top,x-side*4,top+21,Wine);
                    Line(x-side*3,top+24,x-side*3,119,0x411325);
                    Jewel(x,top+22,2,4,Blood);
                    Dot(x,top+20,Coral);
                }
            }
            for(int y=119;y<H;y++) Span(0,W-1,y,Black);
        }

        void Threads(double t)
        {
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<6;i++)
            {
                int x0=160+side*166;
                int start=22+(i*19+side*6)%100;
                int end=160+side*(47+i);
                int height=94+(i%3)*8;
                double stretch=Ease(.04+i*.04,.48+i*.042,t);
                int last=start;
                for(int j=1;j<=118*stretch;j++)
                {
                    double u=j/118.0;
                    int v=R(start+(height-start)*u+Sin(PI*u)*(27-16*stretch+4*Sin(13*t+i)));
                    int x=R(x0+(end-x0)*u);
                    int ink=i%3==0 ? Red : i%3==1 ? Blood : Wine;
                    Line(x+side,last,x,v,ink);
                    if (j%36==13)
                    {
                        Dot(x,v-1,Coral);
                        Line(x,v,x,v+3,ink);
                    }
                    last=v;
                }
            }
        }

        void Frame(double t)
        {
            for(int j=0;j<40;j++)
            {
                int x=Noise(j,6)*W/256;
                int y=R(127-((Noise(j,3)+t*(24+j%5*4))%108));
                if (x>90 && x<230 && y<99) continue;
                Dot(x,y,j%3==0 ? Red : Brass);
                Dot(x-1,y+1,Wine);
            }
            for(int side=-1;side<=1;side+=2)
            {
                int X(int x)=>side==1 ? x : W-1-x;
                for(int y=0;y<H;y++)
                {
                    Dot(X(4),y,Ink);
                    Dot(X(6),y,Rust);
                    if (y%18==0) Jewel(X(6),y,1,2,Gold);
                }
                for(int row=0;row<2;row++)
                {
                    int Y(int y)=>row==0 ? y : H-1-y;
                    if (side==1)
                    {
                        Span(0,W-1,Y(0),Black);
                        Span(4,W-5,Y(4),Ink);
                        Span(6,W-7,Y(6),Rust);
                        Span(105,214,Y(6),Brass);
                        Jewel(160,Y(6),11,3,Rust);
                        Jewel(160,Y(6),6,3,Gold);
                        Jewel(160,Y(6),3,2,Blood);
                    }
                    Line(X(6),Y(30),X(30),Y(6),Brass);
                    Line(X(6),Y(26),X(26),Y(6),Rust);
                    Line(X(12),Y(12),X(39),Y(12),Wine);
                    Line(X(12),Y(12),X(12),Y(39),Wine);
                    Jewel(X(13),Y(13),4,4,Brass);
                    Jewel(X(13),Y(13),3,3,Black);
                    Jewel(X(13),Y(13),1,2,Red);
                    for(int j=0;j<5;j++)
                    {
                        int x=31+j*7;
                        Line(X(x),Y(6),X(x-5),Y(10),j==0 ? Brass : Rust);
                        Line(X(6),Y(x),X(10),Y(x-5),j==0 ? Brass : Rust);
                    }
                }
                Line(X(37),151,X(73),151,Rust);
                Jewel(X(74),151,3,2,Brass);
            }
        }
        public void Render(double t)
        {
            Array.Copy(bed,print,bed.Length);
            canvas=print;
            if (crown) BreakCrown(t);
            else { Howl(t); Threads(t); }
            Frame(t);
            for(int y=0;y<H;y++)
            for(int x=0;x<W;x++)
            {
                int c=print[x+y*W];
                Pixels[x+(H-1-y)*W]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
        }
    }
}
