using UnityEngine;

namespace DongHwa.Tutorial
{
    // 원화 192×160에서 문짝만 한 픽셀 단위로 움직인다.
    // 세로 4~149, 가로 11~95와 96~180. 외곽의 문설주와 문턱은 고정한다.
    sealed class StoneGate : System.IDisposable
    {
        public const int MaxGap = 18;
        const int Centre = 96, PanelWidth = 85, Sill = 4, Height = 146;
        static readonly Color Glimmer = new(.3f, .72f, .95f), Floor = new(.1f, .18f, .22f);
        readonly SpriteRenderer gate, left, right, inside;
        readonly Sprite[] positions = new Sprite[MaxGap + 1];
        public int Opening { get; private set; }

        public StoneGate(SpriteRenderer gate, Sprite interior)
        {
            this.gate = gate;
            inside = Layer("Light through the crack", 0, Slice(interior, Centre, MaxGap));
            inside.color = Glimmer;
            inside.sortingOrder = gate.sortingOrder + 1;
            // 왼쪽 문짝은 발이 문턱을 넘을 때부터만 앞에 그린다.
            left = Layer("Fixed leaf", -PanelWidth, Slice(gate.sprite, Centre - PanelWidth, PanelWidth));
            left.enabled = false;
            for (int i = 0; i <= MaxGap; i++)
                positions[i] = Slice(gate.sprite, Centre, PanelWidth - i);
            right = Layer("Heavy leaf", 0, positions[0]);
            right.sortingOrder = gate.sortingOrder + 2;
        }

        static Sprite Slice(Sprite source, int x, int width)
        {
            var rect = new Rect(source.rect.x + x, source.rect.y + Sill, width, Height);
            return Sprite.Create(source.texture, rect, Vector2.zero, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        SpriteRenderer Layer(string name, int x, Sprite sprite)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(gate.transform, false);
            renderer.transform.localPosition = new Vector2(x, Sill) / sprite.pixelsPerUnit;
            renderer.sprite = sprite;
            renderer.sharedMaterial = gate.sharedMaterial;
            renderer.sortingLayerID = gate.sortingLayerID;
            renderer.color = gate.color;
            return renderer;
        }

        public void Slide(int pixels)
        {
            Opening = Mathf.Clamp(pixels, 0, MaxGap);
            right.sprite = positions[Opening];
            right.transform.localPosition = new Vector2(Opening, Sill) / right.sprite.pixelsPerUnit;
        }

        public void CrossThreshold(int heroOrder)
        {
            left.enabled = true;
            left.sortingOrder = right.sortingOrder = heroOrder + 3;
        }

        public void EnterShadow(float progress) => inside.color = Color.Lerp(Glimmer, Floor, progress);

        public void Dispose()
        {
            if (inside) Object.Destroy(inside.sprite);
            if (left) Object.Destroy(left.sprite);
            foreach (var sprite in positions) Object.Destroy(sprite);
        }
    }
}
