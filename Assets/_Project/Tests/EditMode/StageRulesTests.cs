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

    [TestCase(8, false)]
    [TestCase(9, true)]
    [TestCase(10, false)]
    [TestCase(19, true)]
    public void LastStageOfChapter_IsBoss(int index, bool expected) =>
        Assert.AreEqual(expected, StageRules.IsBoss(index));

    [Test]
    public void BossStage_HasSingleStrongMonster()
    {
        Assert.AreEqual(1, StageRules.MonsterCount(9));
        Assert.Greater(StageRules.BossHp(9), StageRules.MonsterHp(9));
    }

    [Test]
    public void Monsters_GetStrongerEachStage()
    {
        for (int i = 0; i < 50; i++)
        {
            Assert.Greater(StageRules.MonsterHp(i + 1), StageRules.MonsterHp(i));
            Assert.Greater(StageRules.MonsterDamage(i + 1), StageRules.MonsterDamage(i));
        }
    }
}
