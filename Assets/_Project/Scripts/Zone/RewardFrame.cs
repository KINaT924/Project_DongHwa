using UnityEngine;
using static DongHwa.Zone.RunHudArt;

namespace DongHwa.Zone
{
    // Reuse the map and HP bar's pixel grid. Frames are painted only when
    // entries or focus change. Light and motion are animated by the view.
    internal static class RewardFrame
    {
        static readonly Color32 Ebony = new(12, 8, 18, 255);
        static readonly Color32 Velvet = new(31, 19, 33, 255);
        static readonly Color32 Bronze = new(105, 70, 54, 255);
        static readonly Color32 Rose = new(255, 139, 109, 255);
        static readonly Color32 Ice = new(129, 220, 209, 255);

        public static Color32 Accent(string form) => form switch
        {
            "망토" => Rose,
            "단검" or "회복" => Ice,
            _ => Ivory
        };

        static void Bevel(RunHudArt art, int w, int h, int edge, int cut, Color32 tint)
        {
            for (int y = edge; y < h-edge; y++)
            {
                int x = edge + Mathf.Max(0, cut + edge - Mathf.Min(y,h-1-y));
                art.Fill(x,y,w-2*x,1,tint);
            }
        }

        public static void Card(RunHudArt art, string form, bool selected)
        {
            const int w = 162, h = 194;
            var accent = Accent(form);
            Color32 rim = selected ? Gold : Bronze;
            Color32 shine = selected ? Ivory : Gold;
            art.Clear();
            Bevel(art,w,h,0,14,Ebony);
            Bevel(art,w,h,2,13,Copper);
            Bevel(art,w,h,3,12,shine);
            Bevel(art,w,h,4,12,Ink);
            Bevel(art,w,h,6,11,rim);
            Bevel(art,w,h,7,11,Velvet);

            // Woven silk under a circular metal mount. Keep the grain out of the text.
            Color32 silk = Color32.Lerp(Velvet,accent,selected ? .12f : .07f);
            Color32 high = Color32.Lerp(silk,accent,.05f);
            for (int y = 105; y < 184; y++)
            for (int x = 11; x < 151; x++)
            {
                int u = Mathf.Abs(81-x), v = Mathf.Abs(y-134);
                if (u + v > 103) continue;
                bool warp = (u+v)%10 == 0 || (u-v)%10 == 0;
                art.Pixel(x,y,warp ? high : silk);
            }
            const int cx=81, cy=133;
            for (int y=-33; y<=33; y++)
            for (int x=-33; x<=33; x++)
            {
                int rr = x*x + y*y;
                if (rr>1089) continue;
                Color32 ink = rr>1024 ? Ebony : rr>961 ? (y>x ? shine : rim) :
                    rr>841 ? Ink : rr>784 ? rim :
                    Color32.Lerp(silk,Ebony,Mathf.Sqrt(rr)/38);
                art.Pixel(cx+x,cy+y,ink);
            }

            for (int side=-1; side<=1; side+=2)
            {
                // Winged fittings on the central locket.
                for (int n=0; n<3; n++)
                {
                    int length=24-n*4;
                    for(int k=0;k<length;k++)
                    {
                        int x=cx+(34+k)*side, y=cy+3-5*n+k/4;
                        art.Fill(x,y,1,k<length-3 ? 3 : 1,k>5 ? rim : Bronze);
                        art.Pixel(x,y+1,k>length/2 ? shine : rim);
                    }
                }
                for (int v=-1;v<=1;v+=2)
                {
                    int x=side<0?12:w-13, y=v<0?12:h-13;
                    for (int k=11;k<32;k++)
                    {
                        Color32 c=k<16?shine:k<24?rim:Copper;
                        art.Pixel(x-side*k,y+v*7,c);
                        art.Pixel(x+side*7,y-v*k,c);
                    }
                    art.Gem(x,y,6,Ebony);
                    art.Gem(x,y,5,rim);
                    art.Gem(x,y,4,Ink);
                    art.Gem(x,y,3,Color32.Lerp(Enamel,accent,.24f));
                    art.Gem(x-1,y+1,1,accent);
                }
                art.Gem(cx+side*61,cy+8,2,shine);
                art.Gem(cx+side*61,cy+8,1,accent);
                art.Gem(cx+side*40,cy+21,1,shine);
                art.Gem(cx+side*46,cy-20,1,rim);
                art.Pixel(cx+side*42,cy-15,shine);
            }
            art.Fill(21,80,120,1,Bronze);
            art.Gem(cx,80,4,Velvet);
            art.Gem(cx,80,2,rim);
            art.Pixel(cx,80,accent);
            // Lower ribbon doubles as an action prompt.
            for (int y=12;y<=32;y++)
            {
                int x=18+Mathf.Abs(22-y)/2;
                art.Fill(x,y,w-x*2,1,selected ? Enamel : Ebony);
                art.Pixel(x,y,rim);
                art.Pixel(w-1-x,y,rim);
            }
            art.Fill(23,33,116,1,rim);
            art.Fill(23,11,116,1,Copper);
            if (selected)
            {
                for (int d=-3;d<=3;d++)
                {
                    art.Fill(14-Mathf.Abs(d),22+d,3,1,Ivory);
                    art.Fill(w-17+Mathf.Abs(d),22+d,3,1,Ivory);
                }
            }
            art.Apply();
        }

        public static void Purse(RunHudArt art)
        {
            const int w=76, h=18;
            art.Clear();
            for(int i=0;i<w;i++)
                art.Fill(i,1,1,h-2,new Color32(11,9,14,(byte)Mathf.Min(178,Mathf.Min(i,w-i)*24)));
            art.Fill(36,4,1,10,Bronze);
            // Crown coin and the red enamel pendant.
            for (int y=-5;y<=5;y++)
            for (int x=-5;x<=5;x++)
            {
                int rr=x*x+y*y;
                if (rr<=28)
                    art.Pixel(x+10,y+9,rr>19 ? (y>x ? Ivory : Gold) : rr>13 ? Copper : Gold);
            }
            art.Gem(10,9,2,Copper);
            art.Gem(10,10,1,Ivory);
            art.Gem(46,9,6,Gold);
            art.Gem(46,9,5,Enamel);
            art.Gem(46,9,3,Ruby);
            art.Gem(45,10,1,Ivory);
            art.Apply();
        }
    }
}
