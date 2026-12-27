using System.Collections;
using DongHwa.Common;
using DongHwa.Tutorial;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    public sealed class TrialHall : MonoBehaviour
    {
        [SerializeField] internal Camera cam;
        [SerializeField] internal SpriteRenderer hero;
        [SerializeField] internal SpriteRenderer room;
        [SerializeField] internal Image fade;
        [Header("시련 진행 / 두 옵션을 끄면 무작위 세 동화와 최종 시련")]
        [Tooltip("어느 카드 위치를 골라도 처음 공개되는 동화를 빨간 망토로 고정")]
        [SerializeField] bool redHoodFirst=true;
        [Tooltip("첫 장의 왕을 쓰러뜨리면 데모 완료. 끄면 남은 두 장과 최종 시련으로 이어짐")]
        [SerializeField] bool endDemoAfterFirst=true;
        [SerializeField] string nextScene="Run";

        enum Entry { Return, Wounded, Skip }
        static Entry entry;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEntry() => entry=Entry.Return;
        internal static void EnterFromTrail(string scene,bool skip)
        {
            entry=skip ? Entry.Skip : Entry.Wounded;
            SceneManager.LoadScene(scene);
        }
        public enum Moment { Collapse, Blackout, Wake, Call, Explain, Choose, Reveal, Ready, Enter }
        public Moment State { get; private set; }
        public TrialDeck Deck { get; private set; }
        public bool Healed { get; private set; }
        readonly System.Random random = new();
        GameplayInput input;
        StrideView stride;
        GameObject hint, next;
        [Header("방과 카드 배치 · Hero는 쓰러지는 위치")]
        [SerializeField] internal Transform tableStand;
        [SerializeField] internal CardTable table;
        [SerializeField] internal HallAtmosphere atmosphere;
        VisionVeil veil;
        SpeechBalloon speech;
        bool advance;
        StoryViewport viewport;
        Vector2 lastPointer;
        int navigation;
        float repeatAt;
        const float RepeatDelay=.35f, RepeatPeriod=.14f;
        Vector3 floor, cameraStart;
        float wide;

        void Awake()
        {
            // Keep the perspective and card positions under the same camera.
            if(cam.TryGetComponent<PixelPerfectCamera>(out var pixelCamera)) pixelCamera.enabled=false;
            viewport=new StoryViewport(fade.GetComponentInParent<Canvas>());
            input=new GameplayInput();
            stride=new StrideView(hero);
            Deck=new TrialDeck(random,redHoodFirst);
            floor=hero.transform.position;
            cameraStart=cam.transform.position;
            wide=cam.orthographicSize;
            atmosphere.Bind(room);
            table.Bind(fade,Deck,endDemoAfterFirst);
            fade.color=Color.black;
            var previous=TrialJourney.Current;
            var old=previous?.Outcome;
            TrialJourney.Reset();
            var start=entry;
            ResetEntry();
            if(start!=Entry.Return)
            {
                // The first line is interactive even while the corners of the room are still dark.
                veil=VisionVeil.Create(fade);
                hint=SkipHint.Create(fade);
                next=SkipHint.Create(fade,true);
                next.SetActive(false);
                speech=SpeechBalloon.Create(fade);
                StartCoroutine(start==Entry.Wounded ? Arrival() : Briefing());
            }
            else
            {
                Choose(old switch {
                    TrialResult.Defeat=>"시련에 실패했다.   다시 세 장을 뽑아라.",
                    TrialResult.DemoClear=>TrialDeck.Title(previous.Story)+"  ·  데모 완료     다시 도전하려면 세 장을 고르세요",
                    TrialResult.DungeonClear=>"마지막 시련을 넘어섰다.     새로운 여정을 시작할 수 있다.",
                    _=>null
                });
            }
        }
        void OnDestroy()
        {
            atmosphere?.Dispose();
            stride?.Dispose();
            input?.Dispose();
        }
        void LateUpdate()
        {
            atmosphere.Flicker(Time.time);
            // Keep the felt and overlaid cards aligned on wide and tall displays.
            viewport.Apply(cam);
        }
        void Frame(float close)
        {
            var shift = (Vector2)(floor-cameraStart) + Vector2.up*.68f;
            cam.transform.position=cameraStart+(Vector3)(shift*close);
            cam.orthographicSize=wide*(1-close*.5f);
            table.Frame(wide/cam.orthographicSize,shift*close*(360f/wide));
        }
        IEnumerator Arrival()
        {
            State = Moment.Collapse;
            Frame(1);
            hero.transform.position = floor;
            // Carry the doorway's darkness through the cut. Her knees buckle,
            // then the last light disappears as her shoulder meets the floor.
            bool landed = false;
            for (float t = 0; t < 1.12f; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / .85f);
                float fall = u * (.62f + .38f * u);
                stride.DrawCollapse(fall);
                if (!landed && fall >= .74f)
                {
                    GameSound.Play("Fall", .7f);
                    landed = true;
                }
                float dim = Mathf.SmoothStep(0, 1, (t - .57f) / .55f);
                veil.Open(Mathf.Lerp(0, -44, fall), 350 - 55 * dim, 270 - 160 * dim, .5f);
                fade.color = new Color(0, 0, 0, .28f + .16f * fall + .56f * dim);
                yield return null;
            }
            stride.DrawCollapse(1);
            fade.color = Color.black;
            State = Moment.Blackout;
            yield return new WaitForSeconds(3);

            State = Moment.Wake;
            Healed = true;
            for (float t = 0; t < 2.1f; t += Time.deltaTime)
            {
                // A tentative slit, one reflex blink, then a sustained opening.
                float blink = Mathf.SmoothStep(0, 1, t / .42f) * Mathf.SmoothStep(1, .14f, (t - .42f) / .2f);
                float sight = Mathf.SmoothStep(0, 1, (t - .62f) / .84f);
                float open = Mathf.Lerp(.21f * blink, 1, sight);
                float rise = Mathf.SmoothStep(0, 1, (t - 1.13f) / .93f);
                stride.DrawCollapse(1 - rise, true);
                veil.Open(Mathf.Lerp(-44, 28, rise), 250 + open * 160, open * 248, Mathf.Lerp(.78f, .55f, open));
                fade.color = new Color(0, 0, 0, 1 - Mathf.Lerp(.65f * blink, 1, sight));
                yield return null;
            }
            stride.Reset(Vector2.up);
            for (float t = 0; t < .25f; t += Time.deltaTime)
            {
                stride.Draw(Vector2.left + Vector2.down, Vector2.zero, Time.deltaTime * .55f);
                yield return null;
            }
            yield return Line(true, "……내 팔.\n상처가 사라졌어.", 2.05f);
            yield return Knock();
            yield return Briefing();
        }

        IEnumerator Knock()
        {
            State = Moment.Call;
            GameSound.Play("Call", 1f);
            bool called = false, stepped = false;
            for (float t = 0; t < 2.62f; t += Time.deltaTime)
            {
                // The first knock is heard in the dark. Follow the sound up
                // to the lifting glove in time for the second impact.
                float pull = 1 - Mathf.Clamp01(t / 1.08f);
                Frame(pull * pull * pull);
                if (t < 1.08f)
                {
                    float light = Mathf.SmoothStep(0, 1, t / 1.08f);
                    float lookUp = Mathf.SmoothStep(0, 1, t / .32f);
                    veil.Open((28 + 59 * lookUp) * (1 - light), 410 + 900 * light,
                        248 + 204 * lookUp + 420 * light, .55f + .17f * light);
                    table.Spread(0, atmosphere.Knock(t));
                }
                else veil.Hide();

                var before = (Vector2)hero.transform.position;
                float walk = Mathf.SmoothStep(0, 1, (t - .65f) / .46f);
                hero.transform.position = Vector3.Lerp(floor,tableStand.position,walk);
                if (t >= .09f) stride.Draw(Vector2.up, (Vector2)hero.transform.position - before, Time.deltaTime * .56f);
                if (!stepped && walk > .4f)
                {
                    stepped = true;
                    GameSound.Play("Step", .17f, .95f);
                }
                if (t >= .57f)
                {
                    if (!called)
                    {
                        called = true;
                        advance = false;
                        speech.Say(false, "이봐. 정신이 드나?");
                        next.SetActive(true);
                    }
                    speech.Reveal(Mathf.Min((t - .57f) / .16f, (2.62f - t) / .14f));
                    if (advance && t >= 1.14f) break;
                }
                yield return null;
            }
        }

        IEnumerator Line(bool girl, string words, float duration, bool lookBack = false)
        {
            advance = false;
            speech.Say(girl, words, State == Moment.Wake);
            next.SetActive(true);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                speech.Reveal(Mathf.Min(t / .16f, (duration - .06f - t) / .14f));
                if (lookBack && t > .68f)
                    stride.Draw(girl ? Vector2.left + Vector2.down : Vector2.up, Vector2.zero, Time.deltaTime * .48f);
                if (advance && t > .16f) break;
                yield return null;
            }
            if (lookBack && !girl) LookAtDealer();
            speech.Hide();
            next.SetActive(false);
        }

        void LookAtDealer()
        {
            stride.Reset(Vector2.up);
            stride.Draw(Vector2.up, Vector2.zero, 0);
        }

        void Seated()
        {
            Healed = true;
            hero.transform.position = tableStand.position;
            LookAtDealer();
            Frame(0);
            atmosphere.Rest();
            if (veil) veil.Hide();
            if (speech) speech.Hide();
            fade.color = Color.clear;
        }

        IEnumerator Briefing()
        {
            State = Moment.Explain;
            Seated();
            SkipHint.AtTable(hint);
            table.Spread(0);
            yield return Line(true, "……당신이 제 팔을\n고쳐 주신 건가요?", 2.55f);
            yield return Line(false, "그래. 여긴 시련의 던전.\n나는 이곳의 운영자라네.", 2.95f);
            yield return Line(true, "잠깐 몸을 숨기려던 것뿐이에요.\n이만 돌아갈게요.", 2.9f, lookBack: true);
            yield return Line(false, "그 문은 이쪽에선 안 열려.\n나가는 길은 여기 있네.", 3f, lookBack: true);
            yield return Line(false, "카드 한 장에 동화 한 편.\n뽑는 순서대로 들어가게 될 걸세.", 3f);
            yield return Line(false, "그 안에선 자네가\n이야기의 주인공과 하나가 되지.", 2.85f);
            yield return Line(true, "……제가 그 아이들 대신\n시련을 겪는 건가요?", 2.75f);
            yield return Line(false, "그래. 세 이야기를 마치고\n마지막 시련의 주인을 쓰러뜨리게.", 3.35f);

            // A line advance can start the deal early, but never jumps to its last
            // frame or selects a card. The hand opens as soon as the fan settles.
            advance = false;
            speech.Say(false, "그때 문이 열릴 걸세.\n자, 그 손으로 세 장을 뽑게.");
            next.SetActive(true);
            for (float t = 0; t < 1.65f; t += Time.deltaTime)
            {
                speech.Reveal(t / .16f);
                if (advance && t >= .16f) break;
                yield return null;
            }
            next.SetActive(false);
            GameSound.Play("Deal", .55f);
            for (float t = 0; t < .92f; t += Time.deltaTime)
            {
                table.Spread(t / .92f);
                speech.Reveal((.92f - t) / .14f);
                yield return null;
            }
            Choose(null);
        }

        void Choose(string result)
        {
            DongHwa.Zone.TitleFolio.SawTable();
            if (hint) Destroy(hint);
            if (next) Destroy(next);
            Seated();
            // The lower half of the view becomes the player's hand of cards.
            hero.gameObject.SetActive(false);
            table.Spread(1);
            table.PickMode(result);
            lastPointer = Mouse.current?.position.ReadValue() ?? Vector2.zero;
            State = Moment.Choose;
        }
        IEnumerator Reveal(int place)
        {
            State=Moment.Reveal;
            GameSound.Play("Draw", .57f, 1 + Deck.Order.Count * .025f);
            for(float t=0;t<.48f;t+=Time.deltaTime)
            {
                table.Flip(place,t/.48f);
                yield return null;
            }
            table.Flip(place,1);
            if(Deck.Complete)
            {
                for(float t=0;t<.32f;t+=Time.deltaTime)
                {
                    table.Present(t/.32f);
                    yield return null;
                }
                table.Present(1);
            }
            table.PickMode();
            State=Deck.Complete ? Moment.Ready : Moment.Choose;
            // Keep the auto-focus if the cursor stayed put. A cursor that moved
            // during the flip should already point to the intended next card.
            navigation=Direction();
            repeatAt=Time.unscaledTime+RepeatDelay;
            TrackPointer(false,false);
        }
        IEnumerator Enter()
        {
            State=Moment.Enter;
            TrialJourney.Begin(Deck,endDemoAfterFirst,random.Next());
            TrialJourney.Current.Gamepad=input["Interact"].activeControl?.device is Gamepad;
            GameSound.Play("Draw", .26f, .91f);
            yield return table.LiftFirst(fade);
            SceneManager.LoadScene(nextScene);
        }
        int Direction()
        {
            var keys=Keyboard.current;
            var pad=Gamepad.current;
            bool left=keys?.leftArrowKey.isPressed==true || pad?.dpad.left.isPressed==true;
            bool right=keys?.rightArrowKey.isPressed==true || pad?.dpad.right.isPressed==true;
            float x=left!=right ? (left ? -1 : 1) : input.Movement.x;
            if(x>.50f || (navigation==1 && x>.30f)) return 1;
            if(x<-.50f || (navigation==-1 && x<-.30f)) return -1;
            return 0;
        }

        bool Navigate()
        {
            int direction=Direction();
            bool changed=direction!=navigation;
            navigation=direction;
            if(direction==0 || (!changed && Time.unscaledTime<repeatAt)) return false;
            table.Move(direction);
            repeatAt=Time.unscaledTime+(changed ? RepeatDelay : RepeatPeriod);
            return true;
        }

        bool TrackPointer(bool click,bool usingKeys)
        {
            var mouse=Mouse.current;
            if(mouse==null)return false;
            Vector2 p=mouse.position.ReadValue();
            // Ignore a one-pixel drift over a parked card after a pad move.
            bool moved=(p-lastPointer).sqrMagnitude>=4;
            if(!click && State!=Moment.Ready && !usingKeys && !moved)return false;
            lastPointer=p;
            if(!click && usingKeys && State==Moment.Choose)return false;
            return table.Point(p) && click;
        }

        void Update()
        {
            if(State==Moment.Reveal||State==Moment.Enter)return;
            bool confirm=input.InteractPressed;
            var mouse=Mouse.current;
            bool click=mouse!=null&&mouse.leftButton.wasPressedThisFrame;
            var pad=Gamepad.current;
            if(click || Keyboard.current?.anyKey.wasPressedThisFrame==true)
                table.Instructions(false);
            else if(pad!=null && (pad.buttonSouth.wasPressedThisFrame || pad.dpad.left.isPressed ||
                pad.dpad.right.isPressed || Mathf.Abs(pad.leftStick.x.ReadValue())>.5f))
                table.Instructions(true);
            if(State!=Moment.Choose&&State!=Moment.Ready)
            {
                if(input["Skip"].WasPressedThisFrame())
                {
                    StopAllCoroutines();
                    if(State==Moment.Explain) Choose(null);
                    else StartCoroutine(Briefing());
                }
                else if(confirm||click)advance=true;
                return;
            }
            bool overReturn=mouse!=null && table.OverReturn(mouse.position.ReadValue());
            if((click && overReturn) || Keyboard.current?.escapeKey.wasPressedThisFrame==true ||
                pad?.buttonEast.wasPressedThisFrame==true)
            {
                State=Moment.Enter;
                SceneManager.LoadScene("Title");
                return;
            }
            bool moved=State==Moment.Choose && Navigate();
            confirm |= TrackPointer(click,moved || confirm);
            if(!confirm)return;
            if(State==Moment.Ready) StartCoroutine(Enter());
            else if(Deck.Draw(table.Focus)) StartCoroutine(Reveal(table.Focus));
        }
    }
}
