using UnityEngine;
using UnityEngine.UI;
using Beat = DongHwa.Zone.StoryCurtain.Beat;

namespace DongHwa.Zone
{
    // Simple geometry in the same 1280 x 720 coordinate system as the dealer's
    // table. The middle of the room stays clear while the outer edges move.
    sealed class StoryBorder : MaskableGraphic
    {
        static readonly Color Ink = new Color32(12, 8, 18, 255);
        static readonly Color Brass = new Color32(225, 170, 92, 255);
        static readonly Color Ember = new Color32(210, 87, 69, 255);
        Beat beat;
        float age, opacity, anchor;
        Vector2 entry;
        bool king;

        internal void Pose(Beat scene, float time, float strength, float titleY, Vector2 from, bool crowned)
        {
            useLegacyMeshGeneration = false;
            beat = scene;
            age = time;
            opacity = strength;
            anchor = titleY;
            entry = from;
            king = crowned;
            SetVerticesDirty();
        }

        static Color Tint(Color c, float a)
        {
            c.a = a;
            return c;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (opacity <= 0) return;
            bool crossing = beat == Beat.Door;
            bool opening = beat == Beat.Book;
            bool victory = beat == Beat.Win;
            Vignette(mesh, opacity * (crossing ? king ? .73f : .51f : opening ? .54f : .84f));

            if (crossing)
            {
                Passage(mesh);
                if (!king) return;
            }
            else
            {
                Band(mesh, opening);
            }

            if (opening || crossing)
            {
                var center = Vector2.up * (crossing ? 303 : anchor - 26);
                float span = (crossing ? 108 : 90) * (.63f + .37f * opacity);
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 outward=Vector2.right*side;
                    var start=center+outward*(crossing?31:20);
                    var tip=center+outward*span;
                    Triangle(mesh,start+Vector2.up,tip,start-Vector2.up,Tint(Brass,.88f*opacity));
                    Gem(mesh,center+outward*(span*.68f),4,Tint(Brass,opacity));
                    Gem(mesh,tip+outward*5,2,Tint(Brass,.75f*opacity));
                }
                if(crossing)Crown(mesh,center);
                else Gem(mesh,center,6,Tint(Brass,opacity));
                return;
            }
            Color accent = victory ? Brass : Ember;
            // A few fading flecks keep the still result from freezing in place.
            for (int i = 0; i < 14; i++)
            {
                float t = Mathf.Repeat(age * .32f + i * .37f, 1);
                float x = (i % 2 == 0 ? -1 : 1) * (182 + i * 137 % 246);
                float drift = (victory ? 1 : -1) * (t - .5f) * 132;
                var at = new Vector2(x + 10 * Mathf.Sin(i + t * 3), anchor + drift);
                Gem(mesh, at, 1 + i % 3, Tint(accent, .58f * opacity * Mathf.Sin(t * Mathf.PI)));
            }
        }

        static void Vignette(VertexHelper mesh, float strength)
        {
            const int segments = 48;
            Vector2 half = new(640, 360);
            for (int i = 0; i < segments; i++)
            {
                float a = 2 * Mathf.PI * i / segments;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var inner = Vector2.Scale(half, d * .64f);
                var outer = Vector2.Scale(half, d / Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)));
                float falloff = strength * (.65f + .35f * Mathf.Abs(Mathf.Sin(2 * a)));
                for (int j = 0; j < 4; j++)
                {
                    float u = j / 3f;
                    mesh.AddVert(Vector2.Lerp(inner, outer, u), Tint(Ink, falloff * u * u), Vector2.zero);
                    if (j == 0) continue;
                    int v = i * 4 + j, w = (i + 1) % segments * 4 + j;
                    mesh.AddTriangle(v - 1, w - 1, w);
                    mesh.AddTriangle(w, v, v - 1);
                }
            }
        }

        void Passage(VertexHelper mesh)
        {
            var along = -entry;
            var lateral = new Vector2(-entry.y, entry.x);
            float depth = entry.x == 0 ? 360 : 640;
            float spread = entry.x == 0 ? 640 : 360;
            float travel = Mathf.Clamp01(age / .32f);
            for (int side = -1; side <= 1; side += 2)
            {
                var inward = lateral * side;
                Vector2 corner = entry * depth - inward * spread;
                for (int i = 0; i < 3; i++)
                {
                    var basePoint = corner + inward * (8 + i * 62) + along * (travel * 54);
                    var tip = basePoint + along * ((231 - 57 * i) * (1 - travel * .52f)) + inward * 26;
                    var thorn = Vector2.Lerp(basePoint, tip, .36f);
                    var edge = Tint(king ? Brass : Ember, opacity * (king ? .8f : .42f));
                    Triangle(mesh, basePoint, basePoint + inward * 15, tip, Tint(Ink, .84f * opacity));
                    Triangle(mesh, thorn, thorn + inward * 23 + along * 25, thorn + along * 20, Tint(Ink, .86f * opacity));
                    Triangle(mesh, basePoint, basePoint + inward * 2, tip, edge);
                }
            }
        }

        void Band(VertexHelper mesh, bool shortTitle)
        {
            // Feather both ends and both edges of the ink behind the lettering.
            int first = mesh.currentVertCount;
            for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
            {
                bool outsideX = i == 0 || i == 3, outsideY = j == 0 || j == 3;
                float x = outsideX ? (shortTitle ? 245 : 618) : (shortTitle ? 109 : 310);
                float y = outsideY ? (shortTitle ? 63 : 115) : (shortTitle ? 25 : 58);
                var p = new Vector2(i < 2 ? -x : x, anchor + (j < 2 ? -y : y));
                mesh.AddVert(p, Tint(Ink, outsideX || outsideY ? 0 : .85f * opacity), Vector2.zero);
                if (i == 0 || j == 0) continue;
                int v = first + i * 4 + j;
                mesh.AddTriangle(v - 5, v - 4, v);
                mesh.AddTriangle(v, v - 1, v - 5);
            }
        }

        void Crown(VertexHelper mesh, Vector2 center)
        {
            var gold = Tint(Brass, opacity);
            for (int i = -1; i <= 1; i++)
            {
                var p = center + new Vector2(i * 11, -4);
                var point = center + new Vector2(i * 19, i == 0 ? 15 : 9);
                Triangle(mesh, p - Vector2.right * 6, point, p + Vector2.right * 6, gold);
                Gem(mesh, point, 2, gold);
            }
            var left = center + new Vector2(-17, -6);
            var right = center + new Vector2(17, -6);
            Triangle(mesh, left, right, right + Vector2.down * 3, gold);
            Triangle(mesh, right + Vector2.down * 3, left + Vector2.down * 3, left, gold);
            Gem(mesh, center + Vector2.up, 3, Tint(Ember, opacity));
        }

        static void Gem(VertexHelper mesh, Vector2 p, float r, Color tint)
        {
            Vector2 x = Vector2.right * r, y = Vector2.up * r;
            Triangle(mesh, p - x, p + y, p + x, tint);
            Triangle(mesh, p - x, p + x, p - y, tint);
        }

        static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int v = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
        }
    }
}
