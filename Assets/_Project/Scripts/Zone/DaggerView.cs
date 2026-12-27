using UnityEngine;

namespace DongHwa.Zone
{
    // Page layout in Tools/BakeCombat.ps1: strikes, dodges, landing cuts, shared sparks.
    // Each of the final two pages holds greatsword and parry frames (hood up, then down).
    sealed class CombatFrames : System.IDisposable
    {
        public const int StrikeCount=96, DodgeCount=12, LandingCount=3;
        public const int LandingStart=StrikeCount+DodgeCount;
        const int SparkStart=LandingStart+LandingCount;
        const int PageSize=SparkStart+6, HoodStart=Common.StrideView.Directions*PageSize;
        const int HoodStride=96, HoodFrames=Common.StrideView.Directions*HoodStride;
        byte[] layout;
        readonly Sprite[] cache=new Sprite[HoodStart+2*HoodFrames];
        readonly Texture2D[] pages;
        Texture2D hood, lowered;
        int offset;
        public void SwitchBlade(string path,Texture2D up,Texture2D down,TextAsset original)
        {
            for(int i=HoodStart;i<cache.Length;i++)
            {
                if(cache[i]) Object.Destroy(cache[i]);
                cache[i]=null;
            }
            offset=path.Length==0 ? 0 : HoodStart;
            hood=offset==0?up:Resources.Load<Texture2D>(path+"Crimson");
            lowered=offset==0?down:Resources.Load<Texture2D>(path+"CrimsonDown");
            layout=original.bytes;
            if(offset>0) Resources.Load<TextAsset>(path+"CombatFrames").bytes.CopyTo(layout,HoodStart*8);
        }

        public CombatFrames(Texture2D[] pages, Texture2D hood, Texture2D lowered, TextAsset table)
        {
            this.pages=pages;
            this.hood=hood;
            this.lowered=lowered;
            layout=table.bytes;
            if (layout.Length!=cache.Length*8)
                throw new System.ArgumentException("Rebuild Flash with Tools/BakeCombat.ps1");
        }

        public Sprite Dagger(int heading,int frame) =>
            Get(pages[heading],heading*PageSize+frame,Common.StrideView.HeroPpu);

        public Sprite Spark(int type,int age) => Get(pages[type],type*PageSize+SparkStart+age,Common.StrideView.HeroPpu*.5f);

        public Sprite Crimson(int heading,int frame,bool down) =>
            Get(down ? lowered : hood,HoodStart+(down ? HoodFrames : 0)+heading*HoodStride+frame,Common.StrideView.HoodPpu);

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

    // Articulated parts cut from the original 152px costume. The shoulder
    // leads, the legs tuck in and the boots extend again just before landing.
    sealed class CampRollView : System.IDisposable
    {
        static readonly float[] Angles={0,12,32,58,91,133,179,224,269,308,337,353,360};
        static readonly float[] Tuck={0,.17f,.53f,.81f,.92f,1,1,.98f,.87f,.68f,.48f,.23f,0};
        readonly DongHwa.Common.HeroineSprites poses=Resources.Load<DongHwa.Common.HeroineSprites>("HeroineSprites");
        readonly SpriteRenderer body,hood,coat,boots,blade;
        readonly Sprite[] cache=new Sprite[8*2*4];
        // At boot height the sword lies to one side of the legs. Split off
        // its point so the edge stays rigid while the knees fold independently.
        static readonly int[] BladeSeam={94,152,62,0,56,62,92,92};
        bool visible;

        internal SpriteRenderer Torso=>coat;

        public CampRollView(SpriteRenderer body)
        {
            this.body=body;
            SpriteRenderer Piece(string name)
            {
                var piece=new GameObject(name).AddComponent<SpriteRenderer>();
                piece.transform.SetParent(body.transform.parent,false);
                piece.sortingLayerID=body.sortingLayerID;
                piece.sharedMaterial=body.sharedMaterial;
                return piece;
            }
            hood=Piece("Roll hood");
            coat=Piece("Roll cloak");
            boots=Piece("Roll boots");
            blade=Piece("Roll sword tip");
        }

        Sprite Part(int row,bool down,int part,out float x)
        {
            int index=((down ? 8 : 0)+row)*4+part;
            int seam=BladeSeam[row];
            int left=0,right=152;
            if (part>=2)
            {
                if ((part==2)==(seam<76)) left=seam;
                else right=seam;
            }
            x=((left+right)*.5f-76)/DongHwa.Common.StrideView.HoodPpu;
            if (left==right) return null;
            if(cache[index]) return cache[index];
            Sprite original=poses.Pose(true,down,row,-1);
            var rect=original.rect;
            rect.x+=left;
            rect.width=right-left;
            int y=part==0 ? 93 : part==1 ? 36 : 12;
            rect.y+=y;
            rect.height=part==0 ? 59 : part==1 ? 60 : 27;
            return cache[index]=Sprite.Create(original.texture,rect,new Vector2(.5f,.5f),
                original.pixelsPerUnit,0,SpriteMeshType.FullRect);
        }

        public void Draw(int row,Vector2 direction,float progress,bool down)
        {
            int frame=Mathf.RoundToInt(Mathf.Clamp01(progress)*(Angles.Length-1));
            float tuck=Tuck[frame];
            float spin=Angles[frame]*(direction.x<0 || row==6 ? 1 : -1);
            // A shoulder roll viewed from above foreshortens the sagittal axis.
            float tilt=Mathf.Abs(direction.x);
            float height=Mathf.Lerp(.9375f,.578f,tuck)+.06f*Mathf.Sin(Mathf.PI*progress);
            float axis=Mathf.Lerp(.36f,1,tilt);
            Vector2 center=new(0,height);
            void DrawPart(SpriteRenderer piece,int part,float angle,float radius,float stretch,int order,float extension=0)
            {
                piece.sprite=Part(row,down,part,out float x);
                piece.enabled=piece.sprite;
                if (!piece.enabled) return;
                float radians=angle*Mathf.Deg2Rad;
                float dx=Mathf.Cos(radians),dy=Mathf.Sin(radians);
                Vector2 p=center+new Vector2(-dy*axis,dx)*radius+new Vector2(dx,dy)*x+
                    new Vector2(-dy,dx)*extension;
                var tr=piece.transform;
                tr.localPosition=new Vector3(Mathf.Round(p.x*64)/64,Mathf.Round(p.y*64)/64);
                tr.localRotation=Quaternion.Euler(0,0,angle);
                tr.localScale=new Vector3(1,stretch,1);
                piece.color=body.color;
                piece.sortingOrder=body.sortingOrder+order;
            }
            visible=true;
            body.enabled=false;
            float lead=(spin<0 ? -1 : 1)*tuck;
            DrawPart(boots,2,spin-lead*32,-.789f+.43f*tuck,1-.16f*tuck,1);
            float torso=-.156f+.07f*tuck;
            float stretch=1-.21f*tuck;
            DrawPart(coat,1,spin,torso,stretch,2);
            DrawPart(blade,3,spin,torso,stretch,2,-.6328125f*stretch);
            DrawPart(hood,0,spin+lead*22,.727f-.44f*tuck,1-.06f*tuck,4);
        }

        public void Hide()
        {
            if (!visible || !body) return;
            visible=false;
            body.enabled=true;
            if (hood) hood.enabled=false;
            if (coat) coat.enabled=false;
            if (boots) boots.enabled=false;
            if (blade) blade.enabled=false;
        }

        public void Dispose()
        {
            foreach(var sprite in cache) if(sprite) Object.Destroy(sprite);
            if (hood) Object.Destroy(hood.gameObject);
            if (coat) Object.Destroy(coat.gameObject);
            if (boots) Object.Destroy(boots.gameObject);
            if (blade) Object.Destroy(blade.gameObject);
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
            Kick(push,step >= DaggerCombo.Count ? 2 : 1);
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
