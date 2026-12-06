using UnityEngine;

namespace DongHwa.MainField
{
    // 스테이지 인덱스(0부터) → 표기와 몬스터 구성. 챕터의 마지막 스테이지는 보스전이다.
    // shortcut: 밸런스 수치는 임시 공식, 기획 수치표가 나오면 데이터(ScriptableObject)로 옮긴다.
    public static class StageRules
    {
        public const int StagesPerChapter = 10;
        public const int MaxAlive = 4;

        public static string Label(int index) => $"{index / StagesPerChapter + 1}-{index % StagesPerChapter + 1}";
        public static bool IsBoss(int index) => index % StagesPerChapter == StagesPerChapter - 1;

        public static int MonsterCount(int index) => IsBoss(index) ? 1 : 8 + index / StagesPerChapter * 2;
        public static float MonsterHp(int index) => 30f * Mathf.Pow(1.12f, index);
        public static float MonsterDamage(int index) => 5f * Mathf.Pow(1.10f, index);
        public static float BossHp(int index) => MonsterHp(index) * 20f;
        public static float BossDamage(int index) => MonsterDamage(index) * 2f;
    }
}
