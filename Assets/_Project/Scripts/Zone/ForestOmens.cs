using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using DongHwa.Common;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        RectTransform armory;
        Text armoryDetail;
        readonly Text[] bladeLabels=new Text[3];
        readonly Image[] bladeTabs=new Image[3];
        readonly RawImage[] bladeArt=new RawImage[3];
        readonly Image[] bladeLines=new Image[3];
        readonly Text[] bladeKey=new Text[3];
        int shownBlade=-1, lastOver=-1;
        bool shownPad;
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
        void TickArmory()
        {
            if(armory) armory.parent.gameObject.SetActive(player.Transformed);
            if(!player.Transformed) return;
            if(!armory)
            {
                hud.UseWoodsHud();
                player.ArmoryPointer=()=>PointedBlade()>=0;
                armory=Border(cottageUI,"Choose steel",0,-224,924,214);
                Label(armory,"숲에 들고 갈 검",0,74,404,40,26,Paper);
                VelvetInk.Rule(armory,74,126,254);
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
                Label(armory,"북쪽 가시문을 나서면 이번 시련의 무기가 정해집니다",0,-80,764,26,16,Dull);
            }
            var k=Keyboard.current;
            var pad=Gamepad.current;
            int style=player.BladeStyle;
            if(k?.zKey.wasPressedThisFrame==true) style=0;
            if(k?.xKey.wasPressedThisFrame==true) style=1;
            if(k?.cKey.wasPressedThisFrame==true) style=2;
            var mouse=Mouse.current;
            int over=PointedBlade();
            if(over>=0 && mouse.leftButton.wasPressedThisFrame)style=over;
            bool cycle=pad?.leftShoulder.wasPressedThisFrame==true;
            if(cycle) style=(style+1)%3;
            if(style!=player.BladeStyle && player.State==Player.ActionState.Free)
            {
                player.ChooseBlade(style);
                player.UsingGamepad=cycle;
                GameSound.Play("Steel",.3f,.85f+style*.23f);
            }
            if(shownBlade==player.BladeStyle && player.UsingGamepad==shownPad && over==lastOver) return;
            lastOver=over;
            shownPad=player.UsingGamepad;
            shownBlade=player.BladeStyle;
            for(int i=0;i<3;i++)
            {
                bool chosen=shownBlade==i;
                bool hover=over==i && !shownPad;
                bladeKey[i].text=shownPad?(chosen?"선택":""):i==0?"[Z]":i==1?"[X]":"[C]";
                bladeLabels[i].color=chosen?Gold:Paper;
                bladeTabs[i].color=chosen?new Color32(92,23,34,236):hover?new Color32(100,80,48,125):Color.clear;
                bladeArt[i].color=chosen||hover?Color.white:new Color(.78f,.78f,.81f);
                bladeLines[i].color=chosen?Gold:hover?Paper:Tin;
            }
            string skillKey=options.Label(2,shownPad);
            armoryDetail.text=(shownPad?"LB로 교체    ·    ":"")+(player.BladeStyle switch {
                1=>$"패링 직후   ·   [{options.Label(0,shownPad)}] 추격 반격    [{skillKey}] 강화 반격",
                2=>$"구르기 후 교차 베기   ·   세 번째 칼날 또는 [{skillKey}] 혈흔 폭발",
                _=>$"연타나 [{skillKey}] 2단 차징으로 자세 붕괴   ·   다음 일격 강화"
            });
        }

        readonly HashSet<int> resolvedOmens=new();
        static readonly string[] sites={"사냥꾼의 무덤","붉은 우물","할머니의 바구니","검은 제단","가죽 상인의 저울"};
        static readonly string[] actions={"묻힌 주머니를 꺼낸다","우물물을 마신다","천을 걷어낸다","꺼진 초에 불을 붙인다","저울에 손을 올린다"};
        int site=-1;
        float resultUntil;
        string resultText;
        public Vector2? OmenPosition {get;private set;}
        public string OmenHint {get;private set;}
        void SetOmen()
        {
            site=-1;
            resultUntil=0;
            OmenPosition=null;
            OmenHint=null;
            if(resolvedOmens.Contains(RoomIndex) || Camp.Site is ForestSite.Cottage or ForestSite.Abattoir or ForestSite.Churchyard) return;
            var room=Map.Rooms[RoomIndex];
            site=room.Kind switch {
                RoomKind.Shrine=>3,RoomKind.Cache=>room.Depth<8?2:room.Quiet?1:room.Variant%5,
                RoomKind.Rally=>4,RoomKind.Elite=>0,RoomKind.Crossing=>1,_=>-1
            };
            if(site<0) return;
            OmenPosition=WalkableDrop(new Vector2((room.Variant%2==0?1:-1)*3.1f,1.9f));
        }

        void DrawOmen()
        {
            bool visible=Open && OmenPosition.HasValue && !ChoosingReward && !WoodsModal && !ending;
            scenery?.ShowBargain(site,OmenPosition.GetValueOrDefault(),visible);
        }

        bool TickOmen()
        {
            OmenHint=Time.time<resultUntil ? resultText : null;
            if(!Open || InspectingLoot || OmenPosition is not Vector2 at ||
                Vector2.Distance(player.transform.position,at)>2.2f) return false;
            bool pad=player.UsingGamepad;
            OmenHint=$"[{VisitKey(pad)}] {actions[site]}    ·    [{(pad?"B":"우클릭")}] 지나친다";
            bool decline=Mouse.current?.rightButton.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true;
            if(!decline && !controls["Visit"].WasPressedThisFrame()) return false;
            resolvedOmens.Add(RoomIndex);
            OmenPosition=null;
            ShowGoal();
            var rnd=new System.Random(unchecked(journey.Seed*529+RoomIndex*859));
            int roll=rnd.Next(100);
            bool gain=roll<62;
            if(decline) resultText="손을 거두자 숲이 잠잠해졌다.";
            else if(gain && site is 2 or 3 && Rewards.ReserveRelic(RoomIndex+451,player.Relics,true) is RelicId item)
            {
                PlaceDrop(at,item,default,Relics.Grade(item));
                resultText="천 아래서 낯선 유물이 떨어졌다.";
            }
            else if(gain && site==1 && player.Hp<player.MaxHp)
            {
                float before=player.Hp;
                player.Heal(24);player.Fx.Mend(player.transform.position);
                resultText=$"붉은 물이 상처를 꿰맸다.   체력 +{player.Hp-before:0}";
            }
            else if(gain && site==4)
            {
                var kind=(RSkillKind)rnd.Next(4);
                PlaceDrop(at,null,kind,LootGrade.Unique);
                resultText="저울이 기울며 자줏빛 검술서가 떨어졌다.";
            }
            else if(gain)
            {
                int coins=rnd.Next(18,36);
                Rewards.FindCoins(coins);
                resultText=$"뼈 사이에서 동전이 굴러 나왔다.   +{coins} 골드";
            }
            else if(roll>=82 && Rewards.Gold>0)
            {
                int loss=Mathf.Min(Rewards.Gold,15);
                Rewards.FindCoins(-loss);
                resultText=$"보이지 않는 손이 주머니를 훑었다.   −{loss} 골드";
            }
            else
            {
                float before=player.Hp;
                player.SetHpRatio(Mathf.Max(1,before-12)/player.MaxHp);
                resultText=$"가시가 손목을 휘감았다.   체력 −{before-player.Hp:0}";
            }
            GameSound.Play(decline?"Step":gain?"Deal":"Fall",.36f,gain?1.1f:.85f);
            OmenHint=resultText;
            resultUntil=Time.time+3.1f;
            return true;
        }
    }
}
