using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

// 구역 규칙(ZoneRules: 방 구성·몬스터 수치)과 변신 슬롯 규칙(HeroSlots)의 EditMode 테스트.
// 실행: Window > General > Test Runner > EditMode > Run All.
public class ZoneRulesTests
{
    [Test]
    public void Plan_HasEightToTenRoomsEndingWithRestThenBoss()
    {
        var rng = new System.Random(1);
        for (int i = 0; i < 200; i++)
        {
            var plan = ZoneRules.Plan(rng);
            Assert.That(plan.Length, Is.InRange(ZoneRules.MinRooms, ZoneRules.MaxRooms));
            Assert.AreEqual(RoomType.Combat, plan[0]);
            Assert.AreEqual(RoomType.Story, plan[plan.Length / 2]);
            Assert.AreEqual(RoomType.Rest, plan[^2]);
            Assert.AreEqual(RoomType.Boss, plan[^1]);
            Assert.AreEqual(1, plan.Count(r => r == RoomType.Story));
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
