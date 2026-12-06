using DongHwa.MainField;
using NUnit.Framework;

public class StageRulesTests
{
    [TestCase(0, "1-1")]
    [TestCase(9, "1-10")]
    [TestCase(10, "2-1")]
    [TestCase(25, "3-6")]
    public void Label_IsChapterDashStage(int index, string expected) =>
        Assert.AreEqual(expected, StageRules.Label(index));

    [Test]
    public void Monsters_GetStrongerEachStage()
    {
        for (int i = 0; i < 50; i++)
        {
            Assert.Greater(StageRules.MonsterHp(i + 1), StageRules.MonsterHp(i));
            Assert.Greater(StageRules.MonsterDamage(i + 1), StageRules.MonsterDamage(i));
            Assert.GreaterOrEqual(StageRules.MonsterCount(i + 1), StageRules.MonsterCount(i));
        }
    }
}
