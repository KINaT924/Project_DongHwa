# Archived poses only. Keep the retired memory sheet outside the demo's Resources.
# Run from Tools with Windows PowerShell. No gameplay character art is modified.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class CottageArtist {
    static Bitmap atlas = new Bitmap(12*96,192,PixelFormat.Format32bppArgb);
    static Dictionary<char,Color> colors = new Dictionary<char,Color>();
    static int cell, row;
    static void P(int x,int y,char c) {
        if(c=='.') return;
        if(x<0 || x>=96 || y<0 || y>=96) throw new Exception("Outside cell");
        atlas.SetPixel(cell*96+x,row+y,colors[c]);
    }
    static void Stamp(int x,int y,params string[] rows) {
        for(int j=0;j<rows.Length;j++)
            for(int i=0;i<rows[j].Length;i++) P(i+x,j+y,rows[j][i]);
    }
    static int R(double x) { return (int)Math.Round(x); }
    static void Line(int x,int y,int x2,int y2,int r,char c) {
        int n=Math.Max(1,Math.Max(Math.Abs(x-x2),Math.Abs(y-y2)));
        for(int i=0;i<=n;i++){
            int u=x+R((x2-x)*i/(double)n),v=y+R((y2-y)*i/(double)n);
            for(int a=-r;a<=r;a++) for(int b=-r;b<=r;b++)
                if(a*a+b*b<=r*r+1) P(u+a,v+b,c);
        }
    }
    // Silver bangs, a small ruby clasp, dark red silk and a cream petticoat.
    static void Head(int x,int y) {
        Stamp(x-11,y,
            "..........kkkkk.........",
            "........kkrrhhbkk.......",
            "......kkrhhrrrbrbkk.....",
            ".....krhhrrrbbrrrbbk....",
            "....khhrbbdddbbrrrrbk...",
            "...khrbdkkkkkddbbrrbbk..",
            "..khrbkkiiaaakkdbbrrbbk.",
            "..krbkiawwwaaikkdbbrrbk.",
            ".krdkawwwaswaakkddbrrbk.",
            ".kbkawwwasawawakkdbrrbk.",
            "kdkawaasiasawaaskdbrbbk.",
            "kkswasifsiiawawskdbbbdk.",
            ".kasisffifisawsikdbbdk..",
            ".kiskkkfffsiaaaskdbbdk..",
            ".kisgtffffsiawasikddk...",
            "..ksftffpfssawasikkk....",
            "..ksffhfffsiiawwakdk....",
            "..kspfffppissiawaabk....",
            "..kiikppkskisaiiisak....",
            ".ksaskkddrkisaidbsik....",
            ".kiskkrhggrkisakrbsk....",
            "..kkkbbgYgbbksikbdk.....",
            ".....kkbdbbkkkikkk......");
    }

    static void Leg(int x,int y,int xf,int yf) {
        Line(x,y,xf,yf-2,2,'k');Line(x,y,xf,yf-2,1,'u');
        Line(xf,yf-7,xf,yf-1,2,'k'); Line(xf,yf-6,xf,yf-1,1,'o');
        int toe=xf+(row==0?-3:3);
        Line(toe,yf,xf,yf,1,'k');Line(toe,yf-1,xf,yf-1,0,'c');
        Line(xf-1,yf-6,xf+1,yf-6,0,'g');P(xf-1,yf-5,'o');
    }
    static void Dress(int x,int y,int wind) {
        for(int j=0;j<23;j++){
            int w=j<10 ? 5-j/5 : 4+(j-10)/2;
            int cx=x+(j>10?(j-10)*wind/14:0);
            for(int i=-w;i<=w;i++){
                int v=j==22 || Math.Abs(i)==w ? 0 : j>=20 ? 1 : 2;
                char ink=v==0?'k':v==1?(i%4==0?'s':'a'):i<0?'u':'n';
                if(j>11 && v==2 && (i+j/4)%4==0) ink='z';
                if(j==9 && v==2) ink='o';
                P(cx+i,y+j-Math.Abs(i)/4,ink);
            }
        }
        Line(x-4,y+8,x+3,y+8,0,'c');P(x-2,y+8,'Y');
        for(int i=2;i<8;i+=2)P(x-2,y+i,'g');
    }
    static void Cape(int x,int y,int wind) {
        for(int u=0;u<23;u++){
            int i=x+u, k=y+u/4+R(1.7*Math.Sin(u*.33+cell*.7))-u*wind/12;
            int w=3+u/3;
            for(int j=0;j<=w;j++){
                int yy=k+j;
                char c=j==0 || j==w || u==22?'k':j<3?'r':j<w/2?'b':'d';
                if(j==1 && u<16)c='h';
                if(u+j<30 || j<3)P(i,yy,c);
            }
        }
        // Long separated locks with reflected lavender shadows.
        for(int m=1;m>=0;m--) {
            int end=19-m*3;
            for(int layer=0;layer<2;layer++)for(int u=0;u<end;u++) {
                int a=x+5+u,b=y-3+m*4+u/4+R(Math.Sin((u-cell)*.34+m)*1.7)-u*wind/14;
                int w=u<9?2:u<end-3?1:0;
                if(layer==0) Line(a,b,a,b,w+1,'i');
                else {
                    for(int j=-w;j<=w;j++)P(a,b+j,j==w?'s':'a');
                    if(u<end-5 && (u<7 || u>9))P(a,b-w,'w');
                }
            }
        }
    }
    static void Arm(int x,int y,int hx,int hy,int bend) {
        int ex=(x+hx)/2+bend, ey=(y+hy)/2+3;
        Line(x,y,ex,ey,2,'k');Line(ex,ey,hx,hy,2,'k');
        Line(x,y,ex,ey,1,'o');Line(x-1,y,ex-1,ey,0,'c');
        Line(ex,ey,hx,hy,1,'n'); Line(ex-1,ey,ex+1,ey,0,'g');
        Line(hx,hy,hx,hy,1,'f');
    }
    static void Sword(int x,int y,double a) {
        double dx=Math.Cos(a),dy=Math.Sin(a);
        for(int i=-6;i<33;i++){
            int w=i<4?1:i==4?6:Math.Min(3,(32-i)/3);
            int jx=x+R(i*dx),jy=y+R(i*dy);
            Line(jx+R(w*dy),jy-R(w*dx),jx-R(w*dy),jy+R(w*dx),1,'k');
        }
        for(int i=-6;i<33;i++){
            int w=i<3?0:i<=4?6:Math.Min(3,(32-i)/3);
            for(int j=-w;j<=w;j++){
                char c=i==-6?'g':i<3?'o':i<=4?'g':j==-w?'w':j<0?'a':j==0?'i':j==w?'s':'u';
                P(x+R(i*dx-j*dy),y+R(i*dy+j*dx),c);
                if(i>=5 && i<30)P(x+R((i+.5)*dx-j*dy),y+R((i+.5)*dy+j*dx),c);
            }
        }
        Line(x+R(4*dx),y+R(4*dy),x+R(4*dx),y+R(4*dy),1,'r');
        P(x+R(4*dx),y+R(4*dy),'Y');
    }

    // Trembling guard, brace, recoil, hanging feet, then the fall.
    static int[,] poses={
        {0,1,-10,-17,209,1,0},{1,2,-10,-16,202,0,1},{-1,1,-11,-18,214,1,1},
        {1,3,-10,-15,191,1,2},{0,2,-11,-20,227,3,3},{-1,1,-12,-19,217,2,3},
        {3,2,-14,-10,169,4,3},{2,-1,-11,-7,155,3,0},{1,0,-14,-10,181,4,1}
    };
    static void Grandmother(){
        // Keep the painted bed and pillow visible behind her head.
        Stamp(35,28,
            "..........kiikk...........",
            "........kiiaaaikk.........",
            ".......kiswwaasiik........",
            "......kaawaaawsaask.......",
            ".....kiiaawswwassik.......",
            "....kisawaasaaswwask......",
            "....kawawsiissiawask......",
            "...kisawiffffffiwaask.....",
            "...kaawifppffppfiwsik.....",
            "...kswaiffffffffiwak......",
            "...kswiipkkffkkpfiak......",
            "....ksifpffffffpfik.......",
            "....kippfffppfffppk.......",
            ".....kippffhhffpik........",
            "......kkipffffpik.........",
            ".....kkkkppppppkkk........",
            "...kkiiaakffffkaaiikk.....",
            "..kiisawwaaikkaawwasik....",
            ".kisawwaawsYsswaaaaassk...",
            ".ksaaaaaawsgsswaaaassik...",
            ".kiiaasassswasssaaassiik..",
            "ksaaawsassswassiiiaaasik..",
            "kiswwaksikkikikppkawwasik.",
            "kiiaakipffffppfffpkasaaik.",
            ".kiakppffpppppfffpkisikk..",
            "..kkpppppaaasspppppkk.....",
            "...kkkkkksssssskkkkk......");
        for(int i=-19;i<=19;i++){
            int y=54+Math.Abs(i)/5;
            int end=60-i*i/100;
            for(int j=y;j<=end;j++) {
                int d=(Math.Abs(i)+j)%11;
                char shade=d==0 || (66+j-Math.Abs(i))%11==0?'o':d<4?'c':'p';
                if(j==y+1)shade='p';
                if(j==y || j==y+3)shade='c';
                P(48+i,j,shade);
            }
        }
    }
    static void Spear(){
        Line(29,48,79,48,2,'k');
        Line(29,48,79,48,1,'o');
        Line(30,47,77,47,0,'c');
        for(int i=0;i<4;i++)Line(63+i*2,47,64+i*2,49,0,'g');
        for(int i=0;i<22;i++){
            int w=i<6?2+i/2:(22-i)/3;
            for(int j=-w;j<=w;j++)P(70+i,48+j,Math.Abs(j)==w?'k':j<0?'w':j>0?'i':'g');
        }
        Line(68,50,59,56,1,'b');Line(66,51,56,54,0,'r');
    }

    // Reach down for the hilt on the floor. Straighten before bringing the blade up.
    static int[,] lift={
        {54,69,0,0},{56,72,2,2},{58,74,4,3},{60,76,6,4},
        {61,77,7,5},{61,77,7,5},{61,77,7,5},{61,77,7,5},
        {61,73,6,4},{62,67,4,3},{62,63,2,1},{60,60,0,0}
    };
    static void Pull(Bitmap baseWalk,Bitmap hoodWalk) {
        int hx=lift[cell,0],hy=lift[cell,1],lean=lift[cell,3],bend=lift[cell,2];
        double a=(cell<=7?7:cell==8?9:cell==9?13:cell==10?3:-19)*Math.PI/180;
        int shoulder=48+lean;
        Leg(46,71,44,82);Leg(50,71,51,83);
        Dress(48,56+bend/3,0);
        Line(48,62,shoulder,59+bend,4,'n');
        for(int y=33;y<=69;y++)for(int x=19;x<75;x++) {
            bool red=cell>=7 || (cell==6 && y>50) || (cell==5 && y>60);
            int sx=38+R((x-shoulder)*(red?1:1.3333));
            int sy=68+R((y-84-bend)*(red?1:1.3333));
            if(sx<0 || sx>=76 || sy<0 || sy>67)continue;
            if(y>60+bend && sx>=30)continue;
            Color c=(red?hoodWalk:baseWalk).GetPixel(912+sx,sy);
            if(c.A>128) atlas.SetPixel(cell*96+x,row+y,c);
        }
        Arm(shoulder+4,61+bend,hx-4,hy-1,1);
        if(cell>=4)Sword(hx,hy,a);
        Arm(shoulder-1,60+bend,hx,hy,1);
    }
    public static void Bake(string path) {
        foreach(var item in "k221827 d48132b b821a30 rb52138 hef4950 gdd974c Yffdf88 fffdec2 pce886e o623541 c995547 n272138 u48405a z655776 i6f6786 sa698b5 ad6d5e8 wfff4ed t438690".Split(' '))
            colors.Add(item[0],ColorTranslator.FromHtml("#"+item.Substring(1)));
        for(cell=0;cell<poses.GetLength(0);cell++){
            int x=48+poses[cell,0],y=37+poses[cell,1],wind=poses[cell,5],step=poses[cell,6];
            int hx=48+poses[cell,2],hy=84+poses[cell,3];
            double a=poses[cell,4]*Math.PI/180;
            Leg(50,71,52+step,82); Leg(46,72,44-step,83);
            Cape(x,y+18,wind);
            Dress(x,y+17,wind);
            Arm(x-4,y+21,hx-R(5*Math.Cos(a)),hy-R(5*Math.Sin(a)),-1);
            Head(x,y);
            if(cell<=5) Sword(hx,hy,a);
            Arm(x+1,y+22,cell>=6?x+13:hx,hy,1);
            // Lifted brows and a single tear at this scale.
            P(x-7,y+14,'k');P(x-6,y+13,'k');P(x-6,y+16,'w');
        }
        cell=9; Grandmother();
        cell=10; Spear();
        cell=11; Sword(48,48,0);
        row=96;
        string dir=System.IO.Path.GetDirectoryName(path);
        using(var normal=new Bitmap(dir+"/HeroStride.png"))
        using(var hood=new Bitmap(dir+"/HoodStride.png"))
            for(cell=0;cell<12;cell++) Pull(normal,hood);
        atlas.Save(path,ImageFormat.Png);
        atlas.Dispose();
    }
}
'@
$root=(Resolve-Path "$PSScriptRoot/../Assets/_Project/Art/RedHood").Path
[CottageArtist]::Bake((Join-Path $root 'CottageMemory.png'))
