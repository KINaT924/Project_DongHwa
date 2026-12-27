# Two ranks, five views each. Mirror the eastward rows for west.
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.Drawing;
using static System.Math;

public class PackArtist {
    const int W=96, H=112;
    static Bitmap atlas;
    static int col,row;
    static int R(double n)=>(int)Round(n);
    static void P(int x,int y,int c) {
        if(x<0 || x>=W || y<0 || y>=H) return;
        atlas.SetPixel(col*W+x,row*H+y,Color.FromArgb(255,c>>16,(c>>8)&255,c&255));
    }
    static void L(int x,int y,int a,int b,int r,int c) {
        int n=Max(1,Max(Abs(x-a),Abs(y-b)));
        for(int i=0;i<=n;i++) {
            int u=x+R((a-x)*(double)i/n),v=y+R((b-y)*(double)i/n);
            for(int j=-r;j<=r;j++)for(int k=-r;k<=r;k++)
                if(k*k+j*j<=r*r+1)P(u+k,v+j,c);
        }
    }
    static void Fill(int x,int y,int w,int h,int c){
        for(int j=-h;j<=h;j++){
            int v=R(w*Sqrt(Max(0,1-j*j/(double)(h*h))));
            for(int i=-v;i<=v;i++)P(x+i,y+j,c);
        }
    }
    static void Tuft(int x,int y,int a,int b,int w,int c){
        for(int j=-w;j<=w;j++)L(x+j,y,a,b,0,c);
    }
    const int ink=0x1a1223,dark=0x2d2238, fur=0x453951,lit=0x716178,rim=0xb6958e,
        mail=0x272334,gold=0xe29448,sun=0xffdc89,red=0xb7283b,maroon=0x651933;
    static void Leg(int x,int y,int foot,int floor,int s,int dx){
        int knee=x+dx*5+s*4,ankle=foot-dx*4;
        L(x,y,knee,y+12,7,ink);
        L(knee,y+12,ankle,floor-10,5,ink);
        L(ankle,floor-10,foot,floor-3,4,ink);
        L(x,y,knee,y+12,5,fur);
        L(knee-1,y+12,ankle-1,floor-9,3,dark);
        L(ankle,floor-10,foot,floor-3,3,fur);
        L(knee-3,y+8,knee-2,y+14,1,lit);
        L(ankle-3,floor-11,ankle+3,floor-12,1,mail);
        L(ankle-3,floor-12,ankle+2,floor-13,0,gold);
        for(int i=-1;i<=1;i++){
            int t=foot+i*3+dx*3;
            L(foot+i*2,floor-5,t,floor-2,2,ink);
            L(t-1,floor-4,t,floor-2,1,fur);
            P(t,floor-1,rim);
        }
    }
    static void Arm(int x,int y,int hx,int hy,int s,bool king) {
        int ex=(x+hx)/2+s*4,ey=(y+hy)/2+5;
        L(x,y,ex,ey,7,ink); L(ex,ey,hx,hy,6,ink);
        L(x,y,ex,ey,5,fur); L(ex,ey,hx,hy,5,dark);
        L(x-3,y,ex-3,ey,1,lit); L(ex-3,ey,hx-3,hy,1,fur);
        for(int i=0;i<3;i++)Tuft(ex+s*3,ey+i*2,ex+s*(9-i),ey+5+i*2,3,i==0?lit:fur);
        int bx=R(.42*ex+.58*hx),by=R(.42*ey+.58*hy);
        L(ex,ey,bx,by,5,mail);
        L(ex-4,ey,bx-4,by,1,lit);
        L(bx-5,by-1,bx+5,by+1,1,king?gold:rim);
        L(bx-4,by-2,bx,by-1,0,king?sun:lit);
        Fill(hx,hy,5,5,ink);Fill(hx,hy-1,4,4,fur);
        for(int j=-1;j<=1;j++){
            L(hx+j*3,hy,hx+j*3+s,hy+5,1,ink);
            L(hx+j*3,hy+1,hx+j*3+s,hy+4,0,rim);
        }
    }
    static void Skull(int x,int y,double dx,double dy,bool king){
        bool back=dy<-.25;
        int span=R(8-3*dx), tooth=R(11*dx);
        Fill(x,y+4,13,14,ink);
        for(int s=-1;s<=1;s+=2){
            int ear=x+span*s-R(dx*4);
            Tuft(ear,y-3,ear+s*5-3,y-17,6,ink);
            Tuft(ear,y-3,ear+s*5-3,y-14,4,lit);
            Tuft(ear,y-3,ear+s*5-3,y-12,3,back?fur:maroon);
        }
        Fill(x,y+3,12,13,fur);
        Fill(x,y,10,9,lit);
        for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++){
            int q=x+s*(9-i*2)-R(dx*2);
            Tuft(q,y+i*3,q+s*8-R(dx*3),y+8+i*3,5,ink);
            Tuft(q,y+i*3,q+s*7-R(dx*3),y+6+i*3,4,i%2==0?lit:fur);
        }
        if(back){
            for(int j=-2;j<=2;j++){
                int px=x+j*4;
                Tuft(px,y-3,px-j,y+15-Abs(j)*2,4,dark);
                Tuft(px,y-5,px-j,y+10-Abs(j)*2,3,fur);
                L(px-1,y-6,px,y-2,0,rim);
            }
            if(dx>.45){L(x+10,y+4,x+16,y+5,2,ink);P(x+12,y+1,0xff5839);}
        }else{
            int muzzle=x+tooth;
            L(x+R(dx*4),y+9,muzzle+R(dx*4),y+10,5,ink);
            L(x+R(dx*4),y+5,muzzle+R(dx*5),y+6,4,rim);
            Fill(muzzle+R(dx*6),y+5,3,2,ink);
            L(muzzle-3,y+10,muzzle+3,y+10,0,0xd3373d);
            for(int s=-1;s<=1;s+=2){
                if(dx>.8 && s>0)continue;
                int eye=x+R(dx*7)+s*R(6-dx*3);
                L(eye-2*s,y+2,eye+4*s,y,2,ink);
                L(eye-s,y+2,eye+2*s,y+1,1,0xf0382c);P(eye,y+1,0xffeb92);
                L(eye-2*s,y-1,eye+3*s,y-4,1,rim);
                Tuft(muzzle+s*3,y+9,muzzle+s*3,y+13,1,0xffedc4);
            }
        }
        if(king){
            for(int i=-2;i<=2;i++){
                int tip=y-17+Abs(i)*2;
                Tuft(x+i*4,y-6,x+i*5,tip,3,ink);
                Tuft(x+i*4,y-6,x+i*5,tip+1,2,gold);
                L(x+i*4-1,y-7,x+i*5,tip+2,0,sun);
            }
            L(x-10,y-6,x+10,y-6,2,ink);
            L(x-9,y-6,x+9,y-6,1,gold);
            Fill(x,y-6,2,3,red);P(x-1,y-7,0xffb556);
        }
    }
    static void Pose(int dir,bool king,int f) {
        double dx=Cos(dir*PI/4),dy=-Sin(dir*PI/4);
        bool back=dy<-.25;
        double step=f>=4 && f<=7?Cos((f-4)*PI*.5):0;
        int crouch=f==1?1:f==2?5:f==3?9:f==8?6:f==11?11:f==12?5:f==13?14:f==14?23:f==15?32:f==19?14:0;
        int lean=f==9 || f==10?8:f==11?5:f==12?-5:3;
        int cx=48+R(dx*lean),y=29+crouch+R(Abs(step)*2),hip=64+crouch/2;
        if(f==14 || f==15){
            Fill(46,93,35,6,ink);Fill(45,91,33,6,dark);
            Leg(43,84,23,99,-1,-1);Arm(60,90,68,93,1,king);
            Skull(68, f==14?76:83,1,0,king);return;
        }
        // Digitigrade legs, low tail, interlocked chest and shoulder armour.
        for(int i=0;i<=24;i++){
            int tx=48-R((.68+.55*dx)*i),ty=hip+R(i*.62+Sin(i*.17+step)*4);
            Fill(tx,ty,5-i/6,5-i/6,ink); Fill(tx,ty,4-i/6,4-i/6,i>17?lit:fur);
        }
        for(int s=-1;s<=1;s+=2){
            int stride=R(step*s*10);
            Leg(48+s*6,hip-5,48+s*R(12-6*dx)+R(stride*dx),100-(s<0?R(3*dx):0)+R(stride*dy*.45)-crouch/8,s,R(dx));
        }
        Fill(48,hip-6,14,13,ink);
        L(48,hip-10,cx,y+15,14,ink);
        L(48,hip-10,cx,y+13,12,fur);
        Fill(cx,y+13,22,15,ink);Fill(cx,y+13,20,14,fur);
        for(int i=-3;i<=3;i++)Tuft(cx+i*4,y+10,cx+i*3,y+28-Abs(i)*2,5,i%2==0?lit:dark);
        L(36,hip-2,60,hip-2,3,ink);L(36,hip-3,60,hip-3,1,gold);
        Fill(48,hip-2,3,3,sun);Fill(48,hip-2,2,2,red);
        for(int s=-1;s<=1;s+=2){
            int x=cx+s*R(19-dx*7);
            int hand=x+s*5+R(dx*s*step*7),z=y+35-R(dy*step*s*4);
            if(king && s>0 && back) { hand=69; z=63; }
            if(f==9 || f==10 || f==11){ hand=cx+R(dx*30)+s*9; z=y+18+R(dy*14)+s*4; }
            if(f==8 || f==16){hand=x+s*10;z=y+8;}
            if(f==17 || f==18 || f==19){
                hand=cx+s*18; z=y+(f==17?14:f==18?-7:30);
            }
            Arm(x,y+14,hand,z,s,king);
            Fill(x,y+11,10,8,ink);
            Fill(x,y+10,9,7,king?maroon:mail);
            for(int j=-1;j<=1;j++)Tuft(x+j*5,y+11,x+j*6+s*3,y+1-Abs(j)*2,3,king?gold:lit);
            L(x-7,y+14,x+7,y+14,1,king?sun:rim);
        }
        if(back){
            for(int pass=0;pass<2;pass++)for(int j=-14;j<=14;j++){
                int len=30-Abs(j)/2+(j+20)%4;
                if(pass==0)L(cx+j,y+10,cx+j-R(dx*6),y+len,1,ink);
                else L(cx+j,y+10,cx+j-R(dx*6),y+len-2,0,king?(j%5==0 || j>7?maroon:red):dark);
            }
            if(king){
                for(int s=-1;s<=1;s+=2)L(cx+s*7,y+17,cx,y+26,1,gold);
                L(cx,y+15,cx,y+22,1,sun);
            }
        }
        Skull(cx+R(dx*8),y,dx,dy,king);
        if(f==16){ // Raised muzzle and ripples mark a pack call.
            for(int s=-1;s<=1;s+=2)for(int i=0;i<2;i++)
                for(int k=-7;k<=7;k++)P(cx+s*(20+i*4-k*k/12),y-5+k,sun);
        }
    }
    public static void Bake(string path){
        using(atlas=new Bitmap(20*W,10*H)){
            for(int r=0;r<10;r++)for(int f=0;f<20;f++){
                col=f;row=r;Pose(r%5-2,r>=5,f);
            }
            atlas.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition $source
[PackArtist]::Bake((Join-Path $PSScriptRoot '../Assets/_Project/Art/Enemies/Resources/Werewolves.png'))
