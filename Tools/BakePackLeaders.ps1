# Pack leader's five facings + equipment layers for the 16 WolfMotion poses.
# Adapted from Tools/BakePack.ps1 @ 619de113. No source assets or git required.
# Run in PowerShell 7. The commander uses both hands to raise the horn.
param([string]$OutputDirectory = "$PSScriptRoot/../Assets/_Project/Art/Enemies/Resources")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$source=@'
using System;
using System.Drawing;
using static System.Math;

public static class PackLeaderArt {
    const int W=128, H=112;
    static Bitmap atlas;
    static int col,row;
    static bool ranger;
    static int R(double n)=>(int)Round(n);
    static void P(int x,int y,int c) {
        if(ranger) c=c switch {
            0xe29448=>0x638589,0xffdc89=>0xcbe4c1,0xb7283b=>0x294447,
            0x651933=>0x152633,0x382d3b=>0x283341,0x665264=>0x4a6672,
            _=>c
        };
        x+=16;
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
    const int ivory=0xffebc6, smoke=0x787582, chrome=0xe9dbce, blue=0x163946, teal=0x337889, ice=0x74d5d3, bronze=0x9a4b33, ember=0xf44c39;
    const int ink=0x120e1c,dark=0x201925, fur=0x382d3b,lit=0x665264,rim=0xb08d82,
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
    static void Arm(int x,int y,int hx,int hy,int s) {
        int ex=(x+hx)/2+s*4,ey=(y+hy)/2+5;
        L(x,y,ex,ey,7,ink); L(ex,ey,hx,hy,6,ink);
        L(x,y,ex,ey,5,fur); L(ex,ey,hx,hy,5,dark);
        L(x-3,y,ex-3,ey,1,lit); L(ex-3,ey,hx-3,hy,1,fur);
        for(int i=0;i<3;i++)Tuft(ex+s*3,ey+i*2,ex+s*(9-i),ey+5+i*2,3,i==0?lit:fur);
        int bx=R(.42*ex+.58*hx),by=R(.42*ey+.58*hy);
        L(ex,ey,bx,by,5,mail);
        L(ex-4,ey,bx-4,by,1,lit);
        L(bx-5,by-1,bx+5,by+1,1,gold);
        L(bx-4,by-2,bx,by-1,0,sun);
        Fill(hx,hy,5,5,ink);Fill(hx,hy-1,4,4,fur);
        for(int j=-1;j<=1;j++){
            L(hx+j*3,hy,hx+j*3+s,hy+5,1,ink);
            L(hx+j*3,hy+1,hx+j*3+s,hy+4,0,rim);
        }
    }
    static void Skull(int x,int y,double dx,double dy){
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
            int muzzle=x+tooth+R(dx*4);
            L(x+R(dx*4),y+9,muzzle+R(dx*4),y+10,5,ink);
            L(x+R(dx*4),y+5,muzzle+R(dx*5),y+6,4,rim);
            Fill(muzzle+R(dx*6),y+5,3,2,ink);
            L(muzzle-5,y+10,muzzle+4,y+10,1,0x650c28);
            L(muzzle-3,y+10,muzzle+3,y+10,0,0xd3373d);
            for(int t=-3;t<=4;t+=3) Tuft(muzzle+t,y+9,muzzle+t-1,y+11,1,0xe2bea0);
            int scar=x-7+R(dx*4);
            for(int t=0;t<2;t++){
                int a=scar+t*4;
                L(a,y-8,a-6,y+7,1,ink);
                L(a,y-8,a-6,y+7,0,0xaf3141);
                L(a-2,y-5,a-4,y-1,0,0xf18069);
            }
            for(int s=-1;s<=1;s+=2){
                if(dx>.8 && s>0)continue;
                int eye=x+R(dx*7)+s*R(6-dx*3);
                L(eye-2*s,y+2,eye+4*s,y,2,ink);
                L(eye-s,y+2,eye+2*s,y+1,1,0xf0382c);P(eye,y+1,0xffeb92);
                L(eye-2*s,y-1,eye+3*s,y-4,1,rim);
                Tuft(muzzle+s*4,y+9,muzzle+s*4-1,y+14,1,0xffedc4);
                P(muzzle+s*4-1,y+14,0xc13647);
            }
        }
        // Brass temple studs along a swept-back ridge of white fur.
        for(int s=-1;s<=1;s+=2){
            if(s>0 && dx>.82)continue;
            int x0=x+s*span-R(dx*5);
            L(x0,y-5,x0+s*2,y-9,1,ink);
            L(x0,y-5,x0+s*2,y-9,0,gold);
            P(x0,y-5,sun);
        }
        for(int i=-2;i<=2;i++){
            int nx=x+i*2-R(dx*3);
            Tuft(nx,y-6,nx-R(dx*8)+i*2,y-16+Abs(i)*2,2,lit);
            L(nx,y-7,nx-R(dx*7)+i*2,y-15+Abs(i)*2,0,i%2==0?ivory:rim);
        }
    }
    static void Commander(int dir,int f) {
        double dx=Cos(dir*PI/4),dy=-Sin(dir*PI/4);
        bool back=dy<-.25;
        double step=f>=4 && f<=7?Cos((f-4)*PI*.5):0;
        int crouch=f==1?1:f==2?5:f==3?9:f==8?6:f==11?11:f==12?5:f==13?14:f==14?23:f==15?32:f==19?14:0;
        int lean=f==9?8:f==10?6:f==11?5:f==12?-5:f==18?-4:3;
        int cx=48+R(dx*lean),y=29+crouch+R(Abs(step)*2),hip=64+crouch/2;
        if(f==14 || f==15){
            Fill(46,93,35,6,ink);Fill(45,91,33,6,dark);
            Leg(43,78,23,96,-1,-1);
            Fill(49,84,24,12,ink);Fill(49,84,22,11,fur);
            for(int i=-3;i<=3;i++){
                L(55,80+i*2,26,81+i*2,2,ink);
                L(55,80+i*2,26,81+i*2,1,i%2==0?maroon:red);
            }
            Arm(59,81,41,93,1);
            Plate(55,80,10,7,lit,true);
            Skull(72, f==14?76:83,1,0);return;
        }
        // Digitigrade legs, low tail, interlocked chest and shoulder armour.
        for(int i=0;i<=24;i++){
            int tx=48-R((.68+.55*dx)*i),ty=hip+R(i*.62+Sin(i*.17+step)*4);
            Fill(tx,ty,5-i/6,5-i/6,ink); Fill(tx,ty,4-i/6,4-i/6,i>17?lit:fur);
        }
        // Torn sash below the belt and narrow chain mail kilt.
        for(int j=-13;j<=13;j++){
            int drop=15-(int)(Abs(j)*.5);
            L(48+j,hip,48+j+R(3*step),hip+drop,1,ink);
            L(48+j,hip,48+j+R(3*step),hip+drop-2,0,j%5==0?lit:mail);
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
        for(int j=-5;j<=5;j++){
            int len=12-Abs(j)+(j+8)%3;
            L(48+j,hip,48+j+R(2*step),hip+len,0,Abs(j)==5?gold:j>0?maroon:red);
        }
        Fill(48,hip-2,3,3,sun);Fill(48,hip-2,2,2,red);
        for(int side=-1;side<=1;side+=2){
            L(cx+side*15,y+14,cx,y+26,2,ink);
            L(cx+side*15,y+14,cx,y+26,1,bronze);
            L(cx+side*15,y+13,cx,y+25,0,gold);
            P(cx+side*10,y+17,sun);
        }
        Fill(cx,y+26,3,4,mail);
        Fill(cx,y+26,2,3,gold);
        P(cx-1,y+25,sun);
        for(int s=-1;s<=1;s+=2){
            int x=cx+s*R((ranger?16:19)-dx*7);
            int hand=x+s*5+R(dx*s*step*7),z=y+35-R(dy*step*s*4);
            if(f==9 || f==10 || f==11){
                int reach=f==9?27:f==10?24:18;
                hand=cx+R(dx*reach)+s*(f==9?7:10);
                z=y+(f==9?14:f==10?22:30)+R(dy*12)+s*4;
            }
            if(f==8){hand=x+s*12;z=y+8;}
            if(f>=16){
                hand=cx+s*(f==16||f==19?20:16)+R(10*dx);
                z=y+(f==16||f==19?24:8);
            }
            if(ranger && f>=8 && f<=11){
                hand=cx+R(dx*(s==1?26:6))+s*6;
                z=y+(s<0?11:16)+R(dy*11);
            }
            Arm(x,y+14,hand,z,s);
            if(f<16){
                // Claw tips point forward with the two-hand rake.
                int swing=f==9||f==10?1:0;
                for(int j=-1;j<=1;j++){
                    int x0=hand+j*3, y0=z+3;
                    int x1=x0+R(10*dx*swing)+s*2, y1=y0+(swing>0?R(11*dy)+3:7);
                    int x2=x1-s*2, y2=y1+2;
                    L(x0,y0,x1,y1,1,ink);L(x1,y1,x2,y2,1,ink);
                    L(x0,y0,x1,y1,0,rim);L(x1,y1,x2,y2,0,ivory);
                    P(x0,y0,chrome);
                }
            }
            if(ranger){
                for(int k=-2;k<=2;k++){
                    int u=x+k*3,v=y+5+Abs(k);
                    Tuft(u,v,u+5*s,v+14-Abs(k)*2,4,ink);
                    Tuft(u,v,u+4*s,v+11-Abs(k)*2,3,k%2==0?lit:fur);
                    L(u,v,u+s*2,v+3,0,0xb6c7ad);
                }
                continue;
            }
            Fill(x,y+11,10,8,ink);
            Fill(x,y+10,9,7,mail);
            for(int j=-1;j<=1;j++)Tuft(x+j*5,y+11,x+j*6+s*3,y+1-Abs(j)*2,3,gold);
            L(x-7,y+14,x+7,y+14,1,bronze);
            L(x-7,y+13,x+5,y+13,0,gold);
            L(x-7,y+13,x-4,y+13,0,sun);
            Fill(x,y+10,3,3,bronze);P(x,y+9,sun);P(x-1,y+10,sun);
            for(int j=-1;j<=1;j++){
                int x0=x+4*j;
                Tuft(x0,y+9,x0+s*4+j*2,y-1-Abs(j)*3,3,ink);
                Tuft(x0,y+9,x0+s*4+j*2,y+1-Abs(j)*3,2,smoke);
                L(x0-1,y+8,x0+s*4+j*2,y+2-Abs(j)*3,0,chrome);
            }
        }
        if(back){
            for(int pass=0;pass<2;pass++)for(int j=-14;j<=14;j++){
                int len=30-Abs(j)/2+(j+20)%4;
                if(pass==0)L(cx+j,y+10,cx+j-R(dx*6),y+len,1,ink);
                else L(cx+j,y+10,cx+j-R(dx*6),y+len-2,0,j%5==0 || j>7?maroon:red);
            }
            {
                for(int s=-1;s<=1;s+=2)L(cx+s*7,y+17,cx,y+26,1,gold);
                L(cx,y+15,cx,y+22,1,sun);
            }
        }
        if(ranger){
            // Quiver points away from the bow arm. Fletching stands clear of the ears.
            int q=cx-21-R(dx*3), tip=y+4;
            for(int j=-1;j<=1;j++){
                int u=q+j*4,v=tip-15+Abs(j)*3;
                L(u,v,q+6+j*3,tip+10,1,ink);
                L(u,v,q+6+j*3,tip+10,0,rim);
                Tuft(u,v+7,u-3,v,2,0x74a5a1);
                L(u-2,v,u,v+4,0,0xcae1bc);
            }
            L(q+3,tip+3,q+13,tip+29,7,ink);
            L(q+3,tip+3,q+13,tip+29,5,0x492c35);
            L(q,tip+4,q+7,tip+24,1,0x92534c);
            L(q-3,tip+5,q+9,tip+1,1,gold);
            if(back) L(q+12,tip+19,cx+15,y+10,2,0x472331);
        }
        int nx=cx+R(dx*8);
        Skull(nx,y,dx,dy);
        if(f>=16){
            int ny=y+(f==16||f==19?23:9);
            if(!back){
                // Split ox horn, mouth at the narrow end.
                int hx=nx+R(dx*10),hy=ny;
                for(int i=0;i<=25;i++){
                    int x=hx+i,y0=hy-i*i/35;
                    int r=2+i*i/95;
                    L(x,y0-r-1,x,y0+r+1,0,ink);
                    L(x,y0-r,x,y0+r,0,i%8==0?gold:bronze);
                    L(x,y0-r,x,y0-r+1,0,i%8==0?ivory:gold);
                    L(x,y0+r-1,x,y0+r,0,mail);
                }
                Fill(hx+25,hy-18,4,9,ink);Fill(hx+25,hy-18,3,8,gold);
                Fill(hx+26,hy-18,2,6,maroon);
                L(hx+24,hy-25,hx+26,hy-26,0,ivory);
            }
            else {
                // The back of the head hides the mouthpiece. Show the bell
                // over one shoulder so a signal reads from the north as well.
                int hx=nx+10,hy=ny-7;
                for(int i=0;i<=22;i++){
                    int px=hx+i,py=hy-i*i/28;
                    int r=2+i*i/90;
                    L(px,py-r-1,px,py+r+1,0,ink);
                    L(px,py-r,px,py+r,0,bronze);
                    L(px,py-r,px,py-r+2,0,i%7==0?ivory:gold);
                    L(px,py+r-2,px,py+r,0,mail);
                }
                int x=hx+21,z=hy-17;
                L(x-6,z-4,x+5,z+6,2,ink);
                L(x-6,z-4,x+5,z+6,1,gold);
                L(x-6,z-5,x+4,z+4,0,sun);
                P(x-1,z-1,ivory);
            }
            if(f==18) for(int s=-1;s<=1;s+=2)for(int i=0;i<2;i++)
                for(int k=-8;k<=8;k++)P(nx+s*(20+i*4-k*k/14+(s>0&&back?17:0)),y-7+k,i==0?sun:gold);
        }
    }
    // Pivots relative to each 80 x 64 pose. Points travel with the nose,
    // shoulder and landing frames rather than hovering at fixed heights.
    static readonly int[] EyeX={19,17,16,18,16,15,16,15,19,16,16,17,23,17,24,24};
    static readonly int[] EyeY={37,52,48,52,38,41,39,39,43,27,32,47,25,42,48,53};
    static readonly int[] Spine={24,29,30,35,27,28,26,27,30,20,21,30,21,26,33,41};
    static void Plate(int x,int y,int w,int h,int metal,bool spikes){
        Fill(x,y,w+1,h+1,ink);
        Fill(x,y,w,h,mail);
        Fill(x,y-1,w-1,h-1,lit);
        Fill(x,y-2,w-2,h-2,metal);
        L(x-w+2,y-h+3,x-2,y-h,0,chrome);
        for(int i=-w+1;i<=w-1;i++){
            int u=y+(int)(h*(1-Abs(i)*.45/w));
            P(x+i,u,ink);P(x+i,u-1,smoke);
            if(i%5==0){P(x+i,u-3,ink);P(x+i,u-4,gold);}
        }
        if(!spikes)return;
        for(int i=0;i<=2;i++){
            int sx=x-(w-3)+i*(w-3),sy=y-h+3+i%2;
            Tuft(sx,sy,sx+5,sy-9+i,3,ink);
            Tuft(sx,sy,sx+5,sy-7+i,2,smoke);
            L(sx-1,sy,sx+4,sy-7+i,0,ivory);
        }
    }
    static void Gear(int type,int f){
        int x=8+EyeX[f],y=39+EyeY[f],sx=8+34,sy=39+Spine[f];
        int fall=f>=14?6:0;
        if(f==12) sx-=1;
        if(f==9 ||f==10) sx-=4;
        if(type==0){
            for(int s=0;s<2;s++){
                int len=s==0?31:24;
                for(int i=len;i>=0;i--){
                    int px=sx+i+1,py=sy+9-R(i*.32)+R(2*Sin(i*.23+f*1.3))+s*6+fall;
                    int h=4-i*3/len;
                    L(px,py-h-1,px,py+h+1,0,ink);
                }
                for(int i=len;i>=0;i--){
                    int px=sx+i+1,py=sy+9-R(i*.32)+R(2*Sin(i*.23+f*1.3))+s*6+fall;
                    int h=4-i*3/len;
                    L(px,py-h,px,py+h,0,blue);
                    L(px,py-h,px,py+h-2,0,s==0?teal:blue);
                    P(px,py-h,(len-i)%7==0?ivory:ice);
                    if(i==len-2)P(px,py,chrome);
                }
            }
            L(sx,sy+3,x+5,y+8,4,ink);L(sx,sy+3,x+5,y+8,3,blue);
            L(sx-1,sy+3,x+4,y+7,2,teal);L(sx-3,sy+3,x+3,y+6,0,ice);
            int x0=(x+5+sx)/2,y0=(sy+y+11)/2;
            Fill(x0,y0,4,5,ink);Fill(x0,y0,3,4,bronze);Fill(x0,y0,2,3,gold);
            L(x0-1,y0-1,x0+1,y0-1,0,ivory);P(x0,y0,teal);
        }
        if(type==1){
            L(sx-2,sy+6,sx+17,sy+20,2,ink);L(sx-2,sy+6,sx+17,sy+20,1,bronze);
            L(sx-3,sy+6,sx+16,sy+20,0,gold);
            Plate(sx+14,sy+8,8,5,smoke,false);
            Plate(sx+4,sy+6,10,7,smoke,true);
            Plate(sx-3,sy+11,8,7,lit,false);
            L(x-4,y-2,x+5,y-6,3,ink);L(x-4,y-2,x+5,y-6,2,smoke);L(x-4,y-3,x+4,y-7,0,chrome);
            L(x-5,y-2,x-7,y+4,1,ink);L(x-6,y-2,x-8,y+4,0,chrome);
            P(x+2,y-4,sun);
        }
        if(type==2){
            for(int j=0;j<4;j++){
                int px=sx+16-j*6,py=sy+2+j*2;
                Tuft(px,py+6,px+12,py-7,7,ink);
                Tuft(px,py+5,px+10,py-6,6,maroon);
                Tuft(px,py+3,px+9,py-5,4,red);
                L(px-2,py+1,px+9,py-5,0,ember);
            }
            Plate(sx-1,sy+10,8,6,maroon,false);
            for(int i=-1;i<=1;i++)L(sx-4+i*3,sy+7,sx-2+i*3,sy+11,0,gold);
            for(int i=0;i<=1;i++){
                int hx=x+i*6,hy=y-4+i*3;
                L(hx,hy,hx+4,hy-13,2,ink);L(hx+4,hy-13,hx+16,hy-22,1,ink);
                L(hx,hy,hx+4,hy-13,1,bronze);L(hx+4,hy-13,hx+16,hy-22,0,chrome);
                L(hx-1,hy,hx+3,hy-13,0,ivory);
                L(hx+5,hy-14,hx+4,hy-22,1,ink);L(hx+5,hy-14,hx+4,hy-22,0,ivory);
                L(hx+10,hy-17,hx+11,hy-25,0,ivory);
                L(hx+2,hy-9,hx+10,hy-10,0,gold);
            }
            Fill(x+2,y-3,3,3,ink);Fill(x+2,y-3,2,2,gold);P(x+2,y-3,red);
        }
    }
    // Unbroken line at the signal's crest, interrupted inner ring and four
    // broken cardinal marks. Used for the horn as well as its landing site.
    static void Signal(){
        for(int y=-48;y<=48;y++)for(int x=-48;x<=48;x++){
            double r=Sqrt(x*x+y*y);
            int small=Min(Abs(x),Abs(y)), large=Max(Abs(x),Abs(y));
            if(r>36 && r<=39)P(x+48,y+55,bronze);
            if(r>32 && r<=33.5 && small>9)P(x+48,y+55,gold);
            if(r>37 && r<=38)P(x+48,y+55,sun);
            if(small<5 && Abs(large-39)+small*2<9)P(x+48,y+55,sun);
            if(small<3 && Abs(large-39)+small*2<5)P(x+48,y+55,ivory);
        }
    }
    static void Chevron(int x,int h,int w,int metal){
        // Dark keyline against the claret ground fill. The upper edge alone
        // catches the same ivory highlight as the king's engraved spear.
        for(int side=-1;side<=1;side+=2){
            int y=55+side*h;
            L(x-w,y,x+w,55,4,ink);
            L(x-w,y,x+w,55,3,bronze);
            L(x-w+1,y-side,x+w+1,55,2,metal);
            L(x-w+2,y-side,x+w+2,55,0,ivory);
        }
    }
    static void Arrow(int type){
        if(type==0){
            Chevron(45,29,17,gold);
            for(int i=-1;i<=1;i++){
                L(37+i*3,54,23+i*3,54,3,ink);
                L(37+i*3,54,23+i*3,54,1,bronze);
            }
            L(18,54,41,54,1,sun);
            L(44,47,51,54,1,ink);
            L(44,61,51,54,1,ink);
        }
        else if(type==1){
            Chevron(34,20,11,sun);
            Chevron(62,20,11,sun);
        }
        else Chevron(48,20,11,sun);
    }
    public static void Bake(string path){
        ranger=false;
        using(atlas=new Bitmap(20*W,8*H)){
            for(int r=0;r<8;r++)for(int f=0;f<(r<5?20:16);f++){
                col=f;row=r;
                if (r<5)Commander(r-2,f);
                else Gear(r-5,f);
            }
            col=16;row=5;Signal();
            for(col=17;col<=19;col++) Arrow(col-17);
            atlas.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
        ranger=true;
        using(atlas=new Bitmap(20*W,5*H)){
            for(row=0;row<5;row++)for(col=0;col<20;col++) Commander(row-2,col);
            atlas.Save(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),"BriarArchers.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
'@
Add-Type -ReferencedAssemblies 'System.Drawing.Common','System.Drawing.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus' -TypeDefinition $source
[PackLeaderArt]::Bake((Join-Path $OutputDirectory 'PackLeaders.png'))
