// Ghost of the girl who wore the mantle. A single strip in the king's room.
// Coordinates match the combat rig. The floor pivot is (64, 12) from bottom left.
public static partial class CombatRig
{
    public static void BakeCoda(string art,string output)
    {
        parts=new Pixel152Parts(art);
        int[,] pattern=parts.Body(4,true);
        using var poses=new Bitmap(128*12,144);
        for(int frame=0;frame<12;frame++){
            Clear();
            double bow=Ease(frame/11.0);
            V shoulder=new(-7*bow,-72+3*bow);
            SpiritHem(bow);
            // Keep the original clasp and mantle on the torso as the hood turns.
            for(int y=55;y<=93;y++)
            for(int x=-26;x<=40;x++){
                int shade=pattern[76+x,y];
                if(shade==0)continue;
                int rgb=shade&0xffffff;
                if(y<=57 && x>9)continue;
                if(y>=90 || y>=82 && x<9)continue;
                double high=1-Ease((y-64)/17.0);
                double trail=Window(x,6,27)*Window(y,59,77);
                int u=x+R(high*shoulder.x+trail*2*bow);
                int v=y-136+R(3*bow*high-trail*bow*3);
                Put(u,v,GhostDye(rgb));
            }
            // Fold the hands close against her heart.
            V palm=shoulder+new V(-14,11+bow);
            RestArm(shoulder+new V(1,4),palm,1,false,false);
            Dot(palm+new V(1,-1),3,Skin);
            Line(palm+new V(3,0),palm+new V(3,2),.6,Blush);
            // A pale lock hanging outside the hood, tucked behind the clasp.
            V root=shoulder+new V(3,-12);
            V mid=shoulder+new V(9-5*bow,0);
            V tip=shoulder+new V(10-10*bow,17);
            Stroke(root,mid,5,4,0x503d60);
            Stroke(mid,tip,4,1,0x503d60);
            Stroke(root,mid,4,3,0xbab8d4);
            Stroke(mid,tip,3,.3,0xbab8d4);
            Stroke(mid-Right,tip-Right,1.6,.2,0xfff8ec);
            V collar=shoulder+new V(-7,-7);
            Dot(collar,4,0x582235);
            Dot(collar,3,Gold);
            Dot(collar,2,0xb93944);
            Dot(collar+Up-Right,1,0xfff6cd);
            SpiritHood(pattern,shoulder,bow);
            if(left<=Origin-64 || right>=Origin+63 || top<=Origin-132 || bottom>=Origin+11)
                throw new InvalidOperationException("Clipped bow frame "+frame);
            for(int y=0;y<144;y++)
            for(int x=0;x<128;x++){
                int c=tile[(Origin-132+y)*Stride+Origin-64+x];
                if(c!=0)poses.SetPixel(frame*128+x,y,Color.FromArgb(c));
            }
        }
        poses.Save(Path.Combine(output,"CodaActors.png"),ImageFormat.Png);
        // Use the actual combat blades, including the two forged silhouettes.
        // Bottom-aligned grip at (40,32), point up. Twins share one origin.
        using var weapons=new Bitmap(4*80,3*112);
        engraving=-1;
        for(int level=0;level<3;level++)
        for(int col=0;col<4;col++){
            style=Max(0,col-1);
            finish=col==0?0:level;
            Clear();
            if(col==3){
                Edge(new V(-8,0),new V(-.36,-.93).Unit,43,true,-1,0);
                Edge(new V(8,0),new V(.36,-.93).Unit,43,true,-1,0);
            }
            else Edge(new V(0,0),Up,col==0?31:col==1?68:57,col!=0,-1,0);
            for(int y=0;y<112;y++)
            for(int x=0;x<80;x++){
                int c=tile[(Origin+y-80)*Stride+Origin+x-40];
                if(c!=0)weapons.SetPixel(col*80+x,level*112+y,Color.FromArgb(c));
            }
        }
        weapons.Save(Path.Combine(output,"CodaSteel.png"),ImageFormat.Png);
    }

    // Lift the royal red folds and keep their deep lining legible in the hall.
    static int GhostDye(int rgb)=>rgb switch {
        0x381626=>0x491831,0x661931=>0x8b1d42,0x8a2036=>0xb32842,
        0xb52a3b=>0xe43849,0xd64843=>0xfa6749,0xe7b580=>0xffcc7a,
        0x251f21=>0x38283d,0x242333=>0x342b48,0x39384e=>0x4d4467,
        0x49465f=>0x6b6289,0x58546e=>0x887c9e,_=>rgb
    };

    static void SpiritHood(int[,] pattern,V shoulder,double bow)
    {
        // Inverse sampling around the neck keeps the woven gold border solid.
        double angle=.52*bow,co=Cos(angle),si=Sin(angle);
        for(int y=-129;y<-49;y++)
        for(int x=-58;x<=36;x++){
            int u=76+R((x-shoulder.x)*co-(y-shoulder.y)*si);
            int v=64+R((x-shoulder.x)*si+(y-shoulder.y)*co);
            if(v<=0 || v>55 || u<2 || u>=152)continue;
            int raw=pattern[u,v];
            if(raw==0)continue;
            int rgb=raw&0xffffff,c=GhostDye(rgb);
            bool fringe=u<Min(88,42+v) && v>=20;
            if(rgb==0xb52a3b && (pattern[u-1,v]==0 || pattern[u-2,v-1]==0))
                c=0xff8c64;
            if(fringe){
                if(rgb==Ink)c=0x5b4a70;
                if(rgb==0x483c41)c=0xb9b7d6;
                if(rgb==0x78656b)c=0xfff7ef;
            }
            if(u>=62 && u<=69 && v>=39 && v<=43){
                if(bow>.13)c=(v==42 && u>=63 && u<=68 || v==41 && (u==63 || u==68))
                    ?0x56354b:0xffdfcf;
                else if(rgb==Ink)c=0x38212e;
                else if(u==64 && v==41)c=0xfffce2;
            }
            Put(x,y,c);
        }
    }

    static void SpiritHem(double bow)
    {
        // Let the pleats unravel into three ribbons of light instead of feet.
        for(int y=-54;y<=0;y++){
            double t=(y+54)/54.0;
            double drift=17*t*t-Sin(7*t+bow)*4*t;
            double wide=11+7*Sin(PI*t)-11*t*t;
            for(int i=-22;i<=22;i++){
                double fold=i/wide;
                double wisp=Sin(11*fold+3*t);
                double edge=Abs(fold);
                if(edge>1 || t>.82+.16*wisp)continue;
                int shade=wisp>.6?0x9387ae:wisp>-.1?0x776987:wisp>-.7?0x574861:0x392f57;
                double hem=.48+.04*wisp-.13*edge*edge;
                double v=t-hem;
                if(edge>.90)shade=0x412a4d;
                if(v>-.04)shade=wisp>.3?0xffe3ad:0xf6b472;
                if(v>.0)shade=0x6b3555;
                if(v>.03)shade=wisp>.65 || edge>.88?0xffdfbf:wisp<-.6?0xb94879:0xff7994;
                int alpha=R(255*(1-Window(t,.27,1.07))*(1-Window(v,0,.15)*Sat(.45-.55*wisp)));
                if(alpha>0)Put(i+R(drift),y,shade|(alpha<<24));
            }
        }
        for(int i=0;i<31;i++){
            double u=Sin(i*37);
            int v=i*23%36;
            int x=R(20*u+v*.49+2*bow);
            int y=-31+v-R(3*bow);
            int shade=i%3==0?0xffeac0:0xff8799;
            int c=shade|((230-4*v)<<24);
            Put(x,y,c);
            if(i%5==1)Put(x,y-1,c);
            if(i%13==0){ Put(x+1,y,c); Put(x-1,y,c); Put(x,y-1,c); Put(x,y+1,c); }
        }
    }
}
