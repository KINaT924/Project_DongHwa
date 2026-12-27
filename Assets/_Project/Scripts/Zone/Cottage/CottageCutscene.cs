using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        enum AltarPhase { None, Waking, Explore, Choosing, Binding }
        AltarPhase altarPhase;
        CottageAltar altar;
        Text altarHint,altarKeys;
        int offering;
        float beatTime;
        Rect cottageBounds;
        float cottageSize;
        Vector3 cottageCamera;
        public static readonly Vector2 AltarFront=new(0,-1.4f);

        void BeginAltar()
        {
            cottageSize=follow.orthographicSize;
            cottageCamera=follow.transform.position;
            altar=new CottageAltar(furniture,player.Fx.Pixel);
            hud.UseWoodsHud();
            altarHint=Label(cottageUI,"",0,-294,860,46,22,Paper);
            altarPhase=AltarPhase.Waking;
            player.InStory=true;
            cottageBounds=player.WalkBounds.Value;
            var floor=cottageBounds;
            floor.yMax=furniture.Front.y;
            player.WalkBounds=floor;
            player.transform.position=ClampToRoom(player.transform.position,floor);
            exit.enabled=false;
            bookUntil=0;
        }

        static float EaseAltar(float t,float start,float end)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        void FrameAltar()
        {
            bool wake=altarPhase==AltarPhase.Waking, bind=altarPhase==AltarPhase.Binding;
            float t=beatTime;
            float zoom=wake?1-EaseAltar(t,1.47f,2.74f):
                bind?EaseAltar(t,0,.56f)*(1-EaseAltar(t,2.18f,2.93f)):0;
            Vector2 feet=player.transform.position;
            Vector2 center=Vector2.Lerp(cottageCamera,feet+Vector2.up,zoom);
            float size=Mathf.Lerp(cottageSize,1.85f,zoom);
            follow.orthographicSize=size;
            follow.transform.position=new Vector3(center.x,center.y,cottageCamera.z);
            altar.Draw(feet,center,size,wake?t:-1,bind?t-.53f:-1,
                altarPhase==AltarPhase.Choosing || bind?offering:-1);
        }

        bool TickAltar()
        {
            beatTime+=Time.deltaTime;
            var visit=controls["Visit"];
            if(altarPhase==AltarPhase.Waking)
            {
                player.StoryPose(beatTime<1.78f?Vector2.down:beatTime<2.17f?Vector2.left:
                    beatTime<2.65f?Vector2.right:Vector2.up,false);
                if(beatTime>=3.48f)
                {
                    altarPhase=AltarPhase.Explore;
                    ReleasePlayer();
                }
                return true;
            }
            if(altarPhase==AltarPhase.Explore)
            {
                Vector2 feet=player.transform.position;
                bool near=furniture.IsNear(feet);
                altarHint.text=near?$"[{(player.UsingGamepad?"RB":"F")}]   제단의 검 살펴보기":
                    $"[{(player.UsingGamepad?"왼쪽 스틱":options.MovementLabel)}]   위쪽 제단으로 다가가세요";
                if(near && controls.VisitPressed && player.State==Player.ActionState.Free)
                {
                    player.UsingGamepad=visit.activeControl?.device is Gamepad;
                    player.InStory=true;
                    player.StoryPose(Vector2.up,false);
                    altarHint.text="";
                    altarPhase=AltarPhase.Choosing;
                    offering=furniture.Closest(feet.x);
                    ShowChoices();
                }
                return true;
            }
            if(altarPhase==AltarPhase.Choosing)
            {
                var k=Keyboard.current;
                var g=Gamepad.current;
                bool cancel=k?.escapeKey.wasPressedThisFrame==true || g?.buttonEast.wasPressedThisFrame==true;
                if(cancel)
                {
                    armory.parent.gameObject.SetActive(false);
                    altarPhase=AltarPhase.Explore;
                    ReleasePlayer();
                    return true;
                }
                bool left=g?.dpad.left.wasPressedThisFrame==true || g?.leftStick.left.wasPressedThisFrame==true;
                bool right=g?.dpad.right.wasPressedThisFrame==true || g?.leftStick.right.wasPressedThisFrame==true;
                int change=left || k?.leftArrowKey.wasPressedThisFrame==true || k?.aKey.wasPressedThisFrame==true?-1:
                    right || k?.rightArrowKey.wasPressedThisFrame==true || k?.dKey.wasPressedThisFrame==true?1:0;
                if(change!=0)
                {
                    player.UsingGamepad=left || right;
                    offering=(offering+3+change)%3;
                    GameSound.Play("Steel",.22f,.85f+offering*.23f);
                }
                int hit=PointedBlade();
                bool click=hit>=0 && Mouse.current.leftButton.wasPressedThisFrame;
                bool accept=g?.buttonSouth.wasPressedThisFrame==true;
                if(click || accept || controls.VisitPressed)
                {
                    if(click)offering=hit;
                    player.UsingGamepad=!click && (accept || visit.activeControl?.device is Gamepad);
                    armory.parent.gameObject.SetActive(false);
                    altarPhase=AltarPhase.Binding;
                    beatTime=0;
                    player.StoryPose(Vector2.down,false);
                    GameSound.Play("Draw",.46f,.86f);
                }
                else DrawChoices();
                return true;
            }
            if(beatTime>=1.52f && !player.Transformed)
            {
                player.InStory=false;
                player.Slots.Join(form);
                player.SelectSlot(0,true);
                player.CommitBlade(offering);
                player.InStory=true;
                player.StoryPose(Vector2.down,false);
                GameSound.Play("Steel",.42f,.85f+offering*.23f);
            }
            if(beatTime>=3)
            {
                ReleasePlayer();
                player.WalkBounds=cottageBounds;
                exit.enabled=true;
                passages.Set(0,PassageView.Mark.Home);
                // The forest HUD that reads RoomCaption is only created beyond the door.
                altarHint.text="북쪽 가시 문으로 나가기";
                hud.SetRoom(altarHint.text);
                follow.orthographicSize=cottageSize;
                DisposeAltar(keepHint:true);
            }
            return true;
        }

        void ReleasePlayer()
        {
            player.RoomCleared();
            player.InStory=false;
        }

        void DisposeAltar(bool keepHint=false)
        {
            if(!keepHint && altarHint) Destroy(altarHint.gameObject);
            if(altar==null)return;
            altar.Dispose();
            altar=null;
            altarPhase=AltarPhase.None;
            if(armory)Destroy(armory.parent.gameObject);
        }

        RectTransform armory;
        Text armoryDetail;
        readonly Text[] bladeLabels=new Text[3];
        readonly Image[] bladeTabs=new Image[3];
        readonly RawImage[] bladeArt=new RawImage[3];
        readonly Image[] bladeLines=new Image[3];
        readonly Text[] bladeKey=new Text[3];
        int PointedBlade()
        {
            var mouse=Mouse.current;
            if(!armory || !armory.gameObject.activeInHierarchy || mouse==null)return -1;
            var canvas=armory.GetComponentInParent<Canvas>();
            var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            for(int i=0;i<3;i++)
                if(RectTransformUtility.RectangleContainsScreenPoint(bladeTabs[i].rectTransform,mouse.position.ReadValue(),camera))
                    return i;
            return -1;
        }
        void ShowChoices()
        {
            if(!armory)
            {
                armory=Border(cottageUI,"Choose steel",0,-224,924,214);
                Label(armory,"동화할 검을 고르세요",0,74,404,40,26,Paper);
                VelvetInk.Rule(armory,74,154,226);
                string[] titles={"대검","한손검","쌍검"};
                string[] strengths={"자세 붕괴","패링 반격","혈흔 폭발"};
                for(int i=0;i<3;i++)
                {
                    var tab=bladeTabs[i]=Box(armory,"Blade choice",278*(i-1),10,266,82,Color.clear);
                    bladeArt[i]=VelvetInk.Print(tab.transform,VelvetInk.Blades,i,-80,0,72);
                    bladeLabels[i]=Label(tab.transform,titles[i],16,14,104,36,22,Paper,TextAnchor.MiddleLeft);
                    Label(tab.transform,strengths[i],35,-14,142,26,16,Dull,TextAnchor.MiddleLeft);
                    bladeKey[i]=Label(tab.transform,"",97,14,56,27,16,Gold);
                    bladeLines[i]=Box(tab.transform,"Inlaid edge",0,-40,266,2,Gold);
                }
                armoryDetail=Label(armory,"",0,-53,830,32,17,Paper);
                altarKeys=Label(armory,"",0,-80,764,26,16,Dull);
            }
            armory.parent.gameObject.SetActive(true);
            DrawChoices();
        }

        void DrawChoices()
        {
            int over=PointedBlade();
            bool shownPad=player.UsingGamepad;
            altarKeys.text=(shownPad?"← →  선택    A / RB  확정    B  취소":"← →  선택    F / 클릭  확정    Esc  취소")+
                "       ·       확정하면 이번 판에는 바꿀 수 없습니다";
            for(int i=0;i<3;i++)
            {
                bool chosen=offering==i;
                bool hover=over==i && !shownPad;
                bladeKey[i].text=chosen?"선택":"";
                bladeLabels[i].color=chosen?Gold:Paper;
                bladeTabs[i].color=chosen?new Color32(92,23,34,236):hover?new Color32(100,80,48,125):Color.clear;
                bladeArt[i].color=chosen||hover?Color.white:new Color(.78f,.78f,.81f);
                bladeLines[i].color=chosen?Gold:hover?Paper:Tin;
            }
            string skillKey=options.Label(2,shownPad);
            armoryDetail.text=(offering switch {
                1=>$"패링 직후   ·   [{options.Label(0,shownPad)}] 추격 반격    [{skillKey}] 강화 반격",
                2=>$"구르기 후 교차 베기   ·   세 번째 칼날 또는 [{skillKey}] 혈흔 폭발",
                _=>$"연타나 [{skillKey}] 2단 차징으로 자세 붕괴   ·   다음 일격 강화"
            });
        }
    }
}
