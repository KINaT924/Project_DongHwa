using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Common
{
    // A partial camera viewport never draws its margins. Keep them opaque across
    // scene loads and window resizes without covering overlay text or taking input.
    public sealed class StoryViewport
    {
        readonly Canvas canvas;
        RectTransform first, second;
        RenderTexture lastTarget;
        Rect lastArea;
        bool overlay;
        float glyphScale;
        readonly System.Collections.Generic.List<Text> labels=new();

        public StoryViewport(Canvas canvas) => this.canvas = canvas;

        public static Rect Fit(int width, int height)
        {
            float ratio = Mathf.Max(1, width) / (float)Mathf.Max(1, height);
            const float aspect = 16f / 9;
            float w = Mathf.Min(1, aspect / ratio), h = Mathf.Min(1, ratio / aspect);
            return new Rect((1-w)*.5f, (1-h)*.5f, w, h);
        }

        public void Apply(Camera camera)
        {
            var target = camera.targetTexture;
            // Text built before CanvasScaler settles can keep the previous raster size
            // even with identical logical bounds. Rebuild once on a display change.
            if (canvas && (glyphScale != canvas.scaleFactor || lastTarget != target))
            {
                glyphScale=canvas.scaleFactor;
                canvas.GetComponentsInChildren(false,labels);
                foreach(var label in labels) label.SetAllDirty();
                labels.Clear();
            }
            Rect area = target ? Fit(target.width, target.height) : Fit(Screen.width, Screen.height);
            if (camera.rect != area) camera.rect = area;
            bool useOverlay = !target && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
            if (area == lastArea && target == lastTarget && overlay == useOverlay) return;
            lastArea = area;
            lastTarget = target;
            overlay = useOverlay;

            bool inset = area.width < 1 || area.height < 1;
            if (first) first.gameObject.SetActive(inset && overlay);
            if (second) second.gameObject.SetActive(inset && overlay);
            if (!inset) return;
            if (target)
            {
                // A reused offscreen target can still contain the previous scene
                // outside this shot. Clear it once before the first inset draw.
                var previous = RenderTexture.active;
                try
                {
                    RenderTexture.active = target;
                    GL.Clear(false, true, Color.black);
                }
                finally { RenderTexture.active = previous; }
                return;
            }
            if (!overlay) return;
            if (!first) first = Margin();
            if (!second) second = Margin();
            first.anchorMax = area.xMin > 0 ? new Vector2(area.xMin, 1) : new Vector2(1, area.yMin);
            second.anchorMin = Vector2.one - first.anchorMax;
        }

        RectTransform Margin()
        {
            var image = new GameObject("Frame margin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            var rect = image.rectTransform;
            rect.SetParent(canvas.transform, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }
    }
}
