using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // 마스크 한 칸은 월드 1×1. 색과 크기, 방향은 각 동작에서 정한다.
    // 타격 중에 텍스처를 다시 쓰지 않으며 대검과 단검의 서로 다른 궤적을 각도별로 캐시한다.
    sealed class CombatStamps
    {
        public readonly Sprite Pounce;
        public readonly Sprite Lance, Spark, Flash, Glow, Stone, Ring, Kick, Diamond, Track;
        public readonly Sprite[] Crack = new Sprite[3], Core = new Sprite[3], Heat = new Sprite[3];
        public struct Sector { public Sprite guide, sweep, edge; }

        readonly Dictionary<float, Sector> sectors = new();
        readonly List<Texture2D> textures = new();
        readonly List<Sprite> sprites = new();
        const int Cell = 192;
        public const float SectorRadius = .475f;
        // 한 번에 세 겹만 그린다. 새 각도를 처음 사용할 때도 프레임 중 큰 배열을 할당하지 않는다.
        readonly Color32[] first = new Color32[Cell*Cell], second = new Color32[Cell*Cell], third = new Color32[Cell*Cell];

        void ClearInk()
        {
            System.Array.Clear(first,0,first.Length);
            System.Array.Clear(second,0,second.Length);
            System.Array.Clear(third,0,third.Length);
        }

        Texture2D Page(int size, int columns, int rows)
        {
            var sheet = new Texture2D(size * columns, size * rows, TextureFormat.RGBA32, false)
            {
                name = "Combat masks", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            textures.Add(sheet);
            return sheet;
        }

        Sprite Tile(Texture2D page, int cell, int index, Color32[] pixels, string name)
        {
            int n = page.width / cell;
            int x = index % n * cell, y = index / n * cell;
            page.SetPixels32(x, y, cell, cell, pixels);
            var sprite = Sprite.Create(page, new Rect(x, y, cell, cell), Vector2.one * .5f,
                cell, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            sprites.Add(sprite);
            return sprite;
        }

        public void Dispose()
        {
            foreach (var sprite in sprites) if (sprite) Object.Destroy(sprite);
            foreach (var sheet in textures) if (sheet) Object.Destroy(sheet);
        }

        static Color32 White(float amount) => new(255, 255, 255, (byte)RoundToInt(255 * Clamp01(amount)));

        public CombatStamps()
        {
            // A straight swept path with a round nose. Keep the front 32 pixels
            // fixed when stretching the middle to match a particular leap.
            var lane = Page(64,2,1);
            var ink = new Color32[128*64];
            for (int y=0; y<64; y++)
            for (int x=0; x<128; x++)
            {
                float dx=Max(0,x+.5f-96), dy=y-31.5f;
                float depth=Min(x+.5f,32-Sqrt(dx*dx+dy*dy));
                if (depth<=0) continue;
                ink[x+128*y]=depth<1 ? new Color32(35,4,20,229) :
                    depth<2.6f ? new Color32(255,83,96,230) :
                    depth<5 ? new Color32(229,24,51,130) :
                    new Color32(204,15,49,70);
            }
            lane.SetPixels32(ink);
            lane.Apply(false,true);
            Pounce=Sprite.Create(lane,new Rect(0,0,128,64),new Vector2(0,.5f),32,0,
                SpriteMeshType.FullRect,new Vector4(5,0,32,0));
            Pounce.name="Claw reach";
            sprites.Add(Pounce);

            // 짧은 불똥, 다이아몬드 섬광, 파편 및 뒤꿈치의 올려차기 자국.
            const int n = 64;
            var page = Page(n, 4, 2);
            var patch = new Color32[n * n];
            int cell = 0;
            Sprite Brush(string name, System.Func<float,float,float> sample)
            {
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    patch[x + n*y] = White(sample((x+.5f)*2/n-1, (y+.5f)*2/n-1));
                return Tile(page, n, cell++, patch, name);
            }
            Lance = Brush("Thrust", (x,y) => Abs(y) <= 1 - Abs(x) ? 1 : 0);
            Spark = Brush("Ember", (x,y) => Abs(y) <= Min((x+1)*.62f, (1-x)*3) ? .68f+.32f*x : 0);
            Flash = Brush("Clash", (x,y) => Sqrt(Abs(x)) + Sqrt(Abs(y)) < 1.03f ? 1 : 0);
            Glow = Brush("Bloom", (x,y) => {
                float a = Max(0, 1 - Sqrt(x*x+y*y));
                return Floor(a*a*16)/16;
            });
            Stone = Brush("Shale", (x,y) => Abs(x*.62f+y) < 1 && Abs(x-y*.65f) < 1
                ? y < -.3f ? .56f : 1 : 0);
            Ring = Brush("Shock", (x,y) => {
                float r = x*x + y*y;
                return r < .95f && r > .78f && Abs(y+.44f*x) > .19f ? 1 : 0;
            });
            Kick = Brush("Heel", (x,y) => {
                float r = x - .83f + (y+.18f)*(y+.18f);
                return r <= 0 && r >= -.52f*(1-y*y) ? r > -.09f ? 1 : .45f : 0;
            });
            Diamond = Brush("Charge pip", (x,y) => Abs(x)+Abs(y) < 1 ? 1 : 0);
            page.Apply(false, true);

            var ground = Page(Cell, 5, 2);
            var track = first;
            for (int j = 0; j < Cell; j++)
            for (int i = 0; i < Cell; i++)
            {
                float x = (i+.5f)/Cell, y = Abs((j+.5f)*2/Cell-1);
                // 실제 판정의 네 모서리와 테두리를 남기고 안쪽에만 장식을 덧댄다.
                float a = .048f + .13f * y*y + .038f * x;
                if (y > .983f || x > .992f || x < .005f) a = .88f;
                if (y > .955f && (x > .87f || x < .065f) || x > .98f && y > .74f) a = 1;
                if (Abs(x-.947f+.23f*y) < .008f && y < .18f) a = 1;
                if (Abs(x-.915f+.23f*y) < .008f && y > .05f && y < .23f) a = .7f;
                if (y > .89f && y < .924f && Repeat(x*12,1) < .29f) a = .58f;
                track[j*Cell+i] = White(a);
            }
            Track = Tile(ground, Cell, 0, track, "Strike bounds");
            for (int i = 0; i < 3; i++) MakeRift(ground, i);
            ground.Apply(false, true);
        }

        public Sector Arc(float degrees)
        {
            degrees = Clamp(degrees, 1f, 360f);
            if (sectors.TryGetValue(degrees, out var sector)) return sector;

            // +X가 정면이다. 위에서 아래로 긋고, 반대 방향은 마스크의 Y만 뒤집는다.
            var sheet = Page(Cell, 3, 1);
            ClearInk();
            var guide = first;
            var sweep = second;
            var edge = third;
            float angle = degrees*Deg2Rad;
            for (int j = 0; j < Cell; j++)
            for (int i = 0; i < Cell; i++)
            {
                float x = (i+.5f-Cell/2)/(Cell*SectorRadius);
                float y = (j+.5f-Cell/2)/(Cell*SectorRadius);
                float r = Sqrt(x*x + y*y);
                if (r > 1) continue;
                float t = .5f - Atan2(y,x)/angle;
                if (t < 0 || t > 1) continue;
                int p = j*Cell+i;
                float side = Min(t, 1-t)*angle*r;
                float ink = .065f + .15f*r*r;
                if (side < .012f && r > .16f) ink = .49f;
                if (r > .98f || r > .88f && (side < .025f || Abs(t-.5f) < .006f)) ink = .92f;
                if (r > .914f && r < .943f && Repeat(t*20,1) < .38f) ink = .58f;
                guide[p] = White(ink);

                float taper = Sin(PI*t);
                float depth = .96f + .04f*t - r;
                if (depth < 0) continue;
                float width = (.085f+.30f*t)*taper;
                if (depth < width) sweep[p] = White(.19f+.81f*(1-depth/width));
                if (depth < .058f*taper) edge[p] = White(.6f+.4f*t);
                if (Abs(depth-.085f*taper) < .012f && t > .26f && t < .86f) edge[p] = White(.66f);
                if (Abs(depth-.32f*taper) < .016f && t > .49f) sweep[p] = White(.56f);
            }
            sector.guide = Tile(sheet, Cell, 0, guide, "Sector");
            sector.sweep = Tile(sheet, Cell, 1, sweep, "Crescent");
            sector.edge = Tile(sheet, Cell, 2, edge, "Cutting edge");
            sheet.Apply(false, true);
            sectors.Add(degrees, sector);
            return sector;
        }

        // 갈라진 지면을 검은 홈, 열기, 밝은 모서리로 나눠 각기 다른 속도로 식힌다.
        // 모양만 고정하며 실제 길이와 폭은 SkillData의 단계별 판정을 그대로 사용한다.
        void MakeRift(Texture2D page, int stage)
        {
            ClearInk();
            var scar = first;
            var heat = second;
            var core = third;
            // 지면의 결은 재현 가능해야 하며 전투 중 난수 흐름과 무관해야 한다.
            var rng = new System.Random(1791 + 317*stage);
            float Next(float min, float max) => Lerp(min,max,(float)rng.NextDouble());
            void Segment(Vector2 a, Vector2 b, float startWidth, float endWidth)
            {
                a *= Cell; b *= Cell;
                int steps = Max(1,CeilToInt((b-a).magnitude));
                int size = CeilToInt(Max(startWidth,endWidth)*2.6f);
                for (int k=0; k<=steps; k++)
                {
                    float t = (float)k/steps;
                    var p = Vector2.Lerp(a,b,t);
                    float width = Lerp(startWidth,endWidth,t);
                    for (int y=Max(0,(int)p.y-size); y<=Min(Cell-1,(int)p.y+size); y++)
                    for (int x=Max(0,(int)p.x-size); x<=Min(Cell-1,(int)p.x+size); x++)
                    {
                        float dx = (x-p.x)*1.55f, dy = y-p.y;
                        float d = Sqrt(dx*dx+dy*dy)/width;
                        int at = y*Cell+x;
                        if (d < 2.31f) scar[at] = White(1);
                        var glow = White(1.64f - .84f*d);
                        if (glow.a > heat[at].a) heat[at] = glow;
                        if (d < .52f && width > 1.48f) core[at] = White(1);
                    }
                }
            }
            var spine = new Vector2[23];
            spine[0] = new Vector2(0,.5f);
            float thickness = .75f;
            for (int i=1; i<spine.Length; i++)
            {
                float x = (float)i/(spine.Length-1);
                spine[i] = new Vector2(x, .5f+Next(-.046f,.046f));
                float next = Lerp(.85f,Next(1.83f,4.45f)+stage*.32f,Clamp01(3.7f*Min(x,1-x)));
                Segment(spine[i-1],spine[i],thickness,next);
                thickness = next;
            }
            for (int s=-1; s<=1; s+=2)
            for (int k=0; k<3+stage; k++)
            {
                int joint = 2 + (int)((k+Next(.15f,.95f))*19/(3+stage));
                Vector2 p = spine[joint];
                float lean = Next(-.072f,.108f);
                float depth = s*(k%3==1 ? .50f : Next(.22f,.47f));
                float width = Next(1.65f,2.67f);
                int bends = rng.Next(4,7);
                for (int i=1; i<=bends; i++)
                {
                    float t = (float)i/bends;
                    var q = new Vector2(Clamp(spine[joint].x + t*lean + Next(-.051f,.051f),.01f,.99f),
                        .5f + t*depth);
                    float next = Lerp(2.02f,.47f,t);
                    Segment(p,q,width,next);
                    if (i==2 || (i==4 && stage>0))
                    {
                        float sign = q.x > p.x ? -1 : 1;
                        var spur = p + new Vector2(sign*Next(.034f,.093f),s*Next(.025f,.092f));
                        Segment(p,spur,1.35f,.81f);
                        Segment(spur,spur+new Vector2(Next(-.047f,.062f),s*.064f),.9f,.4f);
                    }
                    width = next;
                    p = q;
                }
            }
            int tile = 1+stage*3;
            Crack[stage] = Tile(page, Cell, tile, scar, "Shattered ground");
            Heat[stage] = Tile(page, Cell, tile+1, heat, "Fissures");
            Core[stage] = Tile(page, Cell, tile+2, core, "Residual light");
        }
    }
}
