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

public class WoodsSweepPlayTests
{
    // The normal cottage supplies the real player rig and both weapons. Disable
    // the room director to isolate the woods attack cadence from enemy AI and menu timing.
    sealed class Target : Enemy
    {
        protected override void Awake()
        {
            body=new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform,false);
            base.Awake();
        }
    }

    readonly List<Target> targets=new();
    InputSettings previous, settings;
    Gamepad pad;
    Player player;
    GameplayInput controls;
    CampField field;
    float delta;

    [UnitySetUp]
    public IEnumerator Enter()
    {
        previous=InputSystem.settings;
        settings=Object.Instantiate(previous);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=settings;
        pad=InputSystem.AddDevice<Gamepad>();
        delta=Time.captureDeltaTime;
        Time.captureDeltaTime=1f/60;
        var deck=new TrialDeck(new System.Random(713),true);
        for (int i=0;i<TrialDeck.Required;i++) deck.Draw(i);
        TrialJourney.Begin(deck,true,713);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        Object.FindFirstObjectByType<ZoneRun>().enabled=false;
        player=Object.FindFirstObjectByType<Player>();
        var hood=player.Character;
        controls=new GameplayInput(false,true);
        player.BindInput(controls,hood);
        player.ResetRun();
        player.Slots.Join(hood);
        player.HoodDown=false;
        player.Field=field=new CampField(119,RoomKind.Glade,0);
        field.AimAssist=false;
        player.SelectSlot(0,true);
        player.transform.position=Vector3.zero;
    }

    [TearDown]
    public void Restore()
    {
        foreach(var target in targets)
        {
            Enemy.Alive.Remove(target);
            if(target) Object.Destroy(target.gameObject);
        }
        targets.Clear();
        if (player) player.enabled=false;
        controls?.Dispose();
        TrialJourney.Reset();
        Time.captureDeltaTime=delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.settings=previous;
        Object.Destroy(settings);
    }

    void Send(Vector2 aim,GamepadButton? button=null,Vector2 move=default)
    {
        var state=new GamepadState { rightStick=aim,leftStick=move };
        InputSystem.QueueStateEvent(pad,button.HasValue ? state.WithButton(button.Value) : state);
    }

    Target Place(float x,float y)
    {
        var target=new GameObject("Camp target").AddComponent<Target>();
        target.enabled=false;
        target.transform.position=new Vector3(x,y);
        target.Init(player,300,0);
        target.Field=field;
        targets.Add(target);
        return target;
    }

    [UnityTest]
    public IEnumerator SameSwingHitsBothFlanksOnceThenChainsOnTime()
    {
        var center=Place(.75f,0);
        var north=Place(.10f,2.97f);
        var south=Place(.10f,-2.97f);
        var rear=Place(-2,0);
        var far=Place(3.15f,0);
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.27f);
        Assert.AreEqual(274,center.Hp,.01f);
        Assert.AreEqual(center.Hp,north.Hp);
        Assert.AreEqual(center.Hp,south.Hp);
        Assert.AreEqual(300,rear.Hp);
        Assert.AreEqual(300,far.Hp);
        yield return new WaitForSeconds(.45f);
        Assert.AreEqual(244.88f,center.Hp,.01f);
        Assert.AreEqual(270.88f,far.Hp,.01f);
        yield return new WaitForSeconds(.55f);
        Assert.AreEqual(203.28f,center.Hp,.01f);
        Assert.AreEqual(300,rear.Hp);
        Assert.AreEqual(2.15f,player.Character.attackRange,.01f);
    }

    [UnityTest]
    public IEnumerator ParryInterruptsEarlyAndLateRollTapCompletesHitFirst()
    {
        var target=Place(.88f,0);
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.078f);
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        Assert.IsTrue(player.Parrying);
        Assert.AreEqual(300,target.Hp);
        Send(Vector2.right);
        yield return new WaitForSeconds(.42f);
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.17f);
        Send(Vector2.right,GamepadButton.South,Vector2.up);
        yield return null;
        Send(Vector2.right);
        yield return new WaitForSeconds(.16f);
        Assert.IsTrue(player.CampRolling);
        Assert.Greater(player.transform.position.y,.16f);
        Assert.AreEqual(274,target.Hp,.01f);
    }

    [UnityTest]
    public IEnumerator ForestGreatswordKeepsTheFrontGuardForTwoMoreFrames()
    {
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        Send(Vector2.right);
        for(int i=0;i<12;i++) yield return null;
        Assert.IsTrue(player.Parrying);
        for(int i=0;i<2;i++) yield return null;
        Assert.IsFalse(player.Parrying);
    }

    [UnityTest]
    public IEnumerator RoyalChargeGuideAndActualCutShareTheExpandedBounds()
    {
        player.Field=field=new CampField(48,RoomKind.Crown,16);
        var inside=Place(5.91f,2.03f);
        var far=Place(6.18f,0);
        var wide=Place(4.12f,-2.24f);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(1.22f);
        Assert.AreEqual(3,player.ChargeTier);
        Assert.IsTrue(player.CampChargeCovers(inside.transform.position));
        Assert.IsFalse(player.CampChargeCovers(far.transform.position));
        Assert.IsFalse(player.CampChargeCovers(wide.transform.position));
        Send(Vector2.left);
        yield return new WaitForSeconds(.25f);
        Assert.AreEqual(196,inside.Hp,.01f);
        Assert.AreEqual(300,far.Hp);
        Assert.AreEqual(300,wide.Hp);
    }

    [UnityTest]
    public IEnumerator BarricadeStopsTheDestroyingCutButNotTheNextSwing()
    {
        CampProp fence=null;
        foreach(var prop in field.Props)
            if(prop.Kind==CampKind.Fence) { fence=prop; break; }
        Assert.IsNotNull(fence);
        player.transform.position=fence.Center-Vector2.up*1.29f;
        var enemy=Place(fence.Center.x,fence.Center.y+1.12f);
        Send(Vector2.up,GamepadButton.West);
        yield return new WaitForSeconds(.77f);
        Assert.IsTrue(fence.Broken);
        Assert.AreEqual(300,enemy.Hp);
        yield return new WaitForSeconds(.60f);
        Assert.AreEqual(258.4f,enemy.Hp,.01f);
    }

    CampProp FirstFence()
    {
        foreach (var prop in field.Props)
            if (prop.Kind==CampKind.Fence) return prop;
        Assert.Fail("Glade should have a fence");
        return null;
    }

    [UnityTest]
    public IEnumerator LegendaryRingReachesBeyondFirstSpinOnlyOnLastEcho()
    {
        player.Field=field=new CampField(48,RoomKind.Crown,16);
        player.EquipRSkill(RSkillKind.Ring,LootGrade.Legendary);
        var center=Place(1,0);
        var edge=Place(4.45f,0);
        var outside=Place(5,0);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.09f);
        Send(Vector2.right);
        float main=26*2.25f*1.30f;
        Assert.AreEqual(300-main,center.Hp,.01f);
        Assert.AreEqual(300,edge.Hp);
        yield return new WaitForSeconds(.37f);
        Assert.AreEqual(300-main*1.39f,center.Hp,.01f);
        Assert.AreEqual(300,edge.Hp);
        yield return new WaitForSeconds(.25f);
        Assert.AreEqual(300-main*1.87f,center.Hp,.01f);
        Assert.AreEqual(300-main*.48f,edge.Hp,.01f);
        Assert.AreEqual(300,outside.Hp);
    }

    [UnityTest]
    public IEnumerator RoomChangeDiscardsAllQueuedDoubleDashAndRelicHits()
    {
        player.Field=field=new CampField(48,RoomKind.Crown,16);
        player.GrantRelic(RelicId.Mirror);
        player.GrantRelic(RelicId.Briar);
        player.EquipRSkill(RSkillKind.Dash,LootGrade.Legendary);
        var near=Place(2,0);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.22f);
        Send(Vector2.right);
        Assert.AreEqual(300-65*1.3f,near.Hp,.01f);
        player.ClearRoomEffects();
        yield return new WaitForSeconds(.86f);
        Assert.AreEqual(300-65*1.3f,near.Hp,.01f);
    }

    [UnityTest]
    public IEnumerator TwinSteelSecondaryArcCannotReachBehindOrHitAnEnemyTwicePerBlade()
    {
        player.Field=null;
        player.ChooseBlade(2);
        player.Field=field=new CampField(48,RoomKind.Crown,16);
        var center=Place(1.8f,0);
        var behind=Place(-1.8f,0);
        Send(Vector2.right,GamepadButton.West);
        yield return null;
        Send(Vector2.right);
        yield return new WaitForSeconds(.35f);
        Assert.AreEqual(300-26*.51f*1.73f,center.Hp,.01f);
        Assert.AreEqual(300,behind.Hp);
    }

    [UnityTest]
    public IEnumerator LegendaryStrikeExpandsTheChargeGuideAndDamageTogether()
    {
        player.Field=field=new CampField(48,RoomKind.Crown,16);
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Strike,LootGrade.Legendary));
        var inside=Place(7f,2.50f);
        var beyond=Place(7.25f,0);
        var wide=Place(5,2.56f);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(1.23f);
        Assert.AreEqual(3,player.ChargeTier);
        Assert.IsTrue(player.CampChargeCovers(inside.transform.position));
        Assert.IsFalse(player.CampChargeCovers(beyond.transform.position));
        Assert.IsFalse(player.CampChargeCovers(wide.transform.position));
        Send(Vector2.left);
        yield return new WaitForSeconds(.26f);
        Assert.AreEqual(300-104*1.30f,inside.Hp,.001f);
        Assert.AreEqual(300,beyond.Hp);
        Assert.AreEqual(300,wide.Hp);
    }

    [UnityTest]
    public IEnumerator TwinMoonReplacesTheCentreAndCountsEachWolfOnceForThorn()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Fork,LootGrade.Common));
        Assert.IsTrue(player.GrantRelic(RelicId.Thorn));
        Assert.AreEqual(LootGrade.Rare,player.RGrade);
        var root=Place(.7f,0);
        var upper=Place(4.15f,2.1f);
        var lower=Place(4.15f,-2.1f);
        var gap=Place(4,0);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.31f);
        Assert.IsFalse(player.CampChargeCovers(upper.transform.position));
        yield return new WaitForSeconds(.36f);
        Assert.AreEqual(2,player.ChargeTier);
        Assert.IsTrue(player.CampChargeCovers(upper.transform.position));
        Assert.IsTrue(player.CampChargeCovers(lower.transform.position));
        Assert.IsFalse(player.CampChargeCovers(gap.transform.position));
        Send(Vector2.left);
        yield return new WaitForSeconds(.28f);
        // A tier-two fork breaks stance once per wolf, including the overlap.
        float fork=65*.85f*1.1f;
        const float thorn=8;
        Assert.AreEqual(3,player.GuardBreaks);
        Assert.AreEqual(3,player.BondEvents);
        float hp=300-(fork+thorn)*1.12f;
        Assert.AreEqual(hp,root.Hp,.001f);
        Assert.AreEqual(hp,upper.Hp,.001f);
        Assert.AreEqual(hp,lower.Hp,.001f);
        Assert.AreEqual(300,gap.Hp);
    }

    [UnityTest]
    public IEnumerator TwinMoonGuardCancelsBeforeReleaseAndWoodBlocksBothArms()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Fork,LootGrade.Common));
        var fence=FirstFence();
        player.transform.position=fence.Center-Vector2.up*.82f;
        var behind=Place(fence.Center.x+.80f,fence.Center.y+.55f);
        Send(Vector2.up,GamepadButton.North);
        yield return new WaitForSeconds(.63f);
        Send(Vector2.up,GamepadButton.East);
        yield return null;
        Assert.IsTrue(player.Parrying);
        Send(Vector2.up);
        yield return new WaitForSeconds(.43f);
        Assert.AreEqual(0,player.CampSkillSeconds);
        Assert.IsFalse(fence.Broken);
        Send(Vector2.up,GamepadButton.North);
        yield return new WaitForSeconds(1.22f);
        Assert.AreEqual(3,player.ChargeTier);
        Assert.IsFalse(player.CampChargeCovers(behind.transform.position));
        Send(Vector2.up);
        yield return new WaitForSeconds(.25f);
        Assert.IsTrue(fence.Broken);
        Assert.AreEqual(300,behind.Hp);
    }

    [UnityTest]
    public IEnumerator InstantRingHitsAllAroundOnceAndCanCancelIntoParry()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Ring,LootGrade.Rare));
        var fence=FirstFence();
        Vector2 at=fence.Center-Vector2.up*1.2f;
        player.transform.position=at;
        var side=Place(at.x+3.55f,at.y);
        var rear=Place(at.x-2,at.y-2.9f);
        var outside=Place(at.x-3.70f,at.y);
        var hidden=Place(at.x,fence.Center.y+.74f);
        Send(Vector2.up,GamepadButton.North);
        yield return new WaitForSeconds(.07f);
        Assert.AreEqual(0,player.ChargeTier);
        Assert.Greater(player.CampSkillSeconds,3.8f);
        Assert.AreEqual(300-26*2.25f*1.1f,side.Hp,.001f);
        Assert.AreEqual(side.Hp,rear.Hp);
        Assert.AreEqual(300,outside.Hp);
        Assert.AreEqual(300,hidden.Hp);
        Assert.IsTrue(fence.Broken);
        Send(Vector2.up,GamepadButton.East);
        yield return null;
        Assert.IsTrue(player.Parrying);
        yield return new WaitForSeconds(.2f);
        Assert.AreEqual(300,hidden.Hp);
    }

    [UnityTest]
    public IEnumerator DashSweepsTheTravelledPathOnceAndIgnoresAReleasedStick()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Dash,LootGrade.Unique));
        var near=Place(.25f,0);
        var far=Place(4.95f,-1.1f);
        var beyond=Place(5.22f,0);
        var wide=Place(3,1.20f);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.05f);
        Assert.AreEqual(0,player.ChargeTier);
        Assert.AreEqual(300-65*1.2f,near.Hp,.001f);
        Assert.AreEqual(300,far.Hp);
        Send(Vector2.left);
        yield return new WaitForSeconds(.32f);
        Assert.AreEqual(4.6f*1.12f,player.transform.position.x,.015f);
        Assert.AreEqual(300-65*1.2f,near.Hp,.001f);
        Assert.AreEqual(near.Hp,far.Hp);
        Assert.AreEqual(300,beyond.Hp);
        Assert.AreEqual(300,wide.Hp);
        Assert.AreEqual(Player.ActionState.Free,player.State);
    }

    [UnityTest]
    public IEnumerator DashStopsAtTheFenceEvenWhenTheFinalCutDestroysIt()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Dash,LootGrade.Common));
        var fence=FirstFence();
        player.transform.position=fence.Center-Vector2.up*1.40f;
        var behind=Place(fence.Center.x,fence.Center.y+.52f);
        Send(Vector2.up,GamepadButton.North);
        yield return new WaitForSeconds(.37f);
        Assert.LessOrEqual(player.transform.position.y,fence.Center.y-fence.Size.y*.5f-.299f);
        Assert.Greater(player.transform.position.y,fence.Center.y-.67f);
        Assert.IsTrue(fence.Broken);
        Assert.AreEqual(300,behind.Hp);
    }

    [UnityTest]
    public IEnumerator QueuedRollCancelsTheDashWithoutDamagingTheUntravelledTail()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Dash,LootGrade.Common));
        var distant=Place(4.4f,0);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.044f);
        Send(Vector2.right,GamepadButton.South,Vector2.up);
        yield return null;
        Send(Vector2.right);
        yield return new WaitForSeconds(.16f);
        Assert.IsTrue(player.CampRolling);
        Assert.Greater(player.transform.position.y,.5f);
        Assert.Less(player.transform.position.x,4);
        Assert.AreEqual(300,distant.Hp);
        Assert.Greater(player.CampSkillSeconds,3);
    }

    [UnityTest]
    public IEnumerator DaggerKeepsItsReapButSharesSlotRankAndResetsOnNewRun()
    {
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Dash,LootGrade.Legendary));
        Assert.IsTrue(player.SelectSlot(0,true));
        var side=Place(0,3.5f);
        var rear=Place(-1,0);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.23f);
        Assert.AreEqual(Player.ActionState.Reap,player.State);
        Assert.AreEqual(300-20*1.3f,side.Hp,.001f);
        Assert.AreEqual(300,rear.Hp);
        Assert.LessOrEqual(player.transform.position.x,.02f);
        player.ResetRun();
        Assert.AreEqual(RSkillKind.Strike,player.RSkill);
        Assert.AreEqual(LootGrade.Common,player.RGrade);
    }

    void Blade(int n)
    {
        player.Field=null;
        player.ChooseBlade(n);
        player.Field=field;
        Assert.AreEqual(n,player.BladeStyle);
    }

    IEnumerator PressSteel(GamepadButton button,float wait=.62f)
    {
        Send(Vector2.right,button);
        yield return null;
        Send(Vector2.right);
        yield return new WaitForSeconds(wait);
    }

    [UnityTest]
    public IEnumerator SwordLinksWaitForGuardBreakThenHealOnlyOncePerGroup()
    {
        Blade(0);
        Assert.IsTrue(player.GrantRelic(RelicId.Apple));
        Assert.IsTrue(player.GrantRelic(RelicId.Bell));
        Assert.IsFalse(player.GrantRelic(RelicId.Apple));
        Assert.AreEqual(2,player.BondLevel(RelicId.Apple));
        player.TakeHit(15,Vector2.zero);
        yield return new WaitForSeconds(.52f);
        float start=player.Hp;
        Place(1.15f,.05f);
        Place(1.15f,-.05f);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(1.21f);
        Send(Vector2.right);
        yield return new WaitForSeconds(.48f);
        Assert.AreEqual(2,player.GuardBreaks);
        Assert.AreEqual(start+2,player.Hp,.01f);
        Assert.AreEqual(1,player.BondEvents);
        player.ResetRun();
        Assert.AreEqual(0,player.BondLevel(RelicId.Apple));
        Assert.AreEqual(0,player.BondEvents);
    }

    [UnityTest]
    public IEnumerator TwinLinkWaitsForRuptureAndTheAftershockDoesNotStackMoreWounds()
    {
        Blade(2);
        player.GrantRelic(RelicId.Thimble);
        var center=Place(1.2f,0);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(0,player.BondEvents);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(1,player.Ruptures);
        Assert.AreEqual(1,player.BondEvents);
        float after=center.Hp;
        yield return new WaitForSeconds(.8f);
        Assert.AreEqual(after,center.Hp);
        Assert.AreEqual(1,player.Ruptures);
    }

    [UnityTest]
    public IEnumerator RapierLinkReachesPastTheCounterTarget()
    {
        Blade(1);
        player.GrantRelic(RelicId.Thimble);
        var near=Place(1.25f,0);
        var rear=Place(4.75f,0);
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        player.TakeHit(12,Vector2.left);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(1,player.Ripostes);
        Assert.AreEqual(1,player.BondEvents);
        Assert.Less(rear.Hp,300);
        Assert.Greater(rear.Hp,near.Hp);
    }

    [UnityTest]
    public IEnumerator TwoTwinEdgesLeaveTwoWoundsForTheNextPhysicalBlade()
    {
        Blade(2);
        var e=Place(1.2f,0);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(0,player.Ruptures);
        Assert.Less(e.Hp,280);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(1,player.Ruptures);
        Assert.Less(e.Hp,252);
        player.ResetRun();
        Assert.AreEqual(0,player.Ruptures);
    }

    [UnityTest]
    public IEnumerator TwinRingConsumesOnlyLivingWoundsOnEnemiesItHits()
    {
        Blade(2);
        Assert.IsTrue(player.EquipRSkill(RSkillKind.Ring,LootGrade.Common));
        var e=Place(1.2f,0);
        yield return PressSteel(GamepadButton.West);
        var other=Place(-1.25f,0);
        float prior=e.Hp;
        yield return PressSteel(GamepadButton.North);
        Assert.AreEqual(1,player.Ruptures);
        Assert.Greater(300-other.Hp,0);
        Assert.AreEqual((300-other.Hp)*1.28f,prior-e.Hp,.03f);
    }

    [UnityTest]
    public IEnumerator ParryLeavesTimeToChooseAChargedRiposte()
    {
        Blade(1);
        var e=Place(1.1f,0);
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        Send(Vector2.right);
        yield return new WaitForSeconds(.21f);
        Assert.IsTrue(player.Parrying);
        player.TakeHit(12,Vector2.left);
        Assert.IsTrue(player.CounterReady);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(1.55f);
        Send(Vector2.right);
        yield return new WaitForSeconds(.52f);
        Assert.AreEqual(1,player.Ripostes);
        Assert.AreEqual(300-104*1.4f,e.Hp,.05f);
        Assert.IsFalse(player.CounterReady);
    }

    [UnityTest]
    public IEnumerator OneRapierCounterCanStrikeTwoEnemiesButCountsOnce()
    {
        Blade(1);
        var a=Place(1.25f,.12f);
        var b=Place(1.25f,-.12f);
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        player.TakeHit(12,Vector2.left);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(1,player.Ripostes);
        Assert.AreEqual(a.Hp,b.Hp,.01f);
        Assert.Less(a.Hp,262);
    }

    [UnityTest]
    public IEnumerator GreatswordCrackBelongsToOneTargetAndIsSpentOnce()
    {
        Blade(0);
        var target=Place(1.15f,.09f);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(1.2f);
        Send(Vector2.right);
        yield return new WaitForSeconds(.72f);
        Assert.AreEqual(1,player.GuardBreaks);
        float before=target.Hp;
        var other=Place(1.15f,-.09f);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(26*1.42f,before-target.Hp,.03f);
        Assert.AreEqual(26,300-other.Hp,.03f);
    }

    [UnityTest]
    public IEnumerator TwinCrossCutIsOnlyOnFirstSwingAfterLanding()
    {
        Blade(2);
        Send(Vector2.right,GamepadButton.South,Vector2.right);
        yield return null;
        Assert.IsTrue(player.CampRolling);
        Send(Vector2.right);
        yield return new WaitForSeconds(.37f);
        var afterRoll=player.transform.position;
        Assert.AreEqual(2.58f,afterRoll.x,.02f);
        var prey=Place(afterRoll.x+1.2f,0);
        yield return PressSteel(GamepadButton.West,.94f);
        Assert.AreEqual(300-26*.51f*1.73f*1.24f,prey.Hp,.05f);
        var other=Place(player.transform.position.x+1.25f,0);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(300-26*.51f*1.73f,other.Hp,.05f);
    }

    [UnityTest]
    public IEnumerator TimedRapierCounterFinishesFirstHunter()
    {
        Blade(1);
        var target=Place(1.25f,0);
        Send(Vector2.right,GamepadButton.East);
        yield return null;
        player.TakeHit(8,Vector2.left);
        yield return PressSteel(GamepadButton.West);
        Assert.GreaterOrEqual(300-target.Hp,WoodsEncounter.Health(PackRole.Hunter,0));
    }

    [UnityTest]
    public IEnumerator ExpiredWoundsDoNotDetonateOnNextAttack()
    {
        Blade(2);
        Place(1.2f,0);
        yield return PressSteel(GamepadButton.West,2.85f);
        yield return PressSteel(GamepadButton.West);
        Assert.AreEqual(0,player.Ruptures);
    }
}
