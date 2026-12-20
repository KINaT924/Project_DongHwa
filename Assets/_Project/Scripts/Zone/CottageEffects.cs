using UnityEngine;

namespace DongHwa.Zone
{
    // 오두막 한 장면에서만 공유하는 빛, 가장자리 음영, 옷감 조각.
    sealed class CottageEffects : System.IDisposable
    {
        readonly Transform root;
        readonly Sprite halo, shade, pixel;
        readonly SpriteRenderer vignette, flash, light, flare, glint;
        readonly SpriteRenderer[] motes = new SpriteRenderer[40];
        static readonly Color Gold = new Color32(255, 207, 110, 255);
        static readonly Color Thread = new Color32(95, 244, 231, 255);
        static readonly Color Red = new Color32(232, 38, 65, 255);

        public CottageEffects(Transform parent, Sprite square)
        {
            root = parent;
            pixel = square;
            halo = Gradient(false);
            shade = Gradient(true);
            vignette = Make("Vignette", shade, 4000);
            flash = Make("Memory dissolve", pixel, 4100);
            light = Make("Hearth light", halo, -1000);
            flare = Make("Sword gleam", halo, 2100);
            glint = Make("Blade edge", pixel, 2200);
            for (int i = 0; i < motes.Length; i++) motes[i] = Make("Thread", pixel, 2000);
        }

        static Sprite Gradient(bool edge)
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

        // A wave of light spreads from the lost hilt. Cold motes hang over the whole room.
        public void Echo(Vector2 origin,float u)
        {
            if(u<=0)return;
            for(int i=0;i<motes.Length;i++)
            {
                float a=i*2*Mathf.PI/motes.Length;
                Vector2 offset=new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.58f)*u*14;
                Paint(motes[i],origin+offset,new Vector2(.13f+u*.33f,.033f),
                    Tint(Thread,Mathf.Sin(u*Mathf.PI)*.82f),a*Mathf.Rad2Deg+90);
            }
        }

        public void Drift(float t,float strength)
        {
            for(int i=0;i<motes.Length;i++)
            {
                float u=Mathf.Repeat(i*.618f+t*.08f,1);
                Vector2 p=new Vector2(-9.7f+i*.49f+.29f*Mathf.Sin(t+i),u*11-5.5f);
                Paint(motes[i],p,Vector2.one*(.035f+i%3*.017f),
                    Tint(Thread,strength*.67f*Mathf.Sin(u*Mathf.PI)),45);
            }
        }

        public void Embers(Vector2 p, float t, bool weaving)
        {
            for (int i=0; i<motes.Length; i++)
            {
                float phase = i*.618034f + t*(.46f + i%5*.064f);
                float u = Mathf.Repeat(phase, 1);
                float angle = i*2.4f + t*4.3f;
                float arc = Mathf.Sin(u*Mathf.PI);
                float radius = weaving ? 1.35f*(1-u) + .18f : 1.26f;
                Vector2 delta = new(Mathf.Cos(angle)*radius, u*(weaving ? 1.98f : 3.25f));
                var color = weaving ? Color.Lerp(Thread, i%3==0 ? Gold : Red, u) :
                    (i%3==0 ? Gold : Red);
                float side = .03125f*(1+i%3);
                Paint(motes[i], p+delta, new Vector2(side, side*(weaving ? 1 : 1.8f)),
                    Tint(color, arc), i*35+t*126);
            }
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
