// Shared Pixel152 skeleton. The foot pivot is (0,0); y goes down.
// One row per aim. Travel changes the feet, never the head or weapon hand.
public static partial class CombatRig
{
    static readonly V[][] grips={
        // Both hands share the long hilt. Second wrist follows the axis.
        new V[]{new(17,-43),new(18,-49),new(-11,-49),new(-18,-49),new(-17,-43),new(-12,-40),new(6,-42),new(13,-40)},
        new V[]{new(25,-53),new(21,-54),new(-18,-50),new(-21,-54),new(-25,-53),new(-22,-49),new(-18,-48),new(22,-49)},
        new V[]{new(17,-45),new(22,-47),new(20,-44),new(-22,-47),new(-17,-45),new(-22,-44),new(-20,-44),new(22,-44)}
    };
    static readonly V[][] points={
        new V[]{new(57,33),new(52,18),new(-47,27),new(-51,18),new(-57,33),new(-45,35),new(45,37),new(45,35)},
        new V[]{new(57,-8),new(44,-22),new(-27,-36),new(-44,-22),new(-57,-8),new(-41,24),new(-26,40),new(41,24)},
        new V[]{new(35,19),new(34,10),new(27,20),new(-34,10),new(-35,19),new(-31,21),new(-26,24),new(31,21)}
    };
    static readonly V[] otherTwin={
        new(-15,-48),new(-10,-47),new(-20,-44),new(10,-47),new(15,-48),new(10,-46),new(20,-44),new(-10,-46)
    };

    // The idle sleeve narrows below the puff. Bend each elbow out from
    // its shoulder instead of crossing the wrists at a shared hilt.
    static void RestArm(V shoulder,V hand,double side,bool shade,bool occupied)
    {
        var delta=hand-shoulder;
        double slack=Sat((34-delta.Length)/16);
        var elbow=Mix(shoulder,hand,.51)+new V(side*(2+5*slack),2+5*slack);
        var upper=(elbow-shoulder).Unit;
        var mid=Mix(shoulder,elbow,.39);
        var fore=(hand-elbow).Unit;
        var wrist=hand-fore*(occupied?4:3.6);
        var seam=fore.Side;
        int baseTint=shade?0xdabb9b:Silk;
        int lit=shade?Silk:0xfff6e8;
        Stroke(shoulder,mid,5.3,6.4,Ink);
        Stroke(mid,elbow,6.4,4.4,Ink);
        Stroke(elbow,wrist,4.8,3.8,Ink);
        Stroke(shoulder,mid,4,5,Tan);
        Stroke(mid,elbow,5,3,Cloth);
        Stroke(shoulder+Up,mid,3,4.2,baseTint);
        Stroke(mid,elbow-Up,4,1.7,baseTint);
        Stroke(mid-upper*2-Right,mid+upper*3-Right*2,2.2,.8,lit);
        Stroke(mid+Right*3,elbow+Right*2-Up,.75,.45,Tan);
        Stroke(elbow,wrist,3.6,2.5,Tan);
        Stroke(elbow+Up,wrist+Up,2.7,1.6,baseTint);
        Stroke(elbow-fore*2+seam*2,elbow+fore*2-seam,.9,.4,Cloth);
        if(!occupied){
            V tip=hand+Down*3;
            Stroke(hand-fore*3,tip,4,3.2,Ink);
            Stroke(hand-fore*2,tip,2.9,1.8,Blush);
            Stroke(hand-Right,tip-Right+Up,2.1,1,Skin);
            Dot(hand+Right*2,1.25,Blush);
        }
        Line(wrist-seam*2.6,wrist+seam*2.6,2,Ink);
        Line(wrist-seam*2.6,wrist+seam*2.6,.95,Hide);
        Dot(wrist+Up,1,Gold);
    }

    static void CarryPose(int row,int step,bool strafe,bool red,int layer=-1)
    {
        Clear();
        var v=new View(row);
        bool moving=step>=0;
        double a=step*PI/6;
        double swing=moving?Cos(a):0, sway=moving?Sin(a):0;
        double bounce=moving?2*sway*sway:0;
        double flow=moving?Sin(a-.7):0;
        V hip=new V(R(sway*1.25),-54-R(bounce));
        V shoulder=hip+Up*18;
        var near=shoulder+v.Floor(0,10,.35);
        var far=shoulder+v.Floor(0,-10,.35);

        // A 1.3-unit cycle plants one foot for half the travel (about 42px).
        // During a side step, open the leading leg before drawing the other in.
        var forward=v.Floor(1,0,.6);
        var lateral=v.Floor(0,1,.6);
        double stride=Asin(swing)*2/PI;
        V Heel(int sign){
            double lift=6*Max(0,-sign*sway);
            V rest=lateral*sign*(strafe?12:9)+forward*(sign*(strafe?4:Abs(v.aim.y)>.9?1:3));
            V travel=strafe ? lateral*(sign*stride*8) : forward*(sign*stride*18);
            return rest+travel+Up*(1+lift);
        }
        var lead=Heel(1);
        var rear=Heel(-1);
        void Step(V heel,int sign,bool back){
            V thigh=hip+lateral*(sign*5);
            V ankle=heel+Up*14;
            var knee=Mix(thigh,ankle,.66)+forward*(2+Max(0,-sign*sway)*3);
            Stroke(thigh,knee,6,5.5,Ink);
            Stroke(thigh,knee,4.3,3.9,Deep);
            Stroke(knee,ankle,5.5,4.7,Ink);
            Stroke(knee,ankle,3.9,3.2,back?Blush:Skin);
            Stroke(knee,Mix(knee,ankle,.28),3.9,3.4,Blush);
            Shoe(v,heel,-.22*Max(0,-sign*sway)*v.aim.x,back);
        }
        // Separate the head, torso with both hands and steel, and boots
        // before compositing. Cutting a diagonal blade by height detaches
        // the tip when the legs tuck into a roll.
        if(layer==0){
            Body(v,red,hip,shoulder,0,0,0,true);
            return;
        }
        if(lead.y>=rear.y){Step(rear,-1,true);Step(lead,1,false);}
        else{Step(lead,1,true);Step(rear,-1,false);}
        // Keep the waist backing in the coat even in the narrow rear
        // three-quarter view where the hem exposes a few top seam pixels.
        if(layer==1)Array.Clear(tile,(Origin-39)*Stride,(40+bottom-Origin)*Stride);
        if(layer==2){
            for(int y=top;y<Origin-39;y++)Array.Clear(tile,y*Stride,Stride);
            return;
        }

        bool behind=v.aim.y<-.4;
        bool side=Abs(v.aim.y)<.1;
        V hand=near+Down*28-forward*(swing*9)+lateral*6;
        V off=far+Down*28+forward*(swing*9)-lateral*6;
        V blade=default,second=default;
        if(red){
            hand=grips[style][row]+hip+Down*54+forward*(-swing*(style==0?1:style==1?2:4));
            blade=points[style][row]+Down*(flow*(style==0?1:2));
            if(style==0)off=hand-blade.Unit*13;
            if(style==1){
                off=far+Down*26-forward*(7-swing*7)-lateral*5;
                // For a south-facing one-handed guard the sword is on the near (left) side.
            }
            if(style==2){
                off=otherTwin[row]+hip+Down*54+forward*(swing*4);
                second=new V(-blade.x,side?12:blade.y-flow*3);
            }
        }
        void Weapon(V h,V b,bool back){
            Edge(h,b.Unit,b.Length,true,-1,0);
            Grip(h,b.Unit,back);
        }
        if(red && style==0 && !side && !behind)(near,far)=(far,near);
        void BackArm(){
            RestArm(far,off,side?-v.side:Sign(far.x-shoulder.x),side || behind,red && style!=1);
            if(red && style==2)Weapon(off,second,true);
        }
        void FrontArm(){
            RestArm(near,hand,side?-v.side:Sign(near.x-shoulder.x),false,red);
            if(red){
                Weapon(hand,blade,false);
                if(style==0)Grip(off,blade.Unit,true);
            }
        }
        if(behind || side || !red && row!=6)BackArm();
        if(behind)FrontArm();
        Body(v,red,hip,shoulder,flow*2.3,-2*swing*v.aim.x,sway*1.8);
        if(!side && !behind && (red || row==6))BackArm();
        if(!behind)FrontArm();
        if(layer==1){
            // Erase just the head shape. A raised point can sit beside it.
            var torso=(int[])tile.Clone();
            Array.Clear(tile,0,tile.Length);
            Body(v,red,hip,shoulder,0,0,0,true);
            for(int p=0;p<tile.Length;p++)tile[p]=tile[p]==0?torso[p]:0;
        }
        else Body(v,red,hip,shoulder,flow*2.3,-2*swing*v.aim.x,sway*1.8,true);
    }

    public static void BakeCarry(string art,string output,bool proof)
    {
        engraving=-1;
        using var board=proof?new Bitmap(8*180,7*158):null;
        if(proof)using(var g=Graphics.FromImage(board))g.Clear(Color.FromArgb(78,83,92));
        for(int n=0;n<7;n++){
            bool red=n!=0;
            style=red?(n-1)%3:0;
            parts=new Pixel152Parts(art,n>=4);
            for(finish=0;finish<=(proof||!red?0:2);finish++){
                var frames=new Frame[224];
                for(int row=0;row<8;row++){
                    CarryPose(row,-1,false,red);
                    if(proof){
                        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++)
                            if(tile[y*Stride+x]!=0)
                                board.SetPixel(row*180+90+x-Origin,n*158+140+y-Origin,Color.FromArgb(tile[y*Stride+x]));
                        continue;
                    }
                    frames[row]=new Frame(true);
                    var original=(int[])tile.Clone();
                    var layers=new int[tile.Length];
                    for(int layer=0;layer<3;layer++){
                        CarryPose(row,-1,false,red,layer);
                        // Standardised pivot so the same three layers can
                        // also animate the last breath on a south-facing fall.
                        if(left<Origin-96 || right>=Origin+96 || top<Origin-136 || bottom>=Origin+16)
                            throw new InvalidDataException("Clipped roll layer "+row);
                        left=Origin-96;right=Origin+95;top=Origin-136;bottom=Origin+15;
                        frames[200+row*3+layer]=new Frame(true);
                        for(int i=0;i<tile.Length;i++)if(layers[i]==0)layers[i]=tile[i];
                    }
                    for(int p=0;p<tile.Length;p++)
                        if(original[p]!=layers[p])
                            throw new InvalidDataException($"Layer seam {n}/{finish}/{row} at {p%Stride-Origin},{p/Stride-Origin}");
                    for(int j=0;j<24;j++){
                        CarryPose(row,j%12,j>=12,red);
                        frames[8+row*24+j]=new Frame(true);
                    }
                }
                if(proof)continue;
                string path=Path.Combine(output,"Gait"+n+finish);
                using var writer=new BinaryWriter(File.Create(path+".bytes"));
                SavePage(frames,2048,path+".png",writer);
            }
        }
        if(proof)board.Save(Path.Combine(output,"Proof.png"),ImageFormat.Png);
        finish=0;
    }
}
