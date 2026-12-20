using UnityEngine;
using static DongHwa.Zone.CottageEffects;

namespace DongHwa.Zone
{
    public enum CottageBeat
    {
        None, Transition, Discovery, Approach, Resistance, Ambush, FallenSword,
        Understanding, Promise, Assimilation, Draw, Gate, Walk
    }

    // The forest and the combat rooms belong to ZoneRun. All temporary story objects live here.
    sealed class CottageCutscene : System.IDisposable
    {
        static readonly Vector2 Entry = new(0,-4.1f);
        static readonly Vector2 Mark = new(3.86f,-2.25f);
        static readonly Vector2 Hilt = Mark + new Vector2(13f/32,7f/32);
        static readonly Vector2 Tip = Hilt + new Vector2(1.08f,-.13f);
        static readonly Vector2 Door = new(2.2f,1.1f);
        static readonly Vector2 Close = new(4.03f,-1.52f);
        static readonly Vector2 Wide = new(2.74f,.77f);
        static readonly Color Ivory = new Color32(255,236,195,255);
        const float Approach = .94f, Memory = 3.48f, Return = Memory+CottageMemory.End;
        const float FirstLine = Return+1.12f, SecondLine = FirstLine+1.82f;
        const float Weave = SecondLine+1.8f, Draw = Weave+1.05f, Rise = Draw+1.05f, Walk = Rise+1.4f;
        readonly GameObject root;
        readonly Player hero;
        readonly RunHud hud;
        readonly CottageEffects fx;
        readonly CottageMemory memory;
        readonly SpriteRenderer floor, blade, gate, notice, drawing, drawingShadow;
        readonly SpriteRenderer[] heroParts;
        readonly SpriteMask gateMask;
        Vector2 focus;
        float height = 5.625f, time;
        bool hidden;
        public CottageBeat Beat { get; private set; } = CottageBeat.Discovery;

        public CottageCutscene(Transform parent, Player hero, RunHud hud, SpriteRenderer floor,
            Sprite sword, Sprite door, Sprite discovery, PackArt pack, Sprite shadow)
        {
            this.hero = hero;
            this.hud = hud;
            this.floor = floor;
            heroParts = hero.GetComponentsInChildren<SpriteRenderer>(true);
            root = new GameObject("Cottage sequence");
            root.transform.SetParent(parent, false);
            fx = new CottageEffects(root.transform, hero.Fx.Pixel);
            memory = new CottageMemory(fx, pack, shadow);
            blade = fx.Make("Old sword", sword, 330);
            drawing = fx.Make("Drawing the sword", memory.Drawing(0), 330);
            drawingShadow = fx.Make("Drawing shadow", shadow, 50);
            gate = fx.Make("Thorn gate", door, -600);
            gateMask = new GameObject("Gate threshold").AddComponent<SpriteMask>();
            gateMask.transform.SetParent(root.transform, false);
            gateMask.sprite = hero.Fx.Pixel;
            gateMask.transform.position = Door + Vector2.up*2;
            gateMask.transform.localScale = new Vector3(4,4,1);
            notice = fx.Make("Discovery", discovery, 800);
            hero.transform.position = Entry;
            hero.StoryPose(Hilt-Entry);
            RestingSword();
        }

        public void FrameCamera(Camera cam)
        {
            // Keep the 16:9 camera inside the 640x360 cottage, even during the push in.
            float room = 5.625f-height;
            Vector2 center = new(Mathf.Clamp(focus.x,-room*16/9,room*16/9), Mathf.Clamp(focus.y,-room,room));
            cam.orthographicSize = height;
            cam.transform.position = new Vector3(center.x,center.y,-10);
            fx.Frame(center, height, time>=Memory && time<FirstLine && Beat!=CottageBeat.Walk ? 1 : 0);
        }

        void ShowHero(bool visible)
        {
            if (hidden == !visible) return;
            hidden = !visible;
            foreach (var part in heroParts) part.forceRenderingOff = hidden;
        }

        void RestingSword() => Paint(blade,Tip,Vector2.one*.84f,Color.white,83);

        void Move(Vector2 to, Vector2 look)
        {
            Vector2 previous = hero.transform.position;
            hero.transform.position = to;
            hero.StoryPose(look, to-previous);
        }

        // One clock for the optional beats. Skipping bypasses their remaining side effects.
        public bool Tick(float delta, bool skip)
        {
            if (Beat == CottageBeat.Walk) return WalkToGate(delta);
            time += delta;
            if (skip || time >= Walk)
            {
                StartWalk();
                return false;
            }
            fx.Clear();
            if (time < Memory) Discover();
            else if (time < Return) Remember();
            else if (time < FirstLine) DropSword();
            else if (time < Weave) Speak();
            else if (time < Rise) Transform();
            else RaiseGate();
            return false;
        }

        float Ease(float start, float end) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));

        void Discover()
        {
            float approach = Ease(Approach, Memory-.38f);
            Beat = time < Approach ? CottageBeat.Discovery : CottageBeat.Approach;
            Move(Vector2.Lerp(Entry,Mark,approach),Vector2.Lerp(Hilt-Entry,Vector2.right,approach));
            float pop = Ease(.08f,.24f)*(1-Ease(.72f,Approach));
            Paint(notice,Entry+Vector2.up*(1.88f+.12f*pop),Vector2.one*.82f,Tint(Color.white,pop));
            float echo = Ease(Memory-1,Memory);
            floor.color = Color.Lerp(Color.white,new Color(.56f,.64f,.84f),echo);
            fx.Glow(Hilt,4+echo*18,1.3f+echo*14,new Color(.61f,.88f,1,.63f));
            fx.Shine(Vector2.Lerp(Hilt,Tip,Mathf.Repeat(time*.84f,1)),.38f+.27f*Mathf.Sin(time*5));
            fx.Echo(Hilt,echo);
            fx.Wash(Ivory, .86f*Ease(Memory-.19f,Memory));
        }

        void Remember()
        {
            float t=time-Memory;
            Beat = t<CottageMemory.Leap ? CottageBeat.Resistance : CottageBeat.Ambush;
            ShowHero(false);
            notice.enabled=blade.enabled=false;
            height=5.625f;
            focus=Vector2.zero;
            float red=Ease(Memory+CottageMemory.Leap+.1f,Memory+CottageMemory.Strike);
            floor.color=Color.Lerp(new Color(.63f,.73f,.95f),new Color(1,.32f,.26f),red);
            fx.Drift(t,1-red);
            memory.Play(t,Hilt);
        }

        void DropSword()
        {
            Beat = CottageBeat.FallenSword;
            memory.Hide();
            RestingSword();
            ShowHero(true);
            float reveal=Ease(Return,Return+.65f);
            floor.color=Color.Lerp(new Color(.49f,.52f,.76f),Color.white,reveal);
            fx.Wash(new Color(.06f,.03f,.09f),1-reveal);
            fx.Shine(Hilt,.55f*Mathf.Sin(Mathf.PI*reveal));
            fx.Glow(Hilt,3,1,new Color(1,.6f,.1f,.38f));
        }

        void Speak()
        {
            ShowHero(true);
            RestingSword();
            floor.color = Color.white;
            float pull = Ease(FirstLine, FirstLine+.5f);
            height = Mathf.Lerp(5.625f,3.82f,pull);
            focus = Vector2.Lerp(Vector2.zero,Close,pull);
            bool first = time<SecondLine;
            Beat = first ? CottageBeat.Understanding : CottageBeat.Promise;
            float t = time-(first ? FirstLine : SecondLine);
            hud.StoryLine(first ? "..... 그랬구나." : "... 복수해줄게",
                Mathf.Min(t/.24f,(1.8f-t)/.25f));
        }

        void Transform()
        {
            Beat = time<Draw ? CottageBeat.Assimilation : CottageBeat.Draw;
            hud.StoryLine("");
            float u = Ease(Weave, Draw);
            float lift = Ease(Draw+.28f,Draw+.55f);
            float flare = Mathf.Max(0,1-Mathf.Abs(time-Draw-.18f)/.25f);
            float settle = Ease(Draw+.5f,Rise);
            focus = Close + Vector2.up*.12f*lift;
            height = 3.82f-.24f*u+.22f*settle;
            floor.color = Color.Lerp(Color.white,new Color(.54f,.44f,.64f),u*(1-settle));
            fx.Embers(Mark,time-Weave,true);
            fx.Glow(Mark+Vector2.up*.74f,3,3, Tint(new Color(.35f,1,.93f), u*(1-settle)));
            fx.Wash(Ivory,.56f*flare);
            fx.Shine(Hilt+Vector2.up*(lift*.38f),flare);
            // Hands and blade share a cel so the grip stays fixed until the pull.
            ShowHero(false);
            int frame = Mathf.Min(11, (int)(Mathf.InverseLerp(Weave,Rise,time)*12));
            if (frame<4) RestingSword();
            else blade.enabled = false;
            drawing.sprite = memory.Drawing(frame);
            Paint(drawingShadow, Mark, new Vector2(.8f,.26f)/drawingShadow.sprite.bounds.size.x, Color.white);
            Paint(drawing, Mark, Vector2.one, Color.white);
            if (frame>=8) Equip();
        }

        void Equip()
        {
            blade.enabled = false;
            hero.TakeStorySword();
        }

        void RaiseGate()
        {
            Beat = CottageBeat.Gate;
            drawing.enabled = drawingShadow.enabled = false;
            ShowHero(true);
            Equip();
            floor.color = Color.white;
            float pan = Ease(Rise,Rise+.78f);
            height = Mathf.Lerp(3.8f,3.95f,pan);
            focus = Vector2.Lerp(Close+Vector2.up*.12f,Wide,pan);
            hero.StoryPose(Door-Mark);
            float rise = Ease(Rise+.28f,Walk-.12f);
            gate.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            Paint(gate,Door-Vector2.up*((1-rise)*3.5f),Vector2.one, Color.white);
            fx.Embers(Door,time-Rise,false);
            fx.Glow(Door+Vector2.up*rise,5,2+4*rise, new Color(1,.12f,.1f,.7f));
        }

        // Both routes meet here. No optional scene coroutine survives the first step.
        void StartWalk()
        {
            Beat = CottageBeat.Walk;
            hud.StoryLine("");
            hud.SetStatus("");
            memory.Hide();
            notice.enabled = drawing.enabled = drawingShadow.enabled = false;
            fx.Clear();
            floor.color = Color.white;
            ShowHero(true);
            Equip();
            hero.transform.position = Mark;
            hero.FaceGate(Door-Mark);
            gate.maskInteraction = SpriteMaskInteraction.None;
            gateMask.enabled = false;
            Paint(gate,Door,Vector2.one,Color.white);
            height = 3.95f;
            focus = Wide;
            time = 0;
        }

        bool WalkToGate(float dt)
        {
            time += dt;
            Vector2 path = Door-Mark;
            float u = Mathf.Clamp01(time*2.7f/path.magnitude);
            Move(Mark+path*u,path);
            height = Mathf.Lerp(3.95f,3.21f,u);
            focus = Vector2.Lerp(Wide,Door+Vector2.up*.62f,u);
            fx.Glow(Door+Vector2.up, 5,6,new Color(1,.14f,.12f,.7f));
            if (u<1) return false;
            hero.StoryPose(Vector2.up);
            return true;
        }

        public void Dispose()
        {
            if (root)
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
            memory.Dispose();
            fx.Dispose();
        }
    }
}
