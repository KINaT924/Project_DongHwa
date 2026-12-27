namespace DongHwa.Zone
{
    public enum RelicId
    {
        Apple, Whetstone, Hourglass, Bell, Thimble, Thorn, Buckle, Thread, Boots, Knot, Mirror, Glove, Heart, Napkin, Crown, Briar
    }

    // Selection cards, shop stock and carried relics use the same text.
    public static class Relics
    {
        public const int Count = 16;

        public static RelicId? Partner(RelicId item) => item switch
        {
            RelicId.Thimble=>RelicId.Glove, RelicId.Glove=>RelicId.Thimble,
            RelicId.Mirror=>RelicId.Briar, RelicId.Briar=>RelicId.Mirror,
            RelicId.Heart=>RelicId.Napkin, RelicId.Napkin=>RelicId.Heart,
            _=>null
        };

        public static string LinkEffect(RelicId item) => item switch
        {
            RelicId.Thimble or RelicId.Glove=>"반격 시 R 4초 단축",
            RelicId.Mirror or RelicId.Briar=>"잔상 피해 55%",
            RelicId.Heart or RelicId.Napkin=>"처치 회복 두 배",
            _=>""
        };

        public static LootGrade Grade(RelicId id) => id switch
        {
            RelicId.Apple or RelicId.Bell or RelicId.Thread or RelicId.Napkin => LootGrade.Common,
            RelicId.Whetstone or RelicId.Boots or RelicId.Thimble or RelicId.Heart or RelicId.Glove => LootGrade.Rare,
            RelicId.Hourglass or RelicId.Thorn or RelicId.Buckle or RelicId.Briar or RelicId.Crown => LootGrade.Unique,
            RelicId.Knot or RelicId.Mirror => LootGrade.Legendary,
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };

        public static string Form(RelicId id) => id switch
        {
            RelicId.Thimble or RelicId.Thorn or RelicId.Buckle or RelicId.Glove or RelicId.Mirror or RelicId.Briar => "망토",
            RelicId.Thread or RelicId.Boots => "단검",
            _ => "공통"
        };

        public static string Name(RelicId id) => id switch
        {
            RelicId.Mirror => "금이 간 거울",
            RelicId.Glove => "사냥꾼의 장갑",
            RelicId.Heart => "늑대의 심장",
            RelicId.Napkin => "핏빛 손수건",
            RelicId.Crown => "녹슨 왕관",
            RelicId.Briar => "검은 가시덩굴",
            RelicId.Apple => "말린 사과",
            RelicId.Whetstone => "묵은 숫돌",
            RelicId.Hourglass => "작은 모래시계",
            RelicId.Bell => "은방울",
            RelicId.Thimble => "할머니의 골무",
            RelicId.Thorn => "가시 단추",
            RelicId.Buckle => "사냥꾼의 버클",
            RelicId.Thread => "붉은 실타래",
            RelicId.Boots => "굽 닳은 장화",
            RelicId.Knot => "사냥꾼의 매듭",
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };

        public static string Description(RelicId id) => id switch
        {
            RelicId.Mirror => "망토 R을 쓴 자리에\n35% 피해의 잔상 공격",
            RelicId.Glove => "패링 반격 명중 시\nR 대기 시간 2초 단축",
            RelicId.Heart => "체력 35% 이하일 때\n공격 피해 +25%",
            RelicId.Napkin => "적 10마리 처치마다\n체력 4 회복",
            RelicId.Crown => "정예·지휘관·왕에게\n피해 +15%",
            RelicId.Briar => "망토 R 적중 시\n첫 적 주변에 가시 폭발",
            RelicId.Apple => "최대 체력 +10\n현재 체력 +10",
            RelicId.Whetstone => "두 형태의 기본 공격력 +1\n기술 피해에도 적용",
            RelicId.Hourglass => "다음에 쓰는 기술부터\n재사용 시간 10% 단축",
            RelicId.Bell => "전투방을 처음 정리할 때\n체력 4 회복",
            RelicId.Thimble => "패링 반격 명중 시\n다음 피해 30% 감소\n(중첩 불가)",
            RelicId.Thorn => "강격·쌍월 2단으로 둘 이상\n맞히면 각각 추가 피해 8",
            RelicId.Buckle => "강격·쌍월의\n충전 속도 15% 증가",
            RelicId.Thread => "후방 회피 후 2초 안에\n첫 찌르기 피해 40% 증가",
            RelicId.Boots => "단검 3타에 이은\n회수 베기 피해 30% 증가",
            RelicId.Knot => "기본 공격 3타 명중 시\n기술 대기 시간 0.6초 감소",
            _ => throw new System.ArgumentOutOfRangeException(nameof(id))
        };
    }
}
