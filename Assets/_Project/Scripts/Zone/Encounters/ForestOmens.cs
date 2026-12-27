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
            if(!decline && !controls.VisitPressed) return false;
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
