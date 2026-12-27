using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // 캐릭터와 적의 그림 밑에는 판정과 검로를, 위에는 짧은 접촉광과 불똥을 그린다.
    sealed partial class CombatFx
    {
        const int Shadow = -7300, Ground = -6800, Edge = -6200, Front = 3100;
        const int Trails = 20, Particles = 96;
        static readonly Vector2 Up = Vector2.up, Right = Vector2.right;
        static readonly Color Ink = new Color32(31, 16, 30, 255);
        static readonly Color Teal = new Color32(75, 201, 212, 255);
        static readonly Color Frost = new Color32(201, 255, 248, 255);
        static readonly Color Brass = new Color32(248, 155, 60, 255);
        static readonly Color Fire = new Color32(247, 69, 29, 255);
        static readonly Color Ember = new Color32(255, 116, 72, 255);
        static readonly Color Hot = new Color32(255, 245, 191, 255);
        static readonly Color Silk = new Color32(218, 233, 255, 255);

        struct Stroke
        {
            public SpriteRenderer line;
            public Vector2 origin, velocity, size;
            public float start, duration, gravity, angle, turn, from, to;
            public Color tint;
        }

        // 한 번에 여러 적을 때려도 마지막 불똥이 검로나 지면 균열을 덮어쓰지 않는다.
        readonly Stroke[] pool = new Stroke[Trails + Particles];
        readonly SpriteRenderer[] defense = new SpriteRenderer[4];
        readonly SpriteRenderer[] charge = new SpriteRenderer[16], windup = new SpriteRenderer[4];
        readonly Transform root = new GameObject("Combat strokes").transform;
        readonly CombatStamps stamps = new();
        public Sprite Pixel { get; }
        public Sprite ClawReach => stamps.Pounce;
        public bool ReduceFlashes { get; set; }
        int trailCursor, particleCursor;
        public void ChangeSteel(string path) { bladeTrace=Resources.Load<TextAsset>(path+"CrimsonTips")?.bytes; lastFrame=-1; }
        byte[] bladeTrace = Resources.Load<TextAsset>("CrimsonTips")?.bytes;
        int lastRow, lastFrame = -1, lastContact;
        Vector2 lastFeet;
        float lastTraceAt;

        public CombatFx()
        {
            // 적의 발톱 경고도 이 스프라이트를 공유한다.
            Pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1), Vector2.one*.5f, 1, 0, SpriteMeshType.FullRect);
            for (int i = 0; i < pool.Length; i++) pool[i].line = Layer("Streak");
            for (int i = 0; i < defense.Length; i++) defense[i] = Layer("Guard timing");
            for (int i = 0; i < charge.Length; i++) charge[i] = Layer("Greatsword guide");
            for (int i = 0; i < windup.Length; i++) windup[i] = Layer("Greatsword guide");
        }

        SpriteRenderer Layer(string name)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.enabled = false;
            return sr;
        }

        static Color Alpha(Color color, float a) { color.a = a; return color; }
        static Vector2 Square(float size) => new(size, size);
        static Vector2 Turn(Vector2 v, float degrees)
        {
            float x = Cos(Deg2Rad*degrees), y = Sin(Deg2Rad*degrees);
            return new Vector2(v.x*x - v.y*y, v.y*x + v.x*y);
        }

        // Flash의 접촉 프레임 기준. E → NE → N 순으로 발 피벗에서 잰 픽셀 거리다.
        // 손과 발에 붙는 효과만 8방향으로 맞추고 지면 판정은 연속 조준을 따른다.
        static readonly Vector2[] LungeTip = {
            new(94,53), new(75,99), new(28,123), new(-75,99),
            new(-94,53), new(-61,8), new(-8,-7), new(61,8)
        };
        static readonly Vector2[] Heel = {
            new(61,65), new(50,79), new(42,87), new(-50,79),
            new(-61,65), new(-46,62), new(-34,59), new(46,62)
        };
        static readonly Vector2[] StabTip = {
            new(88,38), new(75,83), new(34,110), new(-75,83),
            new(-88,38), new(-52,-3), new(-14,-14), new(52,-3)
        };
        static int Row(Vector2 aim) => (RoundToInt(Atan2(aim.y,aim.x)*Rad2Deg/45f)+8)%8;
        static float Hand(Vector2 aim) => aim.x < -.38268f ? -1f : 1f;
        static Color Steel(int tier) => tier switch
        {
            3 => Fire,
            2 => Brass,
            _ => new Color32(192, 221, 255, 255)
        };

        // Little endian hand and tip coordinates from the same bake that
        // writes CombatFrames. Both Crimson variants share the foot pivot.
        Vector2 TracePoint(int offset)
        {
            var trace=SampleTrace(offset);
            int x = (short)(trace[offset] | trace[offset+1]<<8);
            int y = (short)(trace[offset+2] | trace[offset+3]<<8);
            return new Vector2(x,-y)/DongHwa.Common.StrideView.HoodPpu;
        }

        Vector2 BladeMark(Vector2 aim, int frame, float along=1)
        {
            if (bladeTrace?.Length!=8*96*8) return aim*along*1.7f+Up*.84f;
            int i=(Row(aim)*96+frame)*8;
            return Vector2.Lerp(TracePoint(i),TracePoint(i+4),along);
        }

        public void BladeTrail(Vector2 feet, int row, int frame, int contact)
        {
            if (bladeTrace?.Length != 8*96*8 || (uint)row>=8 || (uint)frame>=96) return;
            // Skip repeated hit-stop frames. A turn, roll or new swing
            // must never draw a line across the player to an old pose.
            if (row==lastRow && lastContact==contact && lastFrame>=contact-4 &&
                frame>lastFrame && frame<=contact+3 && frame>=contact-3 &&
                Time.time-lastTraceAt<.14f && (feet-lastFeet).sqrMagnitude<.8f)
            {
                int i = (row*96+lastFrame)*8;
                Vector2 blade = TracePoint(i+4)-TracePoint(i);
                Vector2 tip = lastFeet + TracePoint(i+4);
                // Include crossed pose keys at low frame rates. The curved
                // half step follows the tip instead of cutting the chord.
                for (int f=lastFrame+1; f<=frame; f++)
                {
                    i+=8;
                    Vector2 pivot = Vector2.Lerp(lastFeet,feet,(float)(f-lastFrame)/(frame-lastFrame));
                    Vector2 next = pivot + TracePoint(i+4);
                    Vector2 axis = next-pivot-TracePoint(i);
                    Vector2 bend = (blade+axis)*.5f;
                    Vector2 mid = (tip+next)*.5f-bend+bend.normalized*((blade.magnitude+axis.magnitude)*.5f);
                    Filament(tip,mid);
                    Filament(mid,next);
                    tip=next;
                    blade=axis;
                }
            }
            lastRow=row;
            lastFrame=frame;
            lastContact=contact;
            lastFeet=feet;
            lastTraceAt=Time.time;
        }

        void Filament(Vector2 a,Vector2 b)
        {
            Vector2 d = b-a;
            float distance = d.magnitude;
            if (distance<.033f || distance>1.35f) return;
            float strength = ReduceFlashes ? .29f : .66f;
            Emit(Pixel,(a+b)*.5f,d,new Vector2(distance+.022f,.038f),Alpha(Silk,strength),
                .094f,Edge+3,to:.93f,trail:true);
        }

        void Emit(Sprite image, Vector2 point, Vector2 axis, Vector2 size, Color color,
            float life, int order = Front, Vector2 velocity = default, float gravity = 0,
            float turn = 0, float from = 1, float to = 0, float delay = 0,
            bool flip = false, bool trail = false)
        {
            int i;
            if (trail) { i = trailCursor; trailCursor = (i+1) % Trails; }
            else { i = Trails + particleCursor; particleCursor = (particleCursor+1) % Particles; }
            ref var s = ref pool[i];
            s.origin = point;
            s.velocity = velocity;
            s.size = size;
            s.start = Time.time + delay;
            s.duration = life;
            s.gravity = gravity;
            s.angle = Atan2(axis.y, axis.x)*Rad2Deg;
            s.turn = turn;
            s.from = from;
            s.to = to;
            if (ReduceFlashes && (image==stamps.Flash || image==stamps.Glow || image==stamps.Ring))
                color.a*=.2f;
            s.tint = color;
            s.line.sprite = image;
            s.line.sortingOrder = order;
            s.line.flipY = flip;
            s.line.enabled = false;
        }

        public void Draw()
        {
            DrawDoubles();
            float now = Time.time;
            for (int i = 0; i < pool.Length; i++)
            {
                ref var s = ref pool[i];
                if (s.duration == 0 || now < s.start) continue;
                float age = now - s.start;
                float u = age / s.duration;
                if (u >= 1)
                {
                    s.duration = 0;
                    s.line.enabled = false;
                    continue;
                }
                // 검은 처음 60ms에 크게 움직이고, 작은 돌에는 낙차와 회전을 남긴다.
                float progress = i < Trails ? SmoothStep(0, 1, age/.06f) : u;
                Vector2 p = s.origin + s.velocity*(age*(1-.42f*u)) - Up*(s.gravity*age*age*.5f);
                var r = Quaternion.Euler(0, 0, s.angle+s.turn*progress);
                var tr = s.line.transform;
                tr.SetPositionAndRotation(p,r);
                Vector2 size = s.size*Lerp(s.from,s.to,progress);
                tr.localScale = new Vector3(size.x,size.y,1);
                s.line.color = Alpha(s.tint,s.tint.a*(1-u*u));
                s.line.enabled = true;
            }
        }

        static void Show(SpriteRenderer sr, Sprite image, Vector2 p, Vector2 aim,
            Vector2 size, Color color, int order)
        {
            sr.sprite = image;
            sr.transform.SetPositionAndRotation(p, Quaternion.Euler(0,0,Atan2(aim.y,aim.x)*Rad2Deg));
            sr.transform.localScale = new Vector3(size.x,size.y,1);
            sr.sortingOrder = order;
            sr.color = color;
            sr.enabled = true;
        }

        static void Hide(SpriteRenderer[] lines)
        {
            // Guard arcs stop before the cooldown stripe. The first layer alone
            // cannot tell us whether the other renderers are still on.
            foreach (var line in lines) if (line.enabled) line.enabled = false;
        }

        // 접촉 위치를 잃지 않도록 섬광은 먼저 꺼지고, 파편만 방향을 따라 멀리 튄다.
        void Clash(Vector2 p, Vector2 aim, Color metal, float force, bool hurt = false)
        {
            Vector2 slant = Turn(aim, Hand(aim)*39);
            var white = hurt ? Brass : Color.white;
            Emit(stamps.Glow,p,aim,Square(force*1.38f),Alpha(metal,.72f),.13f);
            Emit(stamps.Flash,p,slant,new Vector2(1.18f,.89f)*force,white,.116f,Front+3);
            Emit(stamps.Lance,p,Turn(slant,54),new Vector2(.84f,.08f)*force,metal,.143f,Front+1);
            int count = ReduceFlashes ? 3 : force > 1 ? 10 : 6;
            for (int i = 0; i < count; i++)
            {
                Vector2 ray = Turn(aim, i*137.5f+21);
                float length = (i%3==0 ? .46f : .25f)*force;
                Emit(stamps.Spark,p+ray*.12f,ray,new Vector2(length,.064f),i%3==0?white:metal,
                    .151f+.037f*(i%5),Front+2,(ray*(5+i%4)+aim*2)*force,gravity:16,delay:.007f*(i%4));
            }
        }

        public void Burst(Vector2 point, Vector2 aim, bool heavy, bool hurt = false) =>
            Clash(point+Up*.61f,aim,hurt?Fire:Brass,heavy?1.18f:.81f,hurt);

        public void CutImpact(Vector2 point, Vector2 aim, int step) =>
            Clash(point+Up*(step==2?.88f:.61f), step==2?aim+Up*.48f:aim,
                step==2 ? Brass : Frost,step>=3?1.03f:.8f);

        public void SlamImpact(Vector2 point, Vector2 facing, int tier) =>
            Clash(point+Up*.61f,facing,Steel(tier),.98f+.1f*tier);

        // Contacts trace the blade in sequence but resolve on the same tick.
        // Draw mostly below the face and reserve full flashes for a parry.
        public void WoodsContact(Vector2 point,Vector2 aim,Vector2 push,int step,int cut,int prior)
        {
            bool sword=step==0;
            bool broad=sword || step==4;
            float sign=Hand(aim)*(cut==2 || step==4 ? -1 : 1);
            Vector2 stroke=step==2 ? Up : !broad ? aim : Turn(push,-sign*(cut==3 ? 39 : 56));
            Color metal=step==2 || sword ? Brass : Teal;
            float delay=broad ? .032f*Clamp01(.5f-sign*Vector2.SignedAngle(aim,push)/210) : 0;
            Vector2 center=point+Up*(step==2 ? .76f : .53f);
            float width=broad ? 1.37f : .96f;
            Emit(stamps.Lance,center,stroke,new Vector2(width,.105f),Silk,.103f,Front+2,
                stroke*1.28f,from:1,to:.38f,delay:delay);
            Emit(stamps.Lance,center-Up*.06f,stroke,new Vector2(width*1.3f,.15f),metal,.148f,Front,
                stroke*.73f,delay:delay);
            if (!ReduceFlashes && prior<4)
                Emit(stamps.Flash,center,Turn(stroke,28),Square(.44f),Hot,.088f,Front+3,delay:delay);
            int sparks=ReduceFlashes ? 1 : prior<3 ? 4 : 2;
            for(int i=0;i<sparks;i++)
            {
                Vector2 ray=Turn(stroke,i%2==0 ? 32+i*14 : -39-i*8);
                var velocity=ray*(4.1f+i*.75f)+push*2;
                Emit(stamps.Spark,center,velocity,new Vector2(.35f-.035f*i,.048f),i%2==0 ? metal : Silk,
                    .138f+.028f*i,Front+1,velocity,gravity:11,delay:delay);
            }
        }

        // A small cold glint before release is distinct from red danger and
        // the large amber burst on a successful deflection.
        public void ReadyGlint(Vector2 point, bool spear)
        {
            float size = spear ? .92f : .65f;
            Emit(stamps.Glow, point, Right, Square(size*1.36f), Alpha(Teal,.76f), .19f,
                Front, from:1f, to:.32f);
            Emit(stamps.Diamond, point, Up, new Vector2(size, size*.13f), Frost, .17f,
                Front+1, from:1.18f, to:.22f);
            Emit(stamps.Diamond, point, Right, new Vector2(size*1.53f, size*.11f), Color.white, .15f,
                Front+2, from:1, to:.14f);
            Emit(stamps.Flash, point, Right, Square(size*.35f), Color.white, .14f, Front+3);
        }

        // A low rustle marks the landing, distinct from the bright claw warning.
        public void Rustle(Vector2 feet, float lead)
        {
            var umber = new Color32(19,7,23,248);
            Emit(stamps.Glow,feet,Right,new Vector2(3.3f,1.24f),umber,
                lead+.18f,Shadow,from:.55f,to:1.23f);
            for(int i=0;i<7;i++)
            {
                var side = i%2==0 ? Right : -Right;
                var p = feet+side*(.33f+.16f*(i%4));
                var drift = Up*(1.3f+.57f*(i%3))+side*(1.15f+.42f*(i%2));
                var color = i%3==0 ? new Color32(213,117,73,235) : new Color32(145,48,43,239);
                Emit(stamps.Stone,p,side,new Vector2(.18f,.09f),color,
                    .42f,Shadow,drift,8,turn:190+i*28,delay:lead*(i%4)*.22f);
            }
        }

        public void Mend(Vector2 point)
        {
            Emit(stamps.Glow,point+Up*.36f,Right,Square(2.1f),Alpha(Teal,.5f),.57f,
                Shadow,from:.48f,to:1.09f);
            for(int i=0;i<8;i++)
            {
                float x = (i%2==0 ? 1 : -1)*(.29f+.13f*(i%3));
                Emit(stamps.Diamond,point+Right*x+Up*(.06f+.11f*(i%3)),Up,
                    new Vector2(.19f,.071f),i%3==0?Frost:Teal,.61f,
                    Front,Up*(1.2f+.2f*(i%4)),from:.93f,to:.33f,delay:.06f*i);
            }
        }

        public void Parry(Vector2 point, Vector2 aim)
        {
            Vector2 p = point+BladeMark(aim,GreatswordCut.Deflect,.52f);
            Emit(stamps.Ring,p,aim,Square(1.56f),Hot,.16f,Edge,from:.32f,to:1,trail:true);
            Emit(stamps.Ring,p+Up*.03f,Turn(aim,21),Square(1.94f),Brass,.20f,Edge,
                from:.43f,to:1,delay:.025f,trail:true);
            Clash(p,aim,Brass,1.36f);
        }

        public void Dust(Vector2 point, Vector2 aim)
        {
            for (int i=-3; i<=3; i++)
            {
                Vector2 v = Turn(aim,i*23);
                Color color = i%2==0 ? new Color32(192,136,96,147) : new Color32(111,76,70,186);
                Emit(stamps.Stone,point+v*.15f,v,new Vector2(.14f,.074f),color,
                    .17f+.036f*Abs(i),Shadow,v*(2+Abs(i)) + Up*1.8f,12,i*34f);
            }
        }

        // 첫 돌진은 뒤에 가는 선을 남긴다. 2타는 발등이 만드는 곡선, 3타는 짧은 직선이다.
        public void Cut(Vector2 start, Vector2 end, Vector2 aim, int step)
        {
            int row = Row(aim);
            // Player.Apply scales the 83.2 PPU base costume by 1.3. Its
            // effective pixels per world unit match the greatsword form.
            const float screenPpu=Common.StrideView.HoodPpu;
            if (step == 2)
            {
                var heel = end+Heel[row]/screenPpu;
                var outward = Heel[row].x > 0 ? Right : -Right;
                var foot = heel-Up*.49f + outward*.10f;
                var velocity = Up*1.12f;
                Emit(stamps.Kick,foot,outward,new Vector2(.75f,1.15f),Teal,.173f,Ground,
                    velocity,from:.83f,to:1,flip:outward.x<0,trail:true);
                Emit(stamps.Kick,foot+outward*.078f,outward,new Vector2(.54f,1.1f),Frost,.114f,Edge,
                    velocity,from:.8f,to:1,flip:outward.x<0,trail:true);
                for (int i=-1; i<=1; i++)
                    Emit(stamps.Spark,heel+outward*(.23f+i*.12f)-Up*.18f,Up+outward*.28f,
                        new Vector2(.22f,.044f),i==0?Frost:Teal,.175f,Edge,Up*(3+i)+outward*.9f);
                return;
            }
            bool first = step == 1;
            Vector2 point = end + (first ? LungeTip : StabTip)[row]/screenPpu;
            Vector2 side = Vector2.Perpendicular(aim);
            if (first && (end-start).sqrMagnitude>.1f)
            {
                Vector2 trail = (start+end)*.5f + Up*.52f;
                var size = new Vector2(Vector2.Distance(start,end)+.53f,.112f);
                Emit(stamps.Lance,trail,aim,size,Teal,.15f,Ground,velocity:-side*.42f,to:.86f,trail:true);
                Emit(stamps.Lance,trail+side*.045f,aim,new Vector2(size.x,.036f),Frost,.11f,Edge,
                    velocity:side*.38f,to:.76f,trail:true);
            }
            Vector2 blade = Turn(Right,45*row - (first ? 0 : Hand(aim)*4));
            Emit(stamps.Lance,point-blade*.19f,blade,new Vector2(1.04f,.13f),Teal,.146f,Ground,blade*1.7f);
            Emit(stamps.Lance,point-blade*.08f,blade,new Vector2(.97f,.052f),Frost,.107f,Edge,blade*1.85f);
            for (int s=-1; s<=1; s+=2)
                Emit(stamps.Spark,point-blade*.12f+side*(s*.08f),blade,new Vector2(.4f,.044f),Frost,.127f,
                    Edge,blade*2+side*(s*.5f));
        }

        // A short cyan arc only while a deflection is possible. The two halves
        // of the line meet when guard or backstep is available again.
        public void Defense(Vector2 feet, Vector2 facing, float remaining, float duration,
            bool parrying, bool charging)
        {
            if (remaining<=0) { Hide(defense); return; }
            if (parrying)
            {
                var arc=stamps.Arc(Player.ParryAngle);
                Show(defense[0],arc.guide,feet,facing,Square(1.08f/CombatStamps.SectorRadius),Frost,Edge+2);
            }
            else defense[0].enabled=false;
            float t=Clamp01(1-remaining/Max(.01f,duration));
            var center=feet-Up*(charging ? .51f : .29f);
            Show(defense[1],Pixel,center,Right,new Vector2(.85f,.094f),Ink,Front);
            for(int i=0;i<2;i++)
            {
                float x=(i*2-1)*(.38f-.19f*t);
                Show(defense[2+i],Pixel,center+Right*x,Right,new Vector2(Max(.031f,.38f*t),.047f),
                    remaining<.11f?Frost:Teal,Front+1);
            }
        }

        public void ChangeForm(Vector2 feet, bool hood, float time)
        {
            Color cloth=hood ? Fire : Teal;
            Emit(stamps.Glow,feet+Up*.67f,Right,new Vector2(2.35f,2.9f),
                Alpha(cloth,.69f),time,Ground,from:1.15f,to:.54f);
            for(int i=0;i<14;i++)
            {
                float a=i*2.39996f;
                Vector2 radial=new(Cos(a),Sin(a)*.27f);
                float height=i*.071f;
                var thread=(i%4==0?Hot:cloth);
                Emit(stamps.Spark,feet+Up*height+radial*.91f,
                    Up-radial,new Vector2(.31f,.078f),thread,
                    time*.64f,i%2==0 ? Front : Edge,
                    (Up*.67f-radial*.8f)/(time*.4f),turn:60*radial.x,delay:time*height*.35f);
            }
        }

        // Near a wall a single stretched sector would promise damage through
        // cover. Trace the rim of the same sector (or R lane) and stop each
        // spoke at its first obstacle. No textures or meshes are rebuilt per tick.
        const int Rays=24;
        readonly Vector2[] boundary=new Vector2[Rays+1];
        SpriteRenderer[] boundaryLines,forkBoundary;
        bool tracing;
        void HideBoundary()
        {
            if (!tracing) return;
            if (boundaryLines!=null) Hide(boundaryLines);
            if (forkBoundary!=null) Hide(forkBoundary);
            tracing=false;
        }

        bool CampBoundary(CampField field,Vector2 origin,Vector2 aim,float length,float breadth,
            bool lane,Color color,float fill,bool strike,float swing=0,int branch=0)
        {
            if (field==null) return false;
            bool blocked=false;
            for (int i=0;i<=Rays;i++)
            {
                float u=(float)i/Rays;
                Vector2 ray;
                if (lane)
                {
                    float along=Min(1,Min(u,1-u)*4);
                    ray=aim*(along*length)+Vector2.Perpendicular(aim)*(breadth*Clamp(4*u-2,-1,1));
                }
                else ray=Turn(aim,breadth*(u-.5f))*length;
                if (!field.Clear(origin,origin+ray))
                {
                    blocked=true;
                    float lo=0,hi=1;
                    for(int j=0;j<7;j++)
                    {
                        float k=(lo+hi)*.5f;
                        if (field.Clear(origin,origin+ray*k)) lo=k;
                        else hi=k;
                    }
                    ray*=lo;
                }
                boundary[i]=ray;
            }
            if (!blocked) return false;
            var lines=branch==2 ? forkBoundary : boundaryLines;
            if (!strike && lines==null)
            {
                lines=new SpriteRenderer[2*Rays];
                for(int i=0;i<lines.Length;i++) lines[i]=Layer("Camp reach");
                if (branch==2) forkBoundary=lines;
                else boundaryLines=lines;
            }
            for(int i=0;i<Rays;i++)
            {
                var a=boundary[i];
                var b=boundary[i+1];
                if (strike && field.Woods && !lane)
                {
                    // A cut glides around the visible arc. Do not connect the
                    // near and far sides of a tree with a bright radial spoke.
                    float depth=Min(a.magnitude,b.magnitude);
                    if(depth<.13f) continue;
                    a=a.normalized*depth;
                    b=b.normalized*depth;
                    Vector2 mid=(a+b)*.5f;
                    float span=(b-a).magnitude+.02f;
                    float t=(i+.5f)/Rays;
                    float taper=Sin(PI*t);
                    float delay=.054f*(swing>0 ? 1-t : t);
                    Emit(Pixel,origin+mid*.92f,b-a,new Vector2(span*.96f,.043f+.26f*taper),
                        Alpha(color,.72f),.175f,Ground,mid*.42f,to:.96f,delay:delay);
                    Emit(Pixel,origin+mid*.974f,b-a,new Vector2(span,.046f+.052f*taper),
                        Silk,.130f,Edge,mid*.18f,to:.99f,delay:delay);
                    continue;
                }
                var edge=b-a;
                var ray=(a+b)*.5f;
                var tip=origin+ray;
                var size=new Vector2(edge.magnitude+.02f,.039f);
                if (strike)
                {
                    if (branch>0)
                    {
                        Emit(Pixel,tip,edge,new Vector2(size.x,.066f),color,.165f,Edge,to:.91f);
                        if (i%5==0)
                            Emit(stamps.Lance,origin+ray*.5f,ray,new Vector2(ray.magnitude,.12f),
                                Silk,.153f,Ground,to:.89f);
                        continue;
                    }
                    var tint=i%3==0 ? Hot : color;
                    float delay=.033f*i/Rays;
                    Emit(stamps.Lance,origin+ray*.5f,ray,new Vector2(ray.magnitude,.12f),
                        tint,.2f,Ground,delay:delay);
                    Emit(stamps.Spark,tip,edge,size*1.6f,tint,.24f,Edge,ray.normalized*1.28f,delay:delay);
                    if (i%4==0) Emit(stamps.Glow,tip,ray,Square(1),Alpha(color,.54f),.25f,Ground);
                }
                else
                {
                    tracing=true;
                    Show(lines[i],Pixel,tip,edge,size,Alpha(color,.64f+.34f*fill),Edge);
                    // Keep the cut-off edge prominent, with just a few faint
                    // spokes so foes behind cover remain easy to read.
                    var spoke=lines[i+Rays];
                    bool light=field.Woods && !lane;
                    if (light && i%4!=0) spoke.enabled=false;
                    else Show(spoke,stamps.Lance,origin+ray*.5f,ray,
                        new Vector2(ray.magnitude,light?.068f:.15f),
                        Alpha(color,light?.08f+.10f*fill:.12f+.17f*fill),Ground);
                }
            }
            return true;
        }

        public void HeavyWindup(Vector2 origin, Vector2 aim, float reach, float arc, int step, float progress, CampField field=null)
        {
            HideBoundary();
            if (progress < 0) { Hide(windup); return; }
            var sector = stamps.Arc(arc);
            float t = Clamp01(progress);
            float sign = Hand(aim)*(step==2 ? -1 : 1);
            Color metal = step==3 ? Hot : Brass;
            if (CampBoundary(field,origin,aim,reach,arc,false,metal,t,false)) { Hide(windup); return; }
            var size = Square(reach/CombatStamps.SectorRadius);
            Show(windup[0],sector.guide,origin,aim,size,Alpha(metal,.26f+.61f*t),Ground);
            // 축을 중심으로 모아지는 두 불빛이 실제 타격 시점을 알린다.
            for (int i=0; i<2; i++)
            {
                Vector2 ray = Turn(aim,(i==0?sign:-sign)*arc*.48f*(1-SmoothStep(0,1,t)));
                Show(windup[1+i],stamps.Spark,origin+ray*(reach*.97f),
                    Vector2.Perpendicular(ray),new Vector2(.28f,.055f),Alpha(Hot,.38f+.62f*t),Edge);
            }
            Show(windup[3],stamps.Glow,origin+aim*reach*.91f,aim,Square(.95f),Alpha(metal,t*t*.63f),Ground);
        }

        // 부채꼴 외곽은 발밑에서 실제 사거리를 따르고 구부러진 칼자국은 허리 높이에서 지난다.
        void Crescent(Vector2 origin, Vector2 aim, float reach, float arc, float sign,
            Color tint, Color light, float life, bool dagger = false)
        {
            var sector = stamps.Arc(arc);
            var size = Square(reach/CombatStamps.SectorRadius);
            Emit(sector.guide,origin,aim,size,Alpha(light,.57f),life*.43f,Ground,to:1,trail:true);
            // 화면 아래를 향할 때 칼끝이 짧아 보이는 원근을 안쪽 검로에만 반영한다.
            float down = Max(0,-aim.y);
            Vector2 p = origin + Up*(.50f+.19f*down);
            float inner = dagger ? .55f-.25f*down : .78f-.18f*down;
            float from = dagger ? .56f-.16f*down : .89f;
            Vector2 drift = sign == Hand(aim) ? -Up*.93f : Up*1.51f;
            Vector2 start = Turn(aim,sign*18);
            Emit(sector.sweep,p,start,size*.93f,tint,life,Ground+1,drift,turn:-sign*21,from:from,to:1,flip:sign<0,trail:true);
            Emit(sector.edge,p,start,size*.93f,light,life*.74f,Edge,drift,turn:-sign*21,from:from,to:1,flip:sign<0,trail:true);
            Emit(sector.edge,p-drift*.075f,start,size*inner,Alpha(tint,.88f),life,Edge,drift,
                turn:-sign*15,from:.89f,to:1,delay:.035f,flip:sign<0,trail:true);
            for (int i=0; i<10; i++)
            {
                float t = (i+.5f)/10;
                Vector2 ray = Turn(aim,sign*arc*(.5f-t));
                Vector2 tangent = -sign*Vector2.Perpendicular(ray);
                Vector2 v = tangent*(2+i%3)+ray*2.52f+drift;
                Emit(stamps.Spark,p+ray*reach*(.77f+.033f*(i%5)),v,new Vector2(i%3==0?.34f:.18f,.05f),
                    i%3==0?light:tint,.17f+.046f*(i%4),Edge+1,v,10,delay:t*.062f);
            }
        }

        public void Reap(Vector2 origin, Vector2 aim, float range, float arc, bool linked, CampField field=null)
        {
            if (CampBoundary(field,origin,aim,range,arc,false,Teal,1,true,-Hand(aim))) return;
            Crescent(origin,aim,range,arc,-Hand(aim),Teal,Frost,.23f,dagger:true);
            if (!linked) return;
            var sector = stamps.Arc(arc);
            Emit(sector.edge,origin+Up*.34f,aim,Square(range*.91f/CombatStamps.SectorRadius),
                Hot,.23f,Edge,from:.64f,to:1,delay:.052f,flip:Hand(aim)>0,trail:true);
        }

        public void Sweep(Vector2 p, Vector2 aim, float radius, float arc) =>
            Crescent(p,aim,radius,arc,Hand(aim),Fire,Hot,.19f);

        public void Heavy(Vector2 origin, Vector2 aim, float reach, float arc, int step, CampField field=null)
        {
            Hide(windup);
            float sign=Hand(aim)*(step==2 ? -1 : 1);
            Color ink=step==2 ? Brass : Fire;
            if (CampBoundary(field,origin,aim,reach,arc,false,ink,1,true,sign)) return;
            if (field?.Woods==true)
            {
                // Two quick, alternating arcs and a longer finishing ribbon.
                // Keep the ground fracture exclusively for the charged skill.
                Crescent(origin,aim,reach,arc,sign,ink,step==2 ? Hot : Silk,step==3 ? .24f : .185f);
                var blade=stamps.Arc(arc);
                var span=Square(reach/CombatStamps.SectorRadius);
                var start=Turn(aim,sign*12);
                Emit(blade.edge,origin+Up*.24f,start,span*.73f,Alpha(Silk,.8f),
                    .168f,Edge+1,turn:-sign*16,from:.83f,to:1,delay:.021f,flip:sign<0,trail:true);
                if(step==3)
                    Emit(blade.edge,origin,start,span,Hot,.195f,Edge+1,turn:-sign*12,
                        from:.62f,to:1,delay:.036f,flip:sign<0,trail:true);
                return;
            }
            if (step < 3)
            {
                bool rising = step == 2;
                Crescent(origin,aim,reach,arc,Hand(aim)*(rising?-1:1),
                    rising?Brass:Fire,Hot,rising?.26f:.24f);
                return;
            }

            var sector = stamps.Arc(arc);
            var size = Square(reach/CombatStamps.SectorRadius);
            Emit(sector.guide,origin,aim,size,Alpha(Hot,.62f),.115f,Ground,to:1,trail:true);
            Emit(sector.sweep,origin,aim,size,Fire,.34f,Ground+2,from:.28f,to:1,trail:true);
            Emit(sector.edge,origin,aim,size,Hot,.25f,Edge,from:.28f,to:1,trail:true);
            // 대검 3타의 균열 양 끝도 부채꼴 판정 안에 남긴다.
            float width = Min(.34f,.325f*Tan(Clamp(arc,1,166)*.5f*Deg2Rad));
            Rupture(origin+aim*(reach*.33f),aim,reach*.6f,reach*width,2,origin+BladeMark(aim,56));
        }

        public void ChargeGuide(ChargePattern cut,float progress,CampField field)
        {
            int tier=cut.Tier;
            if (tier<1) { Hide(charge); HideExtraGuide(); return; }
            var origin=cut.Origin;
            var metal = tier == 3 ? Ember : Steel(tier);
            if (cut.Kind==RSkillKind.Fork) ForkGuide(cut,field,progress,metal);
            else
            {
                HideExtraGuide();
                if (CampBoundary(field,origin,cut.First,cut.Length,cut.HalfWidth,true,metal,progress,false))
                    Hide(charge);
                else ChargeRails(charge,origin,cut.First,cut.Length,cut.HalfWidth,metal,tier,progress);
            }
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = origin + new Vector2((i-1)*.235f,-.285f);
                Show(charge[8+i],stamps.Diamond,p,Right,Square(.224f),Ink,Edge);
                Show(charge[11+i],stamps.Diamond,p,Right,Square(.158f),i<tier?metal:Alpha(Hot,.28f),Edge+1);
            }
        }

        void ChargeRails(SpriteRenderer[] charge,Vector2 origin,Vector2 aim,float length,float radius,Color metal,int tier,float progress)
        {
            var size = new Vector2(length, radius*2);
            var center = origin + aim*(length*.5f);
            var side = Vector2.Perpendicular(aim);
            float pulse = .5f+.5f*Sin(Time.time*9);
            // 1단계부터 현재 판정 전체를 비춘다. 레일 위의 빛만 축적량에 따라 움직인다.
            Show(charge[0], Pixel, center, aim, size, Alpha(Ink,.44f),Shadow);
            Show(charge[1], stamps.Track, center, aim, size, Alpha(metal,.91f+.09f*pulse),Ground);
            for (int i = 0; i < 2; i++)
            {
                Vector2 outward = side*(i==0?1:-1);
                Vector2 edge = origin+outward*(radius-.052f);
                float fill = Lerp(.10f,length-.10f,progress);
                Show(charge[2+i],stamps.Lance,edge+aim*(fill*.5f),aim,new Vector2(fill,.056f),metal,Edge);
                Show(charge[4+i],stamps.Flash,edge+aim*fill,aim,Square(.19f+.11f*pulse),Hot,Edge+1);
                Show(charge[6+i],stamps.Glow,edge+aim*fill,aim,Square(.99f+.24f*pulse),Alpha(metal,.58f),Ground);
                // 완충 후에도 테두리에 흐르는 미세한 빛으로 계속 홀드 중임을 알린다.
                if (tier == 3)
                {
                    float u = Repeat(Time.time*1.32f,1);
                    Show(charge[14+i],stamps.Lance,edge+aim*Lerp(.48f,fill-.48f,u),aim,
                        new Vector2(.93f,.037f),Alpha(Hot,Sin(PI*u)),Edge+1);
                }
                else charge[14+i].enabled = false;
            }
        }

        public void ChargeStep(Vector2 point, Vector2 aim, int tier)
        {
            var center = point+Up*.7f;
            int count = 5+tier*3;
            var tint = Steel(tier);
            Emit(stamps.Ring,point,aim,new Vector2(1.7f,.72f),tint,.23f,Ground,from:1,to:.37f,trail:true);
            for (int i = 0; i < count; i++)
            {
                Vector2 ray = Turn(aim,360f*i/count);
                Vector2 tangent = Vector2.Perpendicular(ray);
                Vector2 v = -ray*9+tangent*2.1f;
                Emit(stamps.Spark,center+ray*(1+tier*.15f),v,new Vector2(.22f+tier*.08f,.047f),
                    i%3==0?Hot:tint,.166f+tier*.021f,Edge,v,delay:.017f*(i%4));
            }
        }

        // 길이와 양쪽 폭은 한 번의 타격으로 동시에 확정한다. 밝은 중심선은 인물 아래에만 둔다.
        public void Slam(Vector2 origin, Vector2 aim, float reach, float radius, int tier, CampField field=null)
        {
            Hide(charge);
            if (CampBoundary(field,origin,aim,reach,radius,true,Steel(tier),1,true)) return;
            var center = origin + aim*(reach*.5f);
            var size = new Vector2(reach, radius*2);
            Emit(stamps.Track,center,aim,size,Alpha(Hot,.54f),.084f,Ground,to:1,trail:true);
            Rupture(origin,aim,reach,radius,tier,origin+BladeMark(aim,GreatswordCut.Charge+GreatswordCut.Slam));
        }

        void Rupture(Vector2 origin, Vector2 aim, float reach, float radius, int tier, Vector2 impact)
        {
            Vector2 side = Vector2.Perpendicular(aim);
            var center = origin+aim*(reach*.5f);
            var size = new Vector2(reach, radius*2);
            Color metal = Steel(tier);
            Color light = tier==1 ? Color.white : Hot;
            // 파편과 연기보다 지면 자국이 오래 남아 한 번에 맞은 범위를 읽을 수 있다.
            Emit(stamps.Crack[tier-1],center,aim,size,Ink,.85f,Shadow,to:1,trail:true);
            Emit(stamps.Glow,center,aim,size*1.15f,Alpha(metal,.54f),.34f,Ground,to:1,trail:true);
            Emit(stamps.Heat[tier-1],center,aim,size,metal,.33f+.075f*tier,Ground+1,to:1,trail:true);
            Emit(stamps.Core[tier-1],center,aim,size,light,.207f,Edge,to:1,trail:true);
            Emit(stamps.Flash,impact,aim,new Vector2(1.74f,1.41f),light,.166f,Edge+2);
            Emit(stamps.Ring,impact,aim,new Vector2(1.68f,Min(1.65f,radius*1.5f)),Alpha(metal,.85f),
                .22f,Edge,from:.18f,to:1,trail:true);

            int count = 4+tier*2;
            for (int sign=-1; sign<=1; sign+=2)
            for (int i=0; i<count; i++)
            {
                float t = (i+(sign>0?.64f:.37f))/count;
                float distance = reach*t;
                Vector2 away = side*sign;
                Vector2 p = origin + aim*distance + away*(radius*(.28f+.12f*(i%4)));
                Vector2 ray = (away*2 + aim*(i%2==0?1:-1)).normalized;
                float delay = .05f*t;
                // 북쪽 공격에서 팔과 얼굴을 가리는 파편은 바닥 쪽 레이어에 둔다.
                int layer = aim.y > .05f && distance < 2.1f ? Edge : Front;
                Emit(stamps.Spark,p,ray,new Vector2(.26f+.06f*tier,.067f),
                    i%2==0?light:metal,.19f+.035f*(i%3),layer,ray*(4+i%4),11,delay:delay);
                // 3단계도 41개로 제한해 적 4마리 동시 타격의 접촉광을 전부 남긴다.
                if (i%2 != 0) continue;
                Vector2 v = ray*2.1f+Up*(2.7f+.45f*(i%4));
                float life = .27f+.05f*(i%3);
                Emit(stamps.Stone,p,ray,new Vector2(.23f,.127f),Ink,life,layer,
                    v,29,sign*163,from:1,to:.38f,delay:delay);
                Emit(stamps.Stone,p+Up*.023f,ray,new Vector2(.144f,.085f),metal,life*.65f,layer+1,
                    v,29,sign*163,delay:delay);
            }
        }

        public void Clear()
        {
            lastFrame=-1;
            // 씬 언로드 시 별도 루트가 Player.OnDisable보다 먼저 정리될 수 있다.
            if (!root) return;
            ClearChorus();
            HideExtraGuide();
            HideBoundary();
            for (int i=0; i<pool.Length; i++)
            {
                pool[i].duration = 0;
                if (pool[i].line) pool[i].line.enabled = false;
            }
            foreach (var line in defense) if (line) line.enabled = false;
            foreach (var line in charge) if (line) line.enabled = false;
            foreach (var line in windup) if (line) line.enabled = false;
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            if (moon) Object.Destroy(moon);
            if (Pixel) Object.Destroy(Pixel);
            stamps.Dispose();
        }
    }
}
