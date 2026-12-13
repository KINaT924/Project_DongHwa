using UnityEngine;

namespace DongHwa.Zone
{
    // Run의 Body와 같은 발밑 피벗을 쓴다. 필요한 칸만 잘라 두고 씬 종료 때 해제한다.
    sealed class DaggerView
    {
        const int Cell = 160, Columns = 10, Rows = 11;
        const float Ppu = 55.466667f;
        readonly Texture2D[] sheets;
        readonly Sprite[,] cache = new Sprite[8, Columns * Rows];
        readonly SpriteRenderer body;
        readonly SpriteRenderer[] echoes = new SpriteRenderer[3];
        readonly SpriteRenderer[] sparks = new SpriteRenderer[ZoneRules.MaxAlive];
        readonly float[] sparkStart = new float[ZoneRules.MaxAlive];
        readonly int[] sparkType = new int[ZoneRules.MaxAlive];
        readonly Camera camera;
        readonly GameObject effects = new GameObject("DaggerFX");
        Vector3 shake;
        float kickUntil, echoAt;
        int kickSize;

        public DaggerView(SpriteRenderer body, Texture2D[] sheets)
        {
            this.body = body;
            this.sheets = sheets;
            camera = Camera.main;
            for (int i = 0; i < echoes.Length; i++) echoes[i] = Layer("Afterimage");
            for (int i = 0; i < sparks.Length; i++) sparks[i] = Layer("Impact");
        }

        SpriteRenderer Layer(string name)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(effects.transform, false);
            layer.sortingLayerID = body.sortingLayerID;
            layer.enabled = false;
            return layer;
        }

        Sprite Get(int direction, int frame)
        {
            if (cache[direction, frame]) return cache[direction, frame];
            var rect = new Rect(frame % Columns * Cell, (Rows - 1 - frame / Columns) * Cell, Cell, Cell);
            float pivot = frame >= 104 ? 0.5f : 46f / Cell;
            return cache[direction, frame] = Sprite.Create(sheets[direction], rect,
                new Vector2(0.5f, pivot), Ppu, 0, SpriteMeshType.FullRect);
        }

        public void Impact(int step, Vector2 point)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i].enabled) continue;
                sparks[i].enabled = true;
                sparkType[i] = step - 1;
                sparkStart[i] = Time.time;
                sparks[i].transform.position = point + Vector2.up * 0.6f;
                sparks[i].transform.localScale = body.transform.localScale;
                break;
            }
            kickSize = step == DaggerCombo.Count ? 3 : 1;
            kickUntil = Time.time + 0.075f;
        }

        public void Draw(int direction, int frame, bool trail)
        {
            if (frame >= 0) body.sprite = Get(direction, frame);
            if (!trail) ClearTrail();
            else if (Time.time >= echoAt)
            {
                echoAt = Time.time + 0.025f;
                for (int i = echoes.Length - 1; i >= 0; i--)
                {
                    var layer = echoes[i];
                    var from = i == 0 ? body : echoes[i - 1];
                    layer.enabled = from.enabled;
                    layer.sprite = from.sprite;
                    layer.transform.position = from.transform.position;
                    layer.transform.localScale = body.transform.localScale;
                    layer.color = new Color(0.55f, 0.95f, 1f, 0.36f - i * 0.11f);
                    layer.sortingOrder = body.sortingOrder - 1 - i;
                }
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                if (!sparks[i].enabled) continue;
                int age = (int)((Time.time - sparkStart[i]) * 30);
                if (age >= 6) sparks[i].enabled = false;
                else
                {
                    sparks[i].sprite = Get(sparkType[i], 104 + age);
                    sparks[i].sortingOrder = body.sortingOrder + 1;
                }
            }
            Shake(Time.time < kickUntil ? new Vector3((Time.frameCount % 2 == 0 ? 1 : -1) * kickSize / 32f, 0) : Vector3.zero);
        }

        void Shake(Vector3 delta)
        {
            if (camera && shake != delta) camera.transform.position += delta - shake;
            shake = delta;
        }

        void ClearTrail()
        {
            foreach (var layer in echoes) if (layer) layer.enabled = false;
            echoAt = 0;
        }

        public void Reset()
        {
            ClearTrail();
            foreach (var spark in sparks) if (spark) spark.enabled = false;
            kickUntil = 0;
            Shake(Vector3.zero);
        }

        public void Dispose()
        {
            Object.Destroy(effects);
            foreach (var sprite in cache) if (sprite) Object.Destroy(sprite);
        }
    }
}
