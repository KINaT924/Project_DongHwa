using System.Collections.Generic;

namespace DongHwa.Zone
{
    // 이번 판에서 만난 주인공 목록과 변신 규칙(순수 계산만, 테스트: ZoneRulesTests). Player가 하나 들고 있다.
    // - 주인공은 최대 3명, 만난 순서대로 슬롯 1~3에 들어간다.
    // - 다른 슬롯을 고르면 그 주인공으로 바로 바뀐다. 변신 유지 시간 제한은 없다.
    // - 지금 변신한 슬롯을 다시 고르면 기본 캐릭터로 돌아온다(이건 쿨타임 없음).
    // - 떠난 주인공(해제했거나 다른 주인공으로 바꿨음)은 그때부터 20초 동안 다시 고를 수 없다.
    public class HeroSlots
    {
        public const int Max = 3;
        public const float RepickCooldown = 20f; // 떠난 주인공을 다시 고를 수 있기까지(초)

        readonly List<CharacterData> heroes = new();
        // 주인공별로 "이 시각 이후에 다시 고를 수 있음"(게임 시간, 초).
        readonly Dictionary<CharacterData, float> readyAt = new();

        public IReadOnlyList<CharacterData> Heroes => heroes;

        // 주인공을 빈 슬롯에 넣는다. 이미 있거나, 슬롯이 꽉 찼거나, null이면 넣지 않고 false.
        public bool Join(CharacterData hero)
        {
            if (!hero || heroes.Contains(hero) || heroes.Count >= Max) return false;
            heroes.Add(hero);
            return true;
        }

        // 슬롯과 쿨타임 기록을 모두 비운다(새 판 시작).
        public void Clear()
        {
            heroes.Clear();
            readyAt.Clear();
        }

        // 이 주인공을 다시 고를 수 있을 때까지 남은 시간(초). 고를 수 있으면 0.
        // 계산: readyAt - now (readyAt이 없거나 이미 지났으면 0).
        public float Remaining(CharacterData hero, float now) =>
            readyAt.TryGetValue(hero, out var t) && t > now ? t - now : 0;

        // 슬롯 번호(0부터)를 골랐을 때 변신할 수 있는지 판정한다.
        // current: 지금 변신한 주인공(기본 캐릭터면 null). now: 지금 게임 시각.
        // 성공하면 true, next에 바뀔 주인공(null = 기본 캐릭터로 돌아감)을 넣고,
        // 지금 주인공(current)에게는 "now + 20초"까지 다시 못 고르는 쿨타임을 건다.
        // 실패(빈 슬롯, 고른 주인공이 아직 쿨타임 중)하면 false이고 아무것도 바뀌지 않는다.
        public bool TrySelect(int slot, CharacterData current, float now, out CharacterData next, bool freeSwap=false)
        {
            next = null;
            if (slot < 0 || slot >= heroes.Count) return false;
            var hero = heroes[slot];
            if (hero != current)
            {
                if (!freeSwap && Remaining(hero, now) > 0) return false;
                next = hero;
            }
            if (freeSwap)
            {
                readyAt.Remove(hero);
                if (current) readyAt.Remove(current);
            }
            else if (current) readyAt[current] = now + RepickCooldown;
            return true;
        }
    }
}
