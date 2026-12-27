using System.Collections.Generic;
using DongHwa.Zone;
using NUnit.Framework;

public class SkillGrowthTests
{
    [Test]
    public void UniqueOnCommonCarriesFiveToRareAndNeverLosesProgressOnSwap()
    {
        SkillGrowth slot=default;
        slot=slot.Absorb(LootGrade.Unique);
        Assert.AreEqual(LootGrade.Rare,slot.Grade);
        Assert.AreEqual(5,slot.XP);
        Assert.AreEqual(20,slot.Required);
        Assert.AreEqual(.25f,slot.Fill);
        slot=slot.Equip(LootGrade.Unique).Equip(LootGrade.Common);
        Assert.AreEqual(LootGrade.Unique,slot.Grade);
        Assert.AreEqual(5,slot.XP);
        Assert.IsTrue(slot.Absorb(LootGrade.Legendary).Maxed);
    }

    [Test]
    public void TwoRanksAtOnceAndCap()
    {
        SkillGrowth slot=default;
        slot=slot.Absorb(LootGrade.Common).Absorb(LootGrade.Legendary);
        Assert.AreEqual(LootGrade.Unique,slot.Grade);
        Assert.AreEqual(0,slot.XP);
        for(int i=0;i<6;i++) slot=slot.Absorb(LootGrade.Rare);
        Assert.IsTrue(slot.Maxed);
        Assert.AreEqual(0,slot.XP);
        Assert.AreEqual(1,slot.Fill);
    }

    [Test]
    public void ChainNeverAdvancesChestBagOrGradeSchedule()
    {
        int[] rooms={6,5,4,3,2,1,7,8,9,10};
        for(int seed=0;seed<1000;seed++)
        {
            var reference=new WoodsRewards(seed);
            var actual=new WoodsRewards(seed);
            foreach(int room in rooms)
            {
                // Probe at every boundary, including after the bag is empty.
                var expectedChain=new WoodsRewards(seed);
                foreach(int previous in rooms)
                {
                    if(previous==room) break;
                    expectedChain.DrawSkill(previous,out _);
                }
                Assert.AreEqual(expectedChain.DrawSkill(506,out _),actual.ChainSkill(6));
                var expected=reference.DrawSkill(room,out var expectedGrade);
                Assert.AreEqual(expected,actual.DrawSkill(room,out var grade));
                Assert.AreEqual(expectedGrade,grade);
            }
        }
    }

    [Test]
    public void AllGradesAppearAndFirstThreeTechniquesAreDistinct()
    {
        var grades=new HashSet<LootGrade>();
        for(int i=0;i<Relics.Count;i++) grades.Add(Relics.Grade((RelicId)i));
        Assert.AreEqual(4,grades.Count);
        for(int seed=0;seed<256;seed++)
        {
            var wallet=new WoodsRewards(seed);
            var found=new HashSet<RSkillKind>{RSkillKind.Strike};
            for(int i=0;i<12;i++)
            {
                var kind=wallet.DrawSkill(i,out var grade);
                if(i<3) Assert.True(found.Add(kind));
                if(i<2) Assert.AreEqual(LootGrade.Common,grade);
                if(i<7) Assert.LessOrEqual(grade,LootGrade.Rare);
            }
        }
    }
}
