using UnityEngine;
using UnityEngine.Rendering;

namespace DongHwa.Zone
{
    // The three front-facing Pixel152 idles have the same joints. Cut only
    // the current costume, keeping its weapon, trim, scarf and hood intact.
    sealed class DefeatView : System.IDisposable
    {
        readonly SpriteRenderer body;
        readonly Sprite source;
        readonly SortingGroup pose;
        readonly SpriteRenderer heel, coat, boot, knee, sleeve, jaw, brow;
        readonly SpriteRenderer[] ash = new SpriteRenderer[36];
        readonly Sprite[] clips = new Sprite[7];
        readonly Sprite pixel;
        readonly float unit, wind;
        readonly bool red;
        int order;

        public DefeatView(SpriteRenderer body, Vector2 facing)
        {
            this.body = body;
            wind = facing.x < 0 ? -1 : 1;
            source = body.sprite;
            // ZoneRun turns towards the reader before the final pose.
            if (!source || source.rect.size != new Vector2(152,152)) return;
            unit = 1 / source.pixelsPerUnit;
            red = source.name.StartsWith("RedHood");
            pose = new GameObject("Last breath").AddComponent<SortingGroup>();
            pose.transform.SetParent(body.transform, false);
            pose.sortingLayerID = body.sortingLayerID;
            // Even a wolf standing on the landing point must not cover the fall.
            pose.sortingOrder = 1000;

            // Pixel coordinates from the top left of the idle cell. The boot
            // behind the skirt folds under it. The planted boot stays in front.
            heel = Piece("Trailing heel", new(76,114), new(92,114), new(92,136), new(76,136));
            coat = Piece("Coat and blade", new(92,114), new(0,114), new(0,55),
                new(152,55), new(152,128), new(92,128));
            boot = Piece("Planted foot", new(55,114), new(76,114), new(76,136), new(55,136));
            knee = Piece("Fold", new(54,104), new(57,98), new(64,96), new(71,98),
                new(74,104), new(74,114), new(54,114));
            sleeve = red
                ? Piece("Wrist", new(50,69), new(70,69), new(74,83), new(65,86), new(50,83))
                : Piece("Wrist", new(55,73), new(65,73), new(64,94), new(55,94));
            jaw = Piece("Chin", new(0,44), new(152,44), new(152,55), new(0,55));
            // The authored lash line at row 43 meets the cheek as the eyes close.
            brow = Piece("Brow", new(0,0), new(152,0), new(152,44), new(0,44));

            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,1,1),
                Vector2.one * .5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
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

        SpriteRenderer Piece(string name, params Vector2[] points)
        {
            // Only UVs and vertices change. The source sheets stay on the GPU.
            var s = Sprite.Create(source.texture, source.rect, source.pivot / 152,
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            var indices = new ushort[(points.Length - 2) * 3];
            for (int i = 0; i < points.Length; i++)
            {
                points[i].y = 152 - points[i].y;
                if (i < 2) continue;
                indices[(i-2)*3+1] = (ushort)(i-1);
                indices[(i-2)*3+2] = (ushort)i;
            }
            s.OverrideGeometry(points, indices);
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
            if (!pose)
            {
                body.color = tint;
                return;
            }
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
            Place(knee, -5 * buckle, 2 * buckle, tint);
            Place(sleeve, x, y, tint);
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
