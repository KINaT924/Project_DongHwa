using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // The dealer speaks from above the felt and the girl answers from below.
    // Both silhouettes and the six cards stay clear of the balloons.
    sealed class SpeechBalloon : MaskableGraphic
    {
        CanvasGroup group;
        Text line;
        Vector2 rest;
        bool heroine;

        internal static SpeechBalloon Create(Image fade)
        {
            var box = new GameObject("Speech", typeof(RectTransform), typeof(CanvasRenderer), typeof(CanvasGroup)).AddComponent<SpeechBalloon>();
            box.useLegacyMeshGeneration = false;
            box.rectTransform.SetParent(fade.transform.parent, false);
            box.rectTransform.SetSiblingIndex(fade.transform.GetSiblingIndex());
            box.group = box.GetComponent<CanvasGroup>();
            box.group.blocksRaycasts = false;
            box.raycastTarget = false;
            var text = new GameObject("Line", typeof(RectTransform)).AddComponent<Text>();
            text.rectTransform.SetParent(box.rectTransform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.raycastTarget = false;
            text.font = KoreanFont.Display;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color32(255, 240, 212, 255);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            box.line = text;
            box.Hide();
            return box;
        }

        internal void Hide() => gameObject.SetActive(false);

        internal void Say(bool girl, string words, bool close = false)
        {
            gameObject.SetActive(true);
            heroine = girl;
            line.fontSize = 25;
            line.text = words;
            if (line.preferredWidth > 440) line.fontSize = Mathf.FloorToInt(25 * 440 / line.preferredWidth);
            float w = Mathf.Max(208, Mathf.Ceil(line.preferredWidth / 2) * 2 + 58);
            float h = words.Contains('\n') ? 104 : 70;
            rectTransform.sizeDelta = new Vector2(w, h);
            rest = girl
                ? new Vector2((close ? -97 : -73) - w / 2, close ? 88 : -105)
                : new Vector2(87 + w / 2, 231 + h / 2);
            SetVerticesDirty();
            Reveal(0);
        }

        internal void Reveal(float amount)
        {
            group.alpha = Mathf.Clamp01(amount);
            rectTransform.anchoredPosition = rest + Vector2.down * Mathf.Round(6 * (1 - group.alpha));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color32 edge = heroine ? new Color32(122, 184, 184, 255) : new Color32(213, 160, 83, 255);
            Color32 ink = heroine ? new Color32(11, 26, 35, 255) : new Color32(28, 18, 29, 255);
            Layer(mesh, 3, -3, new Color32(3, 4, 11, 210));
            Layer(mesh, 0, 0, edge);
            Layer(mesh, -2, 0, ink);
            var mark = Vector2.right * rectTransform.sizeDelta.x * (heroine ? -.5f : .5f);
            Diamond(mesh, mark, 8, edge);
            Diamond(mesh, mark, 4, ink);
            Diamond(mesh, mark + Vector2.up * 14, 2, edge);
            Diamond(mesh, mark + Vector2.down * 14, 2, edge);
        }

        void Layer(VertexHelper mesh, float grow, float dy, Color32 tint)
        {
            Vector2 half = rectTransform.sizeDelta / 2;
            float x = half.x + grow, y = half.y + grow, cut = 9 + grow * .5f;
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector2(-x + cut, y + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x - cut, y + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x, y - cut + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x, -y + cut + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(x - cut, -y + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(-x + cut, -y + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(-x, -y + cut + dy), tint, Vector2.zero);
            mesh.AddVert(new Vector2(-x, y - cut + dy), tint, Vector2.zero);
            for (int i = 1; i < 7; i++) mesh.AddTriangle(v, v + i, v + i + 1);

            // Overlap the body of this layer, so the tail has no seam at the rim.
            if (heroine)
            {
                mesh.AddVert(new Vector2(x - 8, dy + 21 + grow), tint, Vector2.zero);
                mesh.AddVert(new Vector2(x + 40 + grow * 2, dy + 36 + grow), tint, Vector2.zero);
                mesh.AddVert(new Vector2(x - 8, dy - 6 - grow), tint, Vector2.zero);
            }
            else
            {
                mesh.AddVert(new Vector2(-x + 21, dy - y + 8), tint, Vector2.zero);
                mesh.AddVert(new Vector2(-x + 55 + grow * 2, dy - y + 8), tint, Vector2.zero);
                mesh.AddVert(new Vector2(-x - 37 - grow * 2, dy - y - 27 - grow), tint, Vector2.zero);
            }
            mesh.AddTriangle(v + 8, v + 9, v + 10);
        }

        static void Diamond(VertexHelper mesh, Vector2 center, float r, Color32 tint)
        {
            int v = mesh.currentVertCount;
            mesh.AddVert(center + Vector2.up * r, tint, Vector2.zero);
            mesh.AddVert(center + Vector2.right * r, tint, Vector2.zero);
            mesh.AddVert(center + Vector2.down * r, tint, Vector2.zero);
            mesh.AddVert(center + Vector2.left * r, tint, Vector2.zero);
            mesh.AddTriangle(v, v + 1, v + 2);
            mesh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
