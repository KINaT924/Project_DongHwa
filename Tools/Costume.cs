// Shared hand-drawn parts for the walking and combat rigs, at 32 texels per unit.
public static class Costume
{
    public static Color Ink(char c){
        int h=c switch {
            'k'=>0x251f21,'t'=>0x483c41,'h'=>0x78656b,
            'p'=>0xecaf91,'f'=>0xffd9bc,'m'=>0xc67e64,'r'=>0x503428,'b'=>0xa77250,'w'=>0xfff6e8,
            'u'=>0x203941,'s'=>0x507a7d,'a'=>0x789fa1,'z'=>0x355b60,
            'c'=>0xffe9cd,'d'=>0xc0a48e,'j'=>0x997764,'g'=>0xe7b580,
            'i'=>0x242333,'n'=>0x39384e,'v'=>0x49465f,'l'=>0x58546e,'q'=>0x736e87,
            'o'=>0x875b40,'e'=>0x593c2f,'x'=>0x3e2c28,
            'K'=>0x381626,'D'=>0x661931,'S'=>0x8a2036,'R'=>0xb52a3b,'L'=>0xd64843,'H'=>0xf47753,'G'=>0xf3b569,
            _=>throw new ArgumentException("Unknown swatch "+c)
        };
        return Color.FromArgb(255,h>>16,(h>>8)&255,h&255);
    }
    static readonly string[] Skirt={
        ".........kkiiinivvnvkk....",
        "........kknnniilknknnk....",
        ".......kknnnilliknlvvk....",
        "......kknnniillinnlvvvk...",
        ".....kknnniillvinnlivvk...",
        "....kknnniilliivlllivvk...",
        "...knnnniiiilllivnllivvk..",
        "..kknnniiillliivllliivvk..",
        ".kklvvniinnllliivllliivnk.",
        ".klliiiinnnlliinvlliiivnk.",
        ".klviiinnnllliinvlliiilnk.",
        "..kiiinnnllliinnlllinivnk.",
        "...knnnnnllliinnlliinilk..",
        "...knnniillliinllliinkk...",
        "...knniiiiiliinllliikk....",
        "....kkiiik.kkkllllkk......",
        "......kkk.....kkkk........"
    };
    static readonly string[] Flared={
        ".......kknivlinvlnikk......",
        "......kknivllinvlnivkk.....",
        "......knnivllinvlnivnk.....",
        ".....kknivlllinvllnivk.....",
        ".....knnivlliinvllnivnk....",
        "....kknnillliinvllniivk....",
        "...kknniillliinvlllnivnk...",
        "..kknnniillliinvlllnivvnk..",
        ".kknnviillliinnvlllnivvnkk.",
        ".klvviilllliinnvlllnniivlk.",
        ".klniiilllliinnvllllniivlk.",
        "..kiinillliiinnvllllniink..",
        "..kniinllliinnnvllllniiik..",
        "...kkinnlliininiillniink...",
        ".....kkkliiknnniillnkkk....",
        "........kkkkiiiiikkk.......",
        "............kkkkk.........."
    };
    static readonly string[] Vest={
        ".kinncccnnk.",
        ".kinlvclvvk.",
        ".kinvvlvvvk.",
        ".kiinvvgnik.",
        "..kiinnnnk..",
        "..kinnngnk..",
        "..kinnnnnk..",
        ".kinvnngvnk.",
        "kivvvvvvvnk.",
        "kiinnvvnkink",
        "kk..kiik.kk.",
        ".....kk....."
    };
    // The two bands at the neck overlap the blouse. Rows preserve discrete folds.
    static readonly string[] Wrap={
        "...uu...uu....uu.",
        "..usauuussuuusau.",
        ".usssaausssaassu.",
        "uussuuaaaauussaau",
        "ussssaauuuuaaaau.",
        ".uussuussaaaaau..",
        "...uuuuussssuu...",
        "........uuu......"
    };
    static readonly string[] BackWrap={
        "....uu.......uu...",
        "..uussuuuuuussuu..",
        ".uusaasssssaaassu.",
        "uusssuuuaaaauussu.",
        "uussaassuuuussaau.",
        ".uussuuassssaauu..",
        "...uuuuussssuu....",
        ".......uuuuu......"
    };
    static readonly string[] Streamers={
        ".....uuuuuuu................",
        "....ussssssauu..............",
        "...usccsssssssu.............",
        "..ussccssssssssuu...........",
        ".usccsscczssssssuuuuuuu.....",
        ".uzccssccuuzssssssssssauuu..",
        "uzsssccuu..uuzsssssssssaasu.",
        "uzsssccu......uzzzsssssuuusu",
        "uzu.uuuuzsssssssssssssssauu.",
        "uu.....usccssssssssszsauuu..",
        "......ussccsssssssssuuu.....",
        ".....usccssccssssuuu........",
        ".....uzccssccuuuu...........",
        "....uzsssccuu...............",
        "....uzssucc.................",
        "....uzu.....................",
        "....uu......................"
    };
    static readonly string[] BootFront={
        ".kfffk.",
        ".kfffk.",
        ".kpfpk.",
        "keeeexk",
        "kogggxk",
        "kogegek",
        "kxgggxk",
        "keooexk",
        "keoooxk",
        "kxxxxkk",
        ".kkkk.."
    };
    static readonly string[] BootSide={
        ".kfffk..",
        ".kfffk..",
        ".kfpfk..",
        "keeeexk.",
        "kogggxk.",
        "kegegkk.",
        "kxgggxk.",
        "keooeekk",
        "kxooobox",
        "kkxxxxek",
        "..kkkkkk"
    };
    static readonly string[] BootBack={
        ".kfffk.",
        ".kfffk.",
        ".kpppk.",
        "keeeexk",
        "kooeegk",
        "kexxxek",
        "kgoooek",
        "keooexk",
        "kexxexk",
        "kxxxxkk",
        ".kkkkk."
    };

    public static void Steel(Action<int,int,Color> put,double ax,double ay,double length){
        int bound=(int)Ceiling(length)+2;
        // Taper the steel to a point, with a blue fuller and a single bright edge.
        for(int py=-bound;py<=bound;py++)for(int px=-bound;px<=bound;px++){
            double along=px*ax+py*ay,cross=px*ay-py*ax;
            double half=3.6*Min(1,(length+1-along)/7);
            if(along<3 || along>length+1 || Abs(cross)>half+.65)continue;
            int hue=Abs(cross)>half-.6?0x251f21:cross>half-1.75?0xfff8de:
                cross<1.65-half?0x98a1b5:Abs(cross)<.6?0x40364c:cross>0?0xc9d3d4:0x625c73;
            put(px,py,Color.FromArgb(255,hue>>16,(hue>>8)&255,hue&255));
        }
    }
    public static void Boot(Action<int,int,Color> put,int yaw,bool red) {
        var art=yaw==2?BootBack:yaw==6?BootFront:BootSide;
        int sign=yaw>=3 && yaw<=5?-1:1;
        for(int y=-21;y< -10;y++)for(int x=-2;x<=2;x++)
            put(x,y,Ink(Abs(x)==2?'k':red?'x':'f'));
        for(int y=0;y<art.Length;y++)for(int x=0;x<art[y].Length;x++){
            char c=art[y][x];
            if(c=='.')continue;
            if(red && (c=='p'||c=='f'))c='i';
            put((x-3)*sign,y-10,Ink(c));
        }
    }
    public static void Scarf(Action<int,int,Color> put,int yaw,bool red,double t,double energy,double rise=0,bool wounded=false) {
        int wind=(yaw>=3 && yaw<=5 || wounded)?1:-1;
        bool straight=yaw==2 || yaw==6;
        double length=27;
        if(red)length-=5;
        for(int i=0;i<Streamers[0].Length;i++){
            double u=(27-i)/27.0;
            int x=(int)Round((1+length*u)*wind);
            // Keep the two checker motifs rigid while the cloth between them and the knot flexes.
            double tip=Min(u,.54);
            int dy=(int)Round(tip*(4.2*energy*Sin(t-5*tip)-rise*1.6)+tip*tip*(straight?14:0));
            for(int j=0;j<Streamers.Length;j++){
                char c=Streamers[j][i];
                if(c=='.')continue;
                if(red)c=c switch{'u'=>'K','z'=>'D','s'=>'R','c'=>'G',_=>'L'};
                put(x,j-2+dy,Ink(c));
            }
        }
    }
    public static void Collar(Action<int,int,Color> put,bool red,int yaw) {
        int sign=yaw>=3 && yaw<=5?-1:1;
        var art=yaw>=1 && yaw<=3?BackWrap:Wrap;
        for(int j=0;j<art.Length;j++)for(int i=0;i<art[j].Length;i++){
            char c=art[j][i];
            if(c=='.')continue;
            if(red)c=c switch {'u'=>'D','a'=>'L',_=>'R'};
            put(sign*(i-8),j-1,Ink(c));
        }
        if(red && yaw>=5){
            int x=yaw==6?0:3*sign;
            for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)
                if(Abs(i)+Abs(j)<=2)put(x+i,5+j,Ink(Abs(i)+Abs(j)==2?'K':i==0 && j==0?'S':'G'));
        }
    }
    // Full gathered sleeve on the near side. The anchoring seam stays on the
    // shoulder. The last four rows follow the hand during the stride.
    static readonly string[] Sleeve={
        "......kkk..",
        ".....kjddk.",
        "....kdcccdk",
        "....kdccddk",
        "...kcdccdk.",
        "..kccdccdk.",
        ".kccdccck..",
        "kccddccck..",
        "kccdccdck..",
        ".kdcccdk...",
        ".kdddkk....",
        ".kccck.....",
        "kpfpk......",
        "kfffk......",
        ".kfk.......",
        "..k........"
    };
    static readonly string[] FarSleeve={
        "kdck....",
        "kdcck...",
        "kdcck...",
        "kddcck..",
        "kdccck..",
        ".kdccck.",
        ".kdcdck.",
        ".kdddck.",
        "..kdck..",
        "..kcck..",
        "..kppk..",
        "..kffk..",
        "..kfk...",
        "...k...."
    };
    public static void SleeveAt(Action<int,int,Color> put,int yaw,bool red,int side,double swing,bool wounded) {
        bool straight=yaw==2||yaw==6;
        bool profile=yaw==0||yaw==4;
        int sign=yaw>=3 && yaw<=5?-1:1;
        int flip=straight? -side:sign;
        bool near=side*sign<0;
        int x0=side*(straight?6:profile?0:4);
        if(!straight && !near){
            if(profile)return;
            for(int row=0;row<FarSleeve.Length;row++){
                int bias=(int)Round(swing*row/18);
                for(int i=0;i<FarSleeve[row].Length;i++){
                    char c=FarSleeve[row][i];
                    if(c=='.')continue;
                    if(red)c=c switch{'c'=>'R','d'=>'S',_=>c};
                    put(sign*(i+5)+bias,row+4,Ink(c));
                }
            }
            return;
        }
        for(int row=0;row<Sleeve.Length;row++){
            double k=row/15.0;
            int bias=(int)Round(swing*k + (straight?flip*2:0)*k);
            int y=row+4+(near && !straight?0:-1)-(int)Round(k*Abs(swing)*.36);
            for(int i=0;i<Sleeve[row].Length;i++){
                char c=Sleeve[row][i];if(c=='.')continue;
                int x=x0+flip*(i-7)+bias;
                if(red)c=c switch{'c'=>'R','d'=>'S','j'=>'D',_=>c};
                else if(wounded && c!='k'){
                    if(row>=4 && row<=8 && i>=2 && i<=(row==6?8:6))c= i<4?'R':'D';
                    if(i==3 && row>=9 && row<=11 || i==5 && row==9)c='S';
                }
                put(x,y,Ink(c));
            }
        }
    }
    public static void Paint(Action<double,double,Color> pixel,int yaw,bool red,
            double shoulderX,double shoulderY,double flutter,double drag,double fold=0) {
        double angle=PI*yaw/4,dx=Cos(angle),dy=-Sin(angle);
        int flip=dx<-.1?-1:1;
        bool straight=yaw==2||yaw==6;
        bool back=dy<-.4;
        var skirt=straight?Flared:Skirt;
        int waist=straight?13:14;
        int bottom=Max(4,16-(int)Round(fold*12));
        for(int row=0;row<=bottom;row++){
            int j=(int)Round(16.0*row/bottom);
            double u=row/(double)bottom;
            int shift=(int)Round((-dx*drag+flutter)*u*u);
            for(int i=0;i<skirt[j].Length;i++){
                char c=skirt[j][i];if(c=='.')continue;
                if(red && j>=13 && c=='l')c='g';
                pixel(shift+flip*(i-waist),row,Ink(c));
            }
        }
        int span=Max(1,(int)Round(-shoulderY));
        for(int j=0;j<=span+2;j++){
            double t=(double)j/span;
            int index=(int)Round((t-.31)*13);
            int offset=(int)Round(shoulderX*(1-Min(1,t)));
            if(index<0){
                for(int i=-4;i<=4;i++)pixel(offset+i,j-span,Ink(Abs(i)==4?'k':'d'));
                continue;
            }
            if(index>=Vest.Length)continue;
            for(int i=0;i<Vest[index].Length;i++){
                char c=Vest[index][i];if(c=='.')continue;
                if(back&&(c=='c'||c=='g'))c='v';
                if(back && index==6 && i>1 && i<10)c='i';
                if(!straight && Abs(dx)>.9 && c=='g')c='n';
                int pos=i-(straight?7:4);
                pixel(offset+flip*pos,j-span,Ink(c));
            }
        }
        if(!red || !back)return;
        for(int j=0;j<24;j++){
            double t=j/23.0;
            int w=(int)Round((6+8*t)*(.55-.45*dy));
            double center=shoulderX*(1-t)-dx*(3+t*(6+drag))+flutter*t;
            for(int i=-w;i<=w;i++){
                double s=(double)i/w;
                char c=Abs(i)==w || j==23?'K':j==22?'G':j==21?'D':
                    s<-.73?'L':s<-.5?'S':s<-.22?'R':s<.08?'S':s<.37?'R':s<.62?'L':'S';
                pixel(Round(center)+i,shoulderY+j-Round(3*t*s*s),Ink(c));
            }
        }
    }
}
