using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DongHwa.MainField
{
    // 가로형 HUD: 왼쪽 아래 조이스틱, 오른쪽 아래 공격·회피, 위쪽 체력과 스테이지.
    // 온스크린 컨트롤은 가상 게임패드 입력을 만들고, Player는 그 게임패드 액션을 읽는다.
    // shortcut: 코드로 만든 임시 UI, 아트가 나오면 프리팹으로 옮긴다. 스킬·변신 버튼은 변신 시스템 단계에서 추가.
    public class FieldHud : MonoBehaviour
    {
        public const string StickPath = "<Gamepad>/leftStick";
        public const string AttackPath = "<Gamepad>/buttonSouth";
        public const string DodgePath = "<Gamepad>/buttonEast";

        RectTransform hpFill;
        Text stageText;

        public static FieldHud Create(Sprite circle)
        {
            if (!FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f; // 가로형: 높이 기준

            var hud = go.AddComponent<FieldHud>();
            var root = (RectTransform)go.transform;

            // 조이스틱: 받침 + 움직이는 손잡이
            var stickBase = Box(root, "StickBase", circle, new Vector2(0, 0), new Vector2(220, 180), 240, new Color(1, 1, 1, 0.15f));
            var knob = Box(stickBase, "Knob", circle, new Vector2(0.5f, 0.5f), Vector2.zero, 110, new Color(1, 1, 1, 0.5f));
            var stick = knob.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = 70;
            stick.controlPath = StickPath;

            Button(root, "Attack", circle, new Vector2(-170, 160), 190, "ATK", AttackPath);
            Button(root, "Dodge", circle, new Vector2(-330, 90), 110, "DASH", DodgePath);

            // 체력바
            var hpBack = Box(root, "HpBack", null, new Vector2(0, 1), new Vector2(200, -40), 0, new Color(0, 0, 0, 0.5f));
            hpBack.sizeDelta = new Vector2(320, 24);
            hud.hpFill = Box(hpBack, "HpFill", null, Vector2.zero, Vector2.zero, 0, new Color(0.3f, 0.9f, 0.4f));
            hud.hpFill.anchorMin = Vector2.zero;
            hud.hpFill.anchorMax = Vector2.one;
            hud.hpFill.pivot = new Vector2(0, 0.5f);
            hud.hpFill.sizeDelta = Vector2.zero;

            hud.stageText = Label(root, "Stage", new Vector2(0.5f, 1), new Vector2(0, -40), 36);
            return hud;
        }

        public void SetHp(float ratio) => hpFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
        public void SetStage(string text) => stageText.text = text;

        static void Button(RectTransform parent, string name, Sprite circle, Vector2 pos, float size, string text, string path)
        {
            var rt = Box(parent, name, circle, new Vector2(1, 0), pos, size, new Color(1, 1, 1, 0.3f));
            rt.gameObject.AddComponent<OnScreenButton>().controlPath = path;
            var label = Label(rt, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, 28);
            label.text = text;
            label.raycastTarget = false; // 터치는 버튼 이미지가 받는다
        }

        static RectTransform Box(RectTransform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float size, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return rt;
        }

        static Text Label(RectTransform parent, string name, Vector2 anchor, Vector2 pos, int fontSize)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(400, 60);
            var t = rt.GetComponent<Text>();
            // shortcut: 기본 폰트는 한글이 없다, 한글 UI가 필요해지면 한글 폰트를 넣는다.
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            return t;
        }
    }
}
