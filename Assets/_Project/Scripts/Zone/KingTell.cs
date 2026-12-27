using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // 왕의 창. 찌르기는 +X 방향, 휘두르기는 조준 방향 +80도에서 -80도까지 진행한다.
    // 준비 중에는 전체 위험 범위가 보이고, 발동하면 창날이 지난 지면부터 꺼진다.
    sealed class KingTell : System.IDisposable
    {
        public const float ThrustLength = 5.5f, HalfWidth = .60f;
        public const float SweepRadius = 3.2f, SweepArc = 160f;
        const int Floor = -5550;
        readonly SpriteRenderer ground, tip;
        readonly Field lane = new(false), sector = new(true);
        readonly Texture2D flash;
        readonly Sprite flare;

        public KingTell()
        {
            ground = new GameObject("King's reach").AddComponent<SpriteRenderer>();
            ground.sortingOrder = Floor;
            tip = new GameObject("Spear contact").AddComponent<SpriteRenderer>();
            tip.transform.SetParent(ground.transform,false);
            tip.sortingOrder = Floor+1;
            const int n = 48;
            flash = Sheet(n,n);
            var data = new Color32[n*n];
            for (int y=0;y<n;y++)
            for (int x=0;x<n;x++)
            {
                float a = Abs((x+.5f)*2/n-1);
                float b = Abs((y+.5f)*2/n-1);
                float r = Sqrt(a*a+b*b);
                float cross = Sqrt(a)+Sqrt(b);
                data[x+n*y] = cross < 1.06f ? new Color32(255,246,225,255) :
                    cross < 1.23f ? new Color32(255,87,96,214) :
                    new Color32(255,14,58,(byte)(150*Clamp01(1-r*1.35f)));
            }
            flash.SetPixels32(data);
            flash.Apply(false,true);
            flare = Sprite.Create(flash,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
            flare.name = "Spear point";
            tip.sprite = flare;
            Hide();
        }

        static Texture2D Sheet(int w,int h) => new(w,h,TextureFormat.RGBA32,false)
        {
            name = "King's spear", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };

        public void Windup(Vector2 origin,Vector2 aim,bool sweep,float progress,bool locked,bool enraged,
            float reach, CampField arena,float duration)
        {
            Draw(origin,aim,sweep,Clamp01(progress),locked,enraged,false,reach,arena,
                1-(sweep ? .105f : .155f)/duration);
        }

        public void Strike(Vector2 origin,Vector2 aim,bool sweep,float progress,bool enraged,
            float reach, CampField arena)
        {
            Draw(origin,aim,sweep,Clamp01(progress),true,enraged,true,reach,arena,1);
        }

        void Draw(Vector2 origin,Vector2 aim,bool sweep,float t,bool locked,bool enraged,bool active,
            float reach, CampField arena,float glintAt)
        {
            var field = sweep ? sector : lane;
            field.Paint(t,locked,enraged,active,arena,origin,aim,reach,glintAt);
            ground.transform.SetPositionAndRotation(origin,Quaternion.Euler(0,0,Atan2(aim.y,aim.x)*Rad2Deg));
            float xScale=reach/(sweep ? SweepRadius : ThrustLength);
            float yScale=sweep ? xScale : 1f;
            ground.transform.localScale=new Vector3(xScale,yScale,1f);
            ground.sprite = field.Sprite;
            ground.enabled = true;
            tip.enabled = active;
            if (!active) return;
            float angle = sweep ? (.5f-t)*SweepArc : 0;
            var rotation = Quaternion.Euler(0,0,angle);
            tip.transform.localPosition = rotation*Vector3.right*(sweep ? SweepRadius : t*ThrustLength);
            tip.transform.localRotation = rotation;
            tip.transform.localScale = new Vector3(1/xScale,1/yScale,1)*(enraged ? 1.17f : .96f);
        }

        public void Hide()
        {
            if (ground) ground.enabled = false;
            if (tip) tip.enabled = false;
        }

        bool disposed;
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (ground) Object.Destroy(ground.gameObject);
            if (flare) Object.Destroy(flare);
            if (flash) Object.Destroy(flash);
            lane.Dispose();
            sector.Dispose();
        }

        // 각 픽셀의 도달 시각을 생성 때 한 번만 계산한다. 같은 틱에는 조준과 위치만 갱신한다.
        sealed class Field
        {
            enum Ink : byte { Empty, Fill, Shade, Lip, Edge, Teeth, Arrow, Catch, Barb }
            const int Ppu = 40;
            public readonly Sprite Sprite;
            readonly Texture2D sheet;
            readonly Color32[] colors;
            readonly Ink[] stencil;
            readonly byte[] arrival, distance;
            readonly Color32[] palette = new Color32[9];
            readonly bool sector;
            readonly byte[] visible = new byte[64];
            int last = -1;

            public Field(bool sweep)
            {
                sector=sweep;
                int w = RoundToInt(Ppu*(sweep ? SweepRadius : ThrustLength));
                int h = RoundToInt(Ppu*2*(sweep ? SweepRadius : HalfWidth));
                sheet = Sheet(w,h);
                Sprite = Sprite.Create(sheet,new Rect(0,0,w,h),new Vector2(0,.5f),Ppu,0,SpriteMeshType.FullRect);
                Sprite.name = sweep ? "Royal sweep" : "Royal thrust";
                colors = new Color32[w*h];
                stencil = new Ink[w*h];
                arrival = new byte[w*h];
                distance = new byte[w*h];
                float half = SweepArc*.5f*Deg2Rad;
                for (int j=0;j<h;j++)
                for (int i=0;i<w;i++)
                {
                    float x = (i+.5f)/Ppu;
                    float y = (j+.5f-h*.5f)/Ppu;
                    float u = sweep ? .5f-Atan2(y,x)/(2*half) : x/ThrustLength;
                    float r = sweep ? Sqrt(x*x+y*y) : x;
                    if (u<0 || u>1 || r>(sweep ? SweepRadius : ThrustLength)) continue;
                    int k = i+w*j;
                    arrival[k] = (byte)RoundToInt(255*u);
                    distance[k] = (byte)RoundToInt(255*r/(sweep ? SweepRadius : ThrustLength));
                    float lateral = sweep ? SweepRadius-r : HalfWidth-Abs(y);
                    float end = Min(u,1-u)*(sweep ? r*2*half : ThrustLength);
                    float edge = Min(lateral,end);
                    Ink ink = lateral < .24f ? Ink.Shade : Ink.Fill;
                    // 창이 나아갈 방향에 맞춰 가장자리의 톱니와 화살표를 새긴다.
                    float teeth = Abs(Repeat(u*(sweep?22:14),1)-.5f);
                    if (lateral < .22f-teeth*.47f) ink = Ink.Teeth;
                    if (sweep)
                    {
                        float offset = Abs(lateral-.50f);
                        if (offset < .185f && Abs(Repeat(u*5,1)-.59f+offset*.68f)<.041f)
                            ink = Ink.Arrow;
                    }
                    else
                    {
                        if (Abs(y)<.24f && Abs(Repeat(u*4,1)-.58f+Abs(y)*.82f)<.052f)
                            ink = Ink.Arrow;
                    }
                    if (lateral>.245f && lateral<.29f && teeth<.32f) ink = Ink.Barb;
                    if (edge<.10f) ink = Ink.Lip;
                    if (edge<.065f) ink = Ink.Edge;
                    if (edge<.031f) ink = Ink.Lip;
                    if (edge<.079f && Max(lateral,end)<.42f) ink = Ink.Catch;
                    stencil[k] = ink;
                }
            }

            // Clip one ray for each part of the sweep instead of testing every
            // ground pixel against the pillars. Straight thrusts have already
            // been clipped in KingBattle at the moment their direction locks.
            void ClipSweep(CampField arena,Vector2 origin,Vector2 aim,float reach)
            {
                for(int i=0;i<visible.Length;i++)
                {
                    float a=(.5f-(i+.5f)/visible.Length)*SweepArc*Deg2Rad;
                    Vector2 ray=(aim*Cos(a)+Vector2.Perpendicular(aim)*Sin(a))*reach;
                    bool Clear(float t)
                    {
                        var point=origin+ray*t;
                        return CampField.Bounds.Contains(point) && arena.Clear(origin,point);
                    }
                    if (Clear(1)) { visible[i]=255; continue; }
                    float lo=0,hi=1;
                    for (int j=0;j<7;j++)
                    {
                        float mid=(lo+hi)*.5f;
                        if (Clear(mid)) lo=mid;
                        else hi=mid;
                    }
                    visible[i]=(byte)RoundToInt(255*lo);
                }
            }

            public void Paint(float t,bool locked,bool enraged,bool active,
                CampField arena,Vector2 origin,Vector2 aim,float reach,float glintAt)
            {
                int frame = RoundToInt(255*t);
                int key = frame | (locked ? 256 : 0) | (enraged ? 512 : 0) | (active ? 1024 : 0);
                bool clipped=sector && arena?.Royal==true;
                if (last == key && !clipped) return;
                last = key;
                if (clipped) ClipSweep(arena,origin,aim,reach);
                float heat = active ? 1 : Clamp01(.16f + t*.61f + (locked ? .23f : 0));
                if (enraged) heat = Min(1,heat+.14f);
                var bone = new Color32(255,226,209,255);
                var red = new Color32(255,(byte)(29+33*heat),80,255);
                palette[(int)Ink.Fill] = new Color32(193,7,45,(byte)(47+53*heat));
                palette[(int)Ink.Shade] = new Color32(232,10,49,(byte)(75+65*heat));
                palette[(int)Ink.Lip] = new Color32(52,1,20,230);
                palette[(int)Ink.Edge] = red;
                palette[(int)Ink.Teeth] = locked ? red : new Color32(242,40,72,147);
                palette[(int)Ink.Arrow] = locked ? bone : new Color32(255,107,115,204);
                palette[(int)Ink.Catch] = locked ? bone : red;
                palette[(int)Ink.Barb] = enraged ? bone : palette[(int)Ink.Shade];
                if (locked && !active && t>=glintAt)
                {
                    // Repeat the weapon cue on the floor when the spear reaches beyond the camera.
                    var ice = new Color32(174,255,250,255);
                    palette[(int)Ink.Barb] = palette[(int)Ink.Arrow] = ice;
                    palette[(int)Ink.Teeth] = Color32.Lerp(ice,red,InverseLerp(glintAt,1,t)*.65f);
                }
                for (int i=0;i<colors.Length;i++)
                {
                    var ink = stencil[i];
                    if (ink == Ink.Empty) continue;
                    if (clipped && distance[i]>visible[arrival[i]>>2])
                    {
                        colors[i]=default;
                        continue;
                    }
                    var color = palette[(int)ink];
                    if (active)
                    {
                        int age = frame-arrival[i];
                        if (age>34) color = default;
                        else if (age>=0)
                        {
                            color = age<3 ? bone : age<8 ? red :
                                new Color32(219,8,54,(byte)((34-age)*7));
                        }
                    }
                    else if (ink == Ink.Fill || ink == Ink.Shade)
                    {
                        // 창대부터 바깥 테두리까지 붉게 차오르고 실제 공격에만 밝은 창날이 스친다.
                        int age = frame-distance[i];
                        if (age>=0) color.a += (byte)(age<9 ? 75 : 27);
                    }
                    colors[i] = color;
                }
                sheet.SetPixels32(colors);
                sheet.Apply(false);
            }

            public void Dispose()
            {
                if (Sprite) Object.Destroy(Sprite);
                if (sheet) Object.Destroy(sheet);
            }
        }
    }
}
