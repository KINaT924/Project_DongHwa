using static System.Math;

namespace DongHwa.Zone
{
    sealed partial class KingWoodcut
    {
        void Throne()
        {
            Shape(Black,121,66,130,72,144,63,162,72,177,63,190,72,199,66,205,118,115,118);
            for(int s=-1;s<=1;s+=2)
            {
                int X(int d)=>160+s*d;
                for(int j=0;j<3;j++)
                {
                    int x=X(32+j*7),top=48+j*6;
                    Shape(Black,x,top,x-4,top+18,x-3,111,x+4,111,x+4,top+18);
                    Line(x,top,x-s*3,top+17,Brass);
                    Jewel(x,top+19,2,4,Rust);
                }
                Shape(Black,X(39),120,X(55),111,X(55),92,X(48),91,X(48),86,X(63),86,
                    X(63),94,X(59),96,X(59),120,X(72),121,X(72),128,X(106),133,160,133,160,120);
                Line(X(62),86,X(48),86,Brass);
                Jewel(X(56),87,6,6,Rust);
                Jewel(X(56),87,4,5,Ink);
                Jewel(X(56),87,2,4,Blood);
                Dot(X(55),85,Gold);
                Line(X(57),97,X(57),117,Rust);
                Line(X(55),96,X(55),112,Wine);
                Line(X(58),119,X(23),119,Rust);
                Line(X(72),125,X(13),125,Wine);
            }
            // Ragged mantle, two sleeves and claws hanging over the rails.
            Shape(Black,104,109,116,80,133,74,141,65,164,58,179,70,198,79,214,107,
                202,104,213,118,179,124,147,120,109,122,121,108);
            for(int s=-1;s<=1;s+=2)
            {
                int X(int u)=>160+s*u;
                Shape(Ink,X(16),72,X(42),81,X(49),100,X(38),94,X(24),98);
                Line(X(18),72,X(41),80,Rust);
                Line(X(26),77,X(38),81,Coral);
                Line(X(20),79,X(34),91,Wine);
                Line(X(20),82,X(27),92,Rust);
                for(int j=0;j<4;j++)
                {
                    int x=X(38+j*4);
                    Line(x,92+j,x+s*2,101+j,Black);
                    Line(x+s*2,101+j,x,105+j*2,Brass);
                }
                for(int j=0;j<5;j++)
                {
                    int x=X(5+j*4),y=96-j*2;
                    Jewel(x,y,2,2,Rust);
                    Dot(x,y-1,Gold);
                }
            }
            Jewel(160,99,6,10,Brass);
            Jewel(160,99,5,8,Wine);
            Jewel(160,99,3,6,Red);
            Jewel(159,96,1,2,Bone);
        }

        void Wolf()
        {
            // Stepped silhouette of ears, nape, muzzle and the open jaw.
            Shape(Black,136,78,144,68,130,72,142,58,130,62,141,51,133,50,
                146,46,140,30,156,40,161,32,163,40,171,37,172,40,181,31,
                182,26,188,24,192,28,191,33,184,45,178,51,177,55,
                186,52,195,39,198,43,191,57,178,65,181,74,174,70,
                178,84,167,78,161,93,151,80,148,88,145,76);
            Shape(0x351324,142,58,136,62,150,51,147,59,151,58,138,70,145,59);
            Shape(0x371324,146,47,143,35,153,43,148,41);
            Shape(0x401328,151,67,155,75,162,86,165,74,160,78);
            Shape(Wine,163,60,171,65,185,58,174,70);
            Shape(0x411224,157,46,169,40,162,47,171,45,177,44,156,54,162,48);
            Line(142,31,153,38,Rust);
            Line(146,46,136,50,Blood);
            Line(171,41,181,32,Brass);
            Line(183,27,188,26,Rust);
            Line(196,45,190,56,Rust);
            Line(190,56,183,60,Blood);
            Line(164,47,171,43,Red);
            Line(165,47,169,45,Bone);
            Shape(Bone,186,41,188,43,187,46,184,44);
            Line(182,48,183,51,Gold);
            Line(192,49,191,46,Bone);
            Line(178,56,187,53,Red);
            Line(169,58,174,63,Blood);
            Line(153,60,148,68,Wine);
        }
        void Howl(double t)
        {
            double lift=Ease(.035,.34,t)*Ease(1.04,.78,t);
            double angle=.41-.55*lift;
            double cos=Cos(angle),sin=Sin(angle);
            for(int y=13;y<104;y++)
            for(int x=114;x<215;x++)
            {
                int dx=x-160,dy=y-69;
                int u=160+R(dx*cos+dy*sin);
                int v=69+R(dy*cos-dx*sin);
                if ((uint)v>=H) continue;
                int c=detail[u+v*W];
                if (c!=0) Dot(x,y,c);
            }
            for(int i=0;i<3;i++)
            {
                double u=Ease(.24+i*.079,.58+i*.091,t);
                if (u<=0 || u>=1) continue;
                int d=R(5+u*34);
                for(int j=-7;j<11;j++)
                    Dot(188+d-j*j/30,26-d/3+j,u<.6 ? Gold : Red);
            }
            Glint(164,45,R((1-Ease(0,.12,Abs(t-.39)))*4));
        }

        void Diadem()
        {
            for(int s=-1;s<=1;s+=2)
            {
                int X(int u)=>160+s*u;
                Shape(Black,X(82),38,X(43),67,X(44),25,X(15),61,X(0),20,
                    X(0),114,X(62),101);
                Shape(Rust,X(78),44,X(42),70,X(43),31,X(17),64,X(0),26,
                    X(0),109,X(62),99);
                Shape(Brass,X(77),46,X(43),72,X(23),77,X(40),34,X(39),74,X(19),64,
                    X(0),28,X(0),98,X(57),92);
                Shape(0x57202a,X(73),51,X(52),74,X(65),78);
                Shape(Wine,X(41),42,X(34),70,X(46),77);
                Shape(0x702932,X(0),32,X(16),71,X(0),81);
                Line(X(78),44,X(63),86,Gold);
                Line(X(76),46,X(43),71,Bone);
                Line(X(42),32,X(22),66,Gold);
                Line(X(0),24,X(17),64,Bone);
                Line(X(1),32,X(1),67,Rust);
                for(int i=0;i<3;i++)
                {
                    int x=X(i==0 ? 0 : i==1 ? 43 : 79),y=i==0 ? 23 : i==1 ? 31 : 42;
                    Jewel(x,y,5,5,Black);
                    Jewel(x,y-1,4,4,Gold);
                    Jewel(x,y,2,3,Brass);
                    Dot(x-1,y-2,Bone);
                }
            }
            for(int dx=-65;dx<=65;dx++)
            {
                int y=R(81-dx*dx*.0029);
                for(int j=0;j<29;j++)
                {
                    int c=j<2 || j>=27 ? Black : j==2 ? Bone : j<5 ? Gold :
                        j==5 || j==24 ? Brass : j is 6 or 23 ? Black :
                        j==25 ? Gold : j>=7 && j<=14 ? 0xab5633 : Rust;
                    Dot(160+dx,y+j,c);
                }
            }
            for(int i=-5;i<=5;i++)
            {
                int x=160+i*11,y=95-R(i*i*.36);
                if (Abs(i)==3)
                {
                    Jewel(x,y,9,12,Ink);
                    Jewel(x,y,7,10,Gold);
                    Jewel(x,y,6,8,Wine);
                    Jewel(x,y-1,4,6,Blood);
                    Jewel(x-1,y-3,2,2,Coral);
                }
                else
                {
                    Jewel(x,y,3,4,Ink);
                    Jewel(x,y-1,2,3,Brass);
                    Dot(x-1,y-2,Bone);
                }
            }
            Jewel(160,88,25,32,Black);
            Jewel(160,88,22,30,Brass);
            Jewel(160,88,20,27,Gold);
            Jewel(160,88,18,25,Ink);
            Jewel(160,88,16,21,Wine);
            Shape(Blood,160,68,174,87,159,102,147,88);
            Shape(Red,158,71,164,87,147,88);
            Line(148,87,159,71,Bone);
            Line(164,88,171,89,Coral);
        }
        static int Fault(int y) => 160+R(3*Sin(y*.31)+1.8*Sin(y*.83));

        void BreakCrown(double t)
        {
            double part=Ease(.42,.77,t);
            double spin=.31*part;
            int split=R(part*31),drop=R(24*part*part-12*part);
            int length=R(121*Ease(.16,.46,t));
            if (part>0)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    int x=160+s*14;
                    Line(x-s*9,78,x+s*9,70,Wine);
                    Line(x-s*7,78,x+s*6,73,Blood);
                    Jewel(x,76,4,R(part*3)+1,Red);
                    Jewel(x,76,1,2,Bone);
                    Line(x,80,x,80+R(12*part),Blood);
                }
            }
            for (int s=-1;s<=1;s+=2)
            {
                double cs=Cos(spin),sn=Sin(spin)*s;
                int cx=160+40*s;
                for(int y=8;y<137;y++)
                for(int x=cx-72;x<=cx+72;x++)
                {
                    int dx=x-cx,dy=y-83-drop;
                    int u=cx+R(dx*cs+dy*sn),v=83+R(dy*cs-dx*sn);
                    if ((uint)v>=H) continue;
                    int c=detail[u+v*W];
                    if (c==0) continue;
                    int edge=u-Fault(v);
                    if (s==-1 ? edge>=0 : edge<0) continue;
                    if (v<=length+17 && Abs(edge)<3)
                        c=Abs(edge)<=1 ? (t<.53 && flashes ? Bone : Red) : Wine;
                    Dot(x+s*split,y,c);
                }
            }
            Glint(160,83,R(11*(1-Ease(.0,.1,Abs(t-.425)))));
            if (part<=0) return;
            double spread=Ease(.42,.94,t);
            for(int i=0;i<27;i++)
            {
                int dx=Noise(i,4)-128,dy=Noise(i,48)%86;
                int x=160+R(spread*dx),y=76-R(dy*spread)+R(79*spread*spread);
                if (y>133 || y<8) continue;
                int c=i%3==0 ? Red : i%3==1 ? Gold : Brass;
                Jewel(x,y,1+i%2,1+i%4,c);
                Dot(x-1,y-1,Bone);
            }
        }
    }
}
