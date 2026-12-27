using UnityEngine;

namespace DongHwa.Zone
{
<<<<<<< Updated upstream
    // 오두막에서 동화를 마친 뒤 일반 전투방과 마지막 보스방만 진행한다.
    public enum RoomType { Combat, Boss }

    public static class ZoneRules
    {
=======
<<<<<<< HEAD
    // 동화 구역 하나의 방 구성과 몬스터 수치(순수 계산만, 테스트: ZoneRulesTests).
    public static class ZoneRules
    {
        public const int MaxRooms = 37;
        public const int MaxAlive = 12;

        // 아래 공식의 room은 0부터 세는 시작 지점에서 이어지는 문 수. 방이 뒤로 갈수록 몬스터가 많고 강해진다.
=======
    // 오두막에서 동화를 마친 뒤 일반 전투방과 마지막 보스방만 진행한다.
    public enum RoomType { Combat, Boss }

    public static class ZoneRules
    {
>>>>>>> Stashed changes
        public const int MinRooms = 6, MaxRooms = 8; // 보스방 포함
        public const int MaxAlive = 4;

        public static RoomType[] Plan(System.Random rng)
        {
            var rooms = new RoomType[rng.Next(MinRooms, MaxRooms + 1)];
            rooms[^1] = RoomType.Boss;
            return rooms;
        }

        // 아래 공식의 room은 0부터 세는 방 번호. 방이 뒤로 갈수록 몬스터가 많고 강해진다.
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36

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
