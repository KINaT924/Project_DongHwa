using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // 빨간 망토 배경의 원화 위, 문과 모든 전투 연출 아래에만 놓인다.
    // 좌표는 SetGround가 펼친 20×11.25 월드의 왼쪽 위에서 잰 1280×720 기준 픽셀.
    sealed class RoomAtmosphere : System.IDisposable
    {
        readonly Transform root = new GameObject("Room atmosphere").transform;
        readonly SpriteRenderer[] layers = new SpriteRenderer[12];
        readonly Texture2D sheet;
        readonly Sprite glow, fleck, leaf, edge;
        readonly Sprite[] fire = new Sprite[8];
        int landscape = -2, frame = -1;

        public RoomAtmosphere()
        {
            // 작은 한 장에 빛 번짐, 여덟 장의 불꽃, 먼지와 잎의 앞면·옆면을 미리 그린다.
            const int n = 96;
            sheet = new Texture2D(n,n,TextureFormat.RGBA32,false)
            {
                name = "Lanterns and leaves", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[n*n];
            for (int y=0; y<64; y++)
            for (int x=0; x<64; x++)
            {
                float dx = (x-31.5f)/32, dy = (y-31.5f)/32;
                float k = Max(0,1-Sqrt(dx*dx+dy*dy));
                pixels[y*n+x] = new Color32(255,255,255,(byte)RoundToInt(255*k*k));
            }
            for (int i=0; i<fire.Length; i++)
            {
                int start = 64+i%2*16+i/2*24*n;
                float phase = i*2*PI/fire.Length;
                for (int y=0; y<24; y++)
                {
                    float h = y/(19+3*Sin(phase));
                    float bend = (1+2.2f*h)*Sin(8*h-phase)+.7f*Sin(15*h+phase);
                    for (int x=0; x<16; x++)
                    {
                        float distance = Abs(x-7.5f-bend);
                        float heat = Min(4+y,6.4f*(1-h))-distance;
                        if (heat<=0) continue;
                        pixels[start+n*y+x] = heat>3.7f ? new Color32(255,235,152,244) :
                            heat>2 ? new Color32(255,117,58,217) :
                            heat>1 ? new Color32(255,46,37,201) : new Color32(246,24,49,160);
                    }
                }
            }
            pixels[64*n] = new Color32(255,255,255,255);
            void Row(int y,string dots)
            {
                for (int x=0; x<dots.Length; x++)
                {
                    if (dots[x]=='.') continue;
                    byte k = dots[x]=='*' ? (byte)255 : dots[x]=='+' ? (byte)183 : (byte)96;
                    pixels[y*n+x] = new Color32(k,k,k,255);
                }
            }
            Row(70,"...**+");
            Row(69,".**++-");
            Row(68,".+---.");
            Row(67,"--....");
            Row(74,"..*++-");
            Row(73,"+--...");
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            Sprite Cut(int x,int y,int w,int h,float pivot=.5f) => Sprite.Create(sheet,
                new Rect(x,y,w,h),new Vector2(.5f,pivot),64,0,SpriteMeshType.FullRect);
            glow = Cut(0,0,64,64);
            fleck = Cut(0,64,1,1);
            leaf = Cut(0,67,6,4);
            edge = Cut(0,73,6,2);
            for (int i=0; i<fire.Length; i++) fire[i] = Cut(64+i%2*16,i/2*24,16,24,0);
            for (int i=0; i<layers.Length; i++)
            {
                var sr = new GameObject("Room detail").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root,false);
                sr.sortingOrder = -9200+i;
                sr.enabled = false;
                layers[i] = sr;
            }
        }

        public void Set(int landscape)
        {
            this.landscape = landscape;
            frame = -1;
            foreach (var sr in layers) sr.enabled = false;
            Draw();
        }

        void Mark(int i,Sprite sprite,float x,float y,float scale,Color color,float alpha,bool flip=false)
        {
            var sr = layers[i];
            sr.enabled = alpha>.002f;
            if (!sr.enabled) return;
            sr.sprite = sprite;
            sr.flipX = flip;
            color.a = alpha;
            sr.color = color;
            var tr = sr.transform;
            tr.localPosition = new Vector3((Round(x)-640)/64f,(360-Round(y))/64f,0);
            tr.localScale = new Vector3(scale,scale,1);
        }

        // 화로와 등불은 바람이 닿는 시점과 잔떨림을 따로 둔다.
        void Lights(float time,bool king)
        {
            for (int i=0; i<4; i++)
            {
                bool left = i%2==0, top = i<2;
                float seed = .27f+i*4.3f;
                float gust = PerlinNoise(seed,time*2.1f);
                float spark = PerlinNoise(seed+14,time*6.8f);
                float k = Clamp01(gust+.63f*spark-.32f);
                if (!king)
                {
                    int lamp = left ? 187 : 1101, wick = top ? 94 : 550;
                    Mark(i,glow,lamp,wick,1.65f,new Color32(255,141,40,255),.018f+.12f*k);
                    Mark(i+4,glow,lamp,wick, .35f,new Color32(255,248,167,255),.14f+.68f*k);
                    continue;
                }
                int x = left ? (top ? 204 : 198) : (top ? 1089 : 1090), y = top ? 134 : 588;
                Mark(i,glow,x,y-12,2.5f,new Color32(255,53,27,255),.02f+.088f*k);
                int pose = FloorToInt(time*(9+i*.53f)+seed+spark)%fire.Length;
                Mark(i+4,fire[pose],x,y,2,Color.white,.32f+.42f*k,!left);
                float u = Clamp01(Repeat(time/(1.43f+i*.23f)+seed,1)*1.4f);
                float drift = 9*Sin(u*6+seed)+6*Sin(time*2.7f);
                Mark(i+8,fleck,x+drift,y-19-u*65,2,new Color32(255,115,55,255),.75f*Sin(u*PI));
            }
        }

        // 꺼진 벽난로에는 불을 더하지 않는다. 창에서 바닥으로 드리운 빛 안에서만 먼지가 움직인다.
        void Dust(float time)
        {
            for (int i=0; i<9; i++)
            {
                float u = Repeat(time/(4.8f+i*.36f)+i*.61f,1);
                float x = 271+u*136+Sin(time*.93f+i*4.2f)*27;
                float y = 162+u*198+Sin(time*2+i)*4;
                float twinkle = .34f+.14f*Sin(time*2.3f+i*2.9f);
                Mark(i,fleck,x,y,i%3==0 ? 1 : 2,new Color32(255,215,140,255),Sin(u*PI)*twinkle);
            }
        }

        void Leaves(float time,bool grave)
        {
            for (int i=0; i<4; i++)
            {
                bool left = i%2==0, near = i>=2;
                float t = time/(5.8f+i*.82f)+i*.71f;
                float u = Clamp01(Repeat(t,1)*1.37f);
                float wave = u*11+i*4.7f;
                float roll = Sin(wave*1.6f);
                float x = (grave ? (near ? 227 : 168) : (near ? 351 : 123)) +
                    u*(76+42*Sin(Floor(t)+i))+19*Sin(wave);
                float y = grave ? (near ? 573 : 165)+u*54-28*Sin(PI*u) :
                    (near ? 13 : 42)+(near ? 170 : 273)*u;
                Color tint = grave ? new Color32(192,111,178,255) :
                    near ? new Color32(233,89,37,255) : new Color32(207,32,40,255);
                Mark(i,Abs(roll)<.44f ? edge : leaf,left ? x : 1280-x,y+6*Sin(wave*1.8f),
                    grave ? 1.25f : 2,tint,Min(1,Min(u,1-u)*6)*(grave ? .56f : .78f),roll<0);
            }
        }

        public void Draw()
        {
            int tick = FloorToInt(Time.time*15);
            if (frame==tick || !root) return;
            frame = tick;
            float t = tick/15f;
            switch (landscape)
            {
                case -1: Dust(t); break;
                case 0: case 2: Leaves(t,landscape==2); break;
                case 1: case 3: Lights(t,landscape==3); break;
            }
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            foreach (var sprite in fire) if (sprite) Object.Destroy(sprite);
            if (glow) Object.Destroy(glow);
            if (fleck) Object.Destroy(fleck);
            if (leaf) Object.Destroy(leaf);
            if (edge) Object.Destroy(edge);
            if (sheet) Object.Destroy(sheet);
        }
    }
}
