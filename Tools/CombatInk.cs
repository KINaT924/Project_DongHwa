// Native-grid rasterisation for the hand-keyed strike poses. The actor is
// drawn around her gameplay foot pivot; no per-frame position fixups at run time.
public static partial class CombatRig
{
    static readonly V Up=new V(0,-1),Down=new V(0,1),Right=new V(1,0);
    static readonly int[] ScarfSide={-1,-1,1,1,1,1,-1,-1};
    const double Rad=PI/180;
    static int R(double x)=>(int)Round(x,MidpointRounding.AwayFromZero);
    static double Sat(double x)=>Clamp(x,0,1);
    static double Ease(double x){x=Sat(x);return x*x*(3-2*x);}
    static double Window(double x,double a,double b)=>Ease((x-a)/(b-a));
    static double Mix(double a,double b,double u)=>a+(b-a)*u;
    static V Mix(V a,V b,double u)=>a+(b-a)*u;
    static V Direction(double angle)=>new V(Cos(angle),Sin(angle));
    static Pixel152Parts parts;
    // Local grip and tip on the same pixel grid as the body. Both hood
    // variants have the same joints, even when their cropped outlines differ.
    static readonly short[] swordTrace=new short[8*96*4];
    static readonly int[] firstSwordFrame={0,20,42,70,78};

    const int Ink=0x251f21,Dark=0x242333,Deep=0x39384e,Fold=0x49465f,
              Lilac=0x58546e,Silk=0xffe9cd,Tan=0xc0a48e,Cloth=0x997764,
              Skin=0xffd9bc,Blush=0xecaf91,Hide=0x593c2f,Gold=0xe7b580,Light=0xffdc8c;
    const int Origin=256,Stride=Origin*2;
    static readonly int[] tile=new int[Stride*Stride];
    static int left,right,top,bottom;
    static void Clear(){
        if(finish!=0)Array.Clear(steelMask,0,steelMask.Length);
        Array.Clear(tile,0,tile.Length);
        left=right=top=bottom=Origin;
    }
    static void Put(int i,int j,int color){
        int x=i+Origin,y=j+Origin;
        if((uint)x>=Stride || (uint)y>=Stride)throw new InvalidOperationException("Pose exceeds working area.");
        if(finish!=0)steelMask[y*Stride+x]=metal;
        tile[y*Stride+x]=((uint)color<0x1000000u ? color|unchecked((int)0xff000000) : color);
        left=Min(left,x); right=Max(right,x);
        top=Min(top,y); bottom=Max(bottom,y);
    }

    // Variable-width capsule on the final grid, useful for a cuff or the
    // taper toward the knee. Widths are radii in screen pixels.
    static void Stroke(V a,V b,double start,double end,int color){
        var axis=b-a;
        double r=Max(start,end), inv=1/Max(.01,axis.Dot(axis));
        int x0=(int)Floor(Min(a.x,b.x)-r),x1=(int)Ceiling(Max(a.x,b.x)+r);
        int y0=(int)Floor(Min(a.y,b.y)-r),y1=(int)Ceiling(Max(a.y,b.y)+r);
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            V d=new V(x-a.x,y-a.y);
            double u=Sat(d.Dot(axis)*inv),width=Mix(start,end,u);
            var q=d-axis*u;
            if(q.Dot(q)<=width*width)Put(x,y,color);
        }
    }
    static void Line(V a,V b,double radius,int color)=>Stroke(a,b,radius,radius,color);
    static void Dot(V a,double radius,int color)=>Stroke(a,a,radius,radius,color);

    // Height is independent of floor depth. Mirroring the lateral axis
    // gives the same weapon hand prominence in both three-quarter views.
    readonly struct View
    {
        public readonly int row,side;
        public readonly V aim,across;
        public readonly double angle;
        public View(int d){
            row=d;
            aim=Direction(-d*PI/4);
            side=aim.x<-.01 ? -1 : 1;
            across=aim.Side*side;
            angle=Atan2(aim.y,Abs(aim.x));
        }
        public V Floor(double forward,double lateral,double depth=.52) =>
            new V(aim.x*forward+across.x*lateral,(aim.y*forward+across.y*lateral)*depth);
    }

    // Keep the eyes and face locked to a single integer translation. Map
    // backwards from each destination pixel to preserve solid pleats and trim.
    static void Body(View view,bool red,V hip,V shoulder,double wind,double sweep,double lag,bool headOnly=false){
        int[,] body=parts.Body(view.row,red);
        int ox=R(hip.x),oy=R(hip.y),tx=R(shoulder.x)-ox,ty=R(shoulder.y)-oy+18;
        int side=ScarfSide[view.row];
        for(int v=-87;v<=(headOnly?-16:50);v++){
            int sourceY=v+82;
            double upper=1-Ease((sourceY-63)/19.0);
            double hem=Ease((sourceY-81)/33.0);
            int shift=R(tx*upper+hem*sweep);
            int fixedY=sourceY-R(ty*upper);
            for(int u=-76;u<=76;u++){
                int x=u-shift,y=fixedY;
                double reach=side*x;
                // Blend the velocities *before* snapping to a single pixel.
                // Sampling the hair and scarf sequentially can tear a gap
                // where the two regions meet at the back of the neck.
                if((!red || parts.HoodDown) && Abs(x)>13){
                    double fringe=Window(Abs(x),20,32)*Window(y,28,44)*Window(y,54,46);
                    double tip=red?0:Window(reach,13,34)*Window(y,44,55)*Window(y,91,82);
                    double flow=wind*.7+Window(y,62,74)*lag*.72;
                    double loose=fringe*lag*.43*(1-tip)+tip*flow;
                    y+=R(loose);
                }
                if(y>=54){
                    if(red && y>=61 && y<=106){
                        double flare=view.row==2||view.row==6?Abs(x):reach;
                        double cape=Window(y,60,85)*Window(flare,7,30)*Window(y,106,94);
                        y+=R(cape*wind*.85);
                        x-=R(cape*(sweep*.55+(Abs(view.aim.y)>.9?Sign(x)*Max(0,wind)*.38:0)));
                    }
                    if(hem>0){
                        double stretch=1+hem*Min(.22,(Abs(sweep)+Abs(wind))*.013);
                        x=R(x/stretch);
                        y+=R(hem*(Max(0,wind)*.21+Abs(sweep)*.37*Clamp(1+x*Sign(sweep)/20.0,0,2)));
                    }
                }
                if(headOnly && y>61) continue;
                if((uint)(76+x)>=152 || (uint)y>=152)continue;
                int color=body[76+x,y];
                if(color!=0)Put(ox+u,oy+v,color);
            }
        }
    }

    static void Shoe(View view,V heel,double pitch,bool far){
        const int pivot=Pixel152Parts.BootPivot;
        var pixels=parts.Foot(view.row);
        V axis=Direction(pitch);
        for(int y=-24;y<=24;y++)for(int x=-24;x<=24;x++){
            int sx=R(x*axis.x+y*axis.y),sy=R(y*axis.x-x*axis.y);
            if(view.row%4==2 && far)sx=-sx;
            if((uint)(pivot+sx)>=40 || (uint)(pivot+sy)>=24)continue;
            int color=pixels[pivot+sx,pivot+sy];
            if(color==0)continue;
            if(far){
                int c=color&0xffffff;
                color=c==0x875b40?Hide:c==Gold?Cloth:c==Light?Gold:color;
            }
            Put(R(heel.x)+x,R(heel.y)+y,color);
        }
    }

    readonly struct Leg
    {
        public readonly V upper,knee,ankle,heel;
        public readonly double roll,depth,lift;
        public Leg(View view,V hip,V key,bool front,double kick,double brace){
            int sign=front?1:-1;
            double axial=Abs(view.aim.y);
            double width=7+1.1*axial;
            if(axial>.9)width+=6*brace;
            else if(view.aim.y<-.35)width-=5*brace;
            double side=front?width:-width;
            depth=view.aim.y*key.x+view.across.y*side;
            lift=kick;
            upper=hip+view.Floor(0,sign*5);
            // Lift the trailing toe in profile. Lower it toward the ground
            // on the far diagonal, where the near hem would swallow it.
            double lower=Window(-key.x,7,18)*Window(view.aim.y,.1,.65)*Window(hip.y,-56,-50);
            V plantHeel=view.Floor(key.x,side,.42-.16*brace)+Up*(1+key.y*(1-.84*lower));
            V plantKnee=Mix(upper,plantHeel+Up*14,.57)+view.Floor(5,0,.35);
            double turn=Sign(key.x)*Min(key.y/8,1)*-.35*view.side*Abs(view.aim.x);
            // Cheat the foot to the silhouette for a raised instep. Flatten
            // depth toward the camera as the knee and heel rise together.
            double high=Window(key.y,28,65);
            double extent=key.x*1.1+2;
            double kickSide=axial>.99?(view.aim.y<0?42:34):view.aim.y>0?-3:9;
            V strikeHeel=view.Floor(extent,kickSide,.26)+Up*(1+key.y-3+8*view.aim.y);
            if(view.aim.y<0)strikeHeel+=Up*(12*axial);
            heel=Mix(plantHeel,strikeHeel,kick);
            V chamber=hip+view.Floor(19+3*high,axial>.99?(view.aim.y<0?20:14):6,.24)+Up*Mix(5,1,high);
            knee=Mix(plantKnee,chamber,kick);
            double extension=Window(key.y,23,69);
            double raised=axial>.99?.86*Sign(view.aim.y):-1.3*view.side;
            roll=Mix(turn,raised,extension*kick);
            ankle=heel-Direction(roll+PI*.5)*14;
        }
    }
    static void PaintLeg(View view,Leg leg,bool far){
        V knee=leg.knee;
        Stroke(leg.upper,knee,8,6,Ink);
        Stroke(leg.upper,knee,6,4,far?Dark:Deep);
        Shin(view,leg,far);
    }
    static void Shin(View view,Leg leg,bool far){
        V knee=leg.knee,ankle=leg.ankle;
        Stroke(knee,ankle,6.3,5.4,Ink);
        Stroke(knee,ankle,4.6,3.6,Cloth);
        Stroke(knee,ankle,3.6,2.8,far?Blush:Skin);
        Stroke(knee,Mix(knee,ankle,.37),4.5,3.1,Blush);
        Shoe(view,leg.heel,leg.roll,far);
    }

    // Fan the pleats from the waistband to the edge lifted by the knee.
    // The closing edge falls under the adjacent original garment pixels.
    static void Drape(View view,V hip,Leg leg){
        double amount=leg.lift;
        if(amount<.1)return;
        int side=view.row==6?-1:view.side;
        V from=hip+new V(1*side,2);
        V corner=leg.knee+new V(3*side,-4);
        double width=Abs(corner.x-from.x);
        double height=corner.y-from.y;
        if(width<7)return;
        for(int i=0;i<=width;i++){
            double u=i/width;
            double upper=Mix(0,height,u)+1.5*Sin(u*PI)-1.9*Pow(u,4);
            double lower=Mix(26,height+11,u)+6*Sin(u*PI);
            for(int j=(int)Floor(upper);j<=lower;j++){
                double v=(j-upper)/(lower-upper);
                double fold=Max(1.4,width*.127)*u-.75*v+.17*Sin(v*PI);
                double t=fold-Floor(fold);
                int color=t<.22?Dark:t<.4?Deep:t<.55?Lilac:Fold;
                if(v>.76)color=t<.32?Dark:t>.83?Fold:Deep;
                if((j<upper+1.2 && i>6)||j>=lower-1.65||i>width-2)color=Ink;
                Put(R(from.x)+side*i,R(from.y)+j,color);
            }
        }
    }

    static void Hand(V p,bool far){
        Dot(p,5.0,Ink);
        Dot(p,3.85,Blush);
        Dot(p+Up*.8,2.9,far?Blush:Skin);
        Dot(p+Up*2-Right,1.35,far?Skin:Silk);
    }
    static void Grip(V p,V axis,bool far){
        V n=axis.Side;
        if(n.y<0)n=n*-1;
        // A tucked thumb, a knuckle band and a little occlusion under the
        // fingertips keep the hilt visibly inside the hand at any angle.
        V a=p-axis*1.25,b=p+axis*1.25;
        Line(a,b,4.8,Ink);
        Line(a,b,3.5,far?Tan:Blush);
        Line(a-n,b-n,2.3,far?Blush:Skin);
        Line(a-n*2,b-n*2,1,far?Skin:Silk);
        Dot(b+n*.8,1.55,far?Cloth:0xc67e64);
        Dot(b+axis*.7+n*.2,1.35,far?Blush:Skin);
    }
    static void Arm(View view,V socket,V hand,bool far,bool both){
        V d=hand-socket;
        double reach=d.Length;
        double bend=Min(12,Sqrt(Max(0,17*17-reach*reach*.25)));
        V elbow=Mix(socket,hand,.5)+Down*(bend*.68)+view.Floor(-bend*.54,(far?-1:1)*(both?8:4));
        V arm=(elbow-socket).Unit,fore=(hand-elbow).Unit;
        V puff=Mix(socket,elbow,.45);
        V wrist=hand-fore*5.8;
        V cuff=fore.Side;
        int lit=far?Tan:Silk,mid=far?Cloth:Tan;
        // Taper shoulder, puff and sleeve separately; centre the last
        // highlight toward the top of the cuff regardless of hand angle.
        Stroke(socket,puff,6.5,7.5,Ink);
        Stroke(puff,elbow,7.5,5.9,Ink);
        Stroke(elbow,wrist,6.3,4.8,Ink);
        Stroke(socket,puff,5,6,mid);
        Stroke(puff,elbow,6,4.3,mid);
        Stroke(socket+Up,puff+Up,3.7,4.7,lit);
        Stroke(puff+Up,elbow+Up,4.0,1.6,lit);
        Stroke(puff+arm*3+arm.Side*2,elbow,1.4,.8,Cloth);
        // Stripes following the fold of the puffed sleeve.
        Stroke(puff-arm*2+arm.Side*5,puff+arm*4+arm.Side*3,1.1,.65,mid);
        Stroke(puff+arm*2-arm.Side*4,puff+arm*5-arm.Side*2,1.15,.6,mid);
        Dot(puff-Down*2-Right,1.45,far?Tan:0xfff6e8);
        Stroke(elbow,wrist,4.7,3.3,mid);
        Stroke(elbow+Up,wrist+Up,3,2,lit);
        Stroke(elbow+fore*3,elbow+fore*4+fore.Side*3,1.3,.7,Cloth);
        Line(wrist-cuff*3.4,wrist+cuff*3.4,2.5,Ink);
        Line(wrist-cuff*3,wrist+cuff*3,1.35,Hide);
        Dot(wrist+Up,1.3,Gold);
        Hand(hand,far);
    }
    static void Edge(V hand,V axis,double length,bool red,double shine,int tier){
        metal=red && finish!=0;
        V n=axis.Side;
        double start=red?7:5;
        double width=red?(style==1?3.25:style==2?3.9:6.35):3.8;
        if(metal && finish==2)width+=style==0?2.8:style==1?1:1.6;
        double edge=red?1.25:1;
        V tip=hand+axis*length;
        int x0=(int)Floor(Min(hand.x,tip.x)-width-2);
        int x1=(int)Ceiling(Max(hand.x,tip.x)+width+2);
        int y0=(int)Floor(Min(hand.y,tip.y)-width-2);
        int y1=(int)Ceiling(Max(hand.y,tip.y)+width+2);
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
            V point=new V(x-hand.x,y-hand.y);
            double u=point.Dot(axis);
            if(u<start || u>length+.25)continue;
            double across=point.Dot(n);
            double radius=Min(width,.8+(length-u)*(red?.37:.38));
            double border=radius-Abs(across);
            if(border<0)continue;
            double glint=u-.63*across;
            bool flash=Abs(glint-length*shine)<(red?5:3);
            int c=border<edge?Ink:border<edge+1.05?0xfff9e7:
                flash?0xfff9e7:red?
                    (across<-1?0x66586d:across<.4?0x9388a3:across<2.7?0xc5c0d0:0xeee6e1):
                    (across<-.2?0x547487:0xade4e5);
            if(red && border>3.5 && u<start+14-Abs(across)*1.4)
                c=Abs(across)<1?0xf3b569:0x483c41;
            if(red && u>start+14 && u<length-18 && Abs(across)<.82)
                c=flash?0xfff9e7:0x51465f;
            if(red && Abs(u-start-21)+Abs(across)*1.7<3.3)
                c=Abs(across)<.8?0xffedbd:0xe7aa67;
            if(engraving>=0 && tier==0 && border>1.5 && u>start+3){
                double inset=Abs(across);
                if(inset<.94 || Abs(u-start-12)+inset<2.6)c=flash?0xfff7d0:Enamel[engraving];
                if(inset<.62 && Abs(u-start-8)%14<4)c=0xfff6ca;
            }
            if(metal && finish!=3)c=SteelColor(across,u-start,border,flash);
            if(tier>0){
                // Tempered steel, brass and fire follow the three in-game
                // floor cues. Each stage joins one more notch to the fuller.
                double rail=Abs(across);
                double limit=length*(.25+tier*.25);
                if(border>=1.1){
                    int spark=tier==1?0xe4fcff:tier==2?0xfff2b0:0xfff2b8;
                    int hot=tier==1?0x94d8fa:tier==2?0xffbd56:0xff672e;
                    int cold=tier==1?0x496284:tier==2?0xa75133:0xb12525;
                    double notch=Abs((u-8)%(length*.2)-length*.1)+rail;
                    c=border<2.2?spark:across<0?cold:tier==3?0xf8ad52:hot;
                    if(u+rail<limit){
                        if(rail<1.2 || notch<3.4)c=hot;
                        if(rail<.6 || notch<1.7)c=0xffffff;
                    }
                }
            }
            Put(x,y,c);
        }
        V joint=hand+axis*start;
        V pommel=hand-axis*(red && style==0?19:7);
        Line(pommel,joint,red?4:3,Ink);
        Line(pommel,joint,red?2.45:1.6,red?Hide:0x355b60);
        Dot(pommel,red?4.55:3,Ink);
        Dot(pommel,red?3.2:1.8,Gold);
        Dot(pommel+Up,1.2,Light);
        double span=red?(style==0?12:8):6;
        Line(joint-n*span,joint+n*span,red?3.5:2.3,Ink);
        Line(joint-n*span,joint+n*span,red?2.1:1.2,Gold);
        Line(joint+axis-n*(span-.5),joint+axis+n*(span-.5),.75,Light);
        if(red){
            Dot(joint,4.5,Ink);
            Dot(joint,3.45,0x8a2036);
            Dot(joint+Up,2.45,0xd64843);
            Dot(joint+Up*2-Right,1,Light);
            if(metal && finish!=3)Quillons(joint,axis,span);
            metal=false;
        }
    }

    static void Glint(V p,bool red,double strength){
        if(strength<=0)return;
        int edge=red?0xf3ad68:0x96e9ff;
        double radius=(red?7:5)*strength;
        Stroke(p-Up*radius,p+Up*radius,1.2,1.2,edge);
        Stroke(p-Right*radius,p+Right*radius,1.2,1.2,edge);
        Dot(p,1.9,0xffffff);
        Line(p-Up*radius,p+Up*radius,.64,0xffffff);
        Line(p-Right*radius,p+Right*radius,.64,0xffffff);
    }

    static void Pose(int row,Clip clip,int frame){
        var view=new View(row);
        var keys=engraving>=0?SteelKeys[engraving]:Curves[(int)clip];
        var p=Sample(keys,frame);
        var lag=Sample(keys,frame-3);
        bool red=clip>=Clip.Cleave;
        int hit=frame-Contact[(int)clip];
        double axial=Abs(view.aim.y);
        V hip=view.Floor(p.hip.x,0)+Down*(p.hip.y-54);
        double bend=Clamp(view.aim.y*p.lean*.35+Abs(p.lean)*.27,-4,7);
        V shoulder=hip+Right*(p.lean*view.aim.x)+Down*(bend-18);
        double kick=(clip==Clip.Kick || clip==Clip.Stab)?Window(p.lead.y,7,41):0;
        if(axial>.99)shoulder+=Right*(6*kick*view.aim.y);
        if(red)shoulder+=Right*(p.other.x*view.aim.y*.26);
        double brace=clip==Clip.Charge?Window(frame,1,5)*Window(frame,10,6):0;
        var lead=new Leg(view,hip,p.lead,true,kick,brace);
        var rear=new Leg(view,hip,p.rear,false,0,brace);
        bool highFoot=lead.lift>.25 && view.aim.y>-.2;
        if(lead.depth>=rear.depth){
            PaintLeg(view,rear,true);
            PaintLeg(view,lead,false);
        }else{
            PaintLeg(view,lead,true);
            PaintLeg(view,rear,false);
        }
        if(!highFoot)Drape(view,hip,lead);

        V mainSocket=shoulder+view.Floor(0,9.5,.38);
        V backSocket=shoulder+view.Floor(0,-9.5,.38);
        double lateral=red?p.other.x:9.5;
        double pitch=view.angle+p.angle*Rad;
        double reach=red?83:36;
        if(red){
            double lift=p.other.y;
            double low=Atan2(.58+view.aim.y*.95,Abs(view.aim.x)+.17);
            pitch=Mix(view.angle,lift>0?-PI/2:low,Abs(lift))+p.angle*Rad;
            double overhead=Window(lift,.4,1);
            if(view.aim.y<-.85){
                lateral+=15*Max(Window(p.grip.x,4,21),overhead);
            }
            if(view.aim.y>.8)lateral+=15*overhead;
            if(clip==Clip.Parry){
                // Face the flat of the blade outward, high enough to guard
                // the chest when the camera looks over the opponent.
                double guard=Window(frame,0,3)*Window(frame,7,4);
                pitch-=Min(1,Max(0,view.aim.y)*1.25)*55*Rad*guard;
                pitch+=Max(0,-view.aim.y)*23*Rad*guard;
            }
            if(clip==Clip.Charge){
                // Wind the edge over one shoulder without reversing the
                // rotation in the north view. Then arc through both
                // passing frames on the way to the same planted finish.
                if(view.aim.y>-.4 && frame>=3 && frame<=7){
                    // Three distinct silhouettes leave the whole tempered
                    // edge visible throughout each colour's held pose.
                    double raised=frame switch { 3=>-24,4=>-43,5=>-61,6=>-75,_=>-86 };
                    pitch=(raised+view.aim.y*(8-frame)*6)*Rad;
                }else if(frame>=2 && frame<=7){
                    double north=Max(0,-view.aim.y);
                    pitch-=p.angle*Rad*north*.47;
                }
                if(hit==-1 || hit==-2){
                    double top=view.aim.y>-.4?(-86+view.aim.y*6)*Rad:(-128-18*view.aim.y)*Rad;
                    double floor=low-6*Rad*Window(view.aim.y,.8,1);
                    pitch=Mix(top,floor,hit==-2?.32:.69);
                    reach*=1-(hit==-1?.14:.08)*Max(0,view.aim.y);
                }
            }
            if(clip==Clip.Cleave || clip==Clip.Rise || clip==Clip.Breaker){
                // Most of the swing follows the floor. The blade
                // foreshortens as it points toward or away from the camera.
                V facing=Direction(pitch);
                V mapped=new V(facing.x,facing.y*Mix(.73+.22*axial,1,overhead));
                reach*=mapped.Length;
                pitch=Atan2(mapped.y,mapped.x);
                if(view.aim.y>-.4 && pitch<0){
                    // Leave the upswing readable just clear of the brow.
                    // On the back cut, pass behind the head in one beat.
                    double folded=Window(-pitch,63*Rad,102*Rad)*Window(-pitch,129*Rad,100*Rad);
                    pitch+=folded*29*Rad;
                }
            }
        }else{
            if(view.aim.y<-.85)lateral+=20*Window(p.grip.x,0,20);
            else if(view.aim.y<-.35)lateral+=4*Window(p.grip.x,0,20);
        }
        V hand=shoulder+view.Floor(p.grip.x,lateral,.6)+Down*p.grip.y;
        if(red){
            hand-=Down*(.53*lateral*view.across.y);
            if(clip==Clip.Parry)hand-=Down*(Max(0,view.aim.y)*15*Window(frame,0,3)*Window(frame,7,4));
            if(view.aim.y>.4){
                double above=Window(-p.grip.y,12,23);
                hand+=new V(-7*view.aim.x,6)*above;
            }
        }
        if(kick>0 && view.aim.y>.85){
            hand+=Right*(21*kick)+Down*(27*kick);
            pitch-=1.15*kick;
        }
        if(clip==Clip.Crescent && view.aim.y>.4)
            hand+=Down*(23*Window(frame,13,17)*Window(frame,22,19));
        if(red && view.aim.y>.8 && p.other.y<0){
            pitch+=Rad*6*p.other.y;
        }
        V blade=new V(view.side*Cos(pitch),Sin(pitch));
        if(red){
            double rest=0;
            if(clip==Clip.Cleave || clip==Clip.Parry || clip==Clip.Charge)
                rest=Window(frame,4,0);
            if(clip==Clip.Breaker || clip==Clip.Charge)
                rest=Max(rest,Window(frame,keys[keys.Length-1].t-4,keys[keys.Length-1].t));
            if(clip==Clip.Parry)rest=Max(Window(frame,2,0),Window(frame,5,8));
            if(rest>0){
                double angle=Atan2(10+view.aim.y*2,axial>.99?(view.aim.y<0?-7:9):view.aim.x*12);
                V home=Direction(angle);
                double arc=Atan2(home.Dot(blade.Side),home.Dot(blade));
                blade=Direction(Atan2(blade.y,blade.x)+arc*rest);
                hand=Mix(hand,shoulder+new V(view.aim.x*10,25),rest);
            }
            reach=Mix(reach,46,rest);
        }
        // When both wrists share one hilt, preserve its length and move
        // the entire grip into the intersection of their reachable arcs.
        V off;
        if(red){
            const double maxReach=35;
            if(view.aim.y>-.4){
                // Carry a raised grip beside the jaw, never across the eyes.
                // The elbows still have to reach both ends of the hilt.
                double high=Window(-p.grip.y,-4,11);
                double offset=Max(22,(hand.x-shoulder.x)*view.side);
                hand=Mix(hand,new V(shoulder.x+view.side*offset,Max(shoulder.y,hand.y)),high);
            }
            V near=hand-mainSocket;
            if(near.Length>maxReach)hand=mainSocket+near.Unit*maxReach;
            V far=hand-blade*13-backSocket;
            if(far.Length>maxReach)hand=backSocket+far.Unit*maxReach+blade*13;
            off=hand-blade*13;
            if(style!=0){
                reach*=style==1?.83:.71;
                off=backSocket+new V(-view.side*(12+6*Sin(frame*.37)),15+6*Cos(frame*.4));
            }
            if(engraving>=8){
                double t=Window(hit,-7,1)*Window(hit,9,2);
                off=Mix(off,backSocket+view.Floor(engraving==9?-23:24,engraving==10?-14:9,.42)+Down*(engraving==8?-6:12),t);
            }
            var tip=hand+blade*(reach-2);
            int entry=(row*96+firstSwordFrame[(int)clip-(int)Clip.Cleave]+frame)*4;
            swordTrace[entry]=(short)R(hand.x); swordTrace[entry+1]=(short)R(hand.y);
            swordTrace[entry+2]=(short)R(tip.x); swordTrace[entry+3]=(short)R(tip.y);
        }else{
            double turn=Window(p.grip.x,16,32)*Window(-p.other.x,8,21)*Abs(view.aim.x);
            backSocket-=Right*(view.aim.x*turn*11);
            off=backSocket+view.Floor(p.other.x,0,.57)+Down*(p.other.y+turn*14);
            if(view.aim.y>.4)off+=Down*(10*Window(-p.other.x,0,20));
            V near=hand-mainSocket;
            if(near.Length>35)hand=mainSocket+near.Unit*35;
        }
        bool armed=red || !(clip==Clip.Dodge || clip==Clip.Lunge && frame<3 || clip==Clip.Landing && frame<2 ||
            clip==Clip.Stab && frame>18 || clip==Clip.Crescent && frame>24);
        double shine=hit>=-4&&hit<=1?(hit+4)/5.0:-1;
        bool behind=view.aim.y<-.4;
        bool away=behind || view.aim.y<.3&&!red;
        void MainArm()=>Arm(view,mainSocket,hand,false,red);
        void FarArm(){
            Arm(view,backSocket,off,true,red);
            if(red && style==2){
                double turn=.95+Sin(frame*.26)*.38;
                if(engraving>=8)turn+=Window(hit,-6,1)*Window(hit,10,3)*(engraving==9?1.96:engraving==10?1.62:engraving==11?-1.74:-1.4);
                V second=Direction(Atan2(blade.y,blade.x)+view.side*turn);
                Edge(off,second,reach*.90,true,shine,0);
                Grip(off,second,true);
            }
        }
        void Weapon(){
            if(!armed)return;
            int tier=clip==Clip.Charge && frame>=4 && frame<=6?frame-3:0;
            Edge(hand,blade,reach,red,shine,tier);
            if(red && style==0)Grip(off,blade,true);
            Grip(hand,blade,false);
            if(clip!=Clip.Kick && clip!=Clip.Parry)
                Glint(hand+blade*(reach-2),red,1-Abs(hit)*.56);
        }
        if(away)FarArm();
        if(behind){MainArm();Weapon();}

        double drive=p.hip.x-lag.hip.x+p.lean-lag.lean;
        double wave=Clamp((lag.hip.y-p.hip.y)*.5+drive*.42+Abs(p.lean)*.35+brace*7,-4,8);
        double swing=Clamp(-view.aim.x*(p.lean*.35+drive*.35+brace*11)+view.across.x*(lag.lean-p.lean)*.38,-11,11);
        Body(view,red,hip,shoulder,wave,swing,Clamp(drive*.32,-4,4));
        if(highFoot){
            if(view.aim.y>.3)Shin(view,lead,false);
            Drape(view,hip,lead);
        }
        if(!away)FarArm();
        if(!behind){MainArm();Weapon();}
        // The blade can pass behind the crown on a high wind-up. Restore
        // the exact unwarped pixels of the face above the scarf line.
        if((red || clip==Clip.Crescent) && !behind)
            Body(view,red,hip,shoulder,wave,swing,Clamp(drive*.32,-4,4),true);
    }
}
