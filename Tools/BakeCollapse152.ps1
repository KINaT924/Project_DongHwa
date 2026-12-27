# Pixel152: north-facing collapse, then the healed version played in reverse by TrialHall.
# This authoring utility reads the original sheets as-is. Run with PowerShell 7.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = @'
using System;
using System.Drawing;
using System.IO;
using static System.Math;

namespace DongHwa.Tools.Pixel152
{
    public static class Collapse
    {
        const int Cell = 152, Frames = 14;
        static readonly Color Edge = Color.FromArgb(0x25,0x1f,0x21);

        // All joints use the original north idle's coordinates, y down from the top.
        // The feet stand at y=136. The hips lower before the torso pitches over.
        struct Pose
        {
            public double x, y, pitch, skirt, shoe, hair, brace;
            public Pose(double x,double y,double pitch,double skirt,double shoe,double hair,double brace)
            {
                this.x=x; this.y=y; this.pitch=pitch; this.skirt=skirt;
                this.shoe=shoe; this.hair=hair; this.brace=brace;
            }
        }
        static readonly Pose[] Poses = {
            new Pose(76, 82, 0, 0, 0, 0, 0),
            new Pose(76, 83, 0, 0, 0, 0, 0),
            new Pose(75, 86,-1, 0, 0,-1, 1),
            new Pose(74, 90,-2, 0, 0,-2, 3),
            new Pose(73, 93,-3, 0, 0,-2, 5),
            new Pose(73, 98,-2, 1,  0, 0, 12),
            new Pose(73,104, 2, 3,  4, 3, 20),
            new Pose(72,109, 9, 6, 15, 7, 27),
            new Pose(72,112,20,12, 29,15, 22),
            new Pose(71,114,34,19, 55,27,  8),
            new Pose(68,113,49,28, 81,44, -8),
            new Pose(65,111,65,40,102,65,-26),
            new Pose(62,109,80,51,116,83,-46),
            new Pose(61,108,86,57,122,90,-53)
        };
        static int R(double n) => (int)Round(n);
        static double Rad(double a) => a*PI/180;
        static int RGB(Color c) => c.ToArgb() & 0xffffff;
        static bool Teal(Color c) => RGB(c) switch {
            0x203941 or 0x507a7d or 0x789fa1 or 0x355b60 => true,
            _ => false
        };
        static bool Navy(Color c) => RGB(c) switch {
            0x242333 or 0x39384e or 0x49465f or 0x58546e or 0x736e87 => true,
            _ => false
        };
        static bool Red(Color c) => RGB(c) is 0x661931 or 0x8a2036 or 0xb52a3b or 0xd64843;
        static bool Sleeve(Color c) => c.A!=0 && (c.R>130 || Red(c));

        // Source rectangles include only the visible cloth. Reconstruct the seam
        // underneath the sleeves so rotating a shoulder never opens a transparent hole.
        sealed class Parts
        {
            public readonly Color[,] hair=new Color[Cell,Cell], wrap=new Color[Cell,Cell], tail=new Color[Cell,Cell],
                bodice=new Color[Cell,Cell], skirt=new Color[Cell,Cell],
                left=new Color[Cell,Cell], right=new Color[Cell,Cell],
                bootL=new Color[Cell,Cell], bootR=new Color[Cell,Cell];

            static void Arm(Color[,] src,Color[,] dst,int x0,int x1,int y0,int y1,int offset)
            {
                for(int y=y0;y<=y1;y++)
                {
                    int first=x1+1,last=x0-1;
                    for(int x=x0;x<=x1;x++)if(Sleeve(src[x,y+offset]))
                    {
                        first=Min(first,x);
                        last=Max(last,x);
                    }
                    if(first>last)continue;
                    for(int x=first-1;x<=last+1;x++)
                        dst[x,y]=x<first || x>last ? Edge : src[x,y+offset];
                }
            }
            public Parts(Color[,] idle, Color[,] hurt,bool injured)
            {
                for(int y=8;y<=82;y++)for(int x=42;x<=118;x++)
                {
                    var c=idle[x,y];
                    if(c.A==0)continue;
                    if(y<=56 && x<106 && !Teal(c) && (y<54 || x<99))
                        hair[x,y]=c;
                    if(y>=54 && (Teal(c) || x>=99 && y<=78 && c.R>190))
                    {
                        if(x>=85)tail[x,y]=c;
                        if(x<94)wrap[x,y]=c;
                    }
                }
                for(int y=62;y<=84;y++)for(int x=64;x<=87;x++)
                {
                    var c=idle[x,y];
                    bodice[x,y]=(x==64 || x==87 || y==82) ? Edge :
                        Navy(c) || RGB(c)==RGB(Edge) ? c : idle[76,71];
                }
                for(int y=82;y<=114;y++)
                {
                    int l=100,r=50;
                    for(int x=51;x<=100;x++)if(Navy(idle[x,y]))
                    {
                        l=Min(l,x);r=Max(r,x);
                    }
                    if(y<95){l=Min(l,65-(y-82)/2);r=Max(r,86+(y-82)/2);}
                    if(y==114){l=63;r=88;}
                    for(int x=l-2;x<=r+2;x++)
                        skirt[x,y]=(x<l || x>r || y>=114) ? Edge :
                            Navy(idle[x,y]) ? idle[x,y] : idle[77,89];
                }
                Arm(idle,right,83,96,69,93,0);
                if(injured)Arm(hurt,left,54,69,64,92,5);
                else Arm(idle,left,54,69,63,93,0);
                for(int y=115;y<136;y++)for(int x=63;x<89;x++)
                {
                    if(y==115 && (x<65 || x>86 || x>=73 && x<=78))continue;
                    (x<76 ? bootL : bootR)[x,y]=idle[x,y];
                }
            }
        }

        static Color[,] Source(Bitmap sheet,int column)
        {
            var p=new Color[Cell,Cell];
            for(int y=0;y<Cell;y++)for(int x=0;x<Cell;x++)p[x,y]=sheet.GetPixel(column*Cell+x,y);
            return p;
        }
        static Color[,] Frame(Parts src,int n,bool injured)
        {
            var image=new Color[Cell,Cell];
            var p=Poses[n];
            // Inverse sample each articulated part on the integer grid. A right
            // angle at rest makes every pixel of the prone bob a 1:1 copy.
            void Part(Color[,] art,int u,int v,double x,double y,double degrees,double height=1)
            {
                double c=Cos(Rad(degrees)),s=Sin(Rad(degrees));
                for(int j=0;j<Cell;j++)for(int i=0;i<Cell;i++)
                {
                    int sx=u+R((i-x)*c+(j-y)*s);
                    int sy=v+R(((j-y)*c-(i-x)*s)/height);
                    if(sx<0 || sx>=Cell || sy<0 || sy>=Cell)continue;
                    Color ink=art[sx,sy];
                    if(ink.A!=0)image[i,j]=ink;
                }
            }
            double c1=Cos(Rad(p.skirt)),s1=Sin(Rad(p.skirt));
            double pleat=Min(1,(132-p.y-20*s1)/Max(.5,32*c1));
            pleat=Max(.64,pleat);

            for(int foot=-1;foot<=1;foot+=2)
            {
                double tilt=p.shoe+foot*Max(0,n-8)*2;
                double x=p.x+foot*7.5*c1-29*pleat*s1;
                double y=p.y+foot*7.5*s1+(n<5?32:29)*pleat*c1;
                y=Min(y,135-21*Max(0,Cos(Rad(tilt)))-6*Sin(Rad(tilt)));
                Part(foot<0?src.bootL:src.bootR,foot<0?68:83,114,x,y,tilt);
            }
            Part(src.skirt,76,82,p.x,p.y,p.skirt,pleat);

            double c=Cos(Rad(p.pitch)),s=Sin(Rad(p.pitch));
            double X(double u,double v) => p.x+u*c-v*s;
            double Y(double u,double v) => p.y+u*s+v*c;
            Part(src.bodice,76,82,p.x,p.y,p.pitch);
            Part(src.left,64,67,X(-12,-15),Y(-12,-15),p.pitch*.84);
            // The healthy palm catches her weight before the shoulder reaches the floor.
            Part(src.wrap,76,60,X(0,-22),Y(0,-22),p.pitch);
            Part(src.tail,87,62,X(11,-20),Y(11,-20),p.pitch*1.45);
            Part(src.right,85,70,X(9,-12),Y(9,-12),-p.brace);
            Part(src.hair,76,55,X(0,-27),Y(0,-27)+(injured?2:0)*(1-s),p.hair);
            for(int y=1;y<Cell-1;y++)for(int x=1;x<Cell-1;x++)
            {
                int nearby=image[x-1,y].A+image[x+1,y].A+image[x,y-1].A+image[x,y+1].A;
                if(nearby==1020 && image[x,y].A==0)image[x,y]=Edge;
                if(nearby==0)image[x,y]=Color.Empty;
            }
            return image;
        }

        public static void Bake(string root)
        {
            string dir=Path.Combine(root,"Art/Characters/ScarfHeroine8Way/Pixel152");
            using var idle=new Bitmap(Path.Combine(dir,"DH_Heroine_Idle152.png"));
            using var hurt=new Bitmap(Path.Combine(dir,"Walk/DH_Heroine_InjuredIdle152_N.png"));
            using var stagger=new Bitmap(Path.Combine(dir,"Walk/DH_Heroine_InjuredStagger152_N.png"));
            using var sheet=new Bitmap(Cell*Frames,Cell*2);
            var north=Source(idle,2);
            var wound=Source(hurt,0);
            for(int row=0;row<2;row++)
            {
                bool damaged=row==0;
                var parts=new Parts(north,wound,damaged);
                for(int i=0;i<Frames;i++)
                {
                    var pixels=i==0 ? (damaged?wound:north) :
                        damaged && i<=4 ? Source(stagger,i) : Frame(parts,i,damaged);
                    int blood=0;
                    for(int y=0;y<Cell;y++)for(int x=0;x<Cell;x++)
                    {
                        var color=pixels[x,y];
                        if(color.A==0)continue;
                        if(x==0 || y==0 || x==Cell-1 || y==Cell-1)
                            throw new InvalidOperationException($"Atlas border {row}/{i} at {x},{y}");
                        if(Red(color))blood++;
                        sheet.SetPixel(i*Cell+x,row*Cell+y,color);
                    }
                    if((blood>0)!=damaged)throw new InvalidOperationException($"Sleeve {row}/{i}, {blood}");
                }
            }
            sheet.Save(Path.Combine(root,"Art/Characters/Resources/HeroCollapse152.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@
Add-Type -TypeDefinition $source -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus'
[DongHwa.Tools.Pixel152.Collapse]::Bake((Resolve-Path "$PSScriptRoot/../Assets/_Project").Path)
