# Bake the directional art and frame table as one set. Use PowerShell 7.
# Optional staging folder lets artists preview the same export before Unity imports it.
param(
    [string]$ArtRoot = "$PSScriptRoot/../Assets/_Project/Art",
    [string]$OutputDirectory = "$ArtRoot/Flash",
    [string]$TraceDirectory = "",
    [ValidateRange(0,2)][int]$Style=0,
    [switch]$Awakened,
    [switch]$Gilded
)
$ErrorActionPreference='Stop'
if($Gilded -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/../Resources/BrambleSteel"
}
elseif($Awakened -and !$PSBoundParameters.ContainsKey('OutputDirectory')){
    $OutputDirectory="$ArtRoot/../Resources/Gloam"
}
elseif($Style -gt 0 -and !$PSBoundParameters.ContainsKey("OutputDirectory")){
    $OutputDirectory="$ArtRoot/../Resources/"+@("","Rapier","Twins")[$Style]
}
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;
<<<<<<< HEAD
namespace DongHwa.Tools.Combat
{
public static partial class CombatRig
{
    // Frame records are eight bytes: x, y (16 bits each), then width, height
    // and the pivot measured from the bottom-left. Keep transparent gutters.
    sealed class Frame
    {
        public int x,y,w,h,px,py;
        readonly int[] pixels;
        public Frame(){
            if(finish!=0)CropSteel();
            w=right-left+1; h=bottom-top+1;
            px=Origin-left; py=bottom-Origin+1;
            if(w>255 || h>255 || px>255 || py>255)
                throw new InvalidOperationException($"Frame {w}x{h} at pivot ({px},{py})");
            pixels=new int[w*h];
            for(int row=0;row<h;row++)
                Array.Copy(tile,(top+row)*Stride+left,pixels,row*w,w);
        }
        public void Write(BitmapData page,BinaryWriter writer){
            writer.Write((ushort)x); writer.Write((ushort)y);
            writer.Write((byte)w); writer.Write((byte)h);
            if(finish!=0){writer.Write((short)px);writer.Write((short)py);}
            else {writer.Write((byte)px); writer.Write((byte)py);}
            for(int j=0;j<h;j++)
                Marshal.Copy(pixels,j*w,page.Scan0+(j+y)*page.Stride+x*4,w);
        }
    }

    // Sort *only* the packing order. The binary lookup keeps the gameplay
    // order and permits a tall backswing and a low strike on the same page.
    static void SavePage(Frame[] frames,int width,string path,BinaryWriter writer){
        int[] order=new int[frames.Length];
        for(int i=0;i<order.Length;i++)order[i]=i;
        Array.Sort(order,(a,b)=> {
            int d=frames[b].h-frames[a].h;
            return d!=0 ? d : a-b;
        });
        int[] lineY=new int[frames.Length],lineWidth=new int[frames.Length];
        int lines=0,height=0;
        foreach(int index in order){
            var f=frames[index];
            int j=0;
            while(j<lines && lineWidth[j]+f.w+2>width)j++;
            if(j==lines){
                lineY[lines++]=height;
                height+=f.h+2;
=======
public class CombatRig {
    struct V {
        public double x,y;
        public V(double x,double y){this.x=x;this.y=y;}
        public static V operator +(V a,V b)=>new V(a.x+b.x,a.y+b.y);
        public static V operator -(V a,V b)=>new V(a.x-b.x,a.y-b.y);
        public static V operator *(V a,double s)=>new V(a.x*s,a.y*s);
        public V side=>new V(-y,x);
    }
    static V up=new V(0,-1),right=new V(1,0);
    static V Dir(double a)=>new V(Cos(a),Sin(a));
    static Bitmap sheet,stride;
    // Trim each frame around its foot pivot. Four adjacent headings share a page.
    static readonly Color[,] pixels=new Color[192,192];
    static int left,top,bottom,rightEdge,x0,y0,nextRow;
    static System.IO.BinaryWriter layout;
    static void Clear(){
        Array.Clear(pixels,0,pixels.Length);
        left=top=rightEdge=bottom=96;
    }
    static Color C(int n)=>Color.FromArgb(255,n>>16,(n>>8)&255,n&255);
    static Color ink=C(0x211c28),skin=C(0xffcfac),silk=C(0xffebce),gold=C(0xe8ab5f);
    static void Put(V p,Color c){
        if(c.A==0)return;
        int x=(int)Round(p.x)+96,y=(int)Round(p.y)+96;
        pixels[x,y]=c;
        left=Min(x,left);rightEdge=Max(x,rightEdge);top=Min(y,top);bottom=Max(y,bottom);
    }
    static void Pack(){
        int w=rightEdge-left+1,h=bottom-top+1;
        if(x0+w+2>sheet.Width){x0=0;y0=nextRow;}
        // Record top-left, dimensions and bottom-left relative pivot, in pixels.
        layout.Write((ushort)(x0+1));layout.Write((ushort)(y0+1));
        layout.Write(checked((byte)w));layout.Write(checked((byte)h));
        layout.Write((byte)(96-left));layout.Write((byte)(bottom-96+1));
        for(int y=top;y<=bottom;y++)for(int x=left;x<=rightEdge;x++)
            if(pixels[x,y].A>0)sheet.SetPixel(x0+1+x-left,y0+1+y-top,pixels[x,y]);
        x0+=w+2;
        nextRow=Max(nextRow,y0+h+2);
    }
    static void SavePage(string path){
        var bounds=new Rectangle(0,0,sheet.Width,(nextRow+3)/4*4);
        using(var page=sheet.Clone(bounds,sheet.PixelFormat))
            page.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        sheet.Dispose();
        x0=y0=nextRow=0;
    }
    static void Line(V a,V b,double width,Color c){
        V d=b-a;
        int steps=Max(1,(int)(Max(Abs(d.x),Abs(d.y))*1.5));
        int r=(int)Ceiling(width);
        for(int i=0;i<=steps;i++){
            V q=a+d*((double)i/steps);
            for(int x=-r;x<=r;x++) for(int y=-r;y<=r;y++)
                if(x*x+y*y<=width*width)Put(q+new V(x,y),c);
        }
    }
    static void Arm(V a,V elbow,V hand,bool red){
        Line(a,elbow,2.35,ink);Line(elbow,hand,2.15,ink);
        Line(a,elbow,1.55,red?C(0x852636):C(0xb7927a));
        Line(a+up,elbow+up,.85,red?C(0xde4042):silk);
        Line(elbow,hand,1.35,red?C(0x513346):silk);
        Line(hand,hand,1.45,skin);
    }
    // Short single-edged knife. Draw tang first, then the curled fingers over it.
    static void Knife(V h,V d){
        V n=d.side,heel=h+d*3,tip=h+d*15;
        Line(h-d*3,heel,1.65,ink);
        Line(h-d*3,heel,.7,C(0x75463b));
        Line(heel-n,tip,1.4,ink);
        Line(heel+n,tip,1.3,ink);
        Line(heel-n,tip,.85,C(0x617481));
        Line(heel+n,tip,.75,C(0xfff6dd));
        Line(heel,tip,.6,C(0xafdee0));
        Line(h-n*2,h+n*2,1.85,ink);
        Line(h-n*2,h+n*2,1.12,C(0xc88163));
        Line(h-n*2-d,h+n-d,.95,skin);
        Put(h-d*3,gold);
        Put(tip,C(0xffffff));
    }
    static void Blade(V h,V d,bool red){
        if(!red){Knife(h,d);return;}
        V n=d.side;double len=25;
        Line(h-d*6,h+d*5,2,ink);Line(h-d*6,h+d*5,1,C(0x995337));
        Line(h-d*6,h-d*6,1.45,gold);
        for(int i=0;i<=(int)len;i++){
            V p=h+d*(i+4);
            double w=(red?3.2:1.9)*Min(1,(len-i)/9);
            Line(p-n*w,p+n*w,1,ink);
        }
        for(int i=1;i<=len;i++){
            V p=h+d*(i+4);
            double w=(red?3.2:1.9)*Min(1,(len-i)/9);
            Line(p-n*w,p+n*w,.4,red?C(0x926460):C(0x567790));
            Line(p-n*w,p,.4,red?C(0xe7b288):C(0xa4c4cd));
            Put(p+n*w,C(0xe2e6dd));
            if(red && i<24)Put(p,C(0x48303a));
        }
        V g=h+d*4; double guard=red?5:3;
        Line(g-n*guard,g+n*guard,1.6,ink);Line(g-n*guard,g+n*guard,.85,gold);
        Line(g,g,1.45,red?C(0xcd2933):C(0x428494));
        Line(h,h,1.5,skin);
    }
    static double Ease(double x){x=Max(0,Min(1,x));return x*x*(3-2*x);}
    static void Pose(int dir,int step,int frame,int count,int contact,bool red,bool fromDodge=false){
        bool dodge=step==0,guard=step==6,cut=!red&&!dodge;
        double angle=-dir*PI/16;
        V f=Dir(angle);
        double phase=(double)frame/contact;
        double recover=Max(0,(double)(frame-contact)/(count-contact-1));
        double coil=Ease(phase*2.1)*(1-Ease((phase-.53)*2.5));
        double snap=Ease((phase-.5)*2)*(1-Ease((recover-.13)*1.6));
        double finish=Sin(PI*recover);
        double motion=Ease((phase-.47)*1.5+recover*.72);
        double drive=(step==5?1.35:1)*snap;
        if(guard){coil=.8;drive=0;snap=0;finish=0;}
        // The dash starts from a bent knee, extends the trailing leg and then
        // plants the lead foot. Absorb the landing before the dagger comes out.
        double plant=0,flight=0;
        if(dodge){
            coil=Sin(PI*Min(1,frame/3.0));
            drive=Ease(frame/3.0)*(1-Ease((frame-5)/4.0));
            flight=Sin(PI*Ease((frame-1)/6.0));
            plant=Sin(PI*Ease((frame-5)/7.5));
            finish=0;
        }
        // Keep the landing compression through the first three windup poses.
        // At frame 3 this meets the normal cut at full coil.
        if(cut){
            coil=Ease(frame/3.0)*(1-Ease((phase-.38)*2.5));
            snap=Ease((phase-.30)/.52)*(1-Ease((recover-.12)*1.35));
            drive=snap*(step==1?1:step==5?1.18:step==4?.85:.72);
            finish=Sin(PI*recover);
        }
        if(fromDodge)coil=.61+.39*Ease(frame/3.0);
        bool follow=cut && step>1;
        // The turn starts at the hips. Keep the contact direction and foot pivot fixed.
        double load=follow?Ease(phase/.44)*(1-Ease((phase-.44)/.42)):0;
        double strike=follow?Ease((phase-.46)/.54)*(1-Ease((recover-.18)/.69)):0;
        double travel=Ease((phase-.48)/.8);
        double twist=step==4?(travel*2-1)*1.55*Ease(phase/.4)*(1-Ease(recover)):0;
        int heading=(dir+32-(int)Round(twist*16/PI))%32;
        double yaw=heading*PI/16;
        V front=f;
        double side=f.x<-.01?-1:1;
        double pitch=guard?(-1.22+.28*Cos(frame*.91)):(-1.15-.82*coil+2.35*motion-.66*Ease((recover-.47)*2));
        double ready=guard?1:Ease(frame/3.0)*(1-Ease((recover-.60)*2.5));
        if(dodge)ready=0;
        double bladeAngle=angle+pitch*side;
        if(red && !guard){
            double resting=Atan2(8+f.y*6,f.x*16);
            double delta=bladeAngle-resting;
            bladeAngle=resting+ready*Atan2(Sin(delta),Cos(delta));
        }
        V blade=Dir(bladeAngle);
        V walk=new V(f.x,f.y*.48);
        double lean=drive*9-coil*5-finish*3;
        if(cut)lean=drive*10-coil*2+finish*2;
        if(follow)lean=(step==5?16:step==2?12:9)*strike-8*load-3*Sin(PI*recover);
        if(fromDodge)lean*=Ease(frame/3.0);
        V hip=up*(red?17:22)+walk*(lean*.46)-up*(coil*3+drive*2);
        if(dodge)hip+=up*(flight*3-plant*5-coil*2)-walk*(drive*4);
        if(cut)hip-=up*(coil*2+snap*2+finish*2);
        double liftOff=step==3?Sin(PI*Ease((phase-.5)/1.14)):0;
        if(follow){
            double height=step==2?5*load-7*strike:step==3?13*liftOff-7*load:
                step==4?-5*load-3*strike:-7*load-5*strike;
            hip=up*(22+height)+walk*(lean*.39);
        }
        V shoulder=hip+up*(red?8:12)+walk*(lean*.56)-up*(drive*2)+right*Round(front.x*1.25);
        if(dodge)shoulder+=walk*(drive*4+plant*1.5)-up*(drive*4+plant);
        if(cut)shoulder+=walk*(drive*3+coil*2)-up*(drive*4+coil*2);
        if(follow)shoulder=hip+up*(12-4*strike)+walk*(lean*.68)+right*Round(front.x*1.25)
            +new V(-f.y,f.x*.45)*(Sin(twist)*6);
        V knee=hip-up*8;
        double span=coil*3+drive*10+finish*4;
        for(int k=-1;k<=1;k+=2){
            V boot=right*(k*(2.6+1.8*Abs(f.y))*side)+walk*(k*span)+up*(k==1?1:2);
            if(k<0)boot+=up*(3*finish+2*drive);
            if(follow){
                double spread=2+load*4+strike*(step==5?12:8);
                boot=right*(k*4*side)+walk*(k*spread)+up*(k==1?1:2);
                boot+=up*(liftOff*(k>0?13:8)+(k<0?strike*3:load*3));
                if(step==4)boot+=right*(k*Sin(twist)*4);
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            }
            f.x=lineWidth[j]+1;
            f.y=lineY[j]+1;
            lineWidth[j]+=f.w+2;
        }
<<<<<<< HEAD
        height=(height+3)/4*4;
        if(height>4096)throw new InvalidOperationException($"{path} too tall ({height})");
        using var sheet=new Bitmap(width,height,PixelFormat.Format32bppArgb);
        var locked=sheet.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,sheet.PixelFormat);
        try { foreach(var f in frames)f.Write(locked,writer); }
        finally { sheet.UnlockBits(locked); }
        sheet.Save(path,ImageFormat.Png);
    }

    static void BakeClip(Frame[] dst,int start,int row,Clip clip,int count){
        for(int i=0;i<count;i++){
            Clear();
            Pose(row,clip,i);
            dst[start+i]=new Frame();
=======
        V rest=shoulder+right*(-side*(2+5*Abs(front.y)))-up*13;
        if(red)rest=shoulder+right*(-side*(4+1.65*Abs(front.y)))-up*10;
        V hand=rest*(1-ready)+(shoulder+front*(guard?10:8+drive*10-coil*4)+blade*(red?6:4)-up*2)*ready;
        V elbow=(hand+shoulder)*.5-up*(5-4*snap)-front*(3*coil);
        V rear=shoulder-front*(7+drive*8)-up*(7-6*drive);
        if(red)rear=hand-blade*5;
        else rear=(shoulder+right*(side*(2+5*Abs(front.y)))-up*13)*(1-ready)+rear*ready;
        if(cut){
            // Wind across the belt, pull through the cut, fold the elbow on exit.
            double sweep=Ease((phase-.46)/.67);
            double lift=step==1?1:step==2?-1:step==3?1.32:step==4?-.48:0;
            double cross=(2*sweep-1)*lift;
            V across=new V(-f.y*side,f.x*side*.62);
            V target=shoulder+walk*(3+10*snap-6*coil-6*finish)
                     -across*(cross*10)-up*(6+coil*2-2*snap);
            hand=rest*(1-ready)+target*ready;
            elbow=(shoulder+hand)*.5-walk*(6-4*snap)-up*(4-2*snap);
            rear=shoulder-walk*(4+13*drive)-up*(12-10*snap)+right*(side*3);
            blade=Dir(angle+side*(PI-.68+cross*.84-.35*coil));
            if(step>1){
                // Descending return, rising rip, waist-level hook, then a planted stab.
                double arc=step==2?-1.94+3.18*travel:step==3?1.58-3.16*travel:
                    step==4?3.94*travel-2.4:0;
                V swing=Dir(angle+side*arc);
                if(step==4)swing.y*=.52;
                V reach=shoulder+swing*(16+4*strike)-up*2;
                if(step==5)reach=shoulder+walk*(4-11*load+18*strike)-up*(10-8*strike);
                hand=rest*(1-ready)+reach*ready;
                elbow=(shoulder+hand)*.5-walk*(6-5*strike)-up*(5-4*strike);
                rear=shoulder-walk*(5+14*strike-12*load)-up*(9-10*strike);
                blade=Dir(angle+side*(step==5?1.08*(1-strike):arc+(step==3?.34:-.34)));
                // Tapered edge follows the blade through the swing, before and after impact.
                if(step!=5 && phase>.51 && recover<.65){
                    double fade=Ease((phase-.51)*3)*(1-Ease(recover/.65));
                    double sweepLength=Min(travel*(step==4?3.94:3.16),step==4?3.35:2.15);
                    V prev=new V();
                    for(int j=0;j<=72;j++){
                        double t=j/72.0;
                        V ray=Dir(angle+side*(arc+(step==3?1:-1)*sweepLength*t));
                        if(step==4)ray.y*=.52;
                        V pos=shoulder-up*2+ray*(34+(step==4?20:12)*Sin(PI*t)-4*t);
                        double width=Sin(PI*t)*fade;
                        if(j>0){
                            Line(prev,pos,4*width,Color.FromArgb((int)(126*fade),48,173,196));
                            Line(prev+ray*(width*3),pos+ray*(width*3),1.8*width,Color.FromArgb((int)(244*fade),211,255,252));
                        }
                        prev=pos;
                    }
                }
            }
        }
        if(dodge){
            V wrist=shoulder+walk*9-up*6+right*(side*2);
            hand=rest*(1-drive)+wrist*drive+walk*(plant*4);
            elbow=(shoulder+hand)*.5-walk*(drive*6)-up*(3+drive*2);
            rear=rear*(1-drive)+(shoulder-walk*17-up*3)*drive;
        }
        Arm(shoulder,shoulder-front*6-up*4,rear,red);
        bool behind=front.y<-.4 && !guard && (!cut || follow);
        if(behind){Arm(shoulder,elbow,hand,red);if(red||ready>.1)Blade(hand,blade,red);}
        // Cape and scarf stream backwards during the stroke.
        for(int layer=0;layer<2;layer++)for(int j=0;j<2;j++){
            V last=shoulder+up*4;
            for(int i=0;i<=24;i++){
                double u=i/24.0;
                V q=shoulder+up-right*(i*((red?.66:.86)*Cos(yaw)+.21-j*.08+drive*.24))
                   -up*(u*(j*8-2-3*f.y-4*drive)+Sin(i*.26-frame*.44+j*.8)*2.3*u);
                if(dodge||cut)q+=(right*1.46-walk*1.48+up*.12)*(i*Min(1,drive));
                if(follow)q+=up*(u*(6*load-6*liftOff+Sin(twist)*9));
                double w=red?2.6:2.2;
                if(layer==0)Line(last,q,w+1,red?C(0x731932):C(0x244451));
                else {
                    Line(last,q,w,red?C(0xaf2633):C(0x416971));
                    Put(q+up*w,red?C(0xf45742):C(0x82b3ae));
                }
                last=q;
            }
            if(layer==1 && !red){
                V mark=last+right*3;
                Put(mark-right,silk);Put(mark+right,silk);Put(mark+up,silk);Put(mark-up,silk);
            }
        }
        Costume.Paint((x,y,c)=>Put(hip+new V(x,y),c),heading,red,
            shoulder.x-hip.x,shoulder.y-hip.y,Sin(frame*.4),drive*4);
        V head=shoulder+walk*(drive*2-coil*1.5);
        int neck=red?43:34;
        int anchor=38+(int)Round(Cos(heading*PI/16)*1.25);
        for(int y=0;y<=neck+2;y++) for(int x=-19;x<=19;x++){
            Color c=stride.GetPixel(12*76+anchor+x,heading*76+y);
            if(Abs(x)>(red?11:17) || (y>=neck-5 && Abs(x)>8))continue;
            Put(new V(Round(head.x)+x,Round(head.y)+y-neck),c);
        }
        if(!behind){Arm(shoulder,elbow,hand,red);if(red)Arm(shoulder-front*3,elbow-front*4,rear,true);if(red||ready>.1)Blade(hand,blade,red);}
        if(cut){
            if(step==1 && frame>=contact-3 && frame<=contact+1){
                V tip=hand+blade*15;
                double flash=1-Abs(frame-contact+1)/3.0;
                Line(tip,tip-walk*(14*flash),.55,C(0xc7faff));
                Line(tip-up*flash,tip+up*(2*flash),.5,C(0xffffff));
            }
            return;
        }
        if(guard||dodge)return;
        // Short tapered blade trails. Use a delayed arc for the backswing.
        if(frame>=contact-2 && frame<=contact+3){
            double intensity=1-Abs(frame-contact)/4.0;
            {
                V last=new V();
                for(int i=0;i<=90;i++){
                    double u=i/90.0;
                    double theta=angle+pitch*side-side*1.8*u;
                    V radial=Dir(theta);
                    V q=shoulder+radial*(50-u*6);
                    if(i>0){
                        double w=(red?4.5:3.1)*Sin(PI*u)*intensity;
                        Line(last,q,w,Color.FromArgb((int)(210*(1-u)),red?255:178,red?124:233,red?72:243));
                        Line(last+radial*w,q+radial*w,.55,Color.FromArgb((int)(245*(1-u)),255,red?215:255,red?121:255));
                    }
                    last=q;
                }
            }
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
        }
    }

    static int style;
    public static void Bake(string art,string output,string traceDirectory,int weapon){
        style=weapon;
        string[] names={"E","NE","N","NW","W","SW","S","SE"};
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
        using var bytes=new MemoryStream();
        using var writer=new BinaryWriter(bytes);
        parts=new Pixel152Parts(art);
        if(style==0) for(int i=0;i<8;i++){
            var f=new Frame[117];
            BakeClip(f, 0,i,Clip.Lunge,20);
            BakeClip(f,20,i,Clip.Kick,26);
            BakeClip(f,46,i,Clip.Stab,22);
            BakeClip(f,68,i,Clip.Crescent,28);
            BakeClip(f,96,i,Clip.Dodge,12);
            BakeClip(f,108,i,Clip.Landing,3);
            // These six cells in the original effect sheet contain only the
            // impact sparks. Their display density stays at the original PPU.
            using(var old=new Bitmap(Path.Combine(art,"HeroCombat","Dagger_"+names[i]+".png"))){
=======
>>>>>>> Stashed changes
        using var writer=new System.IO.BinaryWriter(System.IO.File.Create(root+"/Flash/CombatFrames.bytes"));
        layout=writer;
        stride=new Bitmap(root+"/../Resources/HeroStride.png");
        for(int i=0;i<8;i++){
            sheet=new Bitmap(1600,4096);
            int[] length={16,16,16,24,24},contacts={8,8,8,10,10};
            for(int r=0;r<4;r++)for(int j=0;j<5;j++)for(int k=0;k<length[j];k++){
                Clear();
                Pose(i*4+r,j+1,k,length[j],contacts[j],false);
                Pack();
            }
            for(int r=0;r<4;r++)for(int k=0;k<12;k++){
                Clear();
                Pose(i*4+r,0,k,12,4,false);
                Pack();
            }
            for(int r=0;r<4;r++)for(int k=0;k<3;k++){
                Clear();
                Pose(i*4+r,1,k,16,8,false,true);
                Pack();
            }
            // Impact sprites are shared per page.
            using(var old=new Bitmap(root+"/HeroCombat/Dagger_"+names[i]+".png"))
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
                for(int k=104;k<110;k++){
                    Clear();
                    for(int y=0;y<160;y++)for(int x=0;x<160;x++){
                        var c=old.GetPixel(k%10*160+x,k/10*160+y);
                        if(c.A>0)Put(R((x-80)*.75),R((y-80)*.75),c.ToArgb());
                    }
                    f[111+k-104]=new Frame();
                }
            }
            SavePage(f,1600,Path.Combine(output,"Dagger_"+names[i]+".png"),writer);
        }
        for(int hood=0;hood<2;hood++){
            if(hood==1)parts=new Pixel152Parts(art,true);
            var f=new Frame[8*96];
            for(int i=0;i<8;i++){
                int first=i*96;
                BakeClip(f,first,   i,Clip.Cleave,20);
                BakeClip(f,first+20,i,Clip.Rise,22);
                BakeClip(f,first+42,i,Clip.Breaker,28);
                BakeClip(f,first+70,i,Clip.Parry,8);
                BakeClip(f,first+78,i,Clip.Charge,18);
            }
            SavePage(f,4096,Path.Combine(output,hood==0?"Crimson.png":"CrimsonDown.png"),writer);
        }
<<<<<<< Updated upstream
        SavePage(root+"/Flash/Crimson.png");
        stride.Dispose();
    }
}
'@
=======
<<<<<<< HEAD
        writer.Flush();
        File.WriteAllBytes(Path.Combine(output,"CombatFrames.bytes"),bytes.ToArray());
        using var trail=new BinaryWriter(File.Create(Path.Combine(traceDirectory,"CrimsonTips.bytes")));
        foreach(short value in swordTrace)trail.Write(value);
    }
}
'@
foreach($file in 'Pixel152Parts.cs','CombatPoses.cs','CombatInk.cs','ForgePoses.cs','GildedSteel.cs'){
    $source += "`n" + [IO.File]::ReadAllText("$PSScriptRoot/$file")
}
Add-Type -ReferencedAssemblies 'System.Collections','System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition ($source + "`n}")
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
if($Gilded){
    [DongHwa.Tools.Combat.CombatRig]::BakeBlades([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory))
    return
}
if($Awakened){
    [DongHwa.Tools.Combat.CombatRig]::BakeSeals([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory))
    return
}
if (-not $TraceDirectory) {
    $TraceDirectory=if([IO.Path]::GetFullPath($OutputDirectory) -eq [IO.Path]::GetFullPath("$ArtRoot/Flash")){"$ArtRoot/../Resources"}else{$OutputDirectory}
}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($TraceDirectory))
[DongHwa.Tools.Combat.CombatRig]::Bake([IO.Path]::GetFullPath($ArtRoot),[IO.Path]::GetFullPath($OutputDirectory),[IO.Path]::GetFullPath($TraceDirectory),$Style)
=======
        SavePage(root+"/Flash/Crimson.png");
        stride.Dispose();
    }
}
'@
>>>>>>> Stashed changes
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition ($source + [IO.File]::ReadAllText("$PSScriptRoot/Costume.cs"))
$root=(Resolve-Path "$PSScriptRoot/../Assets/_Project/Art").Path
New-Item -ItemType Directory -Force "$root/Flash" | Out-Null
[CombatRig]::Bake($root)
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
