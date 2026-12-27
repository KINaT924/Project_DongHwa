using System.Linq;
using DongHwa.Zone;
using DongHwa.Common;
using NUnit.Framework;
using UnityEngine;

// 구역 규칙(ZoneRules: 방 구성·몬스터 수치)과 변신 슬롯 규칙(HeroSlots)의 EditMode 테스트.
// 실행: Window > General > Test Runner > EditMode > Run All.
public class ZoneRulesTests
{
    [Test]
    public void ConcealedSpots_DemoIsAlwaysRedFirst_ThenDistinct()
    {
        for(int i=0;i<TrialDeck.Cards;i++)
        {
            var deck=new TrialDeck(new System.Random(i),true);
            Assert.IsTrue(deck.Draw(i));
            Assert.IsFalse(deck.Draw(i));
            Assert.IsTrue(deck.Draw((i+1)%6));
            Assert.IsTrue(deck.Draw((i+3)%6));
            Assert.IsFalse(deck.Draw((i+2)%6));
            Assert.AreEqual(StoryId.RedHood,deck.Order[0]);
            Assert.AreEqual(3,deck.Order.Distinct().Count());
            var demo=new TrialJourney(deck,true,1);
            Assert.AreEqual(TrialResult.DemoClear,demo.Finish(true));
        }
    }
    [TestCase(true,true)]
    [TestCase(true,false)]
    [TestCase(false,true)]
    [TestCase(false,false)]
    public void FirstCardAndDemoEndingAreIndependent(bool redFirst,bool demo)
    {
        var starters=new System.Collections.Generic.HashSet<StoryId>();
        for(int seed=0;seed<120;seed++)
        {
            var deck=new TrialDeck(new System.Random(seed),redFirst);
            for(int i=0;i<3;i++) deck.Draw((seed+i)%6);
            var journey=new TrialJourney(deck,demo,seed);
            starters.Add(journey.Story);
            Assert.AreEqual(demo?TrialResult.DemoClear:TrialResult.NextStory,journey.Finish(true));
            Assert.AreEqual(demo?0:1,journey.Chapter);
        }
        Assert.AreEqual(redFirst?1:6,starters.Count);
        Assert.IsTrue(starters.Contains(StoryId.RedHood));
    }

    [Test]
    public void FullTrial_FollowsRandomDraftThenFinal_LossEndsAttempt()
    {
        var starters=new System.Collections.Generic.HashSet<StoryId>();
        for(int i=0;i<120;i++)
        {
            var deck=new TrialDeck(new System.Random(i),false);
            deck.Draw(3);deck.Draw(2);deck.Draw(5);
            starters.Add(deck.Order[0]);
            var route=new TrialJourney(deck,false,i);
            Assert.AreEqual(deck.Order[0],route.Story);
            Assert.AreEqual(TrialResult.NextStory,route.Finish(true));
            Assert.AreEqual(deck.Order[1],route.Story);
            Assert.AreEqual(TrialResult.NextStory,route.Finish(true));
            Assert.AreEqual(deck.Order[2],route.Story);
            Assert.AreEqual(TrialResult.FinalTrial,route.Finish(true));
            Assert.IsTrue(route.Final);
            Assert.AreEqual(TrialResult.DungeonClear,route.Finish(true));
            var failure=new TrialJourney(deck,false,i);
            Assert.AreEqual(TrialResult.Defeat,failure.Finish(false));
            Assert.AreEqual(TrialResult.Defeat,failure.Finish(true));
        }
        Assert.AreEqual(6,starters.Count);
    }
    [Test]
    public void AllSeeds_BidirectionalDistinctRooms_BossIsReachable()
    {
        for(int i=0;i<200;i++)
        {
            var map=new TrialMap(i);
            Assert.LessOrEqual(map.Rooms.Count, ZoneRules.MaxRooms);
            Assert.AreEqual(map.Rooms.Count,map.Rooms.Select(n=>n.Cell).Distinct().Count());
            Assert.GreaterOrEqual(map.Rooms[map.Boss].Depth,5);
            Assert.IsTrue(map.Rooms[map.Boss].DeadEnd);
            for(int j=0;j<map.Rooms.Count;j++)
            {
                var n=map.Rooms[j];
                if(j>0)Assert.IsTrue(n.Doors.Any(k=>k>=0 && map.Rooms[k].Depth<n.Depth));
                for(int d=0;d<4;d++)
                    if(n.Doors[d]>=0)Assert.AreEqual(j,map.Rooms[n.Doors[d]].Doors[(d+2)%4]);
            }
        }
    }

    [Test]
    public void Monsters_GetStrongerEachRoom()
    {
        for (int i = 0; i < ZoneRules.MaxRooms; i++)
        {
            Assert.Greater(ZoneRules.MonsterHp(i + 1), ZoneRules.MonsterHp(i));
            Assert.Greater(ZoneRules.MonsterDamage(i + 1), ZoneRules.MonsterDamage(i));
        }
    }
}

public class HeroSlotsTests
{
    CharacterData a, b, c, d;
    HeroSlots slots;

    [SetUp]
    public void SetUp()
    {
        a = ScriptableObject.CreateInstance<CharacterData>();
        b = ScriptableObject.CreateInstance<CharacterData>();
        c = ScriptableObject.CreateInstance<CharacterData>();
        d = ScriptableObject.CreateInstance<CharacterData>();
        slots = new HeroSlots();
        slots.Join(a);
        slots.Join(b);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var x in new[] { a, b, c, d }) Object.DestroyImmediate(x);
    }

    [Test]
    public void Join_KeepsMeetOrderUpToThreeWithoutDuplicates()
    {
        Assert.IsFalse(slots.Join(a));
        Assert.IsTrue(slots.Join(c));
        Assert.IsFalse(slots.Join(d));
        CollectionAssert.AreEqual(new[] { a, b, c }, slots.Heroes);
    }

    [Test]
    public void EmptySlot_CannotBeSelected() =>
        Assert.IsFalse(slots.TrySelect(2, null, 0, out _));

    [Test]
    public void SelectingActiveSlot_ReturnsToBaseWithNoCooldown()
    {
        Assert.IsTrue(slots.TrySelect(0, null, 0, out var next));
        Assert.AreEqual(a, next);
        Assert.IsTrue(slots.TrySelect(0, a, 1, out next));
        Assert.IsNull(next);
        // 기본 캐릭터로 돌아온 직후 다른 주인공은 바로 고를 수 있다
        Assert.IsTrue(slots.TrySelect(1, null, 1, out next));
        Assert.AreEqual(b, next);
    }

    [Test]
    public void LeftHero_IsLockedForTwentySeconds()
    {
        slots.TrySelect(0, null, 0, out _);
        Assert.IsTrue(slots.TrySelect(1, a, 5, out var next)); // a → b 로 바꾸면 a가 잠긴다
        Assert.AreEqual(b, next);
        Assert.IsFalse(slots.TrySelect(0, b, 5 + HeroSlots.RepickCooldown - 0.1f, out _));
        Assert.IsTrue(slots.TrySelect(0, b, 5 + HeroSlots.RepickCooldown, out next));
        Assert.AreEqual(a, next);
    }

    [Test]
    public void Clear_ForgetsHeroesAndCooldowns()
    {
        slots.TrySelect(0, null, 0, out _);
        slots.TrySelect(0, a, 1, out _);
        slots.Clear();
        Assert.AreEqual(0, slots.Heroes.Count);
        slots.Join(a);
        Assert.AreEqual(0, slots.Remaining(a, 1));
    }
}
