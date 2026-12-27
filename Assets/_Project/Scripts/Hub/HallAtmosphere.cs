using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DongHwa.Hub
{
    // DealerHall's wick and glove positions are measured in source pixels, from
    // the upper left. Everything follows the world camera during the pull-back.
    sealed class HallAtmosphere : System.IDisposable
    {
        readonly SpriteRenderer room, hand, felt;
        readonly SpriteRenderer[] flames = new SpriteRenderer[14], glints = new SpriteRenderer[4];
        readonly Light2D[] lights = new Light2D[4];
        readonly Sprite flame, pixel, glove, rail;
        readonly Texture2D fire;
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

        Light2D Candlelight(int x, int y)
        {
            var light = new GameObject("Candlelight").AddComponent<Light2D>();
            light.transform.SetParent(room.transform, false);
            light.transform.localPosition = At(x, y);
            light.lightType = Light2D.LightType.Point;
            light.shadowsEnabled = false;
            light.pointLightInnerRadius = .25f;
            light.pointLightOuterRadius = 2.1f;
            light.color = new Color(1, .53f, .17f);
            return light;
        }

        public HallAtmosphere(SpriteRenderer backdrop)
        {
            room = backdrop;
            float ppu = room.sprite.pixelsPerUnit;
            fire = new Texture2D(7, 21, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < fire.height; y++)
            for (int x = 0; x < fire.width; x++)
            {
                int d = Mathf.Abs(x - 3);
                int width = y < 3 ? 1 : y < 8 ? 3 : y < 13 ? 2 : y < 17 ? 1 : 0;
                fire.SetPixel(x, y, d > width ? new Color32(0, 0, 0, 0) :
                    d == width ? new Color32(255, 125, 24, 196) :
                    y < 10 && d < 2 ? new Color32(255, 255, 220, 255) : new Color32(255, 209, 69, 255));
            }
            fire.Apply(false, true);
            flame = Sprite.Create(fire, new Rect(0, 0, 7, 21), new Vector2(.5f, 0), ppu, 0, SpriteMeshType.FullRect);
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, ppu, 0, SpriteMeshType.FullRect);
            Vector2Int[] wicks =
            {
                new(304, 230), new(322, 223), new(344, 200), new(375, 222),
                new(121, 396), new(150, 364), new(172, 412)
            };
            for (int side = 0; side < 2; side++)
            {
                int X(int x) => side == 0 ? x : (int)room.sprite.rect.width - x;
                for (int i = 0; i < wicks.Length; i++)
                {
                    var f = Layer("Flame", flame, 1);
                    f.transform.localPosition = At(X(wicks[i].x), wicks[i].y);
                    flames[side * wicks.Length + i] = f;
                }
                lights[side * 2] = Candlelight(X(340), 212);
                lights[side * 2 + 1] = Candlelight(X(148), 391);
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
                float seed = i * 3.71f + .77f;
                float gust = Mathf.PerlinNoise(seed, seconds * 2.4f);
                float flutter = Mathf.PerlinNoise(seed + 11, seconds * 8.5f);
                lights[i].intensity = .12f + gust * .45f + flutter * .22f;
            }
            int frame = Mathf.FloorToInt(seconds * 15);
            if (frame == flameFrame) return;
            flameFrame = frame;
            for (int i = 0; i < flames.Length; i++)
            {
                float t = frame / 15f + i * .19f;
                float height = Mathf.PerlinNoise(i * 4.4f + .41f, t * 6.7f);
                float bend = Mathf.PerlinNoise(i * 5.3f, t * 4.6f) - .5f;
                var f = flames[i];
                f.transform.localRotation = Quaternion.Euler(0, 0, bend * 32);
                f.transform.localScale = new Vector3(1, .7f + height * .84f, 1);
                f.color = new Color(1, 1, 1, .5f + height * .42f);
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
            Object.Destroy(fire);
            Object.Destroy(flame);
            Object.Destroy(pixel);
            Object.Destroy(glove);
            Object.Destroy(rail);
        }
    }
}
