using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // A scrim behind the lifted card. All positions are relative to the
    // canvas centre, including in a camera-backed or letterboxed canvas.
    sealed class CardGlimmer : MaskableGraphic
    {
        Vector2 centre, half;
        float age;
        static readonly Color32 Ink = new(9, 6, 15, 255);
        static readonly Color32 Amber = new(233, 158, 71, 255);
        static readonly Color32 Light = new(255, 232, 175, 255);

        internal static CardGlimmer Create(Image fade)
        {
            var ui = new GameObject("First story", typeof(RectTransform), typeof(CanvasRenderer))
                .AddComponent<CardGlimmer>();
            ui.useLegacyMeshGeneration = false;
            ui.raycastTarget = false;
            var rect = ui.rectTransform;
            rect.SetParent(fade.transform.parent, false);
            rect.SetSiblingIndex(fade.transform.GetSiblingIndex());
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return ui;
        }

        internal void Draw(float t, Vector2 position, Vector2 extent)
        {
            age = t;
            centre = position;
            half = extent;
            SetVerticesDirty();
        }

        static Color Tint(Color tone, float a)
        {
            tone.a = a;
            return tone;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var room = rectTransform.rect;
            float dim = Mathf.SmoothStep(0, 1, age / .38f);
            var shadow = Tint(Ink, .96f * dim);
            mesh.AddVert(centre, Tint(Ink, .58f * dim), Vector2.zero);
            mesh.AddVert(room.min, shadow, Vector2.zero);
            mesh.AddVert(new Vector2(room.xMin, room.yMax), shadow, Vector2.zero);
            mesh.AddVert(room.max, shadow, Vector2.zero);
            mesh.AddVert(new Vector2(room.xMax, room.yMin), shadow, Vector2.zero);
            for (int i = 0; i < 4; i++) mesh.AddTriangle(0, 1 + i, 1 + (i+1)%4);

            float pulse = Mathf.SmoothStep(0, 1, (age - .15f) / .28f) *
                Mathf.SmoothStep(1, 0, (age - .54f) / .22f);
            if (pulse <= 0) return;
            float travel = Mathf.SmoothStep(-.86f, .86f, (age - .15f) / .62f);
            for (int side = -1; side <= 1; side += 2)
            {
                var outward = Vector2.right * side;
                var edge = centre + outward * half.x;
                // A hairline catching candlelight. Never wash over the image.
                var at = edge + Vector2.up * (travel * half.y);
                Spark(mesh, at, 15, 62, Tint(Amber, .56f * pulse));
                Spark(mesh, at, 2, 64, Tint(Light, pulse));
                Spark(mesh, at, 28, 2, Tint(Light, pulse));
                Spark(mesh, at, 6, 9, Tint(Light, pulse));

                // Echo the small gilded diamonds on the back of each card.
                var mark = edge + outward * 18;
                float span = 44 + 56 * pulse;
                Spark(mesh, mark, 6, 9, Tint(Light, pulse));
                Spark(mesh, mark + outward * (span * .5f + 10), span * .5f, 1.5f, Tint(Amber, pulse));
                Spark(mesh, mark + outward * (span + 16), 3, 5, Tint(Light, pulse));
            }
        }

        static void Spark(VertexHelper mesh, Vector2 at, float x, float y, Color bright)
        {
            int i = mesh.currentVertCount;
            Color edge = Tint(bright, 0);
            mesh.AddVert(at, bright, Vector2.zero);
            mesh.AddVert(at - Vector2.right*x, edge, Vector2.zero);
            mesh.AddVert(at + Vector2.up*y, edge, Vector2.zero);
            mesh.AddVert(at + Vector2.right*x, edge, Vector2.zero);
            mesh.AddVert(at - Vector2.up*y, edge, Vector2.zero);
            for (int j=0;j<4;j++) mesh.AddTriangle(i,i+1+j,i+1+(j+1)%4);
        }
    }
}
