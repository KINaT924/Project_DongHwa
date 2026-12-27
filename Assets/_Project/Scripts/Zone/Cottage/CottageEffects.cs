using UnityEngine;

namespace DongHwa.Zone
{
    // 오두막 한 장면에서만 공유하는 빛, 가장자리 음영, 빛의 나선.
    sealed class CottageEffects : System.IDisposable
    {
        readonly Transform root;
        readonly Sprite halo, shade, pixel;
        public Sprite Halo=>halo;
        readonly SpriteRenderer vignette, flash, light, flare, glint;
        readonly SpriteRenderer[] motes = new SpriteRenderer[100];
        static readonly Color Gold = new Color32(255, 207, 110, 255);

        public CottageEffects(Transform parent, Sprite square)
        {
            root = parent;
            pixel = square;
            halo = Gradient(false);
            shade = Gradient(true);
            vignette = Make("Vignette", shade, 4000);
            flash = Make("Binding flash", pixel, 4100);
            light = Make("Hearth light", halo, -550);
            flare = Make("Sword gleam", halo, 2100);
            glint = Make("Blade edge", pixel, 2200);
            for (int i = 0; i < motes.Length; i++) motes[i] = Make("Thread", pixel, 2000);
        }

        internal static Sprite Gradient(bool edge)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = 2f*x/(size-1)-1, v = 2f*y/(size-1)-1;
                float r = u*u + v*v;
                float alpha = edge ? Mathf.SmoothStep(0,1,(r-.16f)*.8f) :
                    Mathf.Pow(Mathf.Max(0,1-Mathf.Sqrt(r)), 2);
                pixels[y*size+x] = new Color(1,1,1,alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0,0,size,size), Vector2.one*.5f, size, 0, SpriteMeshType.FullRect);
        }

        public SpriteRenderer Make(string name, Sprite sprite, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root, false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        public static void Paint(SpriteRenderer sr, Vector2 p, Vector2 size, Color color, float angle = 0)
        {
            sr.enabled = color.a > .001f;
            sr.color = color;
            sr.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 0, angle));
            sr.transform.localScale = new Vector3(size.x, size.y, 1);
        }

        public static Color Tint(Color c, float alpha)
        {
            c.a = Mathf.Clamp01(alpha);
            return c;
        }

        public void Frame(Vector2 center, float halfHeight, float dream)
        {
            var size = new Vector2(16f/9, 1) * (halfHeight*2.01f);
            Paint(vignette, center, size, new Color(.035f, .009f, .061f, .76f + dream*.22f));
            flash.transform.position = center;
            flash.transform.localScale = new Vector3(size.x, size.y, 1);
        }

        public void HideFrame() => vignette.enabled = false;

        public void Wash(Color c, float intensity)
        {
            flash.enabled = intensity > 0;
            flash.color = Tint(c, intensity);
        }

        public void Glow(Vector2 p, float width, float height, Color color) =>
            Paint(light, p, new Vector2(width, height), color);

        public void Shine(Vector2 p, float amount)
        {
            Paint(flare, p, Vector2.one * (1.2f+amount*2), Tint(Gold, amount*.68f));
            Paint(glint, p, new Vector2(amount*.78f, .036f), Tint(Color.white, amount), 8);
        }

        public void Clear()
        {
            light.enabled = flare.enabled = glint.enabled = flash.enabled = false;
            foreach (var mote in motes) mote.enabled = false;
        }

        public void Weave(Vector2 feet,float t)
        {
            float rise=Mathf.SmoothStep(0,1,t/.95f);
            float fade=1-Mathf.SmoothStep(0,1,(t-1.04f)/.66f);
            Vector2 center=feet+Vector2.up;
            Glow(center,4,5,Tint(Color.white,fade*rise));
            Paint(flare,center,new Vector2(2.7f,4.8f),Tint(Color.white,fade*rise));
            const int segments=80;
            Vector2 last=default;
            for(int i=0;i<=segments;i++)
            {
                float u=i/(float)segments;
                float a=t*8+u*15.7f;
                float radius=(.76f+.18f*Mathf.Sin(u*3.14f))*(1-.4f*rise);
                float front=Mathf.Sin(a);
                var d=new Vector2(Mathf.Cos(a)*radius,(.15f+rise*2.28f)*u-.18f*front);
                if(i>0)
                {
                    var span=d-last;
                    var line=motes[i-1];
                    line.sortingOrder=front>0?2000:-300;
                    float width=(.013f+.025f*Mathf.Abs(front))*Mathf.Sin(u*Mathf.PI);
                    Paint(line,feet+(d+last)*.5f,new Vector2(span.magnitude+.01f,width),
                        Tint(Color.white,fade*Mathf.Clamp01(t*6)),Mathf.Atan2(span.y,span.x)*Mathf.Rad2Deg);
                }
                last=d;
            }
            for(int i=segments;i<motes.Length;i++)
            {
                float u=Mathf.Repeat(i*.618f+t*.7f,1);
                float size=.04f*Mathf.Sin(u*Mathf.PI);
                var d=new Vector2(Mathf.Cos(2.4f*i+u)*.89f,u*2.55f);
                Paint(motes[i],feet+d,Vector2.one*size,Tint(Color.white,fade*Mathf.Clamp01(t*5)),45);
            }
            Wash(Color.white,Mathf.SmoothStep(0,1,(t-.68f)/.31f)*
                (1-Mathf.SmoothStep(0,1,(t-1.06f)/.41f)));
        }

        public void Dispose()
        {
            foreach (var sprite in new[] { halo, shade })
            {
                Object.Destroy(sprite.texture);
                Object.Destroy(sprite);
            }
        }
    }
}
