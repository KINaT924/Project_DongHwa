// Included by BakeCombat.ps1. The equipment and limbs in each 152px idle
// frame are already composited. Separate them once, before posing the body.
public sealed class Pixel152Parts
{
    const int Size = 152;
    const string Key = "kthpfmrbwusazcdjginvlqoexKDSRLHGABCFY";
    static readonly int[] Palette = {
        0x251f21,0x483c41,0x78656b,0xecaf91,0xffd9bc,0xc67e64,0x503428,0xa77250,
        0xfff6e8,0x203941,0x507a7d,0x789fa1,0x355b60,0xffe9cd,0xc0a48e,0x997764,
        0xe7b580,0x242333,0x39384e,0x49465f,0x58546e,0x736e87,0x875b40,0x593c2f,
        0x3e2c28,0x381626,0x661931,0x8a2036,0xb52a3b,0xd64843,0xf47753,0xf3b569,
        0x766a79,0xa69ea4,0xd7cfc9,0xfff9e7,0xffdc8c
    };

    // Order in the original strip is E NE N NW W SW S SE.
    static readonly int[] Waist    = {82,78,82,78,82,79,82,83};
    static readonly int[] Left     = {71,72,68,69,66,68,70,74};
    static readonly int[] Right    = {87,83,82,79,81,78,82,88};
    static readonly int[] Buttons  = {86,-1,-1,-1,67,71,75,82};
    static readonly int[] Neck     = {61,59,62,59,61,62,63,64};

    public const int BootPivot=20;
    readonly int[][,] bodies=new int[16][,],shoes=new int[8][,];
    public readonly bool HoodDown;

    public Pixel152Parts(string artRoot, bool hoodDown=false)
    {
        HoodDown=hoodDown;
        string prefix = System.IO.Path.Combine(artRoot, "Characters/ScarfHeroine8Way/Pixel152/DH_");
        using (var basic = new Bitmap(prefix+"Heroine_Idle152.png"))
        using (var red = new Bitmap(prefix+(hoodDown ? "RedHoodDown" : "RedHoodUp")+"_Idle152.png"))
        {
            for (int row=0; row<8; row++) {
                char[,] source = Read(basic,row);
                var cloth = Garment(source,row);
                bodies[row] = Composite(source,cloth,row,false);
                var cloaked=Read(red,row);
                // Keep skin, eyes and chin from the same head inside the hood.
                if(row>=5 || row==0 || row==4) {
                    for(int y=38;y<=54;y++)
                    for(int x=54;x<=98;x++)
                        if("pfmrwb".IndexOf(source[x,y])>=0 && "KDRSLHjg".IndexOf(cloaked[x,y])<0)
                            cloaked[x,y]=source[x,y];
                }
                bodies[row+8] = Composite(cloaked,cloth,row,true);
                shoes[row] = Boot(row);
            }
        }
    }

    public int[,] Body(int row,bool red) => bodies[row+(red?8:0)];
    public int[,] Foot(int row) => shoes[row];

    static int Ink(char id) => unchecked((int)0xff000000) | Palette[Key.IndexOf(id)];

    static char[,] Read(Bitmap strip,int row) {
        if (strip.Width != 8*Size || strip.Height != Size)
            throw new ArgumentException("Expected a horizontal strip of eight 152px idle frames.");
        var pixels = new char[Size,Size];
        for (int y=0; y<Size; y++)
        for (int x=0; x<Size; x++) {
            var color = strip.GetPixel(row*Size+x,y);
            if (color.A == 0) continue;
            int index = Array.IndexOf(Palette,color.ToArgb() & 0xffffff);
            if (index<0) throw new ArgumentException("Unexpected Pixel152 colour "+color);
            pixels[x,y] = Key[index];
        }
        // Match SE's two-pixel eye stagger and jaw width without reversing
        // the hair part, hood, scarf knot or shoulder on the SW turn.
        if(row==5)
            for(int y=0;y<SouthWest.Length;y++)
            for(int x=0;x<SouthWest[y].Length;x++)
                pixels[64+x,41+y]=SouthWest[y][x];
        return pixels;
    }

    static readonly string[] SouthWest={
        "kkkffkpkbfffpffffkk",
        "kkkkkkpbffffpffpktk",
        "kkrrrwffffffpffktkk",
        "kkrrrwffffffkkkkkkt",
        "kffbbffffffkrrrwwpt",
        "kfffffffffffrrrwwbh",
        "kpffffffffffbbbwpfb",
        "khfffffffffffffffpt",
        "kkpfffffffffffffffk",
        "kkkpffffmmffffffptt",
        "kkkkhffffffffffhtkk",
        "kkkkkpfffffffpmkkkk",
        "kkkkkkbhffffbkkkkkk"
    };

    // Both costumes have the same dress. Use the unobstructed heroine hem
    // under the sword, continuing the pleats through her resting hands.
    static char[,] Garment(char[,] src,int row) {
        var dress = new char[Size,Size];
        int belt=Waist[row], button=Buttons[row];
        for (int y=60; y<=115; y++) {
            int left=Left[row], right=Right[row];
            if (y>belt) {
                int first=Size, last=-1;
                for (int x=40; x<106; x++) {
                    if ("nvlq".IndexOf(src[x,y])<0) continue;
                    first=Min(first,x); last=Max(last,x);
                }
                if (last<0) continue;
                if (y>=94) { left=first; right=last; }
                else {
                    int drop = y-belt;
                    left=Max(left-drop,Min(first,left-drop/2));
                    right=Min(right+drop,Max(last,right+drop/2));
                }
            }
            for (int x=left; x<=right; x++) {
                char c=src[x,y];
                if ("invlq".IndexOf(c)>=0) dress[x,y]=c;
                else if (Abs(y-belt)<=1) dress[x,y]='k';
                else if (y<belt) {
                    if (Abs(x-button)<=2 && "Ygje".IndexOf(c)>=0 && y>=66) dress[x,y]=c;
                    else if (y<=68 && Abs(x-button)<=2 && "dcfwjp".IndexOf(c)>=0) dress[x,y]=c;
                    else dress[x,y] = x<left+2 || x>right-2 ? 'n' : y<69 ? 'l' : 'v';
                }
                else {
                    int sample=x;
                    // Trace the same fold down to the first exposed pixel.
                    for (int sy=y+1; sy<106; sy++) {
                        if ("invlq".IndexOf(src[sample,sy])<0) continue;
                        dress[x,y]=src[sample,sy]; break;
                    }
                    if (dress[x,y]==0) dress[x,y]='n';
                }
            }
        }
        return dress;
    }

    // Keep the original cape, lining and trim. These boundaries follow the
    // folded inner edges and exclude the weapon, hands and puffed sleeves.
    static bool Mantle(int row,int x,int y,char c) {
        if (y<=63) return true;
        if ("KDRSLH".IndexOf(c)>=0 && y<95 && !(row==3 && x<68)) return true;
        if ("kxmjeg".IndexOf(c)<0) return false;
        switch(row) {
            case 0: return y<=94 && x<=Max(64,119-y*7/10);
            case 1: return y<=90 && x<=Min(90-(y-64)/3,169-y);
            case 2: return y<=99;
            case 3: return y<=91 && x>=Min(78,70+(y-64)/2);
            case 4: return y<=89 && x>=Min(86,76+(y-64)/2);
            case 5: return y<=95 && (x>=Min(93,79+(y-64)*2/3) || (y<75 && x<Max(61,68-(y-64))));
            case 6: return y<=96 && (x<=Max(54,72-(y-64)*2) || x>=Min(96,81+y-64));
            default:return y<=98 && (x<=Max(60,79-(y-64)*2) || (y<=68 && x>=85));
        }
    }

    static bool Scarf(char[,] src,int x,int y) {
        if ("usaz".IndexOf(src[x,y])>=0) return true;
        if ((x>=55 && x<97) || y>80 || "wck".IndexOf(src[x,y])<0) return false;
        for (int v=Max(0,y-2); v<=y+2; v++)
        for (int u=Max(0,x-2); u<=Min(Size-1,x+2); u++)
            if ("usaz".IndexOf(src[u,v])>=0) return true;
        return false;
    }

    // Uncover the dark lining between the gold edging and the bodice when
    // an arm moves away. It ends at the lowest point of the original cape.
    static void Lining(char[,] pixels,char[,] dress,int row) {
        for (int y=64; y<=95; y++) {
            int left=76, right=76;
            while (dress[left,y]!=0) left--;
            while (dress[right,y]!=0) right++;
            if (row==6 || row==7 || row==0 || (row==5 && y<76)) {
                int edge=left;
                while (edge>25 && (pixels[edge,y]==0 || (edge>50 && row==6 && pixels[edge,y]!='g'))) edge--;
                if (edge>25)
                    for (int x=edge+1; x<=left; x++)
                        pixels[x,y]=x>left-2 || x==edge+1 || (row==5 && y==75) || (row==6 && y>92) ? 'k' : x>left-5 ? 'K' : 'D';
            }
            if (row==6 || row==5 || row==4) {
                int edge=right;
                while (edge<125 && (pixels[edge,y]==0 || (row==6 && edge<98 && pixels[edge,y]!='g'))) edge++;
                if (edge<125)
                    for (int x=right; x<edge; x++)
                        pixels[x,y]=x<right+2 || x==edge-1 || (row==6 && y>92) ? 'k' : x<right+5 ? 'K' : 'D';
            }
        }
    }

    static int[,] Composite(char[,] src,char[,] dress,int row,bool hood) {
        var pixels=new char[Size,Size];
        for (int y=0; y<118; y++)
        for (int x=0; x<Size; x++) {
            char c=src[x,y];
            bool keep = hood ? Mantle(row,x,y,c)
                : y<=Neck[row] || Scarf(src,x,y);
            pixels[x,y]=keep && c!=0 ? c : dress[x,y];
        }
        if (hood) Lining(pixels,dress,row);
        var dots = new int[Size,Size];
        for (int y=2; y<119; y++)
        for (int x=2; x<Size-2; x++) {
            char c=pixels[x,y];
            if (c==0 && y>=60 && (dress[x-1,y]!=0 || dress[x+1,y]!=0 ||
                dress[x,y-1]!=0 || dress[x,y+1]!=0 || dress[x-2,y]!=0 ||
                dress[x+2,y]!=0 || dress[x,y-2]!=0)) c='k';
            if (c!=0) dots[x,y]=Ink(c);
        }
        return dots;
    }

    // Local shoe tiles and sole pivots from Walk/DH_Walk152_Source.zip,
    // Feet.cs. Using the original unobstructed tiles avoids seams where
    // the two boots overlap in the idle strip.
    static readonly string[] side = {
        ".kkkkkkkkkkk", "kkxeeeeeeeexk", "kkooooeYgggek",
        "kkooooegeejek", "kkooooegoojek", ".kkooeegggjek",
        "..keeeeeeeek", "..keeeeeeeek", "..keooooooxk",
        "..koooooooxk", ".kxooooooookk", "kkeooooooooookkk",
        "kkeoooooooooooooxkk", "kkeoooooooooooooook", ".kkoookoooooooooook",
        ".kkoxxkxxeeeeeeexkk", ".kxkxxkkkkkkkkxxkk", "..kkkkk.kkkkkkkkk"
    };
    static readonly string[] away = {
        ".kkkkkkkkkk", "kxexxxxxxekk", "kxeeeeeeeexk",
        "kxeeeeeeeexk", "kkeeeeeeeekk", ".kkxxeeexkk",
        ".kkkkkkkkkk", ".kkeeeeeekk", ".kkeeeeeekk",
        ".kxeeeeeekk", "kkxeeeeeexkk", "kxeeeeeeeekk",
        "kxeeeeeeeekk", "kxeeeeeeeekk", "kkkkkkkkkxkk",
        ".kkkxxxxkkk", ".kkkxxxxkkk", "..kkkkkkkk"
    };
    static readonly string[] toward = {
        ".kkkkkkkkkk", "kkkkkkkkxxkk", "keeeeeeexxxk",
        "keeYgggexxxk", "keegeejeeekk", "kkxgoojexkkk",
        ".kxgggjexkk", ".kxxxxxexk", ".kxeeeeeek",
        ".kxeeeeeekk", "kkeeeeeeexk", "kxeeooooeekk",
        "kxeoooooeekk", "kxeoooooeekk", "kxeeeeeeeekk",
        "kkeeeeeeexkk", ".kkxxxxxxkk", ".kkkkkkkkk"
    };
    static readonly string[] backNear = {
        ".kkkkkkkkkk", "kkxxxxxeexxk", "kxooooooooxk",
        "kxooooooooxk", ".kxxxeeeoggk", ".kxxxxeegojk",
        ".kxoooeegojk", ".kxoooegjgkk", ".kxoooeeooxkk",
        ".kxoooooeeexkk", ".kxoooooooeexxkk", "kkooooooooooooxk",
        "kxooooooooooooek", "kxeooooooooooxkk", "kxeeexxxxeexxkk",
        "kxexxxxxkkkkkk", ".kxeeexkk", "..kkkkkk"
    };
    static readonly string[] frontNear = {
        "...kkkkkkkkkk", "..kkeekkkxeeek", "..kkeYgggeeeekk",
        "..kkegeejeeexk", "...kxgoojeexxk", "....kgggjxkkk",
        "....kxxxxxxxk", "....kxxxxeexk", "....kooooeexk",
        "...kkooooeexk", "..kkkooooeeexk", ".kxoooooeexeek",
        "koooooooeeeeek", "koooooooeeeexkk", "keoooooxxxkxxkk",
        "keeeexxxxxkkkk", "kkxxxxxxkkkkk", ".kkkkkkkk"
    };

    static int[,] Boot(int row) {
        var dots=new int[40,24];
        string[] tile; int pivot=5, flip=1;
        switch(row) {
            case 0: case 4: tile=side; pivot=6; flip=row==0?1:-1; break;
            case 1: case 3: tile=backNear; flip=row==1?1:-1; break;
            case 2: tile=away; break;
            case 6: tile=toward; break;
            default: tile=frontNear; pivot=8; flip=row==5?1:-1; break;
        }
        for(int y=0; y<tile.Length; y++)
        for(int x=0; x<tile[y].Length; x++) {
            char c=tile[y][x];
            if (c!='.') dots[BootPivot+(x-pivot)*flip,BootPivot+y+1-tile.Length]=Ink(c);
        }
        return dots;
    }
}
