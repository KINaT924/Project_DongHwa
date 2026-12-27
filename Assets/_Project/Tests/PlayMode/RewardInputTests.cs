using System.Collections;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class RewardInputTests
{
    Keyboard keyboard;
    Mouse mouse;
    Gamepad pad;
    InputSettings original, local;
    Player player;
    ZoneRun run;
    float scale, delta;

    [UnitySetUp]
    public IEnumerator ReachClearedFork()
    {
        original=InputSystem.settings;
        local=Object.Instantiate(original);
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=local;
        keyboard=InputSystem.AddDevice<Keyboard>();
        mouse=InputSystem.AddDevice<Mouse>();
        pad=InputSystem.AddDevice<Gamepad>();
        delta=Time.captureDeltaTime;
        scale=Time.timeScale;
        Time.captureDeltaTime=1f/60;
        // The first wood remembers this scale and restores it on unload.
        // Keep the next fixture and the delayed pickup on the same clock.
        Time.timeScale=1;
        var deck=new TrialDeck(new System.Random(372),true);
        for (int i=0;i<TrialDeck.Required;i++) deck.Draw(i);
        TrialJourney.Begin(deck,true,372);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player=Object.FindFirstObjectByType<Player>();
        run=Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(run.InCottage);
        Assert.IsTrue(player.Transformed);

        Assert.AreEqual(0,player.BladeStyle);

        // The first relic is physical loot. Neither a held confirm button
        // nor finishing the encounter should open a modal.
        for (int room=0;room<3;room++)
        {
            player.transform.position=room==0 ? ZoneRun.CottageExit : run.Openings[0];
            yield return null;
            Assert.AreEqual(room,run.RoomIndex);
            if (room==2) Keys(Key.F);
            for (int n=0;n<280 && !run.Open;n++)
            {
                foreach (var enemy in Enemy.Alive.ToArray()) enemy.TakeHit(9999,Vector2.zero);
                yield return null;
            }
            Assert.IsTrue(run.Open);
            Assert.IsFalse(run.ChoosingReward);
            if (room<2) yield return new WaitForSeconds(.45f);
        }
        player.ChooseBlade(1);
        Assert.AreEqual(0,player.BladeStyle);
        Assert.AreEqual(1,run.CurrentDrops.Count);
        var drop=run.CurrentDrops[0];
        Assert.IsTrue(drop.Relic.HasValue);
        Assert.AreEqual(Relics.Grade(drop.Relic.Value),drop.Grade);
        var expected=player.RSlot.Absorb(drop.Grade);
        player.transform.position=drop.Position;
        yield return null;
        Assert.IsTrue(run.InspectingLoot);
        Assert.IsEmpty(player.Relics);
        yield return new WaitForSeconds(.85f);
        Assert.IsEmpty(player.Relics);
        Keys();
        yield return null;
        Keys(Key.Enter);
        yield return null;
        Assert.IsEmpty(player.Relics);
        Keys();
        yield return null;
        Keys(Key.F);
        yield return null;
        Keys();
        yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Assert.IsEmpty(run.CurrentDrops);
        CollectionAssert.AreEqual(new[]{drop.Relic.Value},player.Relics);
        Assert.AreEqual(expected.Grade,player.RGrade);
        Assert.AreEqual(expected.XP,player.RSlot.XP);
        player.LearnRSkill(RSkillKind.Ring,LootGrade.Common);
        player.LearnRSkill(RSkillKind.Dash,LootGrade.Rare);
        Assert.AreEqual(RSkillKind.Strike,player.RSkill);
        Keys();
        yield return null;
    }

    [UnityTest]
    public IEnumerator BuildPairsAndSkillRanksSurviveChangingArts()
    {
        foreach(var id in new[]{RelicId.Glove,RelicId.Thimble,RelicId.Heart,RelicId.Napkin,RelicId.Briar,RelicId.Mirror})
            if(!player.HasRelic(id)) Assert.IsTrue(player.GrantRelic(id));
        StringAssert.Contains("4초",player.PairBonus);
        StringAssert.Contains("55%",player.PairBonus);
        StringAssert.Contains("두 배",player.PairBonus);
        Assert.AreEqual(LootGrade.Legendary,player.RGrade);
        foreach(RSkillKind kind in System.Enum.GetValues(typeof(RSkillKind)))
        {
            player.EquipRSkill(kind,LootGrade.Rare);
            Assert.AreEqual(kind,player.RSkill);
            Assert.AreEqual(LootGrade.Legendary,player.RGrade);
            var names=new System.Collections.Generic.HashSet<string>();
            foreach(LootGrade grade in System.Enum.GetValues(typeof(LootGrade)))
                Assert.IsTrue(names.Add(SkillGrowth.Evolution(kind,grade)));
        }
        yield return null;
    }

    [UnityTest]
    public IEnumerator RefusingTheGraveDoesNotSpendResourcesAndPersistsAcrossVisits()
    {
        yield return new WaitForSeconds(.5f);
        int side=System.Array.IndexOf(run.Map.Rooms[2].Doors,7);
        Assert.GreaterOrEqual(side,0);
        player.transform.position=run.Openings[side];
        yield return null;
        Assert.AreEqual(7,run.RoomIndex);
        for(int n=0;n<360 && !run.Open;n++)
        {
            foreach(var e in Enemy.Alive.ToArray()) e.TakeHit(9999,Vector2.right);
            yield return null;
        }
        Assert.IsTrue(run.Open);
        Assert.IsTrue(run.OmenPosition.HasValue);
        var pos=run.OmenPosition.Value;
        player.transform.position=pos;
        yield return null;
        if(run.InspectingLoot) { Keys(Key.F); yield return null; Keys(); yield return null; }
        StringAssert.Contains("주머니",run.OmenHint);
        StringAssert.DoesNotContain("골드",run.OmenHint);
        float hp=player.Hp;
        int coins=run.Rewards.Gold;
        Pad(GamepadButton.East);
        yield return null;
        Pad();
        yield return new WaitForSeconds(.62f);
        Assert.IsFalse(run.OmenPosition.HasValue);
        Assert.AreEqual(hp,player.Hp);
        Assert.AreEqual(coins,run.Rewards.Gold);
        player.transform.position=run.Openings[(side+2)%4];
        yield return new WaitForSeconds(.62f);
        Assert.AreEqual(2,run.RoomIndex);
        player.transform.position=run.Openings[side];
        yield return null;
        Assert.AreEqual(7,run.RoomIndex);
        Assert.IsFalse(run.OmenPosition.HasValue);
    }

    [UnityTest]
    public IEnumerator UncoveringRootsLeavesOneGiftAndNeverTeleports()
    {
        for(int step=0;step<3;step++)
        {
            yield return new WaitForSeconds(.48f);
            var room=run.Map.Rooms[run.RoomIndex];
            player.transform.position=run.Openings[room.ScentDoor];
            yield return null;
            for(int n=0;n<450 && !run.Open;n++)
            {
                foreach(var e in Enemy.Alive.ToArray()) e.TakeHit(9999,Vector2.right);
                yield return null;
            }
            Assert.IsTrue(run.Open);
        }
        var node=run.Map.Rooms[run.RoomIndex];
        Assert.AreEqual(2,node.BurrowExit);
        int here=run.RoomIndex;
        yield return new WaitForSeconds(.5f);
        player.transform.position=run.BurrowSpot.Value;
        yield return null;
        int before=run.CurrentDrops.Count;
        Keys(Key.Enter);
        yield return null;
        Assert.IsFalse(node.BurrowFound);
        Keys();
        yield return null;
        Keys(Key.F);
        yield return new WaitForSeconds(.6f);
        Assert.IsTrue(node.BurrowFound);
        Assert.AreEqual(before+1,run.CurrentDrops.Count);
        Assert.IsTrue(run.InspectingLoot);
        Keys();
        yield return null;
        Keys(Key.F);
        yield return null;
        Assert.AreEqual(before,run.CurrentDrops.Count);
        Keys();
        yield return null;
        Keys(Key.F);
        yield return null;
        Assert.AreEqual(here,run.RoomIndex);
        Assert.AreEqual(before,run.CurrentDrops.Count);
        Assert.IsNull(run.TrackHint);
        Assert.IsTrue(run.Open);
        Assert.AreEqual(1.36f,run.Camp.TravelScale,.001f);
        Assert.IsTrue(run.Camp.Stand(player.transform.position,.3f));
    }

    [TearDown]
    public void Restore()
    {
        TrialJourney.Reset();
        Time.timeScale=scale;
        Time.captureDeltaTime=delta;
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(pad);
        InputSystem.settings=original;
        Object.Destroy(local);
    }

    void Keys(params Key[] keys) =>
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));

    void Pad(params GamepadButton[] buttons)
    {
        var state=new GamepadState();
        foreach (var button in buttons) state=state.WithButton(button);
        InputSystem.QueueStateEvent(pad,state);
    }

    void MouseAt(Vector2 pos,bool down) =>
        InputSystem.QueueStateEvent(mouse,new MouseState { position=pos }.WithButton(MouseButton.Left,down));

    static RectTransform Card(int number) =>
        GameObject.Find("Reward "+number).GetComponent<RectTransform>();

    IEnumerator OpenSkills(bool gamepad=false)
    {
        if (gamepad) Pad(GamepadButton.LeftShoulder);
        else Keys(Key.Q);
        yield return null;
        if (gamepad) Pad();
        else Keys();
        yield return new WaitForSeconds(.34f);
        Assert.IsTrue(run.ManagingSkills);
        Assert.IsTrue(player.InStory);
        Canvas.ForceUpdateCanvases();
    }

    [UnityTest]
    public IEnumerator HoldingConfirmRequiresFreshPadPress_NoSlotChangeOrAttackOnClose()
    {
        Pad(GamepadButton.South,GamepadButton.LeftShoulder);
        yield return null;
        Pad(GamepadButton.South);
        yield return new WaitForSeconds(.34f);
        Assert.IsTrue(run.ManagingSkills);
        Assert.AreEqual(0,run.RewardFocus);
        var feet=player.transform.position;
        Pad(GamepadButton.DpadLeft);
        yield return null;
        Assert.AreEqual(2,run.RewardFocus);
        Assert.IsTrue(player.Transformed,"D-pad left navigates and must not drop the hood");
        Pad(GamepadButton.South,GamepadButton.West);
        yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Assert.AreEqual(RSkillKind.Dash,player.RSkill);
        Assert.GreaterOrEqual((int)player.RGrade,(int)LootGrade.Rare);
        for (int i=0;i<12;i++) yield return null;
        Assert.AreEqual(1,player.Relics.Count);
        Assert.AreEqual(feet,player.transform.position);
        Assert.AreEqual(Player.ActionState.Free,player.State);
        Pad();
        yield return null;
        Pad(GamepadButton.Select);
        yield return null;
        Assert.IsTrue(run.ChoosingReward);
        Pad(GamepadButton.East);
        yield return null;
        Pad();
        for (int i=0;i<4;i++) yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Assert.AreEqual(Player.ActionState.Free,player.State,"B should not parry after dismissing inventory");
        Pad(GamepadButton.West);
        yield return null;
        Assert.AreEqual(Player.ActionState.Windup,player.State);
    }

    [UnityTest]
    public IEnumerator PointerMissIsIgnored_AHeldChoiceClickCannotBecomeASwordStrike()
    {
        yield return OpenSkills();
        var card=Card(2);
        var center=RectTransformUtility.WorldToScreenPoint(null,card.position);
        Assert.AreEqual(SkillGrowth.SkillName(RSkillKind.Ring),card.Find("Name").GetComponent<Text>().text);
        MouseAt(Vector2.one,true);
        yield return null;
        Assert.IsTrue(run.ChoosingReward);
        MouseAt(center,false);
        yield return null;
        Assert.AreEqual(1,run.RewardFocus);
        MouseAt(center,true);
        for (int n=0;n<16;n++) yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Assert.AreEqual(RSkillKind.Ring,player.RSkill);
        Assert.IsFalse(player.InStory,"A held click must not lock movement after selecting a reward");
        Assert.AreEqual(Player.ActionState.Free,player.State);
        MouseAt(center,false);
        for (int n=0;n<5;n++) yield return null;
        Assert.IsFalse(player.InStory);
        Assert.AreEqual(Player.ActionState.Free,player.State);
        MouseAt(center,true);
        yield return null;
        Assert.AreEqual(Player.ActionState.Windup,player.State);
    }

    [UnityTest]
    public IEnumerator KeyboardNavigation_InventoryAcrossPagesIsReadOnly()
    {
        yield return OpenSkills();
        Keys(Key.D);
        yield return null;
        Assert.AreEqual(1,run.RewardFocus);
        Keys(Key.LeftArrow);
        yield return null;
        Assert.AreEqual(0,run.RewardFocus);
        Keys();
        yield return null;
        Keys(Key.LeftArrow);
        yield return null;
        Assert.AreEqual(2,run.RewardFocus);
        Keys(Key.F);
        yield return null;
        Keys();
        for (int n=0;n<4;n++) yield return null;
        Assert.AreEqual(1,player.Relics.Count);
        Assert.AreEqual(RSkillKind.Dash,player.RSkill);
        for (int n=0;n<Relics.Count && player.Relics.Count<4;n++) player.GrantRelic((RelicId)n);
        var before=run.Rewards.Gold;
        Keys(Key.Tab);
        yield return null;
        Assert.IsTrue(run.ChoosingReward);
        Keys(Key.A);
        yield return null;
        Assert.AreEqual(3,run.RewardFocus);
        Assert.AreEqual(Relics.Name(player.Relics[3]),Card(1).Find("Name").GetComponent<Text>().text);
        Assert.IsNull(GameObject.Find("Reward 2"));
        Keys();
        yield return null;
        foreach(var leaf in new[]{"Previous relics","Next relics"})
        {
            Vector2 position=RectTransformUtility.WorldToScreenPoint(null,GameObject.Find(leaf).transform.position);
            MouseAt(position,true);
            yield return null;
            MouseAt(position,false);
            yield return null;
            Assert.AreEqual(leaf=="Previous relics"?0:3,run.RewardFocus);
            Assert.IsTrue(run.ChoosingReward);
        }
        Keys(Key.Escape);
        yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Assert.AreEqual(before,run.Rewards.Gold);
        Assert.AreEqual(4,player.Relics.Count);
        Assert.AreEqual(2,run.RoomIndex);
    }

    [UnityTest]
    public IEnumerator CancellingWithKeyboardOrPadKeepsTheOriginalTechnique()
    {
        for(int i=0;i<3;i++)
        {
            yield return OpenSkills(i==2);
            Keys(Key.RightArrow);
            yield return null;
            Assert.AreEqual(1,run.RewardFocus);
            Keys();
            yield return null;
            if(i==2) Pad(GamepadButton.East);
            else Keys(i==0 ? Key.Q : Key.Escape);
            yield return null;
            Pad();
            Keys();
            for(int j=0;j<5;j++) yield return null;
            Assert.IsFalse(run.ChoosingReward || run.CampMenuOpen || player.InStory);
            Assert.AreEqual(RSkillKind.Strike,player.RSkill);
            Assert.AreEqual(Player.ActionState.Free,player.State);
        }
    }

    [UnityTest]
    public IEnumerator EquippedSkillTravelsToNextFightAndNeitherInputCanSwapDuringCombat()
    {
        yield return OpenSkills();
        Keys(Key.D);
        yield return null;
        Keys(Key.Enter);
        yield return null;
        Keys();
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(RSkillKind.Ring,player.RSkill);
        var growth=player.RSlot;
        int next=run.Map.Rooms[2].Doors[1];
        player.transform.position=run.Openings[1];
        yield return null;
        Assert.AreEqual(next,run.RoomIndex);
        Assert.IsFalse(run.Open);
        Keys(Key.Q);
        yield return null;
        Assert.IsFalse(run.ChoosingReward);
        Keys();
        Pad(GamepadButton.LeftShoulder);
        yield return null;
        Assert.IsFalse(run.ManagingSkills || player.InStory);
        Assert.AreEqual(RSkillKind.Ring,player.RSkill);
        Assert.AreEqual(growth.Grade,player.RGrade);
        Assert.AreEqual(growth.XP,player.RSlot.XP);
        Assert.AreEqual(1,player.Relics.Count);
    }

    IEnumerator Tap(Key key)
    {
        Keys(key);
        yield return null;
        Keys();
        yield return null;
    }

    IEnumerator Bindings()
    {
        yield return Tap(Key.Escape);
        for(int i=0;i<3;i++) yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
    }

    [UnityTest]
    public IEnumerator RewardGuidesFollowRemappedMovementAndReset()
    {
        string Guide()=>GameObject.Find("Relic table/Display/Controls")?.GetComponent<Text>().text;
        yield return Bindings();
        for(int i=0;i<7;i++) yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.J);
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.L);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Q);
        string skills=Guide();
        yield return Tap(Key.L);
        int right=run.RewardFocus;
        yield return Tap(Key.J);
        int left=run.RewardFocus;
        yield return Tap(Key.Q);
        yield return null;
        yield return Tap(Key.Tab);
        string inventory=Guide();
        yield return Tap(Key.Tab);
        yield return null;
        // Restore the shared session before reporting any failure.
        yield return Bindings();
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Q);
        StringAssert.StartsWith("J L /",skills);
        StringAssert.StartsWith("J L /",inventory);
        Assert.AreEqual(1,right);
        Assert.AreEqual(0,left);
        StringAssert.StartsWith("A D /",Guide());
    }

    [UnityTest]
    public IEnumerator RebindingSkillToQMovesTheMenuToEAndResetRestoresQ()
    {
        yield return Bindings();
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.Q);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Tap(Key.E);
        bool remapped=run.ManagingSkills;
        if(remapped) yield return Tap(Key.E);
        yield return null;
        yield return Bindings();
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Q);
        Assert.IsTrue(remapped);
        Assert.IsTrue(run.ManagingSkills);
    }
}
