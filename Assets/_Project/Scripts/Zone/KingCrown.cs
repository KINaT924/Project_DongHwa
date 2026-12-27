using UnityEngine;
using static UnityEngine.Mathf;
using Act = DongHwa.Zone.KingView.Act;

namespace DongHwa.Zone
{
    // The diadem is painted into the source poses. Pin the split jewel
    // to their shoulder sockets, including the last bounce of the crown.
    sealed class KingCrown : System.IDisposable
    {
        const float Ppu=64;
        readonly SpriteRenderer body,gem;
        readonly SpriteRenderer[] fragments=new SpriteRenderer[10];
        readonly Texture2D atlas;
        readonly Sprite crack, chip;
        Vector2 origin;
        bool scattered,settled;

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public static Vector2 Socket(Vector2 collar,int dir,Act clip,float t,out float angle)
        {
            // Only neck and lean change the baked band relative to the
            // midpoint of the arm sockets. Sample at the actual atlas frame.
            float axis=(dir-2)*PI*.25f;
            float x=Cos(axis),y=-Sin(axis);
            float lean=0,neck=0;
            switch (clip)
            {
                case Act.Idle: neck=1.3f*Sin(t*2*PI); break;
                case Act.Walk: neck=2*Sin(t*4*PI); lean=4; break;
                case Act.ThrustWindup: neck=5*Ease(0,.68f,t); lean=2*neck; break;
                case Act.Thrust: neck=5; lean=10+11*Ease(0,.74f,t); break;
                case Act.SweepWindup: lean=5*Ease(0,.72f,t); break;
                case Act.Sweep: neck=-2*Sin(t*PI); lean=7; break;
                case Act.Call:
                    float lift=Ease(.08f,.47f,t)*Ease(.99f,.64f,t);
                    neck=-6*lift; lean=-8*lift;
                    break;
                case Act.Recover: neck=5*(1-Ease(.08f,.86f,t)); lean=2*neck; break;
                case Act.Stagger:
                    float bend=Ease(0,.24f,t)*Ease(1,.70f,t);
                    neck=11*bend; lean=10*bend;
                    break;
                case Act.Death:
                    t*=.8f;
                    float drop=Ease(0,.35f,t), fall=Ease(.34f,.76f,t);
                    x=Lerp(x,.82f,fall); y=Lerp(y,.56f,fall);
                    float drive=-7*Sin(t*PI), turn=(drive+11*drop)*.42f;
                    Vector2 skull=new(x*(drive+11*drop+13+11*drop*.33f),
                        153-63*drop-y*(turn+4));
                    Vector2 band=Vector2.Lerp(skull,new Vector2(48,24),fall)+new Vector2(y<-.3f ? -2 : x*2,13);
                    angle=.06f*x;
                    return Fall(t*1.45f,band/Ppu,ref angle);
            }
            angle=.06f*x;
            return collar+new Vector2(x*(13+lean*.33f)+(y<-.3f ? -2 : x*2),51-neck-y*4)/Ppu;
        }

        public static Vector2 Fall(float seconds,Vector2 at,ref float angle)
        {
            float u=InverseLerp(.48f,1.06f,seconds),bounce=InverseLerp(1.06f,1.31f,seconds);
            angle=Lerp(angle,-.57f,u)+.59f*Sin(PI*u)+.26f*bounce;
            return Vector2.Lerp(at,new Vector2(98,9)/Ppu,u)+
                new Vector2(12*bounce,225*u*(1-u)+42*bounce*(1-bounce))/Ppu;
        }

        public KingCrown(SpriteRenderer body)
        {
            this.body=body;
            atlas=new Texture2D(48,40,TextureFormat.RGBA32,false)
                { filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Shattered diadem" };
            var pixels=new Color32[48*40];
            var dark=new Color32(33,11,29,255);
            var ruby=new Color32(215,35,41,255);
            var gold=new Color32(251,163,62,255);
            var core=new Color32(255,236,159,255);
            // A missing centre stone, a split prong, two exposed edges.
            for(int y=-6;y<=20;y++)
            {
                int x=y>12 ? 0 : y>8 ? 1 : y>4 ? 5-y : y>0 ? y-3 : -y;
                int width=Abs(y)<5 ? 5-Abs(y)/2 : y>13 ? 1 : 2;
                for(int j=-width;j<=width;j++)
                    pixels[18+x+j+(y+9)*48]=j==-width ? ruby : j==width && y<9 ? gold : dark;
            }
            for(int y=0;y<12;y++)
            for(int x=0;x<8;x++)
            {
                if (x<y/3 || x>y/2+2) continue;
                pixels[39+x+48*y]=x==y/3 ? dark : x==y/2+2 ? core : y<4 ? ruby : gold;
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(false,true);
            crack=Sprite.Create(atlas,new Rect(0,0,36,36),new Vector2(.5f,.25f),Ppu,0,SpriteMeshType.FullRect);
            chip=Sprite.Create(atlas,new Rect(39,0,8,12),Vector2.one*.5f,Ppu,0,SpriteMeshType.FullRect);
            SpriteRenderer Layer(string name,Sprite art,int order)
            {
                var layer=new GameObject(name).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(body.transform,false);
                layer.sortingLayerID=body.sortingLayerID;
                layer.sortingOrder=order;
                layer.sprite=art;
                return layer;
            }
            gem=Layer("Broken crown",crack,body.sortingOrder+3);
            for(int i=0;i<fragments.Length;i++)
                fragments[i]=Layer("Crown shard",chip,body.sortingOrder+11);
        }

        public void Draw(Vector2 at,float angle,int mirror,float age,bool flashes)
        {
            // Depth changes every step, including within the torso's group.
            gem.sortingOrder=body.sortingOrder+3;
            gem.flipX=mirror<0;
            gem.transform.localPosition=at;
            gem.transform.localRotation=Quaternion.Euler(0,0,angle*Rad2Deg*mirror);
            if (settled) return;
            if (!scattered)
            {
                scattered=true;
                origin=gem.transform.position;
            }
            float t=Clamp01(age/.72f);
            for (int i=0;i<fragments.Length;i++)
            {
                var shard=fragments[i];
                shard.enabled=t<1;
                if (!shard.enabled) continue;
                shard.sortingOrder=body.sortingOrder+11;
                float side=(i%2==0 ? -1 : 1);
                float x=side*(.92f+.31f*(i/2))*t;
                float y=(3.65f+.59f*(i%4))*t-7*t*t;
                shard.transform.position=origin+new Vector2(x,y);
                shard.transform.localRotation=Quaternion.Euler(0,0,side*t*(275+i*27));
                shard.transform.localScale=Vector3.one*(.7f+.19f*(i%4));
                shard.color=new Color(1,flashes ? 1 : .72f,.83f,1-Ease(.56f,1,t));
            }
            settled=t>=1;
        }

        public void Dispose()
        {
            if (gem) Object.Destroy(gem.gameObject);
            foreach(var fragment in fragments) if(fragment) Object.Destroy(fragment.gameObject);
            Object.Destroy(crack);
            Object.Destroy(chip);
            Object.Destroy(atlas);
        }
    }
}
