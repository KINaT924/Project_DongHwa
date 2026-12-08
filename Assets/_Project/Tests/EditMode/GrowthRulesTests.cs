using DongHwa.MainField;
using NUnit.Framework;

public class GrowthRulesTests
{
    [Test]
    public void UpgradeCost_GrowsWithLevel()
    {
        for (int i = 0; i < 100; i++)
            Assert.Greater(GrowthRules.UpgradeCost(i + 1), GrowthRules.UpgradeCost(i));
    }

    [Test]
    public void BossGivesMoreGold() =>
        Assert.Greater(GrowthRules.GoldPerKill(9), GrowthRules.GoldPerKill(8) * 5);

    [Test]
    public void OfflineGold_IsCappedAtTwelveHours() =>
        Assert.AreEqual(GrowthRules.OfflineGold(5, 12 * 3600), GrowthRules.OfflineGold(5, 48 * 3600));

    [Test]
    public void OfflineGold_IsThirtyPercentOfExpected()
    {
        double perMinute = GrowthRules.GoldPerKill(5) * 20;
        Assert.AreEqual(System.Math.Floor(perMinute * 60 * 0.3), GrowthRules.OfflineGold(5, 3600));
    }

    [TestCase(-1, 3600)]   // 아직 클리어한 스테이지 없음
    [TestCase(5, -100)]    // 기기 시계를 뒤로 돌림
    public void OfflineGold_IsZeroWhenNotEarned(int stage, double seconds) =>
        Assert.AreEqual(0, GrowthRules.OfflineGold(stage, seconds));

    [TestCase(0, 0)]
    [TestCase(4, 0)]
    [TestCase(5, 1)]
    [TestCase(12, 2)]
    [TestCase(-3, 0)]
    public void FairyLevel_RisesEveryFiveFragments(int fragments, int level) =>
        Assert.AreEqual(level, GrowthRules.FairyLevel(fragments));

    [Test]
    public void TransformDuration_StartsAtFifteenAndGrowsWithFairyLevel()
    {
        Assert.AreEqual(15f, GrowthRules.TransformDuration(0));
        Assert.AreEqual(GrowthRules.TransformDuration(0), GrowthRules.TransformDuration(4));
        Assert.Greater(GrowthRules.TransformDuration(5), GrowthRules.TransformDuration(4));
    }

    [Test]
    public void Character_UnlocksWhenFrontierReachesItsStage()
    {
        var c = UnityEngine.ScriptableObject.CreateInstance<CharacterData>();
        c.unlockStage = 14;
        Assert.IsFalse(c.IsUnlocked(13));
        Assert.IsTrue(c.IsUnlocked(14));
        UnityEngine.Object.DestroyImmediate(c);
    }

    [TestCase(999, "999")]
    [TestCase(1500, "1.5K")]
    [TestCase(1000000, "1M")]
    [TestCase(2345678, "2.3M")]
    public void Format_UsesUnits(double value, string expected) =>
        Assert.AreEqual(expected, GrowthRules.Format(value));
}
