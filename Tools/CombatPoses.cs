// Keys are measured in native sprite pixels, with the ground at zero.
// In each pair, the first coordinate is along the aim. For feet the second
// is lift; for hands it is the screen drop below the shoulder. Angles are
// clockwise degrees relative to aim, mirrored on the three left views.
public static partial class CombatRig
{
    enum Clip { Lunge, Kick, Stab, Crescent, Dodge, Landing, Cleave, Rise, Breaker, Parry, Charge }

    readonly struct V
    {
        public readonly double x,y;
        public V(double x,double y) { this.x=x; this.y=y; }
        public static V operator +(V a,V b)=>new V(a.x+b.x,a.y+b.y);
        public static V operator -(V a,V b)=>new V(a.x-b.x,a.y-b.y);
        public static V operator *(V a,double s)=>new V(a.x*s,a.y*s);
        public V Side=>new V(-y,x);
        public double Length=>Sqrt(x*x+y*y);
        public V Unit=>this*(1/Max(Length,.001));
        public double Dot(V b)=>x*b.x+y*b.y;
    }

    readonly struct Key
    {
        public readonly int t;
        public readonly V hip,lead,rear,grip,other;
        public readonly double lean,angle;
        // 'other' is the balancing arm's wrist for single-handed attacks.
        // Two-handed cuts use it for the hilt's lateral reach and elevation:
        // +1 overhead, 0 at the horizon of the swing, -1 against the floor.
        public Key(int t,double drive,double drop,double lean,
                   double lead,double lift,double rear,double raise,
                   double reach,double dip,double angle,double free,double freeY){
            this.t=t; hip=new V(drive,drop); this.lean=lean;
            this.lead=new V(lead,lift); this.rear=new V(rear,raise);
            grip=new V(reach,dip); this.angle=angle; other=new V(free,freeY);
        }
    }

    // Time | hips & shoulder lean | leading and trailing heels | wrist & edge | free hand
    static readonly Key[] Lunge={
        new( 0,  0, 0, 0,    -4, 0,  5, 0,      0,27, 75,      1,25),
        new( 3, -4, 4,-1,   -10, 0,  7, 3,    -11,17, 32,     15,11),
        new( 5, -8, 8, 2,   -16, 0, 10, 6,    -21,10, 15,     21, 2),
        new( 7, -3, 5, 7,   -21, 1, 17,10,    -13, 4,-12,     16,-3),
        new( 8,  3, 3,10,   -24, 6, 23, 8,      5, 3,-16,      1,-3),
        new( 9,  8, 4,13,   -25,11, 26, 4,     26, 3, -7,    -18, 0),
        new(10, 12, 6,14,   -25,13, 27, 0,     34, 5, -2,    -29, 1),
        new(12, 13, 9,12,   -20,11, 26, 0,     29, 7,  4,    -28, 3),
        new(15,  9, 5, 7,   -10, 6, 21, 0,     16,11, 27,    -12,11),
        new(19,  4, 2, 1,    -4, 1, 13, 0,      4,14, 46,      5,15)
    };
    static readonly Key[] Kick={
        new( 0,  4, 2, 1,    -4, 1, 13, 0,      4,14, 46,      5,15),
        new( 3,  6, 7, 4,    -4, 5, 11, 0,     -4,10, 64,     16, 7),
        new( 6,  5, 4, 1,     4,18,  8, 0,    -14, 5, 84,     20,-3),
        new( 9,  3, 0,-5,    15,32,  4, 0,    -21, 4,102,     18,-7),
        new(11,  3,-2,-8,    30,49,  2, 0,    -26, 4,126,     16,-8),
        new(13,  6,-5,-13,   54,69,  1, 2,    -30, 6,143,     11,-5),
        new(14,  7,-5,-13,   53,73,  0, 2,    -29, 7,142,     10,-3),
        new(17,  6,-3,-9,    39,65,  0, 0,    -23,12,119,     14, 1),
        new(21,  4, 0,-5,    17,42, -1, 0,    -19,14, 74,     19, 3),
        new(25,  1, 2,-2,    11,22, -5, 0,    -16,12, 33,     17, 5)
    };
    static readonly Key[] Stab={
        new( 0,  1, 2,-2,    11,22, -5, 0,    -16,12, 33,     17, 5),
        new( 3, -2, 5,-3,    12,16, -9, 0,    -19, 7, 10,     18, 0),
        new( 5, -2, 8, 1,    15,11,-13, 0,    -10, 3, -9,     16,-3),
        new( 7,  4,10, 6,    21, 5,-18, 1,     13, 4, -5,     -5, 4),
        new( 9, 10,12,12,    25, 0,-23, 4,     32, 9,  7,    -24, 8),
        new(11, 11,12,11,    25, 0,-22, 4,     30,13, 17,    -26, 8),
        new(14,  6, 6, 6,    19, 0,-17, 1,     14,15, 47,    -13,13),
        new(17,  2, 2, 1,    11, 2, -9, 0,      3,19, 83,      4,19),
        new(21,  0, 0, 0,     4, 0, -5, 0,      0,27, 75,      1,25)
    };
    static readonly Key[] Crescent={
        new( 0,  0, 0, 0,     4, 0, -5, 0,      0,27, 75,      1,25),
        new( 4, -4, 6, 4,    10, 4,-10, 0,    -10,18,128,     16, 8),
        new( 7, -6,11, 7,    14, 7,-16, 0,    -19, 9,169,     24, 1),
        new( 9, -1,10, 9,    20, 5,-16, 1,      1,20,118,     16, 6),
        new(11,  5, 6, 9,    23, 2,-18, 5,     26,14, 39,     -9, 7),
        new(12,  8, 3, 6,    24, 0,-19, 7,     34, 6, -6,    -24, 4),
        new(14,  5,-3, 1,    18, 4,-18,10,     23,-8,-66,    -29, 8),
        new(17, -1,-5,-7,    10,12,-20, 5,     -6,-9,-131,   -11,17),
        new(20, -6, 1,-6,     6, 9,-18, 0,    -14, 5,-167,     7,13),
        new(23, -5, 7,-1,     6, 1,-12, 0,     -8,16,-228,    12,16),
        new(27,  0, 0, 0,     4, 0, -5, 0,      0,27,-285,     1,25)
    };
    static readonly Key[] Dodge={
        new( 0,  0, 3, 2,     5, 0, -6, 0,      4,24,  0,      1,23),
        new( 2, -7,11, 9,    15, 0,-13, 3,     19,12,  0,     12, 3),
        new( 4, -9,-2, 5,    19, 9,-19,15,     30, 3,  0,      5,-6),
        new( 6, -7,-9,-2,    13,16,-24,12,     28,-2,  0,    -11,-5),
        new( 8, -6, 2,-5,    17,11,-23, 0,     20, 1,  0,    -15, 1),
        new(10, -6,10, 5,    12, 3,-18, 0,      7,10,  0,     -7, 9),
        new(11, -4, 6, 3,     8, 0,-11, 0,      5,17,  0,      6,12)
    };
    static readonly Key[] Landing={
        new( 0, -4, 6, 3,     8, 0,-11, 0,      5,17, 65,      6,12),
        new( 3, -4, 4,-1,   -10, 0,  7, 3,    -11,17, 32,     15,11)
    };

    // Each exit is the next entrance. By frame 16 of the first clip, and
    // 18 of the second, the carry pose already works as the next pickup.
    static readonly Key[] Cleave={
        new( 0,  0, 0, 0,     -4, 0,  5, 0,    10,23, 43,      4, 0),
        new( 2, -2, 2,-2,     -9, 1,  7, 0,    14,13, -5,     -5, 0),
        new( 4, -5, 4,-5,    -12, 0,  8, 5,     7,-6,-72,    -12, 0),
        new( 5, -6, 5,-5,    -13, 0, 11, 8,     2,-9,-98,    -15, 0),
        new( 6, -5, 5,-2,    -13, 0, 15, 8,     6,-8,-91,    -14, 0),
        new( 7, -1, 5, 4,    -14, 0, 21, 6,    18,-5,-63,    -10, 0),
        new( 8,  5, 6, 8,    -16, 2, 25, 2,    27, 1,-27,     -7, 0),
        new( 9, 10, 7,10,    -18, 5, 25, 0,    33, 9, 10,      0, 0),
        new(10, 11, 9,11,    -17, 5, 25, 0,    28,15, 42,      8, 0),
        new(12, 10,10, 8,    -12, 5, 23, 0,    13,22, 91,     16, 0),
        new(14,  7, 8, 5,     -5, 4, 20, 0,     2,21,120,     17, 0),
        new(16,  4, 6, 1,     -3, 0, 16, 0,     1,18,132,     14, 0),
        new(19,  3, 4, 0,     -4, 0, 14, 0,     2,18,127,     13, 0)
    };
    static readonly Key[] Rise={
        new( 0,  4, 6, 1,    -3, 0, 16, 0,      1,18,132,     14, 0),
        new( 3,  2, 8, 4,    -8, 3, 17, 0,     -3,20,143,     18, 0),
        new( 5, -2,11, 6,    -7, 8, 17, 0,     -5,21,150,     19, 0),
        new( 7, -1,12, 8,     3,10, 15, 0,     11,24,104,     16, 0),
        new( 8,  1,10, 9,    12, 9, 10, 0,     20,20, 65,     10, 0),
        new( 9,  4, 6, 9,    20, 6,  4, 0,     29,12, 29,      5, 0),
        new(10,  7, 1, 7,    23, 2, -3, 1,     32, 3,-22,      0, 0),
        new(11,  8,-2, 4,    23, 0, -9, 4,     29,-5,-40,     -5, 0),
        new(13,  7,-4,-2,    21, 0,-14,10,     17,-16,-72,   -12, 0),
        new(15,  4,-3,-5,    17, 0,-13, 9,     10,-19,-93,   -14, 0),
        new(18,  1, 1,-3,    13, 0,-10, 4,      8,-13,-107,  -13, 0),
        new(21,  1, 2,-2,    12, 0, -9, 0,     10,-10,-109,  -12, 0)
    };
    static readonly Key[] Breaker={
        new( 0,  1, 1,-3,    13, 0,-10, 4,      8,-13,-107,  -13, 0),
        new( 3,  0, 4,-5,    12, 0,-13, 1,      2, -9,-128,  -16, 0),
        new( 6, -4, 7,-7,    10, 0,-18, 0,     -6, -3,-157,  -17, 0),
        new( 8, -6, 8,-6,     9, 4,-20, 0,     -7, -1,-169,  -18, 0),
        new(10, -7, 6,-4,    13, 9,-20, 0,     -3, -7,-149,  -17, 0),
        new(11, -3, 4, 0,    18, 9,-19, 0,      6,-14,-121,  -15, 0),
        new(12,  2, 3, 5,    22, 6,-19, 1,     17,-14, -80,  -12, 0),
        new(13,  7, 4, 9,    25, 3,-20, 3,     28, -4, -23,   -6, 0),
        new(14, 12,10,15,    27, 0,-21, 5,     34, 10,  26,    1, 0),
        new(15, 13,13,14,    27, 0,-20, 7,     29, 17,  53,   10, 0),
        new(17, 12,12,11,    25, 0,-16, 9,     15, 24,  86,   18, 0),
        new(19,  9,10, 8,    22, 0, -8,12,      3, 20, 125,   17, 0),
        new(21,  6, 7, 4,    18, 0, -2,11,      1, 16, 143,   12, 0),
        new(23,  3, 5, 1,    11, 0,  2, 7,      6, 16, 126,    8, 0),
        new(25,  1, 2, 0,     1, 0,  4, 3,     11, 21,  79,    5, 0),
        new(27,  0, 0, 0,    -4, 0,  5, 0,     10, 23,  43,    4, 0)
    };
    static readonly Key[] Parry={
        new( 0, -1, 1, 1,    -6, 0,  7, 0,      13,18, 26,       6, 0),
        new( 1, -2, 3, 3,   -10, 2, 11, 0,      20,12, -7,       8, 0),
        new( 2, -3, 6, 4,   -14, 1, 15, 0,      26,10,-36,       7, 0),
        new( 3, -2, 7, 5,   -16, 0, 17, 0,      28, 7,-55,       6, 0),
        new( 4, -1, 6, 5,   -16, 0, 17, 0,      28, 6,-62,       6, 0),
        new( 5,  3, 3, 2,   -15, 3, 17, 0,      32, 1,-32,       1, 0),
        new( 6,  3, 3, 1,   -12, 3, 15, 0,      27, 8, -6,       1, 0),
        new( 7,  0, 1, 0,    -6, 0,  8, 0,      13,19, 35,       4, 0)
    };
    static readonly Key[] Charge={
        new( 0,  0, 0, 0,    -4, 0,  5, 0,      10, 23, 43,       4, 0),
        new( 1, -1, 3, 2,    -9, 0,  9, 3,      16, 17, 17,       3, 0),
        new( 2, -3, 6, 4,   -13, 0, 13, 4,      19,  9,-13,       1, 0),
        new( 3, -6, 8, 2,   -17, 0, 16, 1,      10, -2,-61,      -5, .15),
        new( 4, -7, 9,-1,   -19, 0, 17, 0,       6, -9,-69,     -12, .26),
        new( 5, -8, 5,-4,   -21, 0, 18, 1,       0,-15,-62,     -16, .55),
        new( 6, -9, 2,-7,   -23, 0, 19, 3,      -6,-18,-52,     -18, .84),
        new( 7, -6,-1,-5,   -23, 0, 22, 7,       0,-23,-38,     -14, 1),
        new( 8,  1, 1, 3,   -22, 1, 25, 5,      19,-17,-15,     -10, .93),
        new( 9,  9, 7,10,   -21, 4, 27, 1,      30, -3,-20,      -3, .12),
        new(10, 13,14,14,   -20, 7, 27, 0,      30, 13,  0,       2,-1),
        new(11, 13,15,13,   -17, 8, 26, 0,      27, 15,  3,       4,-1),
        new(13,  7,10, 8,   -10, 4, 21, 0,      22, 14,  1,       5,-1),
        new(15,  3, 5, 3,    -5, 0, 14, 0,      18, 17,  8,       4,-.61),
        new(17,  0, 0, 0,    -4, 0,  5, 0,      10, 23, 43,       4, 0)
    };
    static readonly Key[][] Curves={Lunge,Kick,Stab,Crescent,Dodge,Landing,Cleave,Rise,Breaker,Parry,Charge};
    static readonly int[] Contact={10,13,9,12,-20,-20,9,10,14,5,10};

    // Monotonic cubic tangents prevent a foot overshooting ground level or
    // a blade wobbling while its held pose is being sampled.
    static Key Sample(Key[] keys,int frame){
        if(frame<=0)return keys[0];
        int end=keys.Length-1;
        if(frame>=keys[end].t)return keys[end];
        int i=0;
        while(keys[i+1].t<frame)i++;
        var a=keys[Max(0,i-1)];var b=keys[i];var c=keys[i+1];var d=keys[Min(end,i+2)];
        double h=c.t-b.t, t=(frame-b.t)/h;
        double Slope(double n,double m) => n*m<=0 ? 0 : 2*n*m/(n+m);
        double Mix(double u,double v,double w,double x){
            double mid=(w-v)/h;
            double left=Slope((v-u)/Max(1,b.t-a.t),mid);
            double right=Slope(mid,(x-w)/Max(1,d.t-c.t));
            return v+(w-v)*t*t*(3-2*t)+h*t*(1-t)*((1-t)*left-t*right);
        }
        V Pair(V u,V v,V w,V x)=>new V(Mix(u.x,v.x,w.x,x.x),Mix(u.y,v.y,w.y,x.y));
        var hip=Pair(a.hip,b.hip,c.hip,d.hip);
        var lead=Pair(a.lead,b.lead,c.lead,d.lead);
        var rear=Pair(a.rear,b.rear,c.rear,d.rear);
        var grip=Pair(a.grip,b.grip,c.grip,d.grip);
        var free=Pair(a.other,b.other,c.other,d.other);
        return new Key(frame,hip.x,hip.y,Mix(a.lean,b.lean,c.lean,d.lean),
            lead.x,lead.y,rear.x,rear.y,grip.x,grip.y,Mix(a.angle,b.angle,c.angle,d.angle),free.x,free.y);
    }
}
