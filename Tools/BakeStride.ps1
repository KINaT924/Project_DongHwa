# Legacy 76px preview generator only. Live movement now uses the supplied Pixel152 sprites directly.
# 8 views x 12 steps + idle + boot. Extra hero rows: wounded walk, fall, restored rise, door push.
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.Drawing;
using static System.Math;
namespace DongHwa.Tools.Stride
{

public class WalkRig
{
    const int Cell=76;
<<<<<<< HEAD
=======
    static Bitmap[] idle=new Bitmap[8];
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
    static Bitmap sheet;
    static int ox,oy;
    static Color C(int n) => Color.FromArgb(255,n>>16,(n>>8)&255,n&255);
    static Color outline=C(0x251f21);
    static int R(double v)=>(int)Round(v);
    static void Dot(double x,double y,Color c){
        int i=38+R(x),j=68+R(y);
        if(i<1 || i>=Cell-1 || j<1 || j>=Cell-1) throw new InvalidOperationException($"Clipped cell at {ox/Cell},{oy/Cell}  ({i},{j})");
        if(c.A>80)sheet.SetPixel(ox+i,oy+j,c);
    }
    static void Brush(double x,double y,double radius,Color c){
        // Quantize the centre once. Rounding each point on a half-pixel track drops odd columns.
        x=Round(x); y=Round(y);
        int n=(int)Ceiling(radius);
        for(int j=-n;j<=n;j++)for(int i=-n;i<=n;i++)
            if(i*i+j*j<=radius*radius) Dot(x+i,y+j,c);
    }
    static void Line(double x,double y,double a,double b,double radius,Color c){
        x=Round(x); y=Round(y); a=Round(a); b=Round(b);
        int n=Max(1,(int)Ceiling(Max(Abs(a-x),Abs(b-y))));
        for(int i=0;i<=n;i++)Brush(x+(a-x)*i/n,y+(b-y)*i/n,radius,c);
    }
<<<<<<< Updated upstream
    static void Scarf(double x,double y,double dx,double dy,double time,bool red) {
        for(int tail=0;tail<2;tail++){
            double width=red?2.6:2.1;
            double len=(red?17:23)-tail*5;
            for(int layer=0;layer<2;layer++)for(int i=0;i<=len;i++){
                double u=i/len;
                // Slipstream behind each shoulder, with a small crosswind from the right.
                double px=x-u*len*dx-u*(3+(red?5:10)*Abs(dy))+tail*4*u*Abs(dy);
                double py=y+u*(3+tail*5-dy*8)+u*Sin(u*5-time+tail)*1.9;
                double w=width*(1-.44*u);
                if(layer==0) Brush(px,py,w+1,red?C(0x50182c):C(0x17323d));
                else {
                    Brush(px,py,w,red?C(0xad2436):C(0x366771));
                    Dot(px,py-w+1,red?C(0xf0594a):C(0x90c2b7));
                    if(i==len-3) Dot(px,py,C(0xffe7aa));
                }
            }
        }
    }
    static void Head(int yaw,double x,double neck,bool red) {
        double dx=Cos(yaw*PI/16),dy=-Sin(yaw*PI/16);
        int view=(yaw+2)/4%8;
        Bitmap hair=idle[view];
        double turn=dx-Cos(view*PI/4);
        if(!red){
            for(int j=3;j<29;j++)for(int i=9;i<=53;i++){
                Color c=hair.GetPixel(i,j);
                if(dy>.94 && j>=12 && i>25 && i<42 && c.R>133)c=outline;
                if(j>=22 && (c.G>c.R+9 || Abs(i-32)>11)) continue;
                Dot(x+i-32+Round(turn*3),neck+j-28,c);
            }
            if(dy>.94){
                string[] eyes={
                    "...ktkkttktk...",".kttkfktktktk..",".ktkkfftfffktk.",
                    "ktkkpffkfffpktk","ktkfkbbffbbfktk","ktkffkbffbkffkk",
                    ".kkffbwffwbffkk",".kkppffffffppkk","..kpffffffffpk.",
                    "...kpffppffpk..","....kpffffpk...",".....kkkkkk...."};
                StampFace(x-7+Round(dx*3),neck-14,1,eyes);
            }
            return;
        }
        // Tailored cowl with different front opening, side trim, back folds and central seam.
        double centre=x+Round(dx);
        int[] profile={2,4,6,7,8,9,9,10,10,10,10,10,10,10,9,9,9,8,7,6};
        for(int j=0;j<profile.Length;j++){
            int w=profile[j];
            for(int i=-w;i<=w;i++){
                double s=(double)i/w;
                double z=dx*s+dy*Sqrt(Max(0,1-s*s));
                double seam=Abs(i+dx*(4+j*.27));
                int dye=s<-.7?0xe44842:s<-.25?0xc12a38:s>.54?0x74152d:0x9f1a31;
                if(Abs(i)==w || j==0 || j==19)dye=0x351627;
                else if(j<3 || i==1-w)dye=0xf25646;
                else if(dy<0 && seam<1)dye=seam<.55?0x681530:0xe33a42;
                else if(j>13 && j+Abs(i)*.51>17)dye=0x6c142b;
                if(dy<-.55 && j>9 && Abs(i)<w-1){
                    int fold=j+(int)Round(Abs(i+dx*5)*.48);
                    if(fold==15 || fold==18)dye=0x72102c;
                    if(fold==16)dye=0xba2735;
                }
                double rim=5+Max(0,(.79-z)*7)+Abs(i-dx*6)*.32;
                bool open=dy>-.65 && z>-.17 && j>=rim;
                Color c=Dye(dye);
                if(open){
                    // Only the matching, direction-specific face below should show through the rim.
                    c=(j+i)%5==0 ? C(0x3d2935):C(0x241c28);
                    if(Abs(dx)>.9 && Abs(i)>8 && j>12)continue;
                }else if(dy>-.65 && z>-.18 && j>=rim-1.3)c=C(0xff9755);
                Dot(centre+i,neck-20+j,c);
            }
        }
        if(dy>-.5){
            // Stagger the bangs and the visible eye along the rim of the hood.
            double side=dx<0?-1:1;
            if(Abs(dx)>.48){
                string[] profileFace={
                    "....kkk..","...kttck.","..ktkfck.",".ktkfpfk.","ktkfffck.",
                    "ktkfkbkk.","kkkfwbfk.","..kffppfk","..kpffkk.","...kppk..","....kk..."};
                StampFace(centre+side,neck-13,side,profileFace);
            }else{
                string[] frontFace={
                    "..kttkcttk..",".ktktkkkctk.",".ktkffffktk.","ktkpkffkpttk",
                    "ktkfbffbfktk","ktkfwffwfktk",".kkpffffpkk.","..kpfppfpk..",
                    "...kpffpk...","....kkkk...."};
                StampFace(centre-5+Round(dx*5),neck-12,1,frontFace);
            }
        }
    }
    static void StampFace(double x,double y,double side,string[] rows){
        for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){
            char p=rows[j][i];
            if(p=='.')continue;
            Dot(x+side*i,y+j,p=='k'?outline:p=='t'?C(0x42313b):p=='c'?C(0x705456):
                p=='b'?C(0x70372a):p=='p'?C(0xe5a07e):p=='w'?C(0xffedc8):C(0xffdab3));
        }
    }
    static Color Dye(int rgb)=>C(rgb);
    static void Pose(int yaw,int frame,bool red){
        double a=PI*yaw/16, dx=Cos(a),dy=-Sin(a);
        double t=frame*PI/6;
=======
<<<<<<< HEAD
    static void Pose(int yaw,int frame,bool red,bool injured,double push=0){
        double a=PI*yaw/4,dx=Cos(a),dy=-Sin(a);
        double t=frame*PI/6;
        bool idle=frame==12;
        double wave=idle?0:Cos(t);
        double lift=idle?0:Round(Sin(t)*Sin(t)*1.4);
        int x=R(dx*1.5)+(injured?-1:0)+R(2*push);
        int belt=-25-R(lift)+(injured?2:0);
        int neck=belt-13+(injured?2:0)+R(2*push);
        int near=dx<-.01?1:-1;
        void Arm(int side) {
            if(injured && side>0){
                double reach=Min(1,push/.4);
                double sx=x+6,sy=neck+6;
                double ex=sx+3+reach*3,ey=sy+6-reach*7;
                double hx=x+2+(10-x)*reach,hy=sy+11-reach*(sy+40);
                for(int pass=0;pass<3;pass++){
                    double w=pass==0?3.9:pass==1?2.9:1.85;
                    var hue=pass==0?outline:pass==1?C(0xc0a48e):C(0xffe9cd);
                    Line(sx,sy,ex,ey,w,hue);
                    Line(ex,ey,hx,hy,w-.48,hue);
                    Brush(hx,hy,pass==0?2.8:1.85,pass==0?outline:C(0xffd9bc));
                }
                return;
            }
            double swing=-side*wave*(red?1.5:4)*dx;
            Costume.SleeveAt((i,j,c)=>Dot(x+i,neck+j,c),yaw,red,side,swing,injured);
        }
        void Tails()=>Costume.Scarf((i,j,c)=>Dot(x+i,neck+j,c),yaw,red,t,idle?0:1,0,injured);
        if(dy>-.33)Tails();
        if(Abs(dx)>.95 || injured)Arm(-near);
        Costume.Paint((i,j,c)=>Dot(i,belt+j,c),yaw,red,x,neck-belt,wave*1.45,0);
        if(Abs(dx)<.95 && !injured)Arm(-near);
        Arm(near);
        if(dy<=-.33)Tails();
        if(red){
            double hx=x+near*(Abs(dx)>.95?5:9)-near*wave*1.5*dx, hy=neck+17;
            double bx=dx*24,by=10+dy*5;
            if(yaw==3 || yaw==1){bx=Sign(dx)*26;by=6;}
            else if(yaw==5 || yaw==7){bx=Sign(dx)*25;by=13;}
            else if(Abs(bx)<8){bx=dy<0?26:-16;by=dy<0?12:17;}
            double length=Sqrt(bx*bx+by*by);
            // Taper the steel to a point, with a blue fuller and a single bright edge.
            double ax=bx/length,ay=by/length;
            Line(hx-ax*5,hy-ay*5,hx+ax*4,hy+ay*4,2,outline);
            Line(hx-ax*5,hy-ay*5,hx+ax*4,hy+ay*4,1,C(0x93583c));
            Brush(hx-ax*5,hy-ay*5,1.3,C(0xe9af68));
            Costume.Steel((i,j,c)=>Dot(R(hx)+i,R(hy)+j,c),ax,ay,length);
            double gx=hx+ax*3,gy=hy+ay*3;
            Line(gx-ay*5,gy+ax*5,gx+ay*5,gy-ax*5,1.65,outline);
            Line(gx-ay*5,gy+ax*5,gx+ay*5,gy-ax*5,.85,C(0xe7ae64));
            Brush(gx,gy,1.45,C(0xb52a3b));
            Dot(gx,gy-1,C(0xffe8af));
            Brush(hx,hy,1.8,C(0xffd4ad));
        }
        Portrait.Paint((i,j,c)=>Dot(x+i,neck+j,c),yaw,red);
        Costume.Collar((i,j,c)=>Dot(x+i,neck+j,c),red,yaw);
    }
    // Keep the knees planted as the good arm catches the fall. Reverse on waking.
    static void Fall(int frame,bool healed){
        double t=frame/13.0;
        double bend=Min(1,t*1.65),reach=Max(0,(t-.26)/.74);
        int belt=R((healed?-25:-23)+(healed?14:12)*bend);
        int neck=R(belt-(healed?13:11)*(1-reach));
        int x=R((healed?0:-1)+14*reach*reach);
        for(int side=-1;side<=1;side+=2){
            double knee=side*4-5*reach,foot=knee-8*reach;
            Line(knee,belt,foot,-5,2.5,outline);
            Line(knee,belt,foot,-5,1.6,C(0xffcba5));
            if(reach<.37){
                Costume.Boot((i,j,c)=>{if(j>=-11)Dot(R(foot)+i,j,c);},2,false);
            } else {
                Line(knee,-5,foot,-2,3.1,outline);
                Line(knee,-5,foot,-2,2.1,C(0x644534));
                Line(knee,-6,foot,-3,1,C(0x976948));
                Dot(foot+1,-4,C(0xedc38b));
            }
        }
        if(frame==0){Pose(2,12,false,!healed);return;}
        // The upper body falls to the right of the tucked legs. Keep the skirt's
        // hem visible to the left and brace the right palm against the floor.
        int hem=R(-6*reach);
        Costume.Paint((u,v,c)=>Dot(hem+u,belt+v,c),2,false,x-hem,neck-belt,-2*reach,0,bend*.69);
        for(int side=-1;side<=1;side+=2){
            int sleeve=side<0 && !healed?0x81273b:0xffe9cd;
            int shadow=side<0 && !healed?0x53162d:0xb89d8a;
            double sx=x+side*6,sy=neck+5;
            double ex=x+side*9,ey=Min(-4,sy+6);
            double hx=side>0?x+6+10*reach:x-8-5*reach,hy=Min(-2,sy+11);
            for(int pass=0;pass<3;pass++){
                double w=pass==0?3.8:pass==1?2.85:1.75;
                Color c=pass==0?outline:C(pass==1?shadow:sleeve);
                Line(sx,sy,ex,ey,w,c);
                Line(ex,ey,hx,hy,w-.5,c);
                Brush(hx,hy,pass==0?2.7:1.9,pass==0?outline:C(0xffd7b7));
            }
        }
        // On the way down and on rising the tail stays on the same shoulder.
        double flow=healed?1:2*Min(1,t*1.5)-1;
        Costume.Scarf((i,j,c)=>Dot(x+R(i*flow),neck+j,c),7,false,1+t*3,.58,reach*6);
        Portrait.Paint((i,j,c)=>Dot(x+R(6*reach)+i,neck+j+R(8*reach),c),reach>.42?1:2,false);
        if(reach<.55) Costume.Collar((i,j,c)=>Dot(x+i,neck+j,c),false,2);
    }
    static void Boot(int yaw,bool red){
        Costume.Boot((i,j,c)=>Dot(i,j,c),yaw,red);
    }
    public static void Bake(string root,bool red){
        int rows=red?8:12;
        sheet=new Bitmap(14*Cell,rows*Cell);
        for(int row=0;row<rows;row++)for(int frame=0;frame<14;frame++){
            bool injured=row==8;
            int yaw=injured?2:row;
            ox=frame*Cell;oy=row*Cell;
            if(row==9 || row==10){ Fall(frame,row==10); continue; }
            if(row==11){ Pose(2,12,false,true,frame/13.0); continue; }
            if(frame==13) Boot(yaw,red); else Pose(yaw,frame,red,injured);
        }
        sheet.Save(root+"/Resources/"+(red?"HoodStride":"HeroStride")+".png",System.Drawing.Imaging.ImageFormat.Png);
        // Full single sprites let Unity's scene preview show the idle artwork, including boots.
        void Preview(int row,int yaw,string name){
            using var tile=new Bitmap(Cell,Cell);
            using(var g=Graphics.FromImage(tile)){
                for(int sign=-1;sign<=1;sign+=2){
                    int dx=sign*(yaw==2?4:3),dy=yaw==2?0:-sign;
                    g.DrawImage(sheet,new Rectangle(dx,dy,Cell,Cell),new Rectangle(Cell*13,Cell*yaw,Cell,Cell),GraphicsUnit.Pixel);
                }
                g.DrawImage(sheet,new Rectangle(0,0,Cell,Cell),new Rectangle(Cell*12,Cell*row,Cell,Cell),GraphicsUnit.Pixel);
            }
            tile.Save(root+"/Art/Characters/ScarfHeroine/"+name+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
        if(red)Preview(7,7,"RedHoodPose");
        else {
            Preview(8,2,"HeroineWounded");
            Preview(2,2,"HeroineAtTable");
            Preview(7,7,"HeroinePose");
        }
        sheet.Dispose();
    }
}
'@
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition ($source + [IO.File]::ReadAllText("$PSScriptRoot/Costume.cs") + [IO.File]::ReadAllText("$PSScriptRoot/Portrait.cs") + "`n}")
=======
    static void Scarf(double x,double y,double dx,double dy,double time,bool red) {
        for(int tail=0;tail<2;tail++){
            double width=red?2.6:2.1;
            double len=(red?17:23)-tail*5;
            for(int layer=0;layer<2;layer++)for(int i=0;i<=len;i++){
                double u=i/len;
                // Slipstream behind each shoulder, with a small crosswind from the right.
                double px=x-u*len*dx-u*(3+(red?5:10)*Abs(dy))+tail*4*u*Abs(dy);
                double py=y+u*(3+tail*5-dy*8)+u*Sin(u*5-time+tail)*1.9;
                double w=width*(1-.44*u);
                if(layer==0) Brush(px,py,w+1,red?C(0x50182c):C(0x17323d));
                else {
                    Brush(px,py,w,red?C(0xad2436):C(0x366771));
                    Dot(px,py-w+1,red?C(0xf0594a):C(0x90c2b7));
                    if(i==len-3) Dot(px,py,C(0xffe7aa));
                }
            }
        }
    }
    static void Head(int yaw,double x,double neck,bool red) {
        double dx=Cos(yaw*PI/16),dy=-Sin(yaw*PI/16);
        int view=(yaw+2)/4%8;
        Bitmap hair=idle[view];
        double turn=dx-Cos(view*PI/4);
        if(!red){
            for(int j=3;j<29;j++)for(int i=9;i<=53;i++){
                Color c=hair.GetPixel(i,j);
                if(dy>.94 && j>=12 && i>25 && i<42 && c.R>133)c=outline;
                if(j>=22 && (c.G>c.R+9 || Abs(i-32)>11)) continue;
                Dot(x+i-32+Round(turn*3),neck+j-28,c);
            }
            if(dy>.94){
                string[] eyes={
                    "...ktkkttktk...",".kttkfktktktk..",".ktkkfftfffktk.",
                    "ktkkpffkfffpktk","ktkfkbbffbbfktk","ktkffkbffbkffkk",
                    ".kkffbwffwbffkk",".kkppffffffppkk","..kpffffffffpk.",
                    "...kpffppffpk..","....kpffffpk...",".....kkkkkk...."};
                StampFace(x-7+Round(dx*3),neck-14,1,eyes);
            }
            return;
        }
        // Tailored cowl with different front opening, side trim, back folds and central seam.
        double centre=x+Round(dx);
        int[] profile={2,4,6,7,8,9,9,10,10,10,10,10,10,10,9,9,9,8,7,6};
        for(int j=0;j<profile.Length;j++){
            int w=profile[j];
            for(int i=-w;i<=w;i++){
                double s=(double)i/w;
                double z=dx*s+dy*Sqrt(Max(0,1-s*s));
                double seam=Abs(i+dx*(4+j*.27));
                int dye=s<-.7?0xe44842:s<-.25?0xc12a38:s>.54?0x74152d:0x9f1a31;
                if(Abs(i)==w || j==0 || j==19)dye=0x351627;
                else if(j<3 || i==1-w)dye=0xf25646;
                else if(dy<0 && seam<1)dye=seam<.55?0x681530:0xe33a42;
                else if(j>13 && j+Abs(i)*.51>17)dye=0x6c142b;
                if(dy<-.55 && j>9 && Abs(i)<w-1){
                    int fold=j+(int)Round(Abs(i+dx*5)*.48);
                    if(fold==15 || fold==18)dye=0x72102c;
                    if(fold==16)dye=0xba2735;
                }
                double rim=5+Max(0,(.79-z)*7)+Abs(i-dx*6)*.32;
                bool open=dy>-.65 && z>-.17 && j>=rim;
                Color c=Dye(dye);
                if(open){
                    // Only the matching, direction-specific face below should show through the rim.
                    c=(j+i)%5==0 ? C(0x3d2935):C(0x241c28);
                    if(Abs(dx)>.9 && Abs(i)>8 && j>12)continue;
                }else if(dy>-.65 && z>-.18 && j>=rim-1.3)c=C(0xff9755);
                Dot(centre+i,neck-20+j,c);
            }
        }
        if(dy>-.5){
            // Stagger the bangs and the visible eye along the rim of the hood.
            double side=dx<0?-1:1;
            if(Abs(dx)>.48){
                string[] profileFace={
                    "....kkk..","...kttck.","..ktkfck.",".ktkfpfk.","ktkfffck.",
                    "ktkfkbkk.","kkkfwbfk.","..kffppfk","..kpffkk.","...kppk..","....kk..."};
                StampFace(centre+side,neck-13,side,profileFace);
            }else{
                string[] frontFace={
                    "..kttkcttk..",".ktktkkkctk.",".ktkffffktk.","ktkpkffkpttk",
                    "ktkfbffbfktk","ktkfwffwfktk",".kkpffffpkk.","..kpfppfpk..",
                    "...kpffpk...","....kkkk...."};
                StampFace(centre-5+Round(dx*5),neck-12,1,frontFace);
            }
        }
    }
    static void StampFace(double x,double y,double side,string[] rows){
        for(int j=0;j<rows.Length;j++)for(int i=0;i<rows[j].Length;i++){
            char p=rows[j][i];
            if(p=='.')continue;
            Dot(x+side*i,y+j,p=='k'?outline:p=='t'?C(0x42313b):p=='c'?C(0x705456):
                p=='b'?C(0x70372a):p=='p'?C(0xe5a07e):p=='w'?C(0xffedc8):C(0xffdab3));
        }
    }
    static Color Dye(int rgb)=>C(rgb);
    static void Pose(int yaw,int frame,bool red){
        double a=PI*yaw/16, dx=Cos(a),dy=-Sin(a);
        double t=frame*PI/6;
>>>>>>> Stashed changes
        bool idlePose=frame==12;
        double wave=idlePose?0:Cos(t);
        double lift=idlePose?0:Round(Abs(Sin(t))*(red?1.3:1.9));
        double x=Round(dx*1.25+wave*dy*.68);
        double belt=(red?-17:-22)-lift;
        double neck=belt-(red?8:12);
        double width=red?6.4:7.2;
        int near=dx>=0?1:-1;
        void Arm(int side) {
            double depth=side*dx;
            double sx=x+side*(-dy*width+dx*1.15);
            double sy=neck+1.5+depth*1.6;
            double swing=side*wave*(red?2.8:4.6);
            double hx=sx+dx*(swing+.4)-side*dy*1.1;
            double hy=sy+(red?8.5:11)+dy*swing*.58-Abs(wave);
            double ex=(hx+sx)*.5-dx*1.55,ey=(sy+hy)*.5+1;
            for(int pass=0;pass<2;pass++){
                double w=pass==0?2.24:1.3;
                Line(sx,sy,ex,ey,w,pass==0?outline:red?C(0xaf2838):C(0xf7c99f));
                Line(ex,ey,hx,hy,w-.22,pass==0?outline:red?C(0x60314a):C(0xdda57f));
                Brush(hx,hy+1,w,pass==0?outline:C(0xffdabb));
            }
            Line(ex-1,ey-1,ex+1,ey-1,.55,red?C(0xe9af6d):C(0xffe3bc));
            if(!red || side!=1)return;
            // The right hand keeps the hilt. The blade projects past the hip in the rear view.
            double bx=dx*19-dy*(dy<0?16:12),by=9+dy*4;
            if(Abs(bx)<8)by+=8-Abs(bx);
            double length=Max(1,Sqrt(bx*bx+by*by));
            Line(hx,hy,hx+bx,hy+by,2.5,outline);
            Line(hx,hy,hx+bx,hy+by,1.5,C(0x736c86));
            Line(hx,hy-1,hx+bx,hy+by-1,.95,C(0xffedcc));
            Line(hx-by*4/length,hy+bx*4/length,hx+by*4/length,hy-bx*4/length,1,C(0xc28244));
            Brush(hx,hy,1.1,C(0xffd4ad));
        }
        if(dy>-.33) Scarf(x,neck,dx,dy,t,red);
        if(Abs(dx)>.48)Arm(-near);
        Costume.Paint((u,v,col)=>Dot(u,belt+v,col),yaw,red,x,neck-belt,wave*1.1,0);
        if(dy<=-.33) Scarf(x,neck,dx,dy,t,red);
        if(Abs(dx)<=.48)Arm(-near);
        Arm(near);
        Head(yaw,x,neck,red);
        double w=red?5:6;
        Line(x-w,neck,x,neck+2,1.3,red?C(0x74152e):braid);
        Line(x,neck+2,x+w,neck,1.4,red?C(0xb3283b):C(0x47717b));
        if(dy>-.45) Dot(x+dx*3,neck+2,C(0xffdc83));
    }
    static void Boot(int yaw,bool red){
        double a=yaw*PI/16;
        double x=Cos(a),y=-Sin(a);
        // Heel and sole are visible from the rear.
        Line(0,-15,0,-2,2.6,outline);
        Line(0,-15,0,-7,1.55,red?C(0x6b4141):C(0xffcba5));
        Line(0,-6,0,-2,1.65,C(0x784c39));
        Line(0,-1,3*x,-1+y,1.65,outline);
        Line(0,-2,3*x,-2+y,1,C(0x966046));
        Line(-1,-5,1,-5,.5,C(0xc49062));
        if(y<-.4)Line(-1,-1,1,-1,.5,C(0x432d36));
        else Dot(x,-5,C(0xffcf9d));
    }
    public static void Bake(string root,bool red){
        string[] names={"E","NE","N","NW","W","SW","S","SE"};
        for(int i=0;i<8;i++)idle[i]=new Bitmap(root+"/Art/Tutorial/Gameplay/Hero/Walk/Walk_"+names[i]+"_08.png");
        sheet=new Bitmap(14*Cell,32*Cell);
        for(int yaw=0;yaw<32;yaw++)for(int frame=0;frame<14;frame++){
            ox=frame*Cell;oy=yaw*Cell;
            if(frame==13)Boot(yaw,red);else Pose(yaw,frame,red);
        }
        sheet.Save(root+"/Resources/"+(red?"HoodStride":"HeroStride")+".png",System.Drawing.Imaging.ImageFormat.Png);
        sheet.Dispose();foreach(var tex in idle)tex.Dispose();
    }
}
'@
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition ($source + [IO.File]::ReadAllText("$PSScriptRoot/Costume.cs"))
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
$root=(Resolve-Path "$PSScriptRoot/../Assets/_Project").Path
[DongHwa.Tools.Stride.WalkRig]::Bake($root,$false)
[DongHwa.Tools.Stride.WalkRig]::Bake($root,$true)
