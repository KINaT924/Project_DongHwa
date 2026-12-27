using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // The dark at the threshold and the first glimpse of the room share the same
    // soft aperture. The black image above it is reserved for actual loss of sight.
    sealed class VisionVeil : MaskableGraphic
    {
        const int Segments = 64, Rings = 8;
        Vector2 center, radius;
        float clear;

        internal static VisionVeil Create(Image fade)
        {
            var veil = new GameObject("Vision", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<VisionVeil>();
            veil.useLegacyMeshGeneration = false;
            var rect = veil.rectTransform;
            rect.SetParent(fade.transform.parent, false);
            rect.SetSiblingIndex(fade.transform.GetSiblingIndex());
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            veil.raycastTarget = false;
            veil.Hide();
            return veil;
        }

        internal void Hide() => gameObject.SetActive(false);

        internal void Open(float y, float width, float height, float inner)
        {
            center = new Vector2(0, y);
            radius = new Vector2(width, Mathf.Max(height, 1));
            clear = inner;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float outside = 3 * Mathf.Max(rectTransform.rect.width, rectTransform.rect.height);
            for (int i = 0; i < Segments; i++)
            {
                float a = i * (2 * Mathf.PI / Segments);
                float s = Mathf.Sin(a);
                // Slightly pointed corners when the eyelids are nearly shut.
                Vector2 axis = new(Mathf.Cos(a) * radius.x, s * radius.y * (.72f + .28f * Mathf.Abs(s)));
                for (int j = 0; j <= Rings + 1; j++)
                {
                    float k = j / (float)Rings;
                    var p = j <= Rings ? axis * Mathf.Lerp(clear, 1, k) : axis.normalized * outside;
                    mesh.AddVert(center + p, new Color(0, 0, 0, Mathf.SmoothStep(0, 1, k)), Vector2.zero);
                    if (j == 0) continue;
                    int u = i * (Rings + 2) + j, v = (i + 1) % Segments * (Rings + 2) + j;
                    mesh.AddTriangle(u - 1, v - 1, v);
                    mesh.AddTriangle(v, u, u - 1);
                }
            }
        }
    }
}
