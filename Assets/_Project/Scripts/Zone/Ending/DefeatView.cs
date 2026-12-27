using UnityEngine;
using UnityEngine.Rendering;

namespace DongHwa.Zone
{
    // Use the same three articulated layers as the selected weapon's roll.
    sealed class DefeatView : System.IDisposable
    {
        readonly SpriteRenderer body;
        readonly SortingGroup pose;
        readonly SpriteRenderer heel, coat, boot, jaw, brow;
        readonly SpriteRenderer[] ash = new SpriteRenderer[36];
        readonly Sprite[] clips = new Sprite[5];
        readonly Sprite pixel;
        readonly float unit, wind;
        readonly bool red;
        int order;

        public DefeatView(SpriteRenderer body, Vector2 facing, DongHwa.Common.StrideView gait, int equipment)
        {
            this.body = body;
            wind = facing.x < 0 ? -1 : 1;
            var feet=gait.Layer(equipment,6,2);
            var head=gait.Layer(equipment,6,0);
            unit = 1 / head.pixelsPerUnit;
            red = equipment!=0;
            pose = new GameObject("Last breath").AddComponent<SortingGroup>();
            pose.transform.SetParent(body.transform, false);
            pose.sortingLayerID = body.sortingLayerID;
            // Even a wolf standing on the landing point must not cover the fall.
            pose.sortingOrder = 1000;

            heel = Piece(feet,"Trailing heel",96,0,96,152);
            boot = Piece(feet,"Planted foot",0,0,96,152);
            coat = Layer("Coat and blade",gait.Layer(equipment,6,1));
            jaw = Piece(head,"Chin",0,44,192,108);
            brow = Piece(head,"Brow",0,0,192,44);

            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1),
                Vector2.one * .5f, head.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            for (int i = 0; i < ash.Length; i++)
                ash[i] = Layer("Ash", pixel);
        }

        SpriteRenderer Layer(string name, Sprite sprite)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(pose.transform, false);
            layer.sortingLayerID = body.sortingLayerID;
            layer.sortingOrder = order++;
            layer.sprite = sprite;
            layer.sharedMaterial = body.sharedMaterial;
            return layer;
        }

        SpriteRenderer Piece(Sprite source,string name,int x,int top,int w,int h)
        {
            var rect=source.rect;
            var s=Sprite.Create(source.texture,rect,source.pivot/rect.size,
                source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            int y=(int)rect.height-top-h;
            s.OverrideGeometry(new Vector2[]{new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)},
                new ushort[]{0,1,2,0,2,3});
            clips[order] = s;
            return Layer(name, s);
        }

        static float Ease(float age, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a,b,age));

        void Place(SpriteRenderer part, float x, float down, Color tint)
        {
            part.transform.localPosition = new Vector2(Mathf.Round(x), -Mathf.Round(down)) * unit;
            part.color = tint;
        }

        public void Draw(float age)
        {
            float fade = Ease(age, .96f, 1.87f);
            Color tint = Color.Lerp(Color.white, new Color(.84f,.71f,.74f), Ease(age, .04f, .34f));
            tint = Color.Lerp(tint, new Color(.31f,.15f,.22f,0), fade);
            body.color = Color.clear;
            // A short recoil, then the knee gives way. Let the head follow a
            // beat later. All translations land on the original sprite grid.
            float buckle = Ease(age, .11f, .43f);
            float recoil = 3 * (Ease(age, 0, .08f) - Ease(age, .08f, .24f));
            float contact = Ease(age, .35f, .43f) - Ease(age, .43f, .53f);
            float bow = Ease(age, .29f, .7f);
            float x = -2 * buckle - recoil * wind;
            float y = 20 * buckle + 3 * contact - recoil;
            Place(heel, 8 * buckle, -5 * buckle, tint);
            Place(coat, x, y, tint);
            Place(boot, -5 * buckle, 2 * buckle, tint);
            Place(jaw, x - 3 * bow, y + 9 * bow, tint);
            Place(brow, x - 3 * bow, y + 9 * bow + 4 * Ease(age,.15f,.23f), tint);
            Drift(age);
        }

        void Drift(float age)
        {
            for (int i = 0; i < ash.Length; i++)
            {
                bool dust = i < 6;
                float start = dust ? .41f : .71f + (i * 17 % 31) * .032f;
                float t = (age - start) / (dust ? .37f : .94f + i % 5 * .07f);
                var fleck = ash[i];
                fleck.enabled = t > 0 && t < 1;
                if (!fleck.enabled) continue;
                float side = i % 2 == 0 ? -1 : 1;
                // Open out on both sides so the ash can still be read against
                // the red runner and the shaft of the king's spear.
                float x = dust ? side * (14 + t * (14 + i * 4)) :
                    side * (4 + i * 19 % 21 + t * (22 + i % 5 * 13)) +
                    wind * (t*t * 14 + Mathf.Sin(t*6 + i) * 8);
                float height = dust ? 3 + Mathf.Sin(t * Mathf.PI) * (5 + i) :
                    6 + i * 23 % 78 + t * (43 + i % 5 * 12);
                Color tint = dust ? new Color(.68f,.51f,.44f) : i % 4 < 2
                    ? new Color(1,.86f,.59f) : red ? new Color(1,.42f,.28f) : new Color(.52f,.8f,.79f);
                tint.a = Mathf.Sin(Mathf.PI * t) * (dust ? .54f : .98f);
                int size = dust ? 1 + i % 3 : 2 + i % 3;
                fleck.transform.localScale = new Vector3(size, dust ? 1 : size+1, 1);
                Place(fleck, x, -height, tint);
            }
        }

        public void Dispose()
        {
            if (body) body.color = Color.white;
            if (pose) Object.Destroy(pose.gameObject);
            if (pixel) Object.Destroy(pixel);
            foreach (var clip in clips) if (clip) Object.Destroy(clip);
        }
    }
}
