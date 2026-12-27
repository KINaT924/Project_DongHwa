using System.Collections;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // Coordinates in the 1280 x 720 reference canvas. Cards rest on the felt,
    // then turn on the narrow edge and move into the three chapter slots.
    [System.Serializable]
    internal sealed class CardTable
    {
        static readonly Color32 gold = new(231,184,106,255), ivory = new(255,237,203,255);
        static readonly Color32 line = new(152,108,64,255);
        [SerializeField] RectTransform root;
        [SerializeField] Texture2D back;
        [SerializeField] Texture2D faces;
        [SerializeField] RawImage[] cards = new RawImage[TrialDeck.Cards];
        [SerializeField] Image[] rims = new Image[TrialDeck.Cards];
        [SerializeField] RectTransform[] slots = new RectTransform[TrialDeck.Required];
        [SerializeField] Text[] names = new Text[TrialDeck.Required];
        [SerializeField] RectTransform tray, button;
        [SerializeField] Text action, prompt, home;
        bool usePad;
        [SerializeField] Image enter;
        Canvas canvas;
        TrialDeck draft;
        bool demo;
        int first, next;
        public int Focus { get; private set; }

        [SerializeField] RectTransform fan;
        [SerializeField] Image[] sockets=new Image[TrialDeck.Required];
        [SerializeField] Image[] markers=new Image[TrialDeck.Cards];
        [SerializeField] Text headline, status;
        readonly int[] hand=new int[TrialDeck.Required];
        [SerializeField] Text[] chapters=new Text[TrialDeck.Required];
        [SerializeField] RectTransform divider;
        [SerializeField] CanvasGroup footer;
        string ask;

        [SerializeField] CanvasGroup desk;
        static readonly Color32 copper=new(151,103,58,255), bronze=new(81,58,38,255);

        readonly Vector2[] places=new Vector2[TrialDeck.Cards];
        readonly Vector3[] cardScales=new Vector3[TrialDeck.Cards];
        readonly Quaternion[] angles=new Quaternion[TrialDeck.Cards];
        readonly Vector2[] captions=new Vector2[TrialDeck.Required];
        Vector2 rootAt,fanAt;
        Vector3 rootScale,fanScale;

        public void Bind(Image fade, TrialDeck deck, bool endAfterFirst)
        {
            canvas=fade.canvas;
            draft=deck;
            ask=prompt.text;
            demo=endAfterFirst;
            rootAt=root.anchoredPosition;
            rootScale=root.localScale;
            fanAt=fan.anchoredPosition;
            fanScale=fan.localScale;
            for(int i=0;i<names.Length;i++) captions[i]=names[i].rectTransform.anchoredPosition;
            for(int i=0;i<cards.Length;i++)
            {
                var r=rims[i].rectTransform;
                places[i]=r.anchoredPosition;
                cardScales[i]=r.localScale;
                angles[i]=r.localRotation;
                r.gameObject.SetActive(false);
            }
            tray.gameObject.SetActive(false);
            footer.alpha=0;
        }

        // Hand off the dealer's actual cards to the overhead view as the last one settles.
        void Approach(float k)
        {
            tray.gameObject.SetActive(k>0);
            desk.alpha=k;
            fan.localScale=Vector3.Lerp(Vector3.one*.84f,fanScale,k);
            fan.anchoredPosition=Vector2.Lerp(Vector2.up*8,fanAt,k);
        }
        public void Frame(float zoom,Vector2 cameraShift)
        {
            root.localScale=rootScale*zoom;
            root.anchoredPosition=rootAt-cameraShift*zoom;
        }
        public void Spread(float t,float knock=0)
        {
            Approach(Mathf.SmoothStep(0,1,(t-.59f)/.41f));
            if(t>.59f && t<1) {prompt.text=ask;status.text="선택   0 / 3";}
            for(int i=0;i<cards.Length;i++)
            {
                var r=rims[i].rectTransform;
                // The top leaves shiver at the knock. Deal from the top of the stack.
                float depth=cards.Length-1-i;
                float k=Mathf.SmoothStep(0,1,(t-depth*.085f)/.575f);
                float kick=knock*(i+1);
                Vector2 stack=new(depth*.65f-2+kick*.4f,59-depth*1.6f+kick);
                Color32 edge=i%2==0 ? new Color32(48,32,28,255) : line;
                rims[i].color=Color.Lerp(edge,line,k);
                r.gameObject.SetActive(true);
                r.anchoredPosition=Vector2.Lerp(stack,places[i],k);
                r.localRotation=angles[i]*Quaternion.Euler(0,0,(1-k)*(depth*.9f-2-kick*1.4f));
                r.localScale=cardScales[i]*Mathf.Lerp(.83f,1,k);
            }
        }
        public void PickMode(string result=null)
        {
            Approach(1);
            next=draft.Order.Count;
            if(draft.Complete)headline.text="시련의 순서";
            prompt.text=draft.Complete ? (demo?"데모에서는 첫 번째 동화만 플레이할 수 있습니다":"선택한 순서대로 동화에 들어갑니다") :
                result ?? ask;
            status.text=draft.Complete?"서약 완료":$"선택   {next} / 3";
            for(int i=0;i<slots.Length;i++)
            {
                slots[i].gameObject.SetActive(i>=next);
                sockets[i].color=i==next?gold:bronze;
            }
            Instructions(usePad,true);
            footer.alpha=1;
            enter.enabled=draft.Complete;
            foreach(Transform trim in button) if(trim!=action.transform)trim.gameObject.SetActive(draft.Complete);
            divider.gameObject.SetActive(!draft.Complete);
            if(draft.Complete)
            {
                HoverEnter(false);
                for(int i=0;i<cards.Length;i++)
                    if(cards[i].texture==back)cards[i].color=new Color(.52f,.48f,.44f);
            }
            else if(!draft.Available(Focus)) Move(1);
            Highlight();
        }
        public void Instructions(bool pad,bool refresh=false)
        {
            if(!refresh && pad==usePad)return;
            usePad=pad;
            home.text=pad?"B    타이틀":"Esc    타이틀";
            action.text=draft.Complete ? TrialDeck.Title(draft.Order[0])+(pad?"   입장     A":"   입장     Enter") :
                pad?"왼쪽 스틱    이동           A    선택":"←  →    이동            클릭  /  Enter    선택";
        }
        void HoverEnter(bool active)
        {
            enter.color=active ? new Color32(150,55,55,255) : new Color32(73,21,25,225);
            action.color=active ? ivory : gold;
        }
        void Highlight()
        {
            for(int i=0;i<cards.Length;i++)
            {
                if(!draft.Available(i)) continue;
                bool active=i==Focus;
                rims[i].color=active?ivory:bronze;
                markers[i].enabled=active;
                cards[i].color=active?Color.white:new Color(.84f,.78f,.73f);
                rims[i].rectTransform.localScale=cardScales[i]*(active?1.16f:1);
                rims[i].rectTransform.anchoredPosition=places[i]+(active?Vector2.up*6:Vector2.zero);
            }
        }
        public void Move(int direction)
        {
            for(int n=0;n<cards.Length;n++)
            {
                Focus=(Focus+cards.Length+direction)%cards.Length;
                if(draft.Available(Focus)) break;
            }
            Highlight();
        }
        public bool OverReturn(Vector2 position)
        {
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            bool over=RectTransformUtility.RectangleContainsScreenPoint(home.rectTransform,position,cam);
            home.color=over ? ivory : gold;
            return over;
        }

        public bool Point(Vector2 position)
        {
            Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if(draft.Complete)
            {
                bool over=RectTransformUtility.RectangleContainsScreenPoint(button,position,cam);
                HoverEnter(over);
                return over;
            }
            for(int i=0;i<cards.Length;i++)
                if(draft.Available(i) && RectTransformUtility.RectangleContainsScreenPoint(rims[i].rectTransform,position,cam))
                {
                    Focus=i;Highlight();return true;
                }
            return false;
        }
        public void Flip(int index,float t)
        {
            var r=rims[index].rectTransform;
            r.SetAsLastSibling();
            hand[next]=index;
            markers[index].enabled=false;
            var slot=slots[next];
            var end=(Vector2)fan.InverseTransformPoint(slot.position);
            float k=Mathf.SmoothStep(0,1,t);
            r.localRotation=Quaternion.Lerp(angles[index],Quaternion.identity,k);
            r.anchoredPosition=Vector2.Lerp(places[index]+Vector2.up*6,end,k)+Vector2.up*(18*Mathf.Sin(t*Mathf.PI));
            float size=slot.rect.width*slot.lossyScale.x/(r.rect.width*fan.lossyScale.x);
            var scale=Vector3.Lerp(cardScales[index]*1.16f,Vector3.one*size,k)+Vector3.one*(.35f*Mathf.Sin(t*Mathf.PI));
            r.localScale=new Vector3(scale.x*Mathf.Abs(Mathf.Cos(t*Mathf.PI)),scale.y,1);
            if(draft.Complete && t>=.72f)
            {
                float vanish=Mathf.SmoothStep(1,0,(t-.72f)/.28f);
                status.canvasRenderer.SetAlpha(vanish);
                for(int j=0;j<cards.Length;j++)
                {
                    if(j==index || cards[j].texture!=back)continue;
                    rims[j].rectTransform.localScale=Vector3.one*vanish;
                }
            }
            if(t<.5f)return;
            slots[next].gameObject.SetActive(false);
            int id=(int)draft.Order[next];
            cards[index].texture=faces;
            cards[index].uvRect=new Rect(id%3/3f+.004f,(1-id/3)*.5f+.005f,1f/3-.008f,.49f);
            rims[index].color=gold;
            if(t>=1)
            {
                if(next==0)first=index;
                names[next].text=TrialDeck.Title((StoryId)id);
            }
        }

        public void Present(float progress)
        {
            divider.gameObject.SetActive(false);
            footer.alpha=1-progress;
            for(int i=0;i<hand.Length;i++)
            {
                int id=hand[i];
                var r=rims[id].rectTransform;
                float k=Mathf.SmoothStep(0,1,(progress-i*.06f)/.88f);
                float x=(i-1)*270;
                var target=tray.TransformPoint(new Vector2(x,-5));
                r.anchoredPosition=fan.InverseTransformPoint(Vector3.Lerp(slots[i].position,target,k));
                float w=Mathf.Lerp(slots[i].rect.width*slots[i].lossyScale.x,(i==0?213:192)*tray.lossyScale.x,k);
                r.localScale=Vector3.one*(w/(r.rect.width*fan.lossyScale.x));
                names[i].rectTransform.anchoredPosition=Vector2.Lerp(captions[i],new Vector2(x,-205),k);
                chapters[i].enabled=true;
                chapters[i].canvasRenderer.SetAlpha(k);
                if(i==0) continue;
                float shade=demo?.71f:.93f;
                cards[id].color=Color.Lerp(Color.white,new Color(shade,shade,shade),k);
                rims[id].color=Color.Lerp(gold,copper,k);
            }
        }

        public IEnumerator LiftFirst(Image fade)
        {
            // Move the actual first draw with its UVs, independent of which
            // back was picked or which story is first in the shuffled deck.
            var rim = rims[first];
            var book = rim.rectTransform;
            var art = cards[first].rectTransform;
            var start = (Vector2)root.parent.InverseTransformPoint(book.position);
            markers[first].enabled=false;
            Vector2 size = book.sizeDelta * (book.lossyScale.x/root.parent.lossyScale.x);
            Vector2 paper = art.sizeDelta * (book.lossyScale.x/root.parent.lossyScale.x);
            var rest = root.gameObject.AddComponent<CanvasGroup>();
            var light = CardGlimmer.Create(fade);
            book.SetParent(light.rectTransform, false);
            book.localScale = Vector3.one;
            // The occupied sockets are hidden by the three faces. Remove them
            // before fading the faces so gold panels do not bleed through.
            foreach (var slot in slots) slot.gameObject.SetActive(false);

            for (float t = 0; t < .90f; t += Time.deltaTime)
            {
                float dim = Mathf.SmoothStep(0, 1, t / .29f);
                float trim = Mathf.SmoothStep(1, 0, t / .08f);
                prompt.canvasRenderer.SetAlpha(trim);
                foreach (var edge in rims) if (edge != rim) edge.canvasRenderer.SetAlpha(trim);
                rest.alpha = 1 - dim;
                root.anchoredPosition = rootAt + Vector2.down * (42 * dim);
                root.localScale = rootScale * (1 - .10f * dim);

                float lift = Mathf.SmoothStep(0, 1, t / .34f);
                float hold = Mathf.SmoothStep(0, 1, (t - .30f) / .35f);
                float enter = Mathf.Clamp01((t - .61f) / .27f);
                book.anchoredPosition = start * (1 - lift) + Vector2.up * (120 * lift * (1 - lift));
                // Keep the thin brass rim in canvas pixels as the painting grows.
                float width = 248 + 6 * hold + 164 * enter * enter;
                var close = new Vector2(width, width * 1.5f);
                art.sizeDelta = Vector2.Lerp(paper, close, lift);
                book.sizeDelta = Vector2.Lerp(size, close + Vector2.one * 4, lift);
                rim.color = Color.Lerp(gold, ivory, .6f * Mathf.Sin(hold * Mathf.PI));
                light.Draw(t, book.anchoredPosition, book.sizeDelta * .5f);
                fade.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (t - .62f) / .23f));
                yield return null;
            }
            fade.color = Color.black;
        }

    }
}
