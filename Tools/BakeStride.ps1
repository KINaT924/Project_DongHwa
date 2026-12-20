# Pose atlas for the two playable forms. Each body row has an independent yaw.
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition @'
using System;
using System.Drawing;
using static System.Math;

public class WalkRig
{
    const int Cell=76;
    static Bitmap[] idle=new Bitmap[8];
    static Bitmap sheet, hood;
    static int ox,oy;
    static Color C(int n) => Color.FromArgb(255,n>>16,(n>>8)&255,n&255);
    static Color outline=C(0x211b25), shadow=C(0x302b40), braid=C(0x264549);
    static int R(double v)=>(int)Round(v);
    static void Dot(double x,double y,Color c){
        int i=38+R(x),j=68+R(y);
        if(c.A>80 && i>=0 && i<Cell && j>=0 && j<Cell)sheet.SetPixel(ox+i,oy+j,c);
    }
    static void Brush(double x,double y,double radius,Color c){
        int n=(int)Ceiling(radius);
        for(int j=-n;j<=n;j++)for(int i=-n;i<=n;i++)
            if(i*i+j*j<=radius*radius) Dot(x+i,y+j,c);
    }
    static void Line(double x,double y,double a,double b,double radius,Color c){
        int n=Max(1,(int)Ceiling(Max(Abs(a-x),Abs(b-y))));
        for(int i=0;i<=n;i++)Brush(x+(a-x)*i/n,y+(b-y)*i/n,radius,c);
    }
    static void Sleeve(double x,double y,double dx,double dy,bool red){
        double h=x+dx, k=y+dy;
        Line(x,y,h,k,3,outline);
        Brush(h,k+2,2,outline);
        Line(x,y,h,k,2.2,red?C(0x782238):C(0xb99880));
        Line(x-1,y,h-1,k-2,1.55,red?C(0xc03638):C(0xffebcd));
        Line(h-1,k-1,h+1,k-1,.5,red?C(0xeeb15b):C(0xfbe4bf));
        Brush(h,k+2,1.15,C(0xffc9a6));
    }
    static void Pose(int yaw,int frame,bool red){
        double a=PI*yaw/16, fx=Cos(a),fy=-Sin(a);
        double t=frame*PI/6;
        double wave=frame==12?0:Cos(t);
        double bounce=frame==12?0:Abs(Sin(t));
        int lift=R(bounce*(red?1.25:2));
        int facing=(yaw+2)/4%8;
        // Rotate the entire shoulder line around the spine. Use one rounded
        // anchor for the hair, collar and shoulders so they never shear apart.
        double x=R(fx*1.25+wave*fy*.62);
        double belt=(red?-17:-22)-lift;
        double neck=belt-(red?8:12);
        // The trailing cloth is in wind space, independent of which side of north the face crosses.
        for(int tail=0;tail<2;tail++){
            double length=(red?19:26)-tail*4+3*fx;
            for(int layer=0;layer<2;layer++)for(int i=0;i<=R(length);i++){
                double u=i/length;
                double py=neck-1+u*(tail*8-2-3*fy)+Sin(u*6.2-t+tail*.8)*u*2.3;
                double px=x-i;
                Color cloth=red?C(0x9e2134):C(0x416971);
                if(layer==0)Brush(px,py,red?3.8:2.8,red?C(0x481628):C(0x18333a));
                else{
                    Brush(px,py,red?3:2.15,cloth);
                    Dot(px,py-2,red?C(0xf24c43):C(0x79a6a1));

                }
            }
            if(!red){
                double u=(length-3)/length;
                double cx=x-length+3;
                double cy=neck-1+u*(tail*8-2-3*fy)+Sin(u*6.2-t+tail*.8)*u*2.3;
                foreach(int k in new[]{-1,1}){
                    Dot(cx+2*k,cy,C(0xffe6c8));Dot(cx,cy+k,C(0xffe6c8));
                }
            }
        }
        // The far and near sleeve swing in opposite directions about the shoulder.
        double front=Abs(fy);
        double half=red?4+front*1.65:1.6+front*5.6;
        double travel=wave*(red?2:4.5);
        void Arm(int side){
            double depth=red?0:-side*fx;
            Sleeve(x+side*half,neck+3+depth,side*(1.2+travel*Abs(fx))-.7*fx,
                (red?7:10)+side*wave*1.5-Abs(wave),red);
        }
        int near=fx>=0?-1:1;
        Arm(-near);
        if(Abs(fx)<.42)Arm(near);
        // Folds and pleats use the original skirt. Anchor the waist above both feet.
        Bitmap skirt=idle[6];
        for(int j=0;j<15;j++){
            int hem=6+Min(j,6);
            for(int i=-hem;i<=hem;i++){
                Color c=skirt.GetPixel(32+i,40+j);
                if(c.A<90 || c.R>145) continue;
                int px=R(i*(red?.77:1)-fx*j*.21+Sin(t-.48)*j*(frame==12?0:.11));
                if(red && j>10)continue;
                Dot(px,belt+j,c);
            }
        }
        double width=red?4.1:3.25+front*1.45;
        Line(x,neck,0,belt,width+1.1,outline);
        Line(x,neck,0,belt,width,shadow);
        Line(x-1,neck+1,-1,belt-1,1.42,C(0x464157));
        if(!red){
            Line(-width,belt-1,width,belt-1,.7,C(0x201f31));
            if(fy>=-.01){
                double seam=R(fx*3);
                for(int j=4;j<=10;j+=3)Dot(seam+x*(1-j/12.0),neck+j,C(0xe1b37e));
            }
        }
        if(Abs(fx)>=.42)Arm(near);
        if(red){
            // Greatsword carried low. The screen projection shortens when pointed north.
            double hx=x+near*half,hy=neck+10;
            double tx=hx+fx*16,ty=hy+8+fy*6;
            Line(hx,hy,tx,ty,2.8,outline);
            Line(hx,hy,tx,ty,1.75,C(0x886058));
            Line(hx,hy-1,tx,ty-1,.7,C(0xe4c193));
            Line(hx-fy*3,hy+fx*3,hx+fy*3,hy-fx*3,1,C(0xc18352));
        }
        // Select a profile and project its features around the centre of the skull.
        // Keep the outlines opaque; no cross-fades between faces.

        double lead=Cos(a)*2;
        if(!red){
            Bitmap hair=idle[facing];
            // Recenter each original view on the collar, not the windblown hair.
            int pivot=facing==0 || facing==7?31:32;
            double turn=fx-Cos(facing*PI/4);
            for(int j=2;j<30;j++)for(int i=11;i<53;i++){
                var color=hair.GetPixel(i,j);
                if(color.A<80 || (j>=24 && Abs(i-32)>10 && color.B>color.R+12))continue;
                Dot(i-pivot+x+R(turn*2),neck+j-28,color);
            }
        }else{
            for(int j=15;j<36;j++)for(int i=23;i<=44;i++){
                var color=hood.GetPixel(i,j);
                if(color.A<80)continue;
                int sx=fx<0?34-i:i-34;
                if(fy<-.38 && j>=19){
                    int band=Abs(sx+(j-19)/4);
                    color=band>8?C(0x401826):band>5?C(0x7b1e2e):C(0xa32235);
                    if((j+sx+22)%11==0)color=C(0xd3383d);
                }
                Dot(sx+x+lead*.47,neck+j-34+fy,color);
            }
        }
        double collar=red?6:5+front*1.6;
        double knot=x+R(fx*2);
        Line(x-collar,neck-1,knot,neck+1,1.6,red?C(0x71192c):braid);
        Line(knot,neck+1,x+collar,neck-1,1.5,red?C(0x9d2736):C(0x47717b));
        Dot(x+fx*3,neck+1,red?C(0xffc97c):C(0x7caaa4));
    }
    static void Boot(int yaw,bool red){
        double a=yaw*PI/16;
        double x=Cos(a),y=-Sin(a);
        Line(0,-15,0,-2,2.6,outline);
        Line(0,-15,0,-7,1.55,red?C(0x6b4141):C(0xffcba5));
        Line(0,-6,0,-2,1.65,C(0x784c39));
        Line(0,-1,3*x,-1+y,1.65,outline);
        Line(0,-2,3*x,-2+y,1,C(0x966046));
        Line(-1,-5,1,-5,.5,C(0xc49062));
        Dot(x,-5,C(0xffcf9d));
    }
    public static void Bake(string root,bool red){
        string[] names={"E","NE","N","NW","W","SW","S","SE"};
        for(int i=0;i<8;i++)idle[i]=new Bitmap(root+"/Art/Tutorial/Gameplay/Hero/Walk/Walk_"+names[i]+"_08.png");
        hood=new Bitmap(root+"/Art/RedHood/Greatsword_SE.png");
        sheet=new Bitmap(14*Cell,32*Cell);
        for(int yaw=0;yaw<32;yaw++)for(int frame=0;frame<14;frame++){
            ox=frame*Cell;oy=yaw*Cell;
            if(frame==13)Boot(yaw,red);else Pose(yaw,frame,red);
        }
        sheet.Save(root+"/Resources/"+(red?"HoodStride":"HeroStride")+".png",System.Drawing.Imaging.ImageFormat.Png);
        sheet.Dispose();hood.Dispose();foreach(var tex in idle)tex.Dispose();
    }
}
'@
$root=(Resolve-Path "$PSScriptRoot/../Assets/_Project").Path
[WalkRig]::Bake($root,$false)
[WalkRig]::Bake($root,$true)
