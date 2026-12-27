using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RelicPlayTests
{
    // Disable AI while preserving Enemy's real hit and death notifications.
    sealed class Target : Enemy
    {
        protected override void Awake()
        {
            body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform, false);
            base.Awake();
        }
    }

    const GamepadButton Attack = GamepadButton.West, Skill = GamepadButton.North, Guard = GamepadButton.East;
    readonly List<Target> targets = new();
    InputSettings previous, settings;
    Gamepad pad;
    Player player;
    float delta;

    [UnitySetUp]
    public IEnumerator EnterCottage()
    {
        previous = InputSystem.settings;
        settings = Object.Instantiate(previous);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        pad = InputSystem.AddDevice<Gamepad>();
        delta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60;
        var deck = new TrialDeck(new System.Random(315), true);
        for (int i = 0; i < TrialDeck.Required; i++) deck.Draw(i);
        TrialJourney.Begin(deck, true, 315);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player = Object.FindFirstObjectByType<Player>();
        Assert.IsTrue(player.Transformed);
        Assert.IsEmpty(player.Relics);
    }

    [TearDown]
    public void Restore()
    {
        foreach (var target in targets)
        {
            Enemy.Alive.Remove(target);
            if (target) Object.Destroy(target.gameObject);
        }
        targets.Clear();
        TrialJourney.Reset();
        Time.captureDeltaTime = delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.settings = previous;
        Object.Destroy(settings);
    }

    void Press(GamepadButton? key = null)
    {
        var state = new GamepadState { rightStick = Vector2.right };
        InputSystem.QueueStateEvent(pad, key.HasValue ? state.WithButton(key.Value) : state);
    }

    Target Place(float x, float y = 0, float health = 300)
    {
        var target = new GameObject("Relic target").AddComponent<Target>();
        target.enabled = false;
        target.transform.position = player.transform.position + new Vector3(x, y);
        target.Init(player, health, 0);
        targets.Add(target);
        return target;
    }

    [Test]
    public void UniqueRelicsShareHealthAcrossFormsAndResetInNewRun()
    {
        var names = new HashSet<string>();
        foreach (RelicId id in System.Enum.GetValues(typeof(RelicId)))
        {
            Assert.IsTrue(names.Add(Relics.Name(id)));
            Assert.IsNotEmpty(Relics.Form(id));
            Assert.IsNotEmpty(Relics.Description(id));
        }
        Assert.AreEqual(Relics.Count, names.Count);
        player.SetHpRatio(.85f);
        Assert.IsFalse(player.GrantRelic((RelicId)(-1)));
        Assert.IsFalse(player.GrantRelic((RelicId)Relics.Count));
        Assert.IsTrue(player.GrantRelic(RelicId.Apple));
        Assert.IsFalse(player.GrantRelic(RelicId.Apple));
        Assert.AreEqual(110, player.MaxHp);
        Assert.AreEqual(95, player.Hp, .001f);
        Assert.AreEqual(0, player.MendAfterBattle());
        Assert.IsTrue(player.SelectSlot(0, true));
        Assert.AreEqual(95, player.Hp, .001f);
        Assert.IsTrue(player.GrantRelic(RelicId.Bell));
        Assert.AreEqual(4, player.MendAfterBattle(), .001f);
        player.Heal(10);
        Assert.AreEqual(1, player.MendAfterBattle(), .001f);
        Assert.AreEqual(0, player.MendAfterBattle());
        Assert.AreEqual(110, player.Hp);
        CollectionAssert.AreEqual(new[] { RelicId.Apple, RelicId.Bell }, player.Relics);
        player.ResetRun();
        Assert.IsEmpty(player.Relics);
        Assert.AreEqual(100, player.MaxHp);
        Assert.AreEqual(100, player.Hp);
    }

    [UnityTest]
    public IEnumerator HourglassChangesOnlyNewCastsAndKeepsTheCorrectGauge()
    {
        var hoodSkill = player.Skill(0);
        Press(Skill);
        yield return new WaitForSeconds(.06f);
        Press();
        yield return new WaitForSeconds(.24f);
        float remaining = player.SkillCooldownSeconds(0), ratio = player.SkillCooldown01(0);
        Assert.AreEqual(remaining, ratio * 4, .001f);
        Assert.Greater(remaining, 3);
        Assert.IsTrue(player.GrantRelic(RelicId.Hourglass));
        Assert.AreEqual(remaining, player.SkillCooldownSeconds(0));
        Assert.AreEqual(ratio, player.SkillCooldown01(0));
        Assert.IsTrue(player.SelectSlot(0, true));
        Assert.AreEqual(0, player.SkillCooldownSeconds(0));
        Press(Skill);
        yield return null;
        yield return null;
        Assert.AreEqual(Player.ActionState.Reap, player.State);
        Assert.AreEqual(3.6f, player.SkillCooldownSeconds(0), .04f);
        Assert.AreEqual(player.SkillCooldownSeconds(0), player.SkillCooldown01(0) * 3.6f, .001f);
        Assert.AreEqual(4, hoodSkill.cooldown);
        Assert.AreEqual(4, player.Skill(0).cooldown);
    }

    [UnityTest]
    public IEnumerator BuckleAdvancesChargeAndThornRewardsTwoHitsInTheSameLane()
    {
        player.GrantRelic(RelicId.Buckle);
        player.GrantRelic(RelicId.Thorn);
        player.GrantRelic(RelicId.Whetstone);
        var first = Place(1);
        var second = Place(3.8f, .75f, 75);
        Assert.AreEqual(LootGrade.Unique,player.RGrade);
        var expanded = Place(2, 1.25f);
        var outside = Place(2, 1.38f);
        Press(Skill);
        yield return null;
        yield return new WaitForSeconds(.50f);
        Assert.AreEqual(2, player.ChargeTier);
        Assert.AreEqual(.55f, player.Skill(0).chargeSeconds.x);
        Press();
        yield return new WaitForSeconds(.47f);
        // The skill rank scales the lane and the base damage. Thorn's
        // fixed bonus is applied once after the multiplier.
        Assert.IsTrue(!second || second.Dead);
        Assert.AreEqual(300 - (11 * 2.6f * 2.5f * 1.2f + 8), first.Hp, .001f);
        Assert.AreEqual(first.Hp, expanded.Hp, .001f);
        Assert.AreEqual(300, outside.Hp);
    }

    [Test]
    public void ThornRequiresBothTheRightTierAndTwoEligibleTargets()
    {
        var caster = new SkillCaster();
        try
        {
            int Strike(int tier) => caster.StrikeLane(player.Skill(0), player.transform.position,
                Vector2.right, 26, false, tier, true);
            var near = Place(1);
            var side = Place(2, 1.25f);
            Assert.AreEqual(1, Strike(2));
            Assert.AreEqual(235, near.Hp, .001f);
            Assert.AreEqual(300, side.Hp);
            Assert.AreEqual(2, Strike(3));
            Assert.AreEqual(131, near.Hp, .001f);
            Assert.AreEqual(196, side.Hp, .001f);
        }
        finally { caster.Dispose(); }
    }

    [UnityTest]
    public IEnumerator ThirdSwingReducesOneCooldownOnceEvenIfItHitsTwoEnemies()
    {
        player.GrantRelic(RelicId.Knot);
        Press(Skill);
        yield return new WaitForSeconds(.05f);
        Press();
        yield return new WaitForSeconds(.93f);
        Assert.AreEqual(Player.ActionState.Free, player.State);
        float end = Time.time + player.SkillCooldownSeconds(0);
        var first = Place(.7f);
        var other = Place(1.4f);
        Press(Attack);
        for (int frame = 0; frame < 155 && first.Hp > 210; frame++) yield return null;
        Assert.AreEqual(3, player.HeavyStep);
        Assert.AreEqual(203.28f, first.Hp, .001f);
        Assert.AreEqual(first.Hp, other.Hp);
        Assert.AreEqual(end - .6f, Time.time + player.SkillCooldownSeconds(0), .001f);
    }

    [UnityTest]
    public IEnumerator ThimbleNeedsAConnectedCounterAndSurvivesAnEvadedHit()
    {
        player.GrantRelic(RelicId.Thimble);
        var target = Place(.85f);
        Press(Guard);
        yield return new WaitForSeconds(.06f);
        player.TakeHit(18, Vector2.left);
        Assert.IsTrue(player.CounterReady);
        Assert.IsFalse(player.ThimbleReady);
        Press(Attack);
        yield return new WaitForSeconds(.24f);
        Assert.Less(target.Hp, 300);
        Assert.IsTrue(player.ThimbleReady);
        player.CancelActions();
        Assert.IsTrue(player.SelectSlot(0, true));
        Press(Guard);
        yield return new WaitForSeconds(.07f);
        Assert.AreEqual(Player.ActionState.Dodge, player.State);
        player.TakeHit(10, Vector2.left);
        Assert.AreEqual(100, player.Hp);
        Assert.IsTrue(player.ThimbleReady);
        Press();
        yield return new WaitForSeconds(.24f);
        player.TakeHit(10, Vector2.left);
        Assert.AreEqual(93, player.Hp, .001f);
        Assert.IsFalse(player.ThimbleReady);
        yield return new WaitForSeconds(.48f);
        player.TakeHit(10, Vector2.left);
        Assert.AreEqual(83, player.Hp, .001f);
    }

    [UnityTest]
    public IEnumerator ThreadAndBootsStrengthenOnlyTheOpeningStabAndLinkedReap()
    {
        player.GrantRelic(RelicId.Thread);
        player.GrantRelic(RelicId.Boots);
        player.GrantRelic(RelicId.Whetstone);
        Assert.IsTrue(player.SelectSlot(0, true));
        Press(Guard);
        yield return new WaitForSeconds(.27f);
        var target = Place(1.75f);
        Press(Attack);
        for (int i = 0; i < 30 && target.Hp == 300; i++) yield return null;
        Assert.AreEqual(284.6f, target.Hp, .001f);
        for (int i = 0; i < 85 && player.DaggerStep != 3; i++) yield return null;
        Assert.AreEqual(273.6f, target.Hp, .001f);
        Press(Skill);
        yield return null;
        Press();
        for (int i = 0; i < 50 && !player.LinkedReap; i++) yield return null;
        Assert.IsTrue(player.LinkedReap);
        Assert.AreEqual(262.6f, target.Hp, .001f);
        yield return new WaitForSeconds(.62f);
        Assert.AreEqual(LootGrade.Rare,player.RGrade);
        Assert.AreEqual(262.6f - 11 * 3 * 1.30f * 1.10f, target.Hp, .001f);
    }

    void EvolveTo(int tier)
    {
        for (int i = 1; i <= tier; i++)
        {
            Assert.IsTrue(player.EvolveFang());
            Assert.AreEqual(i, player.FangTier);
        }
        Assert.IsFalse(player.FangReady, "acquiring the fang must not prime a free skill");
    }

    IEnumerator ThreeContacts(Target target)
    {
        Press(Attack);
        float hp = target.Hp;
        int hits = 0;
        for (int i = 0; i < 170 && hits < 3; i++)
        {
            yield return null;
            if (target.Hp >= hp) continue;
            hp = target.Hp;
            hits++;
            if (hits < 3) Assert.IsFalse(player.FangReady);
        }
        Press();
        Assert.AreEqual(3, hits);
    }

    [UnityTest]
    public IEnumerator FangTierOneMultipliesBothFormsWithoutUnlockingTheCharge()
    {
        EvolveTo(1);
        Assert.IsEmpty(player.Relics);
        player.GrantRelic(RelicId.Whetstone);
        var target = Place(.75f);
        yield return ThreeContacts(target);
        Assert.AreEqual(300 - 11 * 1.05f * 2.6f * (1 + 1.12f + 1.6f), target.Hp, .001f);
        Assert.IsFalse(player.FangReady);
        float before = target.Hp;
        Assert.IsTrue(player.SelectSlot(0, true));
        Press(Skill);
        yield return new WaitForSeconds(.34f);
        Assert.AreEqual(LootGrade.Rare,player.RGrade);
        Assert.AreEqual(before - 11 * 1.05f * 2 * 1.10f, target.Hp, .001f);
    }

    [UnityTest]
    public IEnumerator FangTierTwoSurvivesRoomAndFormChangesUntilFirstSuccessfulReap()
    {
        EvolveTo(2);
        player.SetHpRatio(.65f);
        var target = Place(.75f);
        yield return ThreeContacts(target);
        Assert.IsTrue(player.FangReady);
        Enemy.Alive.Remove(target);
        Object.Destroy(target.gameObject);
        player.transform.position = ZoneRun.CottageExit;
        yield return null;
        Assert.IsFalse(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsTrue(player.FangReady);
        Assert.IsTrue(player.SelectSlot(0, true));
        Assert.IsTrue(player.FangReady);
        var next = Place(1);
        Press(Skill);
        yield return new WaitForSeconds(.34f);
        Assert.AreEqual(300 - 20 * 1.05f * 1.25f, next.Hp, .001f);
        Assert.IsFalse(player.FangReady);
        Assert.AreEqual(65, player.Hp, .001f, "the heal belongs to the third tier");
    }

    [UnityTest]
    public IEnumerator FangKeepsChargeOnCanceledAndMissedSkillButResetsOnANewRun()
    {
        EvolveTo(2);
        var target = Place(.75f);
        yield return ThreeContacts(target);
        player.CancelActions();
        Assert.IsTrue(player.EvolveFang());
        Assert.IsFalse(player.EvolveFang());
        Assert.AreEqual(3, player.FangTier);
        Assert.IsTrue(player.FangReady);
        Press(Skill);
        yield return new WaitForSeconds(.12f);
        Assert.AreEqual(Player.ActionState.Charging, player.State);
        Press(Guard);
        yield return new WaitForSeconds(.08f);
        Assert.IsTrue(player.Parrying);
        Assert.AreEqual(0, player.SkillCooldownSeconds(0));
        Assert.IsTrue(player.FangReady);
        Press();
        yield return new WaitForSeconds(.43f);
        float before = target.Hp;
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.left }.WithButton(Skill));
        yield return new WaitForSeconds(.10f);
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.left });
        yield return new WaitForSeconds(.55f);
        Assert.AreEqual(before, target.Hp);
        Assert.Greater(player.SkillCooldownSeconds(0), 0);
        Assert.IsTrue(player.FangReady);
        player.ResetRun();
        Assert.AreEqual(0, player.FangTier);
        Assert.IsFalse(player.FangReady);
    }

    [UnityTest]
    public IEnumerator FangTierThreeEmpowersAllLaneTargetsAndHealsOnlyOnce()
    {
        EvolveTo(3);
        player.GrantRelic(RelicId.Thorn);
        player.SetHpRatio(.6f);
        var first = Place(.75f);
        var second = Place(1.55f);
        yield return ThreeContacts(first);
        Assert.IsTrue(player.FangReady);
        Assert.AreEqual(first.Hp, second.Hp);
        Assert.AreEqual(60, player.Hp, .001f);
        float before = first.Hp;
        player.CancelActions();
        Press(Skill);
        yield return new WaitForSeconds(.71f);
        Assert.AreEqual(2, player.ChargeTier);
        Press();
        yield return new WaitForSeconds(.48f);
        Assert.AreEqual(LootGrade.Rare,player.RGrade);
        Assert.AreEqual(before - (65 * 1.05f * 1.25f * 1.10f + 8), first.Hp, .001f);
        Assert.AreEqual(first.Hp, second.Hp);
        Assert.AreEqual(64, player.Hp, .001f);
        Assert.IsFalse(player.FangReady);
        Assert.IsTrue(player.SelectSlot(0, true));
        before = first.Hp;
        Press(Skill);
        yield return new WaitForSeconds(.38f);
        Assert.AreEqual(before - 20 * 1.05f * 1.10f, first.Hp, .001f);
        Assert.AreEqual(64, player.Hp, .001f);
    }

    [UnityTest]
    public IEnumerator FangTierThreeCanFollowTheThirdDaggerHitWithAnEmpoweredLinkedReap()
    {
        EvolveTo(3);
        player.GrantRelic(RelicId.Boots);
        player.SetHpRatio(.98f);
        Assert.IsTrue(player.SelectSlot(0, true));
        var first = Place(1);
        var second = Place(1.18f, .18f);
        yield return ThreeContacts(first);
        Assert.IsTrue(player.FangReady);
        Assert.AreEqual(300 - 30 * 1.05f, first.Hp, .001f);
        Press(Skill);
        yield return null;
        Press();
        for (int i = 0; i < 40 && !player.LinkedReap; i++) yield return null;
        Assert.IsTrue(player.LinkedReap);
        yield return new WaitForSeconds(.46f);
        Assert.AreEqual(LootGrade.Rare,player.RGrade);
        float damage = 30 * 1.05f * (1 + 1.3f * 1.25f * 1.10f);
        Assert.AreEqual(300 - damage, first.Hp, .001f);
        Assert.AreEqual(first.Hp, second.Hp);
        Assert.IsFalse(player.FangReady);
        Assert.AreEqual(player.MaxHp, player.Hp);
    }
}
