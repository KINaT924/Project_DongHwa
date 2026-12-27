using System.Collections;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // Coordinates in the 1280 x 720 reference canvas. Cards rest on the felt,
    // then turn on the narrow edge and move into the three chapter slots.
    internal sealed class CardTable
    {
        static readonly Color32 gold = new(231,184,106,255), ivory = new(255,237,203,255);
        static readonly Color32 line = new(152,108,64,255);
        readonly RectTransform root;
        readonly Texture2D back;
        readonly Texture2D faces;
        readonly RawImage[] cards = new RawImage[TrialDeck.Cards];
        readonly Image[] rims = new Image[TrialDeck.Cards];
        readonly RectTransform[] slots = new RectTransform[TrialDeck.Required];
        readonly Text[] names = new Text[TrialDeck.Required];
        readonly RectTransform tray, button;
        readonly Text action, prompt, home;
        bool usePad;
        readonly Image enter;
        readonly Canvas canvas;
        readonly TrialDeck draft;
        readonly bool demo;
        int first, next;
        public int Focus { get; private set; }

        static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h,Color color)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchoredPosition=new Vector2(x,y);
            r.sizeDelta=new Vector2(w,h);
            if(color.a>0)
            {
                var image=r.gameObject.AddComponent<Image>();
                image.color=color;
                image.raycastTarget=false;
            }
            return r;
        }
        static Text Label(Transform parent,string name,float x,float y,float w,int size,Color color,string value="")
        {
            var r=Panel(parent,name,x,y,w,size*2,Color.clear);
            var text=r.gameObject.AddComponent<Text>();
            text.font=size>=24?KoreanFont.Display:KoreanFont.Get(size);
            if(size<24)text.fontStyle=FontStyle.Bold;
            text.alignment=TextAnchor.MiddleCenter;
            text.raycastTarget=false;
            text.fontSize=size;
            text.color=color;
            text.text=value;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;
            return text;
        }


        readonly RectTransform fan;
        readonly Image[] sockets=new Image[TrialDeck.Required];
        readonly Image[] markers=new Image[TrialDeck.Cards];
        readonly Text headline, status;
        readonly int[] hand=new int[TrialDeck.Required];
        readonly Text[] chapters=new Text[TrialDeck.Required];
        readonly RectTransform divider;
        readonly CanvasGroup footer;
        const string Ask="세 장을 뽑으세요. 뽑은 순서가 시련의 순서가 됩니다.";

        readonly CanvasGroup desk;
        const float Magnify=1.62f, SlotY=-110, Pitch=225;
        static readonly Color32 copper=new(151,103,58,255), bronze=new(81,58,38,255);
        static RawImage Print(Transform parent,string title,string asset,float x,float y,float w,float h)
        {
            var a=Panel(parent,title,x,y,w,h,Color.clear).gameObject.AddComponent<RawImage>();
            a.texture=Resources.Load<Texture2D>(asset);
            a.raycastTarget=false;
            return a;
        }
        static Image Stud(Transform parent,float x,float y,float d,Color color)
        {
            var r=Panel(parent,"Rivet",x,y,d,d,color);
            r.localRotation=Quaternion.Euler(0,0,45);
            return r.GetComponent<Image>();
        }
        static void Flourish(Transform parent,float centre,float gap,float length)
        {
            foreach(int sign in new[]{-1,1})
            {
                Panel(parent,"Etching",sign*(gap+length*.5f),centre,length,1,copper);
                Stud(parent,sign*gap,centre,6,gold);
                Stud(parent,sign*(gap+length),centre,4,copper);
                Stud(parent,sign*(gap+length+10),centre,2,gold);
            }
        }
        public CardTable(Image fade,TrialDeck deck,bool endAfterFirst)
        {
            canvas=fade.canvas;
            draft=deck;
            demo=endAfterFirst;
            faces=Resources.Load<Texture2D>("VelvetFaces");
            back=Resources.Load<Texture2D>("VelvetBack");
            root=Panel(fade.transform.parent,"Books of trial",0,0,1280,720,Color.clear);
            root.SetSiblingIndex(fade.transform.GetSiblingIndex());
            tray=Panel(root,"Chapter order",0,0,1280,720,Color.clear);
            desk=tray.gameObject.AddComponent<CanvasGroup>();
            Print(tray,"Rose cloth","VelvetTable",0,0,1280,720);
            VelvetLight.Attach(tray);
            Flourish(tray,305,133,142);
            headline=Label(tray,"Heading",0,305,260,33,ivory,"시련의 서약");
            prompt=Label(tray,"Title",0,260,980,18,gold);
            divider=Panel(tray,"Seam",0,12,900,40,Color.clear);
            status=Label(divider,"Count",0,0,210,17,gold);
            Flourish(divider,0,86,204);
            for(int i=0;i<names.Length;i++)
            {
                float x=(i-1)*Pitch;
                var slot=Panel(tray,"Chapter "+(i+1),x,SlotY,128,192,bronze);
                slots[i]=slot;
                sockets[i]=slot.GetComponent<Image>();
                Panel(slot,"Felt",0,0,124,188,new Color32(4,14,15,255));
                foreach(int d in new[]{-1,1})
                {
                    Panel(slot,"Gilt",0,d*76,54,1,copper);
                    Stud(slot,0,d*76,7,gold);
                    foreach(int side in new[]{-1,1})
                    {
                        Panel(slot,"Fillet",side*46,d*89,21,2,copper);
                        Panel(slot,"Fillet",side*56,d*79,2,22,copper);
                    }
                }
                Label(slot,"Number",0,0,96,34,new Color32(176,137,84,255),new[]{"Ⅰ","Ⅱ","Ⅲ"}[i]);
                names[i]=Label(tray,"Title",x,-231,240,20,ivory);
                chapters[i]=Label(tray,"Act",x,191,190,24,gold,new[]{"Ⅰ","Ⅱ","Ⅲ"}[i]);
                chapters[i].enabled=false;
            }
            home=Label(tray,"Return",307,-297,128,17,gold);
            button=Panel(tray,"Enter",0,-297,354,52,Color.clear);
            footer=button.gameObject.AddComponent<CanvasGroup>();
            footer.alpha=0;
            enter=button.gameObject.AddComponent<Image>();
            enter.raycastTarget=false;
            enter.enabled=false;
            action=Label(button,"Instruction",0,0,750,18,ivory);
            foreach(int sign in new[]{-1,1})
            {
                Panel(button,"Embroidered hem",0,sign*25,352,1,copper);
                Stud(button,sign*177,0,8,gold);
            }
            tray.gameObject.SetActive(false);
            fan=Panel(root,"Fan",0,0,1280,720,Color.clear);
            for(int i=0;i<cards.Length;i++)
            {
                var rim=Panel(fan,"Card "+(i+1),0,70,66,99,line);
                rims[i]=rim.GetComponent<Image>();
                var c=Panel(rim,"Face",0,0,64,97,Color.clear).gameObject.AddComponent<RawImage>();
                c.texture=back;
                c.raycastTarget=false;
                cards[i]=c;
                markers[i]=Stud(rim,0,-54,4,gold);
                markers[i].enabled=false;
                rim.gameObject.SetActive(false);
            }
        }

        static Vector2 Place(int i) => new((i-2.5f)*94,52);

        // Hand off the dealer's actual cards to the overhead view as the last one settles.
        void Approach(float k)
        {
            tray.gameObject.SetActive(k>0);
            desk.alpha=k;
            fan.localScale=Vector3.one*Mathf.Lerp(.84f,Magnify,k);
            fan.anchoredPosition=Vector2.up*Mathf.Lerp(8,46,k);
        }
        public void Frame(float zoom,float cameraY)
        {
            root.localScale=Vector3.one*zoom;
            root.anchoredPosition=Vector2.down*(cameraY*64*zoom);
        }
        public void Spread(float t,float knock=0)
        {
            Approach(Mathf.SmoothStep(0,1,(t-.59f)/.41f));
            if(t>.59f && t<1) {prompt.text=Ask;status.text="선택   0 / 3";}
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
                r.anchoredPosition=Vector2.Lerp(stack,Place(i),k);
                r.localRotation=Quaternion.Euler(0,0,(1-k)*(depth*.9f-2-kick*1.4f));
                r.localScale=Vector3.one*Mathf.Lerp(.83f,1,k);
            }
        }
        public void PickMode(string result=null)
        {
            Approach(1);
            next=draft.Order.Count;
            headline.text=draft.Complete?"시련의 순서":"시련의 서약";
            prompt.text=draft.Complete ? (demo?"데모에서는 첫 번째 동화만 플레이할 수 있습니다":"선택한 순서대로 동화에 들어갑니다") :
                result ?? Ask;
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
                rims[i].rectTransform.localScale=Vector3.one*(active?1.16f:1);
                rims[i].rectTransform.anchoredPosition=Place(i)+(active?Vector2.up*6:Vector2.zero);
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
            var end=(new Vector2((next-1)*Pitch,SlotY)-fan.anchoredPosition)/Magnify;
            float k=Mathf.SmoothStep(0,1,t);
            r.anchoredPosition=Vector2.Lerp(Place(index)+Vector2.up*6,end,k)+Vector2.up*(18*Mathf.Sin(t*Mathf.PI));
            float size=Mathf.Lerp(1.16f,128f/(66*Magnify),k)+.35f*Mathf.Sin(t*Mathf.PI);
            r.localScale=new Vector3(size*Mathf.Abs(Mathf.Cos(t*Mathf.PI)),size,1);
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
                float x=(i-1)*Mathf.Lerp(Pitch,270,k);
                r.anchoredPosition=(new Vector2(x,Mathf.Lerp(SlotY,-5,k))-fan.anchoredPosition)/Magnify;
                r.localScale=Vector3.one*(Mathf.Lerp(128,i==0?213:192,k)/(66*Magnify));
                names[i].rectTransform.anchoredPosition=new Vector2(x,Mathf.Lerp(-231,-205,k));
                chapters[i].enabled=true;
                chapters[i].rectTransform.anchoredPosition=new Vector2(x,191);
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
            var start = fan.anchoredPosition+book.anchoredPosition*Magnify;
            markers[first].enabled=false;
            Vector2 size = book.sizeDelta * (book.localScale.x*Magnify);
            Vector2 paper = art.sizeDelta * (book.localScale.x*Magnify);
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
                root.anchoredPosition = Vector2.down * (42 * dim);
                root.localScale = Vector3.one * (1 - .10f * dim);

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
