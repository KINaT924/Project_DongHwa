using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // The world sprite and the inspection card share the same tier artwork.
    internal sealed class CommandLootView : System.IDisposable
    {
        readonly Transform root;
        readonly Texture2D sheet;
        readonly Sprite[] cut=new Sprite[6];
        readonly SpriteRenderer jewel, pool, column, glow, glint;
        readonly SpriteRenderer[] motes=new SpriteRenderer[7];
        readonly float start;
        readonly int rank;

        static Texture2D Bake()
        {
            const int w=128,h=96;
            var sheet=new Texture2D(w,h,TextureFormat.RGBA32,false)
            {
                name="Fang and garnet", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[w*h];
            void Put(int x,int y,Color32 tint) => pixels[y*w+x]=tint;

            // A broken gold ring on the floor. Its low oval stays anchored
            // even when the stone rises at the instant the commander falls.
            for (int y=0;y<24;y++)
            for (int x=0;x<64;x++)
            {
                float dx=Abs(x-31.5f),dy=Abs(y-11.5f);
                float r=Sqrt(dx*dx/1024f+dy*dy/144f);
                float light=Clamp01(1-r);
                Color tint=new(1,.24f,.08f,light*light*.91f);
                if (Abs(r-.69f)<.045f && (dx<14 || dx>18))
                    tint=new Color(1,.69f,.26f,.86f);
                if (r<.32f) tint=new Color(1,.86f,.47f,1-r);
                if (Abs(dx-26)+dy<3 || Abs(dy-10)+dx<2)
                    tint=new Color(1,.94f,.66f,.92f);
                Put(x,y+24,tint);
            }
            // Slightly flared shaft of amber light. The two bright filaments
            // taper away before the top, so the beam never ends in a hard line.
            for (int y=0;y<72;y++)
            for (int x=0;x<32;x++)
            {
                float t=y/71f, d=Abs(x-15.5f);
                float core=Clamp01(1-d/(4+t*6)),edge=Clamp01(1-d/(10+t*5));
                float ray=(d<1 || Abs(d-6-t*2)<.51f) ? .42f : 0;
                float light=(core*.32f+edge*.30f+ray)*(1-t)*(1-t);
                Put(x+64,y,new Color(1,.36f+.51f*core,.14f+.39f*core,light));
            }
            for (int y=0;y<48;y++)
            for (int x=0;x<48;x++)
            {
                float d=Vector2.Distance(new Vector2(23.5f,23.5f),new Vector2(x,y));
                float k=Clamp01(1-d/24);
                Put(x,y+48,new Color(1,.22f+.49f*k,.11f,k*k));
            }
            for (int n=0;n<9;n++)
            {
                var c=n==4?new Color32(255,251,230,255):n<2||n>6?new Color32(246,176,78,255):new Color32(255,241,183,255);
                Put(100+n,4,c);
                Put(104,n,c);
            }
            Put(112,0,Color.white);
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            return sheet;
        }

        public CommandLootView(Vector2 spot,int tier)
        {
            rank=Clamp(tier,1,3);
            start=Time.time;
            root=new GameObject("Command loot").transform;
            root.position=spot;
            sheet=Bake();

            Sprite Cut(int id,int x,int y,int w,int h,float pivot=.5f) =>
                cut[id]=Sprite.Create(sheet,new Rect(x,y,w,h),new Vector2(.5f,pivot),
                    32,0,SpriteMeshType.FullRect);
            SpriteRenderer Layer(string name,Sprite sprite,int order)
            {
                var layer=new GameObject(name).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(root,false);
                layer.sprite=sprite;
                layer.sortingOrder=order;
                return layer;
            }

            pool=Layer("Landing",Cut(0,0,24,64,24),-6770);
            column=Layer("Ray",Cut(1,64,0,32,72,0),-6769);
            glow=Layer("Halo",Cut(2,0,48,48,48),-6768);
            var atlas=Resources.Load<Texture2D>(VelvetInk.Fangs);
            int left=RoundToInt((rank-1)*atlas.width/3f);
            int right=RoundToInt(rank*atlas.width/3f);
            cut[3]=Sprite.Create(atlas,new Rect(left,0,right-left,atlas.height),
                new Vector2(.5f,.5f),atlas.height/.84f,0,SpriteMeshType.FullRect);
            jewel=Layer("Garnet",cut[3],710);
            glint=Layer("Gleam",Cut(4,100,0,9,9),711);
            var ember=Cut(5,112,0,1,1);
            for (int n=0;n<motes.Length;n++)
                motes[n]=Layer("Mote",n%3==0 ? glint.sprite : ember,709);
            Draw();
        }

        public void Draw()
        {
            if (!root) return;
            float t=Time.time-start;
            float hover=Sin(t*3.2f), flash=Clamp01(1-t/.47f);
            float fall=Clamp01(t/.36f), hop=Clamp01((t-.36f)/.18f);
            float height=.53f+.065f*hover + .5f*(1-fall*fall) + .52f*4*fall*(1-fall)
                + .16f*4*hop*(1-hop);
            // Lock the pixel artwork to whole texels. Light still moves smoothly.
            jewel.transform.localPosition=Vector3.up*(Round(height*32)/32);
            glow.transform.localPosition=Vector3.up*height;
            glow.transform.localScale=Vector3.one*(1.56f+.10f*hover+.5f*flash);
            pool.transform.localScale=Vector3.one*(.92f+.04f*hover+.23f*flash);
            pool.color=new Color(1,1,1,.82f+.11f*hover);
            column.transform.localScale=new Vector3(1,1+.12f*rank+.12f*hover+.55f*flash,1);
            glint.transform.localPosition=jewel.transform.localPosition+new Vector3(-.125f,.125f);
            float blink=Clamp01(1-Abs(Repeat(t+.09f,2.3f)-.18f)/.17f);
            glint.enabled=blink>.04f;
            glint.transform.localScale=Vector3.one*(blink*1.48f);

            for (int n=0;n<motes.Length;n++)
            {
                float k=Repeat(t*(.55f+.10f*(n%3))+n*.378f,1);
                float drift=Sin(t*2.1f+n*3.4f)*.082f;
                var mote=motes[n];
                mote.transform.localPosition=new Vector3((n%2==0?1:-1)*(.29f+n*.023f)+drift,
                    .04f+k*(1.23f+.16f*rank));
                float light=Sin(PI*k);
                mote.color=new Color(1,.76f+.19f*light,.48f+.33f*light,light*.88f);
                mote.transform.localScale=Vector3.one*((n%3==0?.65f:2f)*light);
            }
        }

        public void Dispose()
        {
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            foreach (var sprite in cut) if (sprite) Object.Destroy(sprite);
            if (sheet) Object.Destroy(sheet);
        }
    }
}
