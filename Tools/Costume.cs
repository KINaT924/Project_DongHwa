// Shared by the gait and strike bakers. All anchors are relative to the pelvis.
// The view is slightly elevated. Front details turn out of sight at the side seam.
public static class Costume {
    static Color Dye(int rgb) => Color.FromArgb(255,rgb>>16,(rgb>>8)&255,rgb&255);
    public static void Paint(Action<double,double,Color> pixel, int yaw, bool red,
        double shoulderX, double shoulderY, double flutter, double drag) {
        double a=PI*yaw/16, dx=Cos(a),dy=-Sin(a);
        double breadth=Abs(dy), back=Max(0,-dy);
        double torso=red?8:12, hem=red?10:14;
        double scale=red?.77:1;
        for(int j=(int)hem;j>=-torso;j--){
            double u=Max(0,j/hem), v=Max(0,-j/torso);
            double r=scale*(4.6+(2.5*breadth+1)*v+(5.3+2*breadth)*u);
            double mid=shoulderX*v - dx*(1.8+drag)*u*u + flutter*u;
            double y=j+(shoulderY+torso)*v;
            int radius=(int)Round(r);
            for(int i=-radius;i<=radius;i++){
                double s=(double)i/radius;
                double facing=dx*s+dy*Sqrt(Max(0,1-s*s));
                double pleat=Cos(12*Asin(s)-a*4+u*flutter*.3);
                int dye=s<-.3?0x46425d:s>.38?0x242136:0x35324c;
                if(j>1){
                    if(pleat>.41)dye=0x211e33;
                    if(pleat<-.56)dye=s>.3?0x474461:0x595778;
                    if(j==hem-1)dye=red?0xb58267:0x79718a;
                    y=j-Round(2*s*s*u);
                }
                if(j==0 || j==-1) dye=j==0?0x382331:0x8e5441;
                if(facing>.94 && j==-1)dye=0xffce80;
                if(facing>.97 && j< -1 && (-j)%3==0)dye=0xefba74;
                if(j==hem || Abs(i)==radius)dye=0x201828;
                pixel(mid+i,y,Dye(dye));
            }
        }
        if(!red || back<.04)return;
        // Back panel of the hooded mantle. The seam follows the spine and the hem lifts in a turn.
        for(int j=0;j<16;j++){
            double t=j/15.0;
            int w=(int)Round((4+6*t)*(.52+.48*back));
            double seam=shoulderX*(1-t)-dx*(4+t*(6+drag))+flutter*t;
            for(int i=-w;i<=w;i++){
                double s=(double)i/w;
                int dye=Abs(i)==w || j==15?0x451423:j==14?0xf18755:
                    s<-.7?0xd63640:s<-.42?0x86132c:s<.22?0xb42336:s<.53?0x98172d:0x72162d;
                if(Abs(i)<=1 && j==7)dye=0xe55240;
                pixel(seam+i,shoulderY+j-1-Round(2*t*s*s),Dye(dye));
            }
        }
    }
}
