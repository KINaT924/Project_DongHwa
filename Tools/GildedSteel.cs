// BakeCombat.ps1 -Gilded. Layer only steel that is visible after fingers,
// sleeve, cloak and hair occlusion. Pivots can fall outside these small crops.
public static partial class CombatRig
{
    static int finish;
    static bool metal;
    static readonly bool[] steelMask=new bool[Stride*Stride];
    static void CropSteel(){
        int l=Stride,t=Stride,b=-1,r=-1;
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            if(!steelMask[y*Stride+x]){tile[y*Stride+x]=0;continue;}
            l=Min(l,x);t=Min(t,y);b=Max(b,y);r=Max(r,x);
        }
        if(b<0){left=right=top=bottom=Origin;return;}
        left=l;right=r;top=t;bottom=b;
    }

    static int Jewel=>style==0?0xffac42:style==1?0x70ded9:0xf65371;
    static int Umber=>style==0?0x6f392d:style==1?0x20516c:0x6c1d45;
    static int Pearl=>style==0?0xffe59e:style==1?0xcafaff:0xffc1bc;
    static int SteelColor(double a,double u,double border,bool flash){
        if(border<1.1)return Ink;
        double v=Abs(a), band=Abs(u%14-7);
        if(border<2.08)return flash?0xffffff:Pearl;
        if(Abs(band+v*1.3-3)<.88)return 0xfff4cf;
        if(band+v*1.3<2.25)return Umber;
        if(v<.88)return flash?0xffffff:Jewel;
        if(flash && a>0)return 0xfff6e0;
        if(style==0 && a<0 && Abs(v-4.5)<.85)return 0xd29150;
        if(a<0)return Dark;
        return v<2.6?Umber:style==0?0xbd7950:style==1?0x789fcc:0xb23a5c;
    }

    static void Quillons(V joint,V axis,double span){
        V n=axis.Side;
        if(finish==2){
            for(int s=-1;s<=1;s+=2){
                V end=joint+n*(s*span);
                V fang=end+axis*(style==0?14:style==1?-12:9)+n*(s*(style==1?-4:5));
                Stroke(end,fang,style==0?5:3.6,.85,Ink);
                Stroke(end,fang-axis*(style==1?-2:2),style==0?3.3:2,.5,Jewel);
                Line(end,fang-axis*(style==1?-3:3),.8,Pearl);
                if(style==1)Line(fang,joint-axis*16,1.4,Pearl);
                else{
                    V barb=joint+axis*(style==0?19:14)+n*(s*(style==0?13:10));
                    Stroke(joint+n*(s*4),barb,3.5,.9,Ink);
                    Stroke(joint+n*(s*4),barb-axis*2,2,.5,Jewel);
                }
            }
        }
        Dot(joint,4.2,Ink);
        Dot(joint,3.05,Umber);
        Dot(joint+Up,2.45,engraving<0?Jewel:Enamel[engraving]);
        Dot(joint+Up*2-Right,1,0xffffff);
    }

    static readonly V[] carry={
        new(28,26),new(19,28),new(-23,25),new(-25,20),
        new(-26,26),new(-7,34),new(24,27),new(28,27)
    };
    // The off-hand blade is carried in reverse behind the hip. The original
    // hem, legs and sleeves hide the hilt; only uncovered steel is exported.
    static readonly V[] restingTip={new(116,124),new(108,111),new(49,125),new(31,106),
        new(30,127),new(54,130),new(110,126),new(112,127)};
    static void Spare(Bitmap page,int row,int ox,int oy,V motion){
        int sign=row>=2 && row<=5?1:-1;
        var hand=new V(10*sign,-47)+motion;
        var axis=new V(sign*(row==2 || row==6?.68:1),row==2 || row==6?.94:.67).Unit;
        Edge(hand,axis,finish==2?48:43,true,-1,0);
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            int px=x-Origin+76,py=y-Origin+136;
            if((uint)px<152 && (uint)py<152 && page.GetPixel(ox+px,oy+py).A>0)
                steelMask[y*Stride+x]=false;
        }
    }

    // Match the moving tip on the original idle and stride sheets. Never
    // paint on top of the hem when the hand is behind the character.
    static Frame Carry(Bitmap page,int row,int step){
        Clear();
        int ox=(step<0?row:step)*152,oy=step<0?0:row*152;
        V a=carry[row].Unit,tip=new V();
        double max=double.NegativeInfinity;
        for(int y=80;y<146;y++)for(int x=16;x<138;x++){
            int c=page.GetPixel(ox+x,oy+y).ToArgb()&0xffffff;
            if(c!=0x766a79 && c!=0xa69ea4 && c!=0xd7cfc9 && c!=0xfff9e7)continue;
            V p=new(x-76,y-136);
            if(p.Dot(a)>max){tip=p;max=p.Dot(a);}
        }
        if(double.IsNegativeInfinity(max))throw new InvalidDataException($"No carried steel {row}/{step}");
        if(style==2)Spare(page,row,ox,oy,tip+new V(76,136)-restingTip[row]);
        if(finish==3)return new Frame();
        bool behind=row==1 || row==2;
        double reach=behind?12:row==3?29:37;
        V origin=tip-a*reach;
        double width=style==0?5.4:4.4;
        if(finish==2)width+=style==0?2.2:style==1?.65:1.3;
        double length=reach+(style==0?8:2)+(finish==2?4:0);
        metal=true;
        for(int y=-66;y<20;y++)for(int x=-80;x<81;x++){
            V q=new V(x,y)-origin;
            double u=q.Dot(a),v=q.Dot(a.Side);
            if(u<0 || u>length)continue;
            double span=Min(width,1+(length-u)*.58);
            if(style==2 && finish==2)span+=Max(0,3-Abs(u-10)*.6);
            double rim=span-Abs(v);
            if(rim<0)continue;
            if(behind && u<reach && y<16 && x>=-76 && x<76){
                var source=page.GetPixel(ox+x+76,oy+y+136);
                int rgb=source.ToArgb()&0xffffff;
                if(source.A>0 && rgb!=0x766a79 && rgb!=0xa69ea4 && rgb!=0xd7cfc9 && rgb!=0xfff9e7)continue;
            }
            Put(x,y,SteelColor(v,u,rim,false));
        }
        if(!behind)Quillons(origin,a,style==0?8:6);
        metal=false;
        return new Frame();
    }

    public static void BakeBlades(string art,string output){
        const int baseCount=104+8*96;
        string root=Path.Combine(art,"Characters","ScarfHeroine8Way","Pixel152");
        for(int hood=0;hood<2;hood++){
            string source=hood==1?"DH_RedHoodDown":"DH_RedHoodUp";
            using var idle=new Bitmap(Path.Combine(root,source+"_Idle152.png"));
            using var walk=new Bitmap(Path.Combine(root,"Walk",source+"_Walk152.png"));
            parts=new Pixel152Parts(art,hood==1);
            // Compact pre-awakening sheet for the paired sidearm only.
            style=2;finish=3;engraving=-1;
            using(var side=new BinaryWriter(File.Create(Path.Combine(output,$"Edge20{hood}.bytes")))){
                side.Write(new byte[48]);
                var belt=new Frame[104];
                for(int row=0;row<8;row++){
                    belt[row]=Carry(idle,row,-1);
                    for(int j=0;j<12;j++)belt[8+row*12+j]=Carry(walk,row,j);
                }
                SavePage(belt,512,Path.Combine(output,$"Edge20{hood}.png"),side);
            }
            for(style=0;style<3;style++)for(finish=1;finish<=2;finish++){
                string path=Path.Combine(output,$"Edge{style}{finish}{hood}");
                using var writer=new BinaryWriter(File.Create(path+".bytes"));
                int start=baseCount;
                for(int seal=style*4;seal<style*4+4;seal++){
                    var clip=SealClips[seal];
                    int count=Curves[(int)clip][^1].t+1;
                    writer.Write(start);writer.Write(firstSwordFrame[(int)clip-(int)Clip.Cleave]);writer.Write(count);
                    start+=count*8;
                }
                var f=new Frame[start];
                engraving=-1;
                for(int row=0;row<8;row++){
                    f[row]=Carry(idle,row,-1);
                    for(int j=0;j<12;j++)f[8+row*12+j]=Carry(walk,row,j);
                    for(int clip=0;clip<5;clip++){
                        var id=Clip.Cleave+clip;
                        BakeClip(f,104+row*96+firstSwordFrame[clip],row,id,Curves[(int)id][^1].t+1);
                    }
                }
                start=baseCount;
                for(engraving=style*4;engraving<style*4+4;engraving++){
                    var clip=SealClips[engraving];
                    int count=Curves[(int)clip][^1].t+1;
                    for(int row=0;row<8;row++)BakeClip(f,start+row*count,row,clip,count);
                    start+=count*8;
                }
                SavePage(f,3072,path+".png",writer);
            }
        }
        engraving=-1;finish=0;
    }
}
