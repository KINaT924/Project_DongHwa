# Crowned werewolf, derived from the project's former Tools/BakePack.ps1 (619de113).
# PowerShell 7. Rebuild both files together; no history access or input images required.
param([string]$OutputDirectory = "$PSScriptRoot/../Assets/_Project/Art/Enemies/Resources")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using static System.Math;

namespace DongHwa.Tools
{
public static class KingArt
{
    // Coordinates in integer pixels around the stance pivot. Positive Y points down.
    const int Ink=0x130f1e, Ash=0x221c30, Dark=0x302837, Fur=0x43354b,
        Smoke=0x665265, Rim=0x9c7777, Warm=0xd29b85, Bone=0xffdfb3,
        Plate=0x282538, Iron=0x403c53, Edge=0x666278, Steel=0x958799,
        Coal=0x3e2429, Rust=0x7a4034, Brass=0xaf673d, Gold=0xe49a51,
        Sun=0xffdc89, Blood=0x491628, Wine=0x722038, Red=0xa82b3d,
        Hot=0xd74c41, Fire=0xff7133, Eye=0xffda72;
    const double Tau=PI*2;
    readonly struct V
    {
        public readonly double x,y;
        public V(double x,double y){this.x=x;this.y=y;}
        public V At(double a,double b)=>new V(x+a,y+b);
        public static V operator +(V a,V b)=>a.At(b.x,b.y);
        public static V operator -(V a,V b)=>a.At(-b.x,-b.y);
        public static V operator *(V a,double k)=>new V(a.x*k,a.y*k);
        public V N => new V(-y,x);
        public double Dot(V b)=>x*b.x+y*b.y;
        public V Unit=>this*(1/Max(.01,Sqrt(Dot(this))));
    }
    static readonly V Zero=new V(0,0);
    static int R(double n)=>(int)Round(n,MidpointRounding.AwayFromZero);
    static double Mix(double a,double b,double t)=>a+(b-a)*t;
    static V Mix(V a,V b,double t)=>a+(b-a)*t;
    static double Ease(double t){t=Clamp(t,0,1);return t*t*(3-2*t);}
    static double Ramp(double t,double a,double b)=>Ease((t-a)/(b-a));
    const int S=512,C=256;
    static readonly int[] canvas=new int[S*S];
    static int left,right,top,bottom;
    static void Begin(){
        Array.Clear(canvas,0,canvas.Length);
        left=right=top=bottom=C;
    }
    static void Put(int x,int y,int color){
        x+=C; y+=C;
        if((uint)x>=S||(uint)y>=S)throw new Exception("King pose outside scratch tile");
        canvas[y*S+x]=color|unchecked((int)0xff000000);
        left=Min(left,x);right=Max(right,x);top=Min(top,y);bottom=Max(bottom,y);
    }
    static void Dot(V p,double rx,double ry,int color){
        for(int y=R(p.y-ry);y<=R(p.y+ry);y++){
            double dx=rx*Sqrt(Max(0,1-Pow((p.y-y)/ry,2)));
            for(int x=R(p.x-dx);x<=R(p.x+dx);x++)Put(x,y,color);
        }
    }
    static void Stroke(V a,V b,double r,double s,int color){
        int n=Max(1,R(Max(Abs(a.x-b.x),Abs(a.y-b.y))));
        for(int i=0;i<=n;i++){
            double t=(double)i/n,f=Mix(r,s,t);
            V p=Mix(a,b,t);
            if(f<.65)Put(R(p.x),R(p.y),color);
            else Dot(p,f,f,color);
        }
    }
    static void L(V a,V b,int color,double r=0)=>Stroke(a,b,r,r,color);
    static void L(V p,double x1,double y1,double x2,double y2,int color,double size=0)=>
        L(p.At(x1,y1),p.At(x2,y2),color,size);
    static void Poly(int color,params V[] path){
        double ymin=path[0].y,ymax=ymin;
        foreach(V p in path){ymin=Min(ymin,p.y);ymax=Max(ymax,p.y);}
        double[] hits=new double[path.Length];
        for(int y=R(ymin);y<=R(ymax);y++){
            int count=0;
            V a=path[path.Length-1];
            foreach(V b in path){
                if((a.y<=y)!=(b.y<=y))hits[count++]=a.x+(b.x-a.x)*(y-a.y)/(b.y-a.y);
                a=b;
            }
            Array.Sort(hits,0,count);
            for(int i=0;i+1<count;i+=2)
                for(int x=R(hits[i]);x<=R(hits[i+1]);x++)Put(x,y,color);
        }
    }
    static void P(V origin,int color,double sign,params double[] xy){
        var path=new V[xy.Length/2];
        for(int i=0;i<path.Length;i++)path[i]=origin.At(sign*xy[i*2],xy[i*2+1]);
        Poly(color,path);
    }
    static void Gem(V p,int radius=5){
        for(int i=0;i<4;i++){
            int r=radius-i;
            P(p,i==0?Ink:i==1?Gold:i==2?Wine:Hot,1,0,-r-1,r,0,0,r+2,-r,0);
        }
        Dot(p.At(-1,-1),1,1,Sun);
    }
    static void Lock(V a,V b,double width,int baseColor,int light){
        V n=(b-a).Unit.N;
        V m=Mix(a,b,.56)+n*(width*.31);
        Poly(Ink,a-n*width,a+n*width,m+n*(width*.5),b+(b-a).Unit*2,m-n*(width*.65));
        Poly(baseColor,a-n*(width-.8),a+n*(width-.8),m+n*(width*.26),b,m-n*(width*.47));
        Poly(light,a-n*(width*.62),a+n*.4,Mix(m,b,.45),m-n*(width*.26));
    }
    static void Cuff(V a,V b,double width,int shade,int highlight){
        V t=(b-a).Unit,n=t.N;
        L(b-n*width,b+n*width,Ink,2);
        L(b-n*(width-1),b+n*(width-1),shade,1.3);
        L(b-n*(width-2)-t,b+n*2-t,highlight,.65);
    }
    static void Crown(V p,double tilt){
        // The central stone and chipped side prongs catch the light even from the back.
        V At(double x,double y)=>p.At(x-y*tilt,y+x*tilt);
        for(int i=-2;i<=2;i++){
            double x=i*8.5;
            V a=At(x,1),b=At(x*1.24,-21+Abs(i)*3+(i==-1?3:0));
            Poly(Ink,a.At(-6,0),b.At(0,-2),a.At(6,0));
            Poly(i>0?Brass:Gold,a.At(-4,0),b,a.At(4,0));
            L(a.At(-2,-2),b.At(0,2),Sun);
            Dot(b,1.4,1.4,Gold);
            Dot(b.At(-1,-1),.75,.75,Sun);
        }
        L(At(-19,1),At(19,1),Ink,5);
        L(At(-18,1),At(18,1),Rust,3.7);
        L(At(-18,-1),At(18,-1),Gold,1.1);
        L(At(-16,-2),At(7,-2),Sun);
        L(At(-17,4),At(17,4),Brass);
        Gem(p,6);
        for(int d=-1;d<=1;d+=2){
            Dot(At(d*13,1),2.5,2.3,Coal);
            Dot(At(d*13,.5),1.4,1.4,Red);
        }
    }
    static void Skull(V head,double dx,double dy,double lift,double drop,double rage,double death){
        bool back=dy<-.3;
        int look=R(dx*10);
        V p=head;
        for(int d=-1;d<=1;d+=2){
            V ear=p.At(d*(18-5*dx)-7*dx,-6);
            double tilt=d*10-8*dx;
            V tip=ear.At(tilt*1.27,-28+5*drop);
            Poly(Ink,ear.At(-10,11),tip,ear.At(10,8));
            Poly(Smoke,ear.At(-8,9),tip.At(-d,4),ear.At(9,7));
            Poly(back?Dark:Blood,ear.At(-6,4),tip.At(-d,9),ear.At(6,7));
            L(tip.At(0,3),ear.At(7*d,2),Rim);
        }
        Dot(p.At(0,6),25,26,Ink);
        Dot(p.At(0,4),23,22,Fur);
        Dot(p.At(2,-2),20,15,Smoke);
        // The cheek locks flare away from the muzzle. Keep the outline jagged
        // and use broad facets rather than noisy individual hairs.
        for(int s=-1;s<=1;s+=2){
            double weight=1-s*dx*.6;
            for(int j=4;j>=0;j--){
                double offset=(13-j*1.5)*s;
                V a=p.At(offset-dx*5,-6+6*j);
                V b=a.At(s*(9+10*weight-j*.85),8+3*j+Sin(j*2.52+dx)*3);
                Lock(a,b,7.3,j%2==0?Fur:Dark,j%2==0?Rim:Smoke);
            }
        }
        if(back){
            for(int i=-3;i<=3;i++){
                V a=p.At(i*5,-6);
                V b=a.At(-dx*6+i,33-Abs(i)*4+(i%2==0?0:-4));
                Lock(a,b,6,Dark,Fur);
                L(a.At(-1,-2),a.At(1,7),Smoke);
            }
            if(dx>.4){
                V jaw=p.At(21,8-6*lift);
                P(jaw,Ink,1,-5,-8,9,-5,14,-6,12,4,5,9,-5,11);
                P(jaw,Fur,1,-6,-5,8,-3,9,4,1,8,-4,6);
                Dot(jaw.At(-1,-5),1.5,1,Fire);
            }
        }else{
            // Lower jaw opens for the howl and the last third of the wind-up.
            double gape=(lift*7+rage*3)*(1-drop);
            V muzzle=p.At(dx*32,14-7*lift+dy*2);
            // Three slashes in the left cheek, visible under the diadem.
            for(int k=0;k<3;k++){
                V scar=p.At(look-15+k*5,-10+2*k);
                V tip=scar.At(-9,23+k*2);
                L(scar,tip,Ink,2.15);
                L(scar,tip,Wine,1.4);
                L(scar.At(-1,3),tip.At(1,-2),Red,.85);
                L(scar.At(-5,11),tip.At(0,-5),Hot,.62);
            }
            double w=11+dx*4;
            Dot(muzzle.At(-3*dx,7+gape),w,7,Ink);
            Dot(muzzle.At(-3*dx,7+gape),w-2,5,Smoke);
            Dot(muzzle.At(-dx*2,5+gape*.5),w+1,5+gape*.55,Ink);
            L(muzzle.At(-w+3,6+gape),muzzle.At(w-6,5+gape),Wine,2);
            for(int s=-1;s<=1;s+=2){
                if(s>0 && dx>.83)continue;
                V eye=p.At(look+s*(11-dx*5),1-3*lift);
                P(eye,Ink,s,-7,-1,3,-5,12,-5,6,2,-5,6);
                if(drop<.64){
                    L(eye,-3*s,2,s*6,-1,0xc1252e,2);
                    L(eye,-1*s,2,s*5,-1,Fire,.9);
                    Dot(eye,1.35,1.7,Eye);
                }
                L(eye,-5*s,-1,6*s,-7,Rim,1.2);
                L(eye,-3*s,-3,2*s,-5,Warm);
                L(eye,5*s,-6,10*s,-6,Smoke,1.5);
                V fang=muzzle.At(s*(8-3*dx),4);
                P(fang,Ink,s,-4,-2,4,-2,-1,8+gape*.35);
                P(fang,Bone,s,-2,-1,2,-1,-1,6+gape*.35);
                P(fang,Red,s,-2,4,0,3,-1,7+gape*.35);
                if(gape>1) P(fang,Warm,s,-6,-1,-3,-1,-5,3+gape*.2);
            }
            V bridge=p.At(look,9-3*lift);
            Stroke(bridge,muzzle.At(3*dx,-1),6,w*.55,Smoke);
            Stroke(bridge.At(0,-1),muzzle.At(3*dx,-2),4,w*.47,Rim);
            Dot(muzzle.At(0,-1),w,5,Rim);
            L(muzzle,-w+3,-3,1,-5,Warm,1);
            V nose=muzzle.At(10*dx,-1-3*dx);
            P(nose,Ink,1,-7,-2,-4,-5,5,-5,7,-1,2,4,-3,4);
            L(nose,-4,-3,1,-4,Smoke);
            for(int j=0;j<3;j++)Dot(muzzle.At(-5-j*3,1+(j%2)*2),.8,.8,Dark);
        }
        V band=p.At(back?-2:dx*2,-13);
        if(death==-1) Crown(band,-.06*dx);
        else if(death>=0) FallenCrown(death,band,-.06*dx);
    }
    // Embedded shadows keep the fallen spear and diadem planted after the
    // actor's walking shadow is switched off. Only these halos are translucent.
    static void Pool(V p,double rx,double ry,int color,double density){
        if(density<=0)return;
        for(int y=R(p.y-ry);y<=R(p.y+ry);y++)
        for(int x=R(p.x-rx);x<=R(p.x+rx);x++){
            double r=Pow((x-p.x)/rx,2)+Pow((y-p.y)/ry,2);
            int a=R(255*Clamp(density*Pow(Max(0,1-r),2),0,1));
            if(a==0) continue;
            int i=(C+y)*S+C+x;
            int old=canvas[i],remain=(int)((uint)old>>24)*(255-a)/255;
            int Channel(int bit)=>(((color>>bit&255)*a+(old>>bit&255)*remain)/(a+remain))<<bit;
            Put(x,y,0);
            canvas[i]=((a+remain)<<24)|Channel(16)|Channel(8)|Channel(0);
        }
    }
    static void Glint(V p,double light){
        if(light<=.04)return;
        Pool(p,26,20,0xff902c,.46*light);
        int size=R(18*light);
        int hue=light>.46?0xfff9e8:Sun;
        for(int axis=-1;axis<=1;axis+=2){
            L(p,p.At(size*axis,0),Gold);
            L(p,p.At(0,size*axis),Gold);
            L(p,p.At(size*.74*axis,0),hue);
            L(p,p.At(0,size*.89*axis),hue);
        }
        for(int i=0;i<size*.23;i++){
            int h=R(size*.27-i);
            L(p,-h,i,h,i,hue);
            L(p,-h,-i,h,-i,hue);
        }
    }
    static void FallenCrown(double seconds,V start,double tilt){
        // Cast away at the knee, tumble past the shoulder and bounce once.
        double u=Clamp((seconds-.48)/.58,0,1);
        double bounce=Clamp((seconds-1.06)/.25,0,1);
        V p=Mix(start,new V(98,-9),u).At(12*bounce,-225*u*(1-u)-42*bounce*(1-bounce));
        double angle=Mix(tilt,.57,u)-.59*Sin(PI*u)-.26*bounce;
        if(u>.45)Pool(new V(p.x,0),36,9,0x100916,.84*Ramp(u,.45,1));
        if(seconds>1.16){
            // The gem keeps a very faint light after the host is gone.
            double glow=Ramp(seconds,1.2,2.6);
            Pool(p,38,20,0xd74c1f,glow*(.13+.05*Sin(seconds*5)));
            for(int i=0;i<5;i++){
                double phase=seconds*1.15+i*.23;
                double life=phase-Floor(phase);
                V q=p.At(-23+i*10+4*Sin(life*5+i),-5-36*life);
                if(life<.79&&glow>.23)Put(R(q.x),R(q.y),life<.31?Sun:Brass);
            }
        }
        Crown(p,angle);
        double Pulse(double peak,double width)=>Ramp(Abs(seconds-peak),width,0);
        Glint(p.At(-7,-14-angle*7),.90*Pulse(.74,.13));
        Glint(p.At(15,-13+angle*15),Pulse(1.08,.12)+Pulse(3.87,.23));
        Glint(p.At(-3,-18),Pulse(2.72,.21));
        Glint(p.At(-1,-1),.49*Pulse(2.82,.19)+.48*Pulse(4.03,.17));
    }
    static void Leg(V hip,V foot,double dx,double dy,int side,double crouch,bool behind,double kneel,double fall){
        V knee=Mix(hip,foot,.42).At(12*dx+side*10, -4-crouch*.1);
        V ankle=foot.At(-10*dx,-18+crouch*.11);
        if(side<0){
            knee=Mix(knee,new V(-13,-12),kneel);
            ankle=Mix(ankle,new V(-35,-9),kneel);
        }
        knee=Mix(knee,new V(-35+side*6,-19+side*5),fall);
        ankle=Mix(ankle,foot.At(6,-5),fall);
        Stroke(hip,knee,17,13,Ink);
        Stroke(hip,knee,14,10,behind?Dark:Fur);
        Stroke(hip.At(-6,1),knee.At(-5,0),6,3,behind?Fur:Smoke);
        for(int i=0;i<3;i++){
            V a=Mix(hip,knee,.24+i*.16);
            Lock(a.At(-9,1),a.At(-17+i,13),4,Dark,Fur);
        }
        Stroke(knee,ankle,12,7,Ink);
        Stroke(knee,ankle,10,5,behind?Ash:Dark);
        L(knee.At(-5,0),ankle.At(-3,0),behind?Dark:Smoke,2);
        V plate=Mix(knee,ankle,.74);
        Cuff(knee,plate,8,Brass,Gold);
        // The shin plates taper to a point below the knee.
        P(knee,Ink,1,-12,-7,-3,-13,9,-11,13,-3,8,9,0,15,-11,6);
        P(knee,Iron,1,-10,-5,-1,-11,7,-9,11,-3,7,6,0,12,-9,4);
        P(knee,behind?Plate:Edge,1,-10,-4,-1,-10,1,-4,-2,9,-9,4);
        L(knee,-10,-5,-2,-11,behind?Edge:Steel,1);
        L(knee,-9,3,0,11,behind?Rust:Brass,.7);
        L(knee,0,11,8,5,Coal);
        Dot(knee.At(-4,-5),1.5,1.5,Gold);
        Stroke(ankle,foot.At(0,-7),7,8,Ink);
        Stroke(ankle,foot.At(0,-7),5,5,behind?Ash:Fur);
        for(int j=-1;j<=1;j++){
            double shift=j*7+dx*6;
            V toe=foot.At(shift,-5+Abs(j));
            Dot(toe,6,5,Ink);
            Dot(toe.At(0,-.8),4,3.5,behind?Dark:Fur);
            if(dy>-.82){
                P(toe,Ink,1,dx*2-2,-1,dx*2+2,-1,dx*6+2,5);
                P(toe,behind?Smoke:Rim,1,dx*2-1,-2,dx*2+2,-2,dx*6+1,4);
            }
        }
    }
    static void Tail(V hip,double dx,double dy,double wave){
        V root=hip.At(-12*dx,2),turn=hip.At(-32-10*dx,Min(23,-10-hip.y));
        V end=hip.At(-57-24*dx,Min(-11-hip.y,17+10*Sin(wave)-8*dy));
        Stroke(root,turn,7,14,Ink);
        Stroke(root,turn,5,10,Dark);
        Lock(turn.At(1,4),end.At(-6,3),14,Fur,Smoke);
        for(int j=0;j<4;j++){
            V a=Mix(turn,end,.21*j);
            Lock(a.At(2,6-j*3),a.At(-15,9-7*j),6,j==0?Dark:Fur,j==0?Fur:Smoke);
        }
    }
    static void Cape(V collar,V hip,double dx,double dy,double wave,double pull,double fall){
        bool reverse=dy<-.3;
        // A broad heavy mantle, lined and ragged. The local hem falls in
        // separately before each long fold so the tips can catch the wind.
        V Hem(double u){
            double down=49-Abs(u)*11+Sin(wave+u*4)*4;
            double lateral=56*u-dx*(13+pull*19);
            double fringe=5*Sin(u*16)+3*Sin(u*24+1);
            return hip.At(lateral,Min(-hip.y-10+fringe*.52,down+fringe-10*pull+fall*7));
        }
        V Top(double u)=>collar.At(u*39,-3);
        for(int j=0;j<12;j++){
            double u=j/6.0-1,v=(j+1)/6.0-1;
            V a=Top(u),b=Top(v),c=Hem(v),d=Hem(u);
            int shadow=(j%3==0 || j>8)?Blood:Wine;
            int paint=reverse?(j%3==1?Red:Wine):shadow;
            Poly(Ink,a,b.At(2,0),c.At(2,2),d.At(-2,2));
            Poly(paint,a,b,c,d);
            Poly(j%2==0?shadow:Blood,Mix(a,b,.6),b,c,Mix(c,d,.43));
            L(d.At(0,-4),c.At(0,-4),reverse?Brass:Rust,1);
            if(j%3==0){
                L(d.At(2,-7),c.At(-1,-7),reverse?Gold:Brass);
                V notch=Mix(c,d,.3);
                Poly(Ink,notch.At(-4,0),notch.At(0,-11),notch.At(2,0));
            }
            if(reverse && j%2==1)L(Mix(a,d,.15),Mix(a,d,.77),Red,1.4);
        }
        L(Top(-1),Hem(-1),Rust,2);
        L(Top(-1).At(1,2),Mix(Top(-1),Hem(-1),.6),Gold,1);
        L(Top(1),Hem(1),Blood,1.6);
        if(reverse){
            V p=Mix(collar,hip,.68);
            // The twin fangs match the silhouette beneath the crown.
            for(int d=-1;d<=1;d+=2){
                P(p,Blood,d,1,7,18,-6,14,15,5,9,0,25);
                P(p,Brass,d,1,6,17,-8,13,10,9,4,0,18);
                L(p,1,7,d*15,-6,Gold,1);
            }
            Gem(p.At(0,-1),5);
        }
    }
    static void Torso(V collar,V hip,double dx){
        V throat=collar.At(0,-4),chest=collar.At(dx*5,16);
        Poly(Ink,hip.At(-24,2),throat.At(-38,-6),throat.At(38,-6),hip.At(24,2));
        Poly(Plate,hip.At(-21,0),throat.At(-34,-3),throat.At(34,-3),hip.At(21,0));
        for(int j=2;j>=0;j--){
            V row=Mix(chest,hip,.15+j*.26);
            double width=28-j*2;
            P(row,Ink,1,-width,-9,width,-9,width-6,6,0,13,-width+6,6);
            P(row,Iron,1,-width+3,-8,width-3,-8,width-7,4,0,10,-width+7,4);
            P(row,Plate,1,2,-5,width-2,-8,width-8,3,1,10);
            L(row,-width+7,4,-2,9,Edge,1);
        }
        for(int s=-1;s<=1;s+=2){
            P(chest,Ink,s,0,-22,33,-21,35,1,19,15,1,22,-3,13);
            P(chest,Iron,s,0,-19,32,-19,33,0,18,13,2,19,-1,11);
            P(chest,s<0?Edge:Plate,s,1,2,30,-12,30,-2,18,10,2,16);
            L(chest,2*s,17,s*17,11,Brass,1);
            L(chest,s*15,12,s*31,0,Gold);
            L(chest,2*s,12,16*s,4,Plate);
            L(chest,5*s,7,16*s,1,Plate);
        }
        L(hip,-23,0,23,0,Ink,6);
        L(hip,-23,0,23,0,Rust,4);
        L(hip,-21,-3,20,-3,Brass,1);
        for(int i=-2;i<=2;i++)Dot(hip.At(i*9,-1),1.5,1.5,Gold);
        V knot=hip.At(dx*12,0);
        P(knot,Ink,1,-10,-1,11,0,15,32,4,24,-7,39,-10,22);
        P(knot,Wine,1,-8,-3,9,-2,12,27,2,22,-6,35,-9,23);
        P(knot,Red,1,-5,0,2,-2,0,18,-5,27);
        L(knot,-6,29,1,18,Brass);
        Gem(knot,8);
    }
    static void Mane(V p,double dx,double dy,double motion){
        for(int s=-1;s<=1;s+=2){
            for(int i=4;i>=0;i--){
                double x=s*(13+i*4);
                V a=p.At(x-3*dx,i*1.5-11);
                V b=a.At(-dx*7+s*(3+i*2+motion),38-i*4);
                Lock(a,b,9,i>2?Dark:Fur,i%2==0?Smoke:Rim);
            }
        }
        if(dy>-.3){
            V chest=p.At(dx*8,16);
            for(int i=-2;i<=2;i++){
                V a=chest.At(i*5,-14);
                Lock(a,a.At(-dx*7+i*1.5,28-Abs(i)*4),6,Dark,Fur);
            }
            L(chest,-23,-7,0,9,Brass,.7);
            L(chest,0,9,20,-5,Brass,.7);
            Gem(chest.At(0,9),5);
        }
    }
    // Clip order is shared with KingView.Act. Idle and walk wrap. Other
    // clips include both endpoints, with a longer settle on the bent knee.
    static readonly int[] count={6,10,9,7,9,8,14,8,15,19};
    static void Body(int dir,int clip,int frame,bool remains=false){
        Begin();
        double angle=(dir-2)*PI/4;
        double dx=Cos(angle),dy=-Sin(angle);
        double t=(double)frame/(count[clip]-(clip<2?0:1));
        if(clip==9)t*=.8;
        double wave=t*Tau;
        double gait=0,drive=0,drop=0,lean=0,turn=0,neck=0,lift=0,braced=0,pull=0,fall=0;
        switch(clip){
            case 0: // resting breath
                drop=1.6*Cos(wave); neck=1.3*Sin(wave); break;
            case 1:
                gait=1;drive=2;lean=4;drop=4*Cos(wave*2);
                turn=5*Cos(wave);neck=2*Sin(wave*2);pull=.5;break;
            case 2: // draw the spear back and lower the shoulder
                braced=Ramp(t,0,.68);
                drive=-9*braced;
                drop=20*braced;
                neck=5*braced;
                lean=10*braced;turn=-7*braced;
                pull=.55*Sin(PI*t);break;
            case 3: // drive off the trailing leg
                double press=Ramp(t,0,.74);
                braced=1;drive=Mix(-9,17,press);drop=20-11*Sin(PI*t);
                neck=5;lean=10+11*press;turn=Mix(-7,2,press);
                pull=1.2*Sin(PI*t*.72);break;
            case 4: // open the hips in the opposite direction
                braced=Ramp(t,0,.72);
                drive=-3*braced;drop=12*braced;
                turn=-16*braced;lean=5*braced;
                pull=.8*braced;break;
            case 5:
                braced=1;drive=8*Sin(t*PI);drop=12-6*Sin(PI*t);
                turn=Mix(-16,15,Ease(t));lean=7;
                neck=-2*Sin(t*PI);pull=1;break;
            case 6: // shoulders widen under the lifted muzzle
                lift=Ramp(t,.08,.47)*Ramp(t,.99,.64);
                braced=Sin(t*PI);drop=-7*lift;
                neck=-6*lift;lean=-8*lift;pull=lift;break;
            case 7:
                braced=1-Ramp(t,.08,.86);drive=11*braced;
                drop=16*braced;lean=10*braced;neck=5*braced;pull=.76*braced;break;
            case 8: // a distinct, long silhouette on one knee after a parry
                braced=Ramp(t,0,.24)*Ramp(t,1,.70);
                drop=52*braced;drive=-8*Sin(t*PI);
                lean=10*braced;neck=11*braced;turn=-6*braced;
                pull=.9*Sin(2*PI*t);break;
            case 9:
                braced=Ramp(t,0,.35);fall=Ramp(t,.34,.76);
                drop=52*braced;lean=11*braced;
                neck=11*braced;drive=-7*Sin(t*PI);
                pull=Sin(PI*t)*(1-fall);
                // All five directions settle onto the same side.
                dx=Mix(dx,.82,fall);dy=Mix(dy,.56,fall);break;
        }
        V forward=new V(dx,dy*.42),lateral=new V(dy,-dx*.46);
        V hip=new V(0,-70+drop*.72)+forward*drive;
        V collar=hip.At(0,-52+drop*.28)+forward*lean+lateral*turn;
        V skull=collar.At(dx*(13+lean*.33),-31+neck+dy*4);
        V foot(int s){
            double step=gait*Cos(wave)*s;
            double pace=24*step;
            double raise=gait*Max(0,s*Sin(wave))*11;
            var side=new V(Abs(dy),-dx*.46);
            return (side*(20*s)+forward*(s*(10+braced*12)+pace)).At(0,-3-raise);
        }
        V a=foot(-1),b=foot(1);
        hip=Mix(hip,new V(-16,-16),fall);
        collar=Mix(collar,new V(17,-30),fall);
        skull=Mix(skull,new V(48,-24),fall);
        double kneel=clip==8 || clip==9?braced:0;
        a=Mix(a,new V(-45,-4),kneel);
        b=Mix(b,new V(28,-4),kneel);
        a=Mix(a,new V(-64,-7),fall);
        b=Mix(b,new V(-39,-5),fall);
        if(!remains&&clip==9)Pool(Zero,72+47*fall,19+11*fall,0x100916,.84);
        Tail(hip,dx,dy,wave);
        if(dy>=-.3)Cape(collar,hip,dx,dy,wave,pull,fall);
        int first=a.y<b.y?-1:1;
        Leg(hip.At(first*12,-1),first<0?a:b,dx,dy,first,drop,true,kneel,fall);
        Leg(hip.At(-first*12,-1),first>0?a:b,dx,dy,-first,drop,false,kneel,fall);
        Torso(collar,hip,dx);
        if(dy<-.3)Cape(collar,hip,dx,dy,wave,pull,fall);
        Mane(collar,dx,dy,pull*3);
        Skull(skull,dx,dy,lift,fall,braced,remains?-2:clip==9?t*1.45:-1);
        if(remains)return;
        // Two socket locations plus the relaxed grip. The spear and both
        // wrists are resolved against the real attack point in KingView.
        V arm(V center,int s)=>center+new V(s*(42-19*dx),-s*6*dx);
        V joint=collar.At(0,7+fall*4);
        V socketL=Mix(arm(joint,-1),new V(-1,-25),fall);
        V socketR=Mix(arm(joint,1),new V(23,-25),fall);
        V grip=collar.At(dx*21+dy*13,33+dy*4);
        frames.Add(new Tile(socketL,socketR,grip));
    }
    // Parts are drawn along +X from a socket, except for the helmet-like
    // shoulder plates (at the socket) and the blade (pivot at its tip).
    static void Part(){frames.Add(new Tile(Zero,Zero,Zero));}
    static void Gear(){
        // Upper arm, 38 px between joints.
        Begin();
        V a=Zero,b=new V(38,0);
        Stroke(a,b,15,10,Ink);Stroke(a,b,13,8,Dark);
        Stroke(a.At(0,-2),b.At(0,-2),9,5,Fur);
        Stroke(a.At(0,-7),b.At(-7,-6),3,1,Smoke);
        Cuff(a,b.At(-14,0),11,Rust,Brass);
        Cuff(a,b.At(-9,0),10,Plate,Edge);
        for(int j=0;j<3;j++){
            V p=b.At(-9+j*5,7);
            Lock(p,p.At(6,9-j*2),4,Dark,Fur);
        }
        Part();
        // Overlapping iron bracers with brass cuffs.
        Begin();
        P(a,Ink,1,-10,-6,0,-13,14,-13,28,-9,40,-10,44,8,12,13,-6,10);
        P(a,Plate,1,-8,-4,0,-10,13,-10,26,-7,38,-8,40,6,11,11,-6,8);
        P(a,Iron,1,-6,-7,0,-11,12,-11,24,-8,37,-7,38,2,12,3,-6,1);
        P(a,Edge,1,0,-10,12,-11,25,-7,31,-7,9,-4,-3,-6);
        L(a,0,-10,12,-10,Steel);
        for(int i=0;i<3;i++){
            int x=6+8*i;
            L(a,x,-9,x+4,1,Plate,1);
            L(a,x+4,1,x,10,Ink);
            L(a,x+6,1,x+3,8,Rust);
        }
        Cuff(a,b.At(-5,0),9,Brass,Sun);
        Dot(a.At(0,-1),6,6,Ink);Dot(a.At(0,-2),4,4,Rust);
        Dot(a.At(-1,-3),2,2,Gold);
        Part();
        // Mirrored pauldrons. Upper spikes, nested plates, dangling chain.
        Begin();
        P(a,Ink,1,-23,1,-18,-12,-8,-18,4,-19,15,-13,24,-1,26,11,12,19,-14,15);
        P(a,Plate,1,-19,2,-15,-10,-7,-15,5,-16,13,-11,21,-2,23,9,12,16,-12,12);
        P(a,Iron,1,-19,1,-13,-10,-7,-15,4,-16,13,-10,17,-3,1,3);
        P(a,Edge,1,-16,-3,-8,-13,3,-16,10,-10,-2,-7);
        for(int i=-1;i<=1;i++){
            V q=new V(i*12,-6+Abs(i)*3);
            V tip=q.At(8+i*4,-23+Abs(i)*3);
            Poly(Ink,q.At(-7,1),tip.At(0,-2),q.At(6,1));
            Poly(i==1?Brass:Gold,q.At(-5,1),tip.At(0,3),q.At(4,0));
            Poly(Rust,q.At(-1,1),tip.At(0,6),q.At(5,0));
            L(q.At(-4,-2),tip.At(-2,6),Sun);
        }
        P(a,Coal,1,-20,-4,-3,-5,20,-6,24,4,13,12,-6,11,-19,5);
        P(a,Brass,1,-19,-3,20,-5,23,3,11,10,-5,9,-17,4);
        P(a,Gold,1,-18,-2,20,-4,21,0,6,5,-13,3);
        L(a,-17,-2,15,-4,Sun);
        L(a,11,10,22,4,Gold);
        for(int i=-1;i<=1;i++)Dot(a.At(i*11,-1),1.3,1.3,Rust);
        Gem(a.At(3,4),6);
        Part();
        // Same pauldron after the pack call. Broken enamel exposes the
        // hot iron underneath. Position and silhouette remain identical.
        P(a,Wine,1,-21,-4,21,-6,24,3,10,11,-8,10,-19,5);
        P(a,Red,1,-20,-3,19,-5,22,3,10,8,-7,8,-17,4);
        L(a,-17,-2,15,-4,Fire);
        L(a,-12,-18,-5,-6,Ink,1);
        L(a,-5,-6,-10,1,Ink,1);
        L(a,-10,1,-4,6,Ink,1);
        L(a,-4,-5,-9,1,Gold);
        L(a,-6,7,-1,11,Gold);
        L(a,10,-3,16,3,Gold);
        L(a,16,3,12,14,Ink,1);
        Gem(a.At(3,4),6);
        Dot(a.At(3,4),2,2,Eye);
        Part();
        // The claw grip crosses the shaft at the socket, with a dark palm.
        Begin();
        Dot(a,12,11,Ink);Dot(a.At(-1,-1),10,9,Fur);
        for(int j=-1;j<=1;j++){
            V q=a.At(j*6,-4+Abs(j));
            L(q,q.At(-1,9),Ink,4);
            L(q,q.At(-1,8),j<0?Smoke:Fur,2.5);
            L(q.At(-1,0),q.At(-2,3),Rim,.8);
            P(q,Bone,1,-3,7,1,6,-2,11);
        }
        L(a,-10,-4,-3,-9,Ink,4);
        L(a,-10,-4,-3,-9,Smoke,2);
        Part();
        // The wooden shaft is the only piece that stretches.
        Begin();
        L(a,0,0,192,0,Ink,4);
        L(a,0,0,192,0,Coal,2.5);
        L(a,0,-1,192,-1,Brass,.75);
        L(a,0,2,192,2,Rust);
        for(int i=4;i<187;i+=6)L(a,i,-2,i+2,1,Coal);
        Part();
        // Silver wolf-tooth head on a gold socket. Tip at (0,0).
        Begin();
        P(a,Ink,1,-62,-5,-49,-6,-40,-15,-39,-10,-23,-10,0,0,-23,10,-39,10,-40,15,-49,6,-62,5);
        P(a,Plate,1,-50,0,-39,-9,-25,-9,-3,0,-25,9,-39,9);
        P(a,Edge,1,-49,0,-38,-8,-24,-8,-3,0);
        P(a,Steel,1,-44,0,-25,-6,-3,0);
        P(a,Bone,1,-37,-8,-25,-9,-1,0,-26,-6);
        L(a,-45,0,-4,0,Warm);
        L(a,-39,7,-25,9,Rim);
        L(a,-25,9,-2,0,Bone);
        P(a,Brass,1,-50,0,-40,-11,-43,-2,-28,0,-43,2,-40,11);
        L(a,-48,0,-39,-10,Sun);
        L(a,-60,-2,-49,-2,Gold,1);
        L(a,-60,2,-49,2,Rust,1);
        Cuff(a.At(-64,0),a.At(-54,0),6,Gold,Sun);
        Gem(a.At(-39,0),5);
        Part();
        // Counterweight. The narrow trail is a torn red ribbon, not a damage cue.
        Begin();
        P(a,Ink,1,1,-6,13,-7,27,0,13,7,0,6);
        P(a,Rust,1,1,-4,12,-5,24,0,13,5,0,4);
        P(a,Gold,1,1,-4,13,-4,24,0,2,0);
        Cuff(a,a.At(3,0),6,Brass,Sun);
        Part();
        Begin();
        P(a,Ink,1,0,0,-27,25,-50,22,-65,32,-59,18,-46,13,-31,14,-7,-5);
        P(a,Wine,1,0,2,-26,23,-51,20,-63,28,-56,18,-45,15,-31,16,-5,-4);
        P(a,Red,1,0,1,-27,20,-50,17,-31,17,-6,-4);
        L(a,-3,-2,-29,17,Hot);
        L(a,-47,16,-47,20,Gold);
        Dot(a,7,6,Ink);Dot(a,5,4,Red);
        Part();
    }
    // The prone pose has settled. Flatten all joints and the dropped blade
    // into one silhouette so the same burn edge cuts through every layer.
    static Tile Prone(int gear){
        Body(1,9,count[9]-1,true);
        var torso=new Tile();
        Begin();
        void Arm(V a,V b,int side){
            V ab=b-a;
            V elbow=Mix(a,b,.5)+ab.Unit.N*(-side*.83*Sqrt(Max(0,38*38-ab.Dot(ab)*.25)));
            elbow=new V(elbow.x,Max(elbow.y,Min(a.y,b.y)+5));
            void Joint(int id,V p,V q)=>frames[gear+id].Stamp(p,q-p,Sqrt((q-p).Dot(q-p))/38);
            Joint(0,a,elbow);Joint(1,elbow,b);
            frames[gear+3].Stamp(a,new V(1,0),side);
        }
        V front=new V(58,-7),back=new V(-16,-4);
        Arm(new V(23,-25),front,1);
        torso.Stamp(Zero,new V(1,0));
        Arm(new V(-1,-25),back,-1);
        V tip=new V(150,18),center=new V(15,13),axis=(tip-center).Unit;
        V butt=center-axis*70;
        frames[gear+5].Stamp(butt,axis,((tip-butt).Dot(axis)-50)/192);
        frames[gear+6].Stamp(tip,axis);
        frames[gear+7].Stamp(butt,axis*(-1));
        frames[gear+8].Stamp(tip-axis*56,axis,.8);
        frames[gear+4].Stamp(back,axis);
        frames[gear+4].Stamp(front,axis);
        return new Tile();
    }
    static double Grain(int x,int y,int salt=0){
        unchecked{
            uint n=(uint)(x*1709+y*87961+salt*971);
            n=(n^(n>>16))*0x45d9f3b;
            n=(n^(n>>16))*0x45d9f3b;
            return ((n^(n>>16))&65535)/65535.0;
        }
    }
    static int Tint(int a,int b,double t){
        int Channel(int bit)=>R(Mix(a>>bit&255,b>>bit&255,t))<<bit;
        return Channel(16)|Channel(8)|Channel(0);
    }
    static void Ashes(int gear){
        Tile pose=Prone(gear);
        for(int frame=0;frame<54;frame++){
            double t=frame/16.0;
            Begin();
            double shade=Ramp(t,1.57,.47);
            Pool(Zero,119,30,0x100916,.84*shade);
            Pool(new V(23,15),149,15,0x150e19,.54*shade);
            if(t<1.44)pose.Burn(t);
            // Dark flakes lift off the silhouette, bright cinders linger.
            for(int i=0;i<141;i++){
                double g=Grain(i,3),h=Grain(i,4);
                double x=Mix(-91,99,g),y=Mix(-34,9,h);
                bool lit=i%4==1;
                double u=(t-(.28+.61*Grain(i,5)+.23*g))/(.40+.65*Grain(i,6)+(lit?.36:0));
                if(u<0||u>=1)continue;
                int size=R((lit?1.35:2.7)*Pow(1-u,.65));
                V p=new V(x+u*(21*Sin(i*8.13+u*4)-5),y-u*(35+93*Grain(i,7)));
                int color=lit?(u<.13?Sun:u<.45?Fire:u<.67?Red:Blood):(h<.5?Ash:Ink);
                if(size==0&&u>.89)continue;
                if(size<1)Put(R(p.x),R(p.y),color);
                else {
                    Dot(p,size,size+1,color);
                    if(!lit&&size>1&&h>.6)L(p,-1,1,1,1,Wine);
                }
            }
            // A few pieces of gold skip along the floor as the band lands.
            for(int i=0;i<12;i++){
                double u=(t+.10-.2*Grain(i,9))/.42;
                if(u<0||u>=1)continue;
                V p=new V(100+u*(Grain(i,10)-.5)*93,-(26+Grain(i,11)*67)*u*(1-u));
                L(p,p.At(1,1),u>.5?Brass:Sun);
            }
            FallenCrown(1.16+t,Zero,0);
            Part();
        }
    }
    sealed class Tile
    {
        public int x,y,w,h;
        readonly int px,py;
        readonly V[] sockets;
        readonly int[] pixels;
        public Tile(params V[] joints){
            sockets=joints;
            w=right-left+1;h=bottom-top+1;
            px=C-left;py=bottom-C+1;
            pixels=new int[w*h];
            for(int j=0;j<h;j++)Array.Copy(canvas,S*(top+j)+left,pixels,j*w,w);
        }
        public void Stamp(V at,V axis,double scale=1){
            V u=axis.Unit,v=u.N*(axis.x<0?-1:1);
            int radius=R(w*Abs(scale)+h);
            for(int y=R(at.y)-radius;y<=R(at.y)+radius;y++)
            for(int x=R(at.x)-radius;x<=R(at.x)+radius;x++){
                V p=new V(x,y)-at;
                int i=px+R(p.Dot(u)/scale),j=h-py+R(p.Dot(v));
                if((uint)i>=w||(uint)j>=h)continue;
                int color=pixels[j*w+i];
                if(color!=0)Put(x,y,color);
            }
        }
        public void Burn(double seconds){
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++){
                int color=pixels[j*w+i];
                if(color==0)continue;
                int x=i-px,y=j-h+py;
                // Stagger the break-up by height, then split each ridge into
                // irregular chips. Copper flashes briefly on the exposed edge.
                int a=(x+256)/4,b=(y+256)/4;
                double speck=Grain(x,y);
                double patch=Grain(a,b,7);
                double burn=.72+y*.006+x*.0011+.09*Sin(x*.09)
                           +.26*Grain(a/3,b/3,12)+.19*patch+.04*speck;
                double edge=seconds-burn;
                if(edge>=0)continue;
                int coal=patch<.69?0x1d1425:0x33172a;
                color=Tint(color,coal,Ramp(seconds,.07,.52));
                if(edge>-.098)color=Tint(coal,patch>.73?Hot:Wine,Ramp(edge,-.098,0));
                if(edge>-.029&&speck>.86)color=Fire;
                Put(x,y,color);
            }
        }
        public void Place(BitmapData image,BinaryWriter table){
            foreach(int n in new[]{x,y,w,h,px,py})table.Write((ushort)n);
            foreach(V p in sockets){
                table.Write((short)R(p.x));table.Write((short)-R(p.y));
            }
            for(int j=0;j<h;j++)Marshal.Copy(pixels,w*j,image.Scan0+(y+j)*image.Stride+4*x,w);
        }
    }
    static readonly List<Tile> frames=new List<Tile>();
    static void Save(string output){
        int n=frames.Count;
        int[] order=new int[n],lineY=new int[n],lineWidth=new int[n];
        for(int i=0;i<n;i++)order[i]=i;
        Array.Sort(order,(a,b)=>frames[a].h==frames[b].h?a-b:frames[b].h-frames[a].h);
        int lines=0,height=0;
        const int width=4096;
        foreach(int i in order){
            Tile f=frames[i];
            int line=0;
            while(line<lines && lineWidth[line]+f.w+2>width)line++;
            if(line==lines){
                lineY[lines++]=height;
                height+=f.h+2;
            }
            f.x=lineWidth[line]+1;f.y=lineY[line]+1;
            lineWidth[line]+=f.w+2;
        }
        height=4*((height+3)/4);
        if(height>4096)throw new Exception($"King atlas height {height}");
        using var image=new Bitmap(width,height,PixelFormat.Format32bppArgb);
        using var bytes=new MemoryStream();
        using var table=new BinaryWriter(bytes);
        table.Write(0x3130474b); // KG01
        table.Write((ushort)n);
        table.Write((byte)5);
        table.Write((byte)count.Length);
        foreach(int c in count)table.Write((byte)c);
        var bits=image.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,image.PixelFormat);
        try{foreach(var f in frames)f.Place(bits,table);}
        finally{image.UnlockBits(bits);}
        table.Flush();
        image.Save(Path.Combine(output,"King.png"),ImageFormat.Png);
        File.WriteAllBytes(Path.Combine(output,"KingFrames.bytes"),bytes.ToArray());
        Console.WriteLine($"King: {n} cells, {width} x {height}");
    }
    public static void Bake(string output){
        frames.Clear();
        for(int dir=0;dir<5;dir++)for(int clip=0;clip<count.Length;clip++)
            for(int i=0;i<count[clip];i++)Body(dir,clip,i);
        int gear=frames.Count;
        Gear();Ashes(gear);Save(output);
    }
}
}
'@
Add-Type -ReferencedAssemblies 'System.Console','System.Collections','System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition $source
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
[DongHwa.Tools.KingArt]::Bake([IO.Path]::GetFullPath($OutputDirectory))
