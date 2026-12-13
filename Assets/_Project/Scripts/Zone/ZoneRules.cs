using UnityEngine;

namespace DongHwa.Zone
{
    // 방 종류. Combat = 몬스터를 모두 잡아야 출구가 열림, Rest = 체력 회복, Story = 주인공 합류, Boss = 구역 마지막.
    public enum RoomType { Combat, Rest, Story, Boss }

    // 동화 구역 하나의 방 구성과 몬스터 수치(순수 계산만, 테스트: ZoneRulesTests).
    // shortcut: 엘리트·상점 방은 아직 없다(보상·골드가 생기는 빌드 단계에서 추가). 수치는 임시 공식, 기획 수치표가 나오면 데이터로 옮긴다.
    public static class ZoneRules
    {
        public const int MinRooms = 8, MaxRooms = 10; // 구역 하나의 방 개수 범위(양 끝 포함)
        public const int MaxAlive = 4;                // 한 번에 화면에 살아 있을 수 있는 몬스터 수
        public const float RestHeal = 0.3f;           // 휴식 방 회복량 = 최대 체력 × 0.3

        // 이번 구역의 방 순서를 정한다. 방 수는 8~10개 중 무작위.
        // - 가운데(길이 / 2, 소수점 버림) = 스토리 방: 구역 주인공이 합류한다.
        // - 끝에서 두 번째 = 휴식 방, 마지막 = 보스 방.
        // - 나머지는 모두 전투 방(배열 기본값 Combat).
        // 예) 9개: 전 전 전 전 [스토리] 전 전 [휴식] [보스]
        public static RoomType[] Plan(System.Random rng)
        {
            var rooms = new RoomType[rng.Next(MinRooms, MaxRooms + 1)];
            rooms[rooms.Length / 2] = RoomType.Story;
            rooms[^2] = RoomType.Rest;
            rooms[^1] = RoomType.Boss;
            return rooms;
        }

        // 아래 공식의 room은 0부터 세는 방 번호. 방이 뒤로 갈수록 몬스터가 많고 강해진다.

        // 전투 방 몬스터 수 = 4 + 방 번호. (첫 방 4마리, 다섯째 방 8마리)
        public static int MonsterCount(int room) => 4 + room;
        // 몬스터 체력 = 30 × 1.1^방 번호. 방마다 10%씩 복리로 늘어난다. (첫 방 30, 다섯째 방 약 43.9)
        public static float MonsterHp(int room) => 30f * Mathf.Pow(1.1f, room);
        // 몬스터 공격력 = 6 × 1.08^방 번호. 방마다 8%씩 복리로 늘어난다. (첫 방 6, 다섯째 방 약 8.2)
        public static float MonsterDamage(int room) => 6f * Mathf.Pow(1.08f, room);
        // 보스 체력 = 같은 방 몬스터 체력 × 25.
        public static float BossHp(int room) => MonsterHp(room) * 25f;
        // 보스 공격력 = 같은 방 몬스터 공격력 × 2.
        public static float BossDamage(int room) => MonsterDamage(room) * 2f;
    }
}
