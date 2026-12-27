using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Tutorial
{
    // 덮개 아래 배치해 암전 때 안내도 사라진다.
    internal static class SkipHint
    {
        const string Keys = "Space  /  Start     ";
        internal static void AtTable(GameObject hint) => hint.GetComponent<Text>().text = Keys + "카드 선택으로";

        internal static GameObject Create(Image fade, bool next = false)
        {
            var text = new GameObject(next ? "Advance hint" : "Skip hint", typeof(RectTransform)).AddComponent<Text>();
            var rect = text.rectTransform;
            rect.SetParent(fade.transform.parent, false);
            rect.SetSiblingIndex(fade.transform.GetSiblingIndex());
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(next ? 0 : 1, 0);
            rect.anchoredPosition = new Vector2(next ? 24 : -24, 16);
            // Keep the hints inside the 16:9 room when there are side or top bars.
            if (fade.canvas.TryGetComponent<CanvasScaler>(out var scaler) &&
                scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.anchoredPosition = new Vector2(next ? -616 : 616, -344);
            }
            rect.sizeDelta = new Vector2(330, 32);
            text.font = KoreanFont.Get(20);
            text.fontSize = 16;
            text.alignment = next ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            text.color = new Color32(222, 207, 180, 236);
            text.raycastTarget = false;
            text.text = next ? "Enter  /  A     다음" : Keys + "대화로";
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0, 0, 0, .9f);
            outline.effectDistance = new Vector2(1, -1);
            return text.gameObject;
        }
    }
}
