using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    sealed partial class KingBattle
    {
        KingTableau story;
        int shownPhase=1;
        public bool RoyalScenePlaying => story?.Playing==true;

        // Ask only at the zone's input boundary. A locked attack plays to
        // contact before a page opens, leaving the counter window intact.
        public bool TryBeginRoyalScene()
        {
            if (RoyalPhase<=shownPhase || RoyalScenePlaying || retired || self.Dead || hero.Dead ||
                self.Field.Paused || WindingUp || Striking || Enemy.OtherAttacking(self)) return false;
            if (story==null)
            {
                var hud=UnityEngine.Object.FindFirstObjectByType<RunHud>();
                var canvas=hud ? hud.GetComponentInParent<Canvas>() : null;
                if (!canvas) return false;
                story=new KingTableau(canvas);
            }
            story.Open(++shownPhase,self.Field.Flashes);
            return true;
        }

        public bool TickRoyalScene() => story!=null && story.Advance(Time.unscaledDeltaTime);
    }

    // The combat clock belongs to ZoneRun. This overlay is a sibling of
    // the hidden combat HUD and animates entirely on the unscaled clock.
    sealed class KingTableau : System.IDisposable
    {
        const float Duration=1.95f;
        readonly RectTransform screen,panel;
        readonly CanvasGroup group;
        readonly Text verse;
        readonly Texture2D page;
        readonly KingWoodcut art=new();
        int stage,last;
        float age;
        bool sounded;
        public bool Playing { get; private set; }

        public KingTableau(Canvas canvas)
        {
            screen=(RectTransform)canvas.transform;
            panel=CampUI.Node(screen,"Royal folio",0,0,1280,720);
            group=panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;
            group.interactable=false;
            var ink=CampUI.Node(panel,"Woodcut",0,0,1280,720).gameObject.AddComponent<RawImage>();
            ink.raycastTarget=false;
            page=new Texture2D(KingWoodcut.W,KingWoodcut.H,TextureFormat.RGBA32,false)
                { name="The wolf king",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp };
            ink.texture=page;
            verse=CampUI.Label(panel,"",0,-246,1080,60,32,CampUI.Paper);
        }

        public void Open(int phase,bool flashes)
        {
            Playing=true;
            stage=phase;
            age=0;
            last=-1;
            sounded=false;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            art.Prepare(phase,flashes);
            verse.text=phase==2 ? "붉은 달이 뜨자, 숲이 울었다." : "왕관이 깨지고, 짐승만 남았다.";
            Advance(0);
        }

        public bool Advance(float delta)
        {
            if (!Playing) return false;
            age+=Mathf.Clamp(delta,0,.10f);
            if (age>=Duration)
            {
                Playing=false;
                panel.gameObject.SetActive(false);
                return true;
            }
            float t=age/Duration;
            float Ease(float start,float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
            group.alpha=Ease(0,.085f)*Ease(1,.86f);
            verse.color=Color.Lerp(new Color(1,1,1,0),CampUI.Paper,Ease(.07f,.21f));
            panel.localScale=Vector3.one*Mathf.Min(screen.rect.width/1280,screen.rect.height/720);
            if (!sounded && t>=(stage==2 ? .27f : .43f))
            {
                sounded=true;
                if (stage==2) GameSound.Play("Call",.47f,.58f);
                else GameSound.Play("Steel",.52f,.94f);
            }
            int frame=Mathf.FloorToInt(age*24);
            if (last!=frame)
            {
                last=frame;
                art.Render(t);
                page.SetPixels32(art.Pixels);
                page.Apply(false);
            }
            return false;
        }

        public void Dispose()
        {
            if (panel) Object.Destroy(panel.gameObject);
            if (page) Object.Destroy(page);
        }
    }
}
