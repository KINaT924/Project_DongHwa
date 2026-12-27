using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DongHwa.Tutorial
{
    // 소매 아래에서 떨어진 핏방울은 지나온 길에 남는다.
    sealed class TrailEffects : System.IDisposable
    {
        const float Fall = .21f;
        readonly Light2D moon;
        readonly Transform root;
        readonly Sprite pixel;
        readonly Sprite[] crowns=new Sprite[4];
        readonly SpriteRenderer[] boughs=new SpriteRenderer[8];
        readonly Vector2[] roots=new Vector2[8];
        SpriteRenderer falling;
        Vector2 release;
        float time, nextY;
        int count;

        public TrailEffects(Transform parent, Light2D light, Vector2 start)
        {
            root = parent;
            moon = Object.Instantiate(light, parent);
            moon.name = "Moonlight";
            moon.pointLightOuterRadius = 3.6f;
            moon.color = new Color(.75f, .89f, 1);
            moon.intensity = .52f;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f,
                32, 0, SpriteMeshType.FullRect);
            nextY = start.y + 1.28f;
            // The trail carries the same silhouette as the first playable clearing.
            var sheet=Resources.Load<Texture2D>("OldGrowth");
            int w=sheet.width/2,h=sheet.height/2;
            for(int i=0;i<4;i++)crowns[i]=Sprite.Create(sheet,new Rect(i%2*w,(1-i/2)*h,w,h),
                new Vector2(.5f,.08f),w/8.0f,0,SpriteMeshType.FullRect);
            for(int i=0;i<boughs.Length;i++)
            {
                float side=i%2==0?-1:1;
                int layer=i/2;
                var tree=boughs[i]=new GameObject("Canopy").AddComponent<SpriteRenderer>();
                tree.transform.SetParent(parent,false);
                tree.sprite=crowns[(i+layer)%4];
                tree.sortingOrder=13-layer;
                tree.flipX=side>0;
                roots[i]=new Vector2(side*(layer==0?6.6f:layer==3?10.4f:8.7f),
                    start.y-3+layer*5.25f+(side<0?-.85f:.35f));
                tree.color=new Color(.39f,.46f,.55f);
            }
        }

        SpriteRenderer Mark(string name, Vector2 p, int width, int height, int order, Color32 color)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.transform.SetParent(root, false);
            part.transform.position = p;
            part.transform.localScale = new Vector3(width, height, 1);
            part.sprite = pixel;
            part.color = color;
            part.sortingOrder = order;
            return part;
        }

        public void Draw(Vector2 feet, float daylight)
        {
            float lift=feet.y-roots[0].y;
            for(int i=0;i<boughs.Length;i++)
            {
                var tree=boughs[i];
                float wind=.009f*Mathf.Sin(Time.time*.74f+i);
                tree.transform.localScale=new Vector3(1.14f+wind,1.14f,1);
                tree.transform.position=roots[i]-Vector2.up*(lift*(.12f-.011f*i));
            }
            moon.transform.position = feet + Vector2.up * .75f;
            moon.intensity = .52f * daylight;
            if (!falling && count < 10 && feet.y >= nextY)
            {
                nextY = feet.y + (count % 2 == 0 ? 1.36f : 1.94f);
                release = feet + new Vector2(-8, 17) / 32;
                falling = Mark("Blood", release, 2, 3, 2, new Color32(169, 14, 37, 255));
                time = 0;
            }
            if (!falling) return;
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / Fall);
            Vector2 p = release + Vector2.down * (t * t * 18 / 32);
            falling.transform.position = p;
            if (t < 1) return;
            falling.transform.localScale = new Vector3(4, 2, 1);
            falling.sortingOrder = -29;
            Mark("Stain", p - Vector2.up / 32, 5, 3, -30, new Color32(79, 6, 27, 255));
            Mark("Fleck", p + new Vector2(count % 2 == 0 ? -4 : 3, 2) / 32,
                2, 1, -30, new Color32(209, 23, 39, 255));
            falling = null;
            count++;
        }

        public void Dispose()
        {
            foreach(var crown in crowns)Object.Destroy(crown);
            Object.Destroy(pixel);
        }
    }
}
