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
        readonly SpriteRenderer[] boughs;
        readonly Vector3[] roots, scales;
        readonly Vector3 lightOffset;
        readonly float lightPower, referenceHeight;
        SpriteRenderer falling;
        Vector2 release;
        float time, nextY;
        int count;

        public TrailEffects(Transform parent, Light2D lamp, SpriteRenderer[] trees, Vector2 start, Vector3 rest)
        {
            root = parent;
            moon = lamp;
            lightOffset = lamp.transform.position - rest;
            lightPower = lamp.intensity;
            referenceHeight = rest.y;
            pixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f,
                32, 0, SpriteMeshType.FullRect);
            nextY = start.y + 1.28f;
            boughs = trees;
            roots = new Vector3[trees.Length];
            scales = new Vector3[trees.Length];
            for (int i = 0; i < trees.Length; i++)
            {
                if (!trees[i]) continue;
                roots[i] = trees[i].transform.position;
                scales[i] = trees[i].transform.localScale;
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
            float lift=feet.y-referenceHeight;
            for(int i=0;i<boughs.Length;i++)
            {
                var tree=boughs[i];
                if (!tree) continue;
                float wind=.009f*Mathf.Sin(Time.time*.74f+i);
                tree.transform.localScale=scales[i] + Vector3.right * (scales[i].x * wind / 1.14f);
                tree.transform.position=roots[i]-Vector3.up*(lift*(.12f-.011f*i));
            }
            moon.transform.position = (Vector3)feet + lightOffset;
            moon.intensity = lightPower * daylight;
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
            Object.Destroy(pixel);
        }
    }
}
