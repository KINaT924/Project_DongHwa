using UnityEngine;

namespace DongHwa.Zone
{
    // Page layout in Tools/BakeCombat.ps1: strikes, dodges, landing cuts, shared sparks.
    // The last page holds the greatsword and parry (32 × 24).
    sealed class CombatFrames : System.IDisposable
    {
        public const int StrikeCount=96, DodgeCount=12, LandingCount=3;
        public const int LandingStart=StrikeCount+DodgeCount;
        const int SparkStart=LandingStart+LandingCount;
        const int PageSize=4*SparkStart+6, HoodStart=8*PageSize;
        readonly byte[] layout;
        readonly Sprite[] cache=new Sprite[HoodStart+32*24];
        readonly Texture2D[] pages;
        readonly Texture2D hood;

        public CombatFrames(Texture2D[] pages, Texture2D hood, TextAsset table)
        {
            this.pages=pages;
            this.hood=hood;
            layout=table.bytes;
            if (layout.Length!=cache.Length*8)
                throw new System.ArgumentException("Rebuild Flash with Tools/BakeCombat.ps1");
        }

        public Sprite Dagger(int heading, int frame)
        {
            int page=heading/4;
            int local=heading%4;
            int index=page*PageSize;
            if(frame<StrikeCount) index+=local*StrikeCount+frame;
            else if(frame<LandingStart) index+=4*StrikeCount+local*DodgeCount+frame-StrikeCount;
            else if(frame<SparkStart) index+=4*LandingStart+local*LandingCount+frame-LandingStart;
            else index+=4*SparkStart+frame-SparkStart;
            return Get(pages[page],index,55.466667f);
        }

        public Sprite Spark(int type,int age) => Dagger(type*4,SparkStart+age);

        public Sprite Crimson(int heading,int frame) => Get(hood,HoodStart+heading*24+frame,32f);

        Sprite Get(Texture2D page,int index,float ppu)
        {
            if(cache[index]) return cache[index];
            int i=index*8;
            int x=layout[i]+256*layout[i+1], top=layout[i+2]+256*layout[i+3];
            int w=layout[i+4], h=layout[i+5];
            var rect=new Rect(x,page.height-top-h,w,h);
            var pivot=new Vector2((float)layout[i+6]/w,(float)layout[i+7]/h);
            var sprite=Sprite.Create(page,rect,pivot,ppu,0,SpriteMeshType.FullRect);
            sprite.name=$"{page.name}_{index}";
            return cache[index]=sprite;
        }

        public void Dispose()
        {
            foreach(var sprite in cache) if(sprite) Object.Destroy(sprite);
        }
    }

    // Run의 Body와 같은 발밑 피벗을 쓴다. 필요한 칸만 잘라 두고 씬 종료 때 해제한다.
    sealed class DaggerView
    {
        readonly CombatFrames frames;
        readonly SpriteRenderer body;
        readonly SpriteRenderer[] echoes = new SpriteRenderer[3];
        readonly SpriteRenderer[] sparks = new SpriteRenderer[ZoneRules.MaxAlive];
        readonly float[] sparkStart = new float[ZoneRules.MaxAlive];
        readonly int[] sparkType = new int[ZoneRules.MaxAlive];

        readonly GameObject effects = new GameObject("DaggerFX");
        Vector3 shake;
        float kickUntil, echoAt;
        int kickSize;
        Vector3 kickDirection;

        public DaggerView(SpriteRenderer body, CombatFrames frames)
        {
            this.body = body;
            this.frames = frames;

            for (int i = 0; i < echoes.Length; i++) echoes[i] = Layer("Afterimage");
            for (int i = 0; i < sparks.Length; i++) sparks[i] = Layer("Impact");
        }

        SpriteRenderer Layer(string name)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(effects.transform, false);
            layer.sortingLayerID = body.sortingLayerID;
            layer.enabled = false;
            return layer;
        }

        public void Impact(int step, Vector2 point, Vector2 push)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i].enabled) continue;
                sparks[i].enabled = true;
                sparkType[i] = step - 1;
                sparkStart[i] = Time.time;
                sparks[i].transform.position = point + Vector2.up * 0.6f;
                sparks[i].transform.localScale = body.transform.localScale*.56f;
                break;
            }
            Kick(push,step == DaggerCombo.Count ? 2 : 1);
        }

        public void Kick(Vector2 push,int size)
        {
            kickDirection=push;
            kickSize=size;
            kickUntil = Time.time + .11f;
        }

        public void Draw(int heading, int frame, bool trail)
        {
            if (frame >= 0) body.sprite = frames.Dagger(heading, frame);
            if (!trail)
            {
                foreach(var echo in echoes)
                {
                    if (!echo.enabled) continue;
                    var tint=echo.color;
                    tint.a-=Time.deltaTime*3.8f;
                    echo.enabled=tint.a>0;
                    echo.color=tint;
                }
            }
            else if (Time.time >= echoAt)
            {
                echoAt = Time.time + 0.025f;
                for (int i = echoes.Length - 1; i >= 0; i--)
                {
                    var layer = echoes[i];
                    var from = i == 0 ? body : echoes[i - 1];
                    layer.enabled = from.enabled;
                    layer.sprite = from.sprite;
                    layer.transform.position = from.transform.position;
                    layer.transform.localScale = body.transform.localScale;
                    layer.color = new Color(0.55f, 0.95f, 1f, 0.42f - i * 0.12f);
                    layer.sortingOrder = body.sortingOrder - 1 - i;
                }
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].enabled) continue;
                int age = (int)((Time.time - sparkStart[i]) * 30);
                if (age >= 6) sparks[i].enabled = false;
                else
                {
                    sparks[i].sprite = frames.Spark(sparkType[i],age);
                    sparks[i].sortingOrder = 3000;
                }
            }
            float remaining = Mathf.Clamp01((kickUntil-Time.time)/.11f);
            shake = kickDirection * (Mathf.Cos((1-remaining)*8)*kickSize*remaining/32f);
        }

        public Vector3 CameraOffset => shake;


        void ClearTrail()
        {
            foreach (var layer in echoes) if (layer) layer.enabled = false;
            echoAt = 0;
        }

        public void Reset()
        {
            ClearTrail();
            foreach (var spark in sparks) if (spark) spark.enabled = false;
            kickUntil = 0;
            shake = Vector3.zero;
        }

        public void Dispose()
        {
            Object.Destroy(effects);
        }
    }
}
