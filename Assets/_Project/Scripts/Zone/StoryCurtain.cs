using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // All timing follows the scene clock. The curtain never receives pointer
    // events or stops the simulation, even while a room is first appearing.
    internal sealed class StoryCurtain : System.IDisposable
    {
        internal enum Beat { None, Book, Door, Win, Loss }
        readonly RectTransform root;
        readonly Transform actor;
        readonly StoryBorder border;
        readonly Image fade;
        readonly RawImage crest;
        readonly Text heading, detail;
        Beat beat;
        float started, anchor;
        Vector2 from;
        bool king;

        public StoryCurtain(Canvas canvas, Transform player = null)
        {
            actor = player;
            root = new GameObject("Story curtain", typeof(RectTransform)).GetComponent<RectTransform>();
            Stretch(root, canvas.transform);
            border = new GameObject("Thorns", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<StoryBorder>();
            border.rectTransform.SetParent(root, false);
            border.rectTransform.sizeDelta = new Vector2(1280, 720);
            border.raycastTarget = false;
            crest=CampUI.Node(border.transform,"Coda crest",0,0,342,86).gameObject.AddComponent<RawImage>();
            crest.texture=Resources.Load<Texture2D>("VelvetCrests");
            crest.raycastTarget=false;
            heading = Label("Title");
            heading.font=KoreanFont.Display;
            detail = Label("Coda");
            fade = new GameObject("Curtain fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Stretch(fade.rectTransform, root);
            fade.raycastTarget = false;
            root.gameObject.SetActive(false);
        }

        static void Stretch(RectTransform box, Transform parent)
        {
            box.SetParent(parent, false);
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.sizeDelta = Vector2.zero;
        }

        Text Label(string name)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(border.transform, false);
            text.rectTransform.sizeDelta = new Vector2(900, 78);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.font = KoreanFont.Get(36);
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .85f);
            shadow.effectDistance = new Vector2(1, -2);
            return text;
        }

        static void Set(Text label, string words, int size, Color color)
        {
            label.enabled = !string.IsNullOrEmpty(words);
            label.text = words;
            label.fontSize = size;
            if (label.preferredWidth > 820)
                label.fontSize = Mathf.FloorToInt(size * 820 / label.preferredWidth);
            label.color = color;
        }

        void Start(Beat next)
        {
            beat = next;
            started = Time.time;
            // Room thorns pass behind the skill key and health bars. Only
            // a chapter fade should darken the whole interface.
            if (next == Beat.Door) root.SetAsFirstSibling();
            else root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            heading.enabled = detail.enabled = false;
            crest.enabled=false;
            fade.enabled = false;
        }

        public void OpenBook(string title)
        {
            Start(Beat.Book);
            Set(heading, title, 30, new Color32(255, 235, 198, 255));
            anchor = 296;
            GameSound.Play("Draw", .25f, .73f);
            Draw();
        }

        public void Cross(int direction, bool king)
        {
            Start(Beat.Door);
            // fromDoor is the edge we arrived at, with the cottage opening to the north.
            from = direction < 0 ? Vector2.down : (Vector2)TrialMap.Axis[direction];
            this.king = king;
            GameSound.Play("Gate", .2f, .77f);
            Draw();
        }

        public void ShowEnd(bool win, string message)
        {
            if (beat == Beat.Win || beat == Beat.Loss) return;
            Start(win ? Beat.Win : Beat.Loss);
            crest.uvRect=VelvetInk.Cell(win?0:1,1,2);
            crest.enabled=true;
            // Keep the last pose readable on the opposite side of the image.
            anchor = actor && actor.position.y > -.75f ? -175 : 175;
            int split = message.IndexOf('\n');
            if (split < 0) split = message.IndexOf('·');
            string title = split < 0 ? message : message.Substring(0, split).Trim();
            string second = split < 0 ? "" : message.Substring(split + 1).Trim();
            Set(heading, title, 36, win ? new Color32(255, 236, 192, 255) : new Color32(255, 198, 172, 255));
            Set(detail, second, 22, new Color32(232, 218, 205, 255));
            Draw();
        }

        static float Ease(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        static void Show(Text text, float y, float alpha)
        {
            text.rectTransform.anchoredPosition = new Vector2(0, Mathf.Round(y));
            Color color = text.color;
            color.a = alpha;
            text.color = color;
        }

        public void Draw()
        {
            if (beat == Beat.None) return;
            float t = Time.time - started;
            if ((beat == Beat.Book && t >= 1.1f) || (beat == Beat.Door && t >= .32f))
            {
                root.gameObject.SetActive(false);
                beat = Beat.None;
                return;
            }
            // Run renders a centered 16:9 viewport. Keep the ornaments in that
            // rectangle and the final fade over the whole screen, including HUD.
            var size = root.rect.size;
            float fit = Mathf.Min(size.x / 1280, size.y / 720);
            border.rectTransform.localScale = new Vector3(fit, fit, 1);

            float black = 0, strength;
            if (beat == Beat.Book)
            {
                black = 1 - Ease(t, 0, .26f);
                strength = 1 - Ease(t, .78f, 1.1f);
                Show(heading, anchor - 5 * (1 - Ease(t, 0, .36f)), strength);
            }
            else if (beat == Beat.Door)
                strength = 1 - Ease(t, .045f, .32f);
            else
            {
                // Wait until the last enemy's fall or the heroine's collapse is over.
                float end = beat == Beat.Win ? 4.5f : 2.7f;
                strength = Ease(t, .78f, 1.1f);
                crest.color=new Color(1,1,1,strength);
                crest.rectTransform.anchoredPosition=Vector2.up*Mathf.Round(anchor+69+(beat==Beat.Win?-12:12)*(1-strength));
                Show(heading, anchor - 8 * (1 - strength), strength);
                Show(detail, anchor - 44, Ease(t, .94f, 1.22f));
                black = Ease(t, end - .4f, end - .05f);
            }
            fade.enabled = black > 0;
            fade.color = new Color(0, 0, 0, black);
            border.Pose(beat, t, strength, anchor, from, king);
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
