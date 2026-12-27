using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DongHwa.Hub
{
    // DealerHall's wick and glove positions are measured in source pixels, from
    // the upper left. Everything follows the world camera during the pull-back.
    [System.Serializable]
    sealed class HallAtmosphere : System.IDisposable
    {
        [SerializeField] SpriteRenderer[] flames = new SpriteRenderer[14];
        [SerializeField] Light2D[] lights = new Light2D[4];
        SpriteRenderer room, hand, felt;
        readonly SpriteRenderer[] glints = new SpriteRenderer[4];
        readonly float[] brightness = new float[4];
        readonly Color[] tints = new Color[14];
        readonly Vector3[] size = new Vector3[14];
        readonly Quaternion[] rotation = new Quaternion[14];
        Sprite pixel, glove, rail;
        int flameFrame = -1;

        Vector3 At(float x, float y)
        {
            var s = room.sprite;
            return (new Vector2(x, s.rect.height - y) - s.pivot) / s.pixelsPerUnit;
        }

        SpriteRenderer Layer(string name, Sprite sprite, int order)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.transform.SetParent(room.transform, false);
            part.sortingOrder = room.sortingOrder + order;
            part.sprite = sprite;
            return part;
        }


        public void Bind(SpriteRenderer backdrop)
        {
            room = backdrop;
            float ppu = room.sprite.pixelsPerUnit;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            for (int i = 0; i < lights.Length; i++)
                if (lights[i]) brightness[i] = lights[i].intensity;
            for (int i = 0; i < flames.Length; i++)
            {
                if (!flames[i]) continue;
                size[i] = flames[i].transform.localScale;
                rotation[i] = flames[i].transform.localRotation;
                tints[i] = flames[i].color;
            }
            // Lift the painted glove itself. Only during the lift, cover the
            // fingertips with a sliver of the same rail and felt to their right.
            var s = room.sprite;
            Sprite Cut(int x, int bottom, int w, int h) => Sprite.Create(s.texture,
                new Rect(s.rect.x + x, s.rect.yMax - bottom, w, h), Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            rail = Cut(800, 357, 48, 27);
            felt = Layer("Felt", rail, 1);
            felt.transform.localPosition = At(769, 343.5f);
            glove = Cut(745, 357, 48, 42);
            glove.OverrideGeometry(new Vector2[]
            {
                new(0,29), new(10,41), new(25,41), new(36,32), new(48,20),
                new(48,8), new(42,3), new(31,1), new(14,3), new(8,8), new(0,24)
            }, new ushort[] { 0,1,2, 0,2,3, 0,3,4, 0,4,5, 0,5,6, 0,6,7, 0,7,8, 0,8,9, 0,9,10 });
            hand = Layer("Knocking hand", glove, 2);
            hand.sharedMaterial = felt.sharedMaterial = room.sharedMaterial;
            for (int i = 0; i < glints.Length; i++) glints[i] = Layer("Knock", pixel, 3);
            Rest();
        }

        public void Flicker(float seconds)
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (!lights[i]) continue;
                float seed = i * 3.71f + .77f;
                float gust = Mathf.PerlinNoise(seed, seconds * 2.4f);
                float flutter = Mathf.PerlinNoise(seed + 11, seconds * 8.5f);
                lights[i].intensity = brightness[i] * ((.12f + gust * .45f + flutter * .22f) / .46f);
            }
            int frame = Mathf.FloorToInt(seconds * 15);
            if (frame == flameFrame) return;
            flameFrame = frame;
            for (int i = 0; i < flames.Length; i++)
            {
                if (!flames[i]) continue;
                float t = frame / 15f + i * .19f;
                float height = Mathf.PerlinNoise(i * 4.4f + .41f, t * 6.7f);
                float bend = Mathf.PerlinNoise(i * 5.3f, t * 4.6f) - .5f;
                var f = flames[i];
                f.transform.localRotation = rotation[i] * Quaternion.Euler(0, 0, bend * 32);
                f.transform.localScale = Vector3.Scale(size[i], new Vector3(1, .7f + height * .84f, 1));
                f.color = tints[i] * new Color(1, 1, 1, .5f + height * .42f);
            }
        }

        public void Rest()
        {
            hand.enabled = felt.enabled = false;
            foreach (var mark in glints) mark.enabled = false;
        }

        // Second contact is 300 ms after the first in the two-knock cue.
        public float Knock(float t)
        {
            float since = t < .315f ? t - .015f : t - .315f;
            float lift = t < .315f ? Mathf.SmoothStep(0, 1, (t - .055f) / .14f) *
                Mathf.SmoothStep(1, 0, (t - .23f) / .085f) : 0;
            hand.enabled = felt.enabled = lift > .02f;
            hand.transform.localPosition = At(769, 336 - Mathf.Round(8 * lift));
            hand.transform.localRotation = Quaternion.Euler(0, 0, lift * 5);

            float pulse = Mathf.Clamp01(since / .23f);
            for (int i = 0; i < glints.Length; i++)
            {
                var g = glints[i];
                g.enabled = since >= 0 && pulse < 1;
                float side = i % 2 == 0 ? -1 : 1;
                float reach = (i < 2 ? 25 : 11) + pulse * 22;
                g.transform.localPosition = At(772 + side * reach, (i < 2 ? 356 : 360) + pulse * (i < 2 ? 2 : 13));
                g.transform.localScale = new Vector3((1 - pulse) * 9, 2, 1);
                g.transform.localRotation = Quaternion.Euler(0, 0, i < 2 ? 0 : -side * 34);
                g.color = new Color(1, .77f, .46f, (1 - pulse) * .84f);
            }
            return Mathf.Sin(pulse * Mathf.PI) * (1 - pulse);
        }

        public void Dispose()
        {
            Object.Destroy(pixel);
            Object.Destroy(glove);
            Object.Destroy(rail);
        }
    }
}
