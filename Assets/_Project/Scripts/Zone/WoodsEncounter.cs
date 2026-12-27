using System;
using static DongHwa.Zone.PackRole;

namespace DongHwa.Zone
{
    // Fixed budgets per encounter. Returning via a side path never levels up its neighbours.
    public sealed class WoodsEncounter
    {
        public readonly string Title;
        public readonly PackRole[] Pack;
        public readonly int WaveBreak, Coins;
        public readonly bool Offer;
        public readonly int Healing;
        public int Count => Pack.Length;

        WoodsEncounter(string title, PackRole[] pack, int coins=0, int wave=0, bool offer=false, int healing=0)
        {
            Title=title;
            Pack=pack;
            Coins=coins;
            WaveBreak=wave;
            Offer=offer;
            Healing=healing;
        }

        public static WoodsEncounter For(TrialMap.Node room)
        {
            bool late=room.Depth>=8;
            // Repeat visits to the same biome use distinct squads. Rotate the
            // variation by seed without consuming the map's random stream.
            int v=room.Squad;
            var lead=(v&8)==0 ? Flanker : Hunter;
            string Name(params string[] names) => names[room.Ordinal%names.Length];
            var flank=(v&1)==0 ? Flanker : Hunter;
            var rear=(v&2)==0 ? Archer : Flanker;
            var support=(v&4)==0 ? Hunter : Archer;
            // Roles describe an opening formation, then a second angle of attack.
            // Do not split a family of wolves into individual timed arrivals.
            return room.Kind switch
            {
                RoomKind.Glade => new("핏빛 숲의 초입",new[]{Hunter}),
                RoomKind.Hunt when !late => new("핏빛 사냥터",new[]{Hunter,Hunter,Hunter,Flanker},5),
                RoomKind.Hunt => new(Name("들개의 목초지","갈퀴 소나무","빈 사냥터","검은 숯가마"),new[]{Hunter,flank,Hunter,Archer,Brute,Flanker,rear,Hunter},wave:4),
                RoomKind.Fork => new("찢긴 울타리",new[]{Flanker,Hunter,Hunter,Flanker,Hunter},10,offer:true),
                RoomKind.Ambush => late
                    ? new(room.RiverBend ? (room.Cell.x>0?"이끼 다리":"검은 징검돌") :
                        Name("매복 고개","숯장수의 길","올가미 숲","진흙 수레길","무너진 목책","가시 덤불","핏빛 고랑","마른 버들","찢긴 천막","갈라진 바퀴","물푸레 숲"),new[]{lead,Hunter,flank,Brute,Archer,Flanker,support,rear},wave:4)
                    : new(Name("안개 샛길","바람 고개"),new[]{Commander,Hunter,Flanker,flank,rear},5),
                RoomKind.Armor => late
                    ? new(Name("녹슨 흉벽","낡은 성루","무너진 성벽","무쇠 관문"),new[]{Commander,Brute,Hunter,flank,Archer,Flanker,Brute,Hunter},wave:4)
                    : new(Name("무쇠 발톱","기울어진 돌탑"),new[]{Brute,Hunter,flank,Flanker,Hunter},5),
                RoomKind.Patrol => late
                    ? new(CampField.CrossesStream(room) ? Name("물안개 나루","버들 개울","흰 돌 여울","까마귀 나루","핏물 둔치","두 갈래 물길","달빛 여울","녹슨 나루","늑대 물길","핏빛 냇가","버려진 나루") :
                        Name("낡은 보초막","버려진 망루","왕의 순찰로","그을린 마차길","쐐기 고개","밤의 초소","잿빛 오솔길","늑대 이빨길","부서진 보루","검은 망루","봉화 언덕"),new[]{Hunter,Hunter,Archer,Flanker,Brute,Hunter,rear,flank,support},wave:4)
                    : new(CampField.CrossesStream(room)?Name("낙엽 나루","보초의 여울"):Name("감시 초소","두 갈래 망루"),new[]{Hunter,Flanker,Archer,Hunter,Brute,flank},5,wave:3),
                RoomKind.Elite => late
                    ? new("뿔 무덤",new[]{Elite,Flanker,Hunter,rear,Elite,Brute,flank},wave:4,offer:true)
                    : new("사냥꾼의 덫",new[]{Elite,Hunter,Flanker,Hunter},15,offer:true),
                RoomKind.Cache when room.Quiet => new("우물가 빈터",Array.Empty<PackRole>()),
                RoomKind.Cache => late
                    ? new(Name("약초꾼의 솥","잊힌 약초밭","매듭진 뿌리","쓴풀 정원"),new[]{Archer,flank,Hunter,Hunter,rear,Brute},10,healing:24)
                    : new("할머니의 집",new[]{Flanker,Hunter,Flanker},10,healing:18),
                RoomKind.Rally => new("핏빛 도축장",new[]{Brute,Flanker,Hunter,Hunter,Archer,Flanker,Hunter},10,wave:3),
                RoomKind.Camp => new("사냥꾼의 야영지",new[]{Commander,Hunter,Flanker,Brute,Archer,Elite},10,offer:true),
                RoomKind.Shop => new("검은 로브의 상점",Array.Empty<PackRole>()),
                RoomKind.Crossing => new("잊힌 공동묘지",new[]{Hunter,Flanker,Archer,Hunter,Brute,Flanker,Hunter},wave:4),
                RoomKind.Shrine => new("버려진 제단",new[]{Elite,Flanker,Hunter,Brute,Hunter},offer:true,healing:25),
                RoomKind.Vanguard => new("왕의 근위대",new[]{Brute,Flanker,Hunter,Archer,Elite,Brute,Hunter,flank},wave:4,offer:true),
                _ => null
            };
        }

        public static float Health(PackRole role,int depth)
        {
            // The unmodified greatsword deals 26, 55 and 96 cumulative damage.
            // Regular targets stay within two or three hits even at the last fork.
            int tier=Math.Min(3,depth/4);
            return role switch
            {
                Commander => 142+7*Math.Min(depth,10),
                Elite => 145+15*tier,
                Brute => 75+5*tier,
                Archer => 42+3*tier,
                Flanker => 50+4*tier,
                _ => 43+3*tier
            };
        }

        public static float Power(PackRole role,int depth)
        {
            int tier=Math.Min(3,depth/4);
            return role switch
            {
                Commander => 8+tier,
                Elite => 9+tier,
                Brute => 8+tier,
                Archer => 5+tier,
                _ => 4+tier
            };
        }

        public static string Tip(PackRole role) => role switch
        {
            Archer => "붉은 조준선을 피해 수레나 바위 뒤로 이동하자",
            Flanker => "푸른 천을 두른 늑대가 옆을 노린다",
            Brute => "철갑 늑대의 돌진은 쳐내거나 옆으로 피하자",
            Elite => "뿔 늑대는 방향을 틀어 한 번 더 뛴다",
            Commander => "뿔나팔을 들면 공격해 소집을 끊자",
            _ => null
        };
    }
}
