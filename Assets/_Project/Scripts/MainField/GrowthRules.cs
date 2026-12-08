using UnityEngine;

namespace DongHwa.MainField
{
    // 골드 획득, 스탯 강화, 오프라인 보상 공식.
    // shortcut: 밸런스 수치는 임시 공식, 기획 수치표가 나오면 데이터(ScriptableObject)로 옮긴다.
    public static class GrowthRules
    {
        public const float OfflineRate = 0.3f;          // 온라인 획득량 대비
        public const float OfflineMaxSeconds = 12 * 3600f;
        const float KillsPerMinute = 20f;               // 오프라인 계산용 분당 처치 기대값

        public static float Attack(int level) => 10f + 3f * level;
        public static float MaxHp(int level) => 100f + 20f * level;
        public static double UpgradeCost(int level) => System.Math.Floor(20 * System.Math.Pow(1.15, level));

        // 동화율: 캐릭터 조각 5개마다 1단계, 단계마다 변신 유지 시간이 늘어난다.
        // shortcut: 단계당 +3초는 임시값(기획 미정), 수치표가 나오면 교체.
        public const int FragmentsPerFairyLevel = 5;
        public const float BaseTransformSeconds = 15f;
        const float TransformSecondsPerLevel = 3f;

        public static int FairyLevel(int fragments) => Mathf.Max(0, fragments) / FragmentsPerFairyLevel;
        public static float TransformDuration(int fragments) => BaseTransformSeconds + TransformSecondsPerLevel * FairyLevel(fragments);

        public static double GoldPerKill(int stageIndex) =>
            System.Math.Round(5 * System.Math.Pow(1.1, stageIndex)) * (StageRules.IsBoss(stageIndex) ? 10 : 1);

        // 최고 클리어 스테이지의 분당 기대 골드 × 경과 시간(최대 12시간) × 30%.
        // 실제 플레이 평균 대신 고정 공식을 써서, 종료 직전 고효율 파밍으로 부풀릴 수 없게 한다.
        public static double OfflineGold(int bestClearedStage, double elapsedSeconds)
        {
            if (bestClearedStage < 0 || elapsedSeconds <= 0) return 0; // 시계를 뒤로 돌린 경우 포함
            double minutes = System.Math.Min(elapsedSeconds, OfflineMaxSeconds) / 60.0;
            return System.Math.Floor(GoldPerKill(bestClearedStage) * KillsPerMinute * minutes * OfflineRate);
        }

        // 1234 → 1.2K, 5600000 → 5.6M
        public static string Format(double value)
        {
            if (value < 1000) return Mathf.FloorToInt((float)value).ToString();
            string[] units = { "K", "M", "B", "T" };
            int u = -1;
            while (value >= 1000 && u < units.Length - 1) { value /= 1000; u++; }
            return (System.Math.Floor(value * 10) / 10).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + units[u];
        }
    }
}
