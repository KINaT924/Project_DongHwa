using System.Collections;
using System.Linq;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WoodsEconomyPlayTests
{
    InputSettings original, settings;
    Keyboard keyboard;
    Player hero;
    ZoneRun run;
    float scale, delta;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        scale=Time.timeScale;
        delta=Time.captureDeltaTime;
        Time.timeScale=1;
        Time.captureDeltaTime=1f/24;
        original=InputSystem.settings;
        settings=Object.Instantiate(original);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=settings;
        keyboard=InputSystem.AddDevice<Keyboard>();
        yield return StartJourney(9457);
    }

    IEnumerator StartJourney(int seed)
    {
        var deck=new TrialDeck(new System.Random(42),true);
        deck.Draw(2);deck.Draw(0);deck.Draw(4);
        TrialJourney.Begin(deck,true,seed);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        hero=Object.FindFirstObjectByType<Player>();
        run=Object.FindFirstObjectByType<ZoneRun>();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings=original;
        Object.Destroy(settings);
        Time.captureDeltaTime=delta;
        Time.timeScale=scale;
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("TrialHall");
    }

    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;
    }

    [UnityTest]
    public IEnumerator ChartCursorReadsOnlyVisibleNeighboursAndLeavesTheActorInPlace()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        yield return Press(Key.M);
        Assert.IsTrue(run.MapOpen);
        Assert.IsNull(GameObject.Find("Field HUD"));
        Assert.IsNull(GameObject.Find("Gold and relics"));
        var bookmark=GameObject.Find("Bookmark").GetComponent<RectTransform>();
        Vector2 before=bookmark.anchoredPosition;
        var start=hero.transform.position;
        var graph=run.Map;
        int visible=Enumerable.Range(0,graph.Rooms.Count).Count(graph.OnMap);
        int d=System.Array.FindIndex(graph.Rooms[0].Doors,i=>i>=0);
        var directions=new[]{Key.UpArrow,Key.RightArrow,Key.DownArrow,Key.LeftArrow};
        yield return Press(directions[d]);
        Assert.AreNotEqual(before,bookmark.anchoredPosition);
        var edge=bookmark.anchoredPosition;
        yield return Press(directions[d]);
        Assert.AreEqual(edge,bookmark.anchoredPosition);
        Assert.IsFalse(graph.OnMap(graph.Boss));
        Assert.AreEqual(visible,Enumerable.Range(0,graph.Rooms.Count).Count(graph.OnMap));
        Assert.AreEqual(start,hero.transform.position);
        Assert.AreEqual(0,run.RoomIndex);
        yield return Press(directions[(d+2)%4]);
        Assert.AreEqual(before,bookmark.anchoredPosition);
        yield return Press(Key.Escape);
        Assert.IsFalse(run.MapOpen);
        yield return null;
        Assert.IsNotNull(GameObject.Find("Field HUD"));
    }

    [UnityTest]
    public IEnumerator ResidentsWakeAfterAShortWatchAndTrackBothSidesOfAPassage()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        var first=Enemy.Alive.Single();
        Assert.IsTrue(first.Unaware);
        Assert.IsFalse(run.Open);
        yield return Press(Key.M);
        for(int i=0;i<38;i++)yield return null;
        Assert.IsTrue(first.Unaware);
        yield return Press(Key.Escape);
        yield return new WaitForSeconds(1.45f);
        Assert.IsFalse(first.Unaware);
        yield return Clear();
        Assert.IsFalse(run.Map.Rooms[0].Walked(0));
        hero.transform.position=run.Openings[0];
        yield return null;
        yield return null;
        Assert.AreEqual(1,run.RoomIndex);
        Assert.IsTrue(run.Map.Rooms[0].Walked(0) && run.Map.Rooms[1].Walked(2));
        Assert.IsFalse(run.Map.Rooms[1].Walked(0));
        Assert.IsTrue(Enemy.Alive.Any(e=>e.Unaware));
        Enemy.Alive.First(e=>e.Unaware).TakeHit(1,Vector2.zero);
        Assert.IsFalse(Enemy.Alive.Any(e=>e.Unaware));
        Assert.IsFalse(run.Open);
        Assert.IsFalse(run.Map.OnMap(run.Map.Boss));
    }

    IEnumerator WaitForContactCue()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        var wolf=Enemy.Alive.Single();
        for(int i=0;i<180;i++)
        {
            if(wolf.IncomingContact is float eta && eta<=.206f)
            {
                Assert.Greater(eta,.115f,"First cue must leave time to respond.");
                yield break;
            }
            yield return null;
        }
        Assert.Fail("No approach warning before the first attack.");
    }

    [UnityTest]
    public IEnumerator HunterCuePredictsFirstContactAtLowFrameRate()
    {
        yield return WaitForContactCue();
        var wolf=Enemy.Alive.Single();
        float due=Time.time+wolf.IncomingContact.Value;
        float hp=hero.Hp;
        while(Time.time<due+.25f && hero.Hp==hp)yield return null;
        Assert.Less(hero.Hp,hp);
        Assert.That(Time.time-due,Is.InRange(-.045f,.09f));
        Assert.IsNull(wolf.IncomingContact);
        Assert.IsFalse(wolf.OffGuard);
    }

    [UnityTest]
    public IEnumerator LeavingLockedLaneCancelsCueAndExposesHunterTemporarily()
    {
        yield return WaitForContactCue();
        var wolf=Enemy.Alive.Single();
        float hp=hero.Hp;
        hero.transform.position+=Vector3.right*2;
        Assert.IsNull(wolf.IncomingContact);
        for(int i=0;i<28 && !wolf.OffGuard;i++)yield return null;
        Assert.AreEqual(hp,hero.Hp);
        Assert.IsTrue(wolf.OffGuard);
        float before=wolf.Hp;
        wolf.TakeHit(8,Vector2.zero);
        Assert.AreEqual(before-10,wolf.Hp,.01f);
        yield return new WaitForSeconds(.56f);
        Assert.IsFalse(wolf.OffGuard);
        wolf.TakeHit(8,Vector2.zero);
        Assert.AreEqual(before-18,wolf.Hp,.01f);
    }

    [UnityTest]
    public IEnumerator MapAndPauseResumeTheSameFightWithFormSwapAndRoll()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        var first=run.Camp;
        Assert.IsTrue(first.Woods);
        Assert.IsFalse(run.Map.OnMap(run.Map.Boss));
        yield return Press(Key.M);
        Assert.IsTrue(run.MapOpen);
        Assert.IsTrue(first.Paused);
        float clock=Time.time;
        yield return null;
        Assert.AreEqual(clock,Time.time);
        yield return Press(Key.Escape);
        Assert.IsFalse(run.MapOpen);
        Assert.IsFalse(run.CampMenuOpen);
        yield return Press(Key.Escape);
        Assert.IsTrue(run.CampMenuOpen);
        yield return Press(Key.Escape);
        Assert.IsFalse(first.Paused);
        Assert.AreEqual(1,Time.timeScale);
        Assert.IsTrue(hero.Transformed);
        yield return Press(Key.Digit1);
        Assert.IsFalse(hero.Transformed);
        yield return Press(Key.Digit1);
        Assert.IsTrue(hero.Transformed);
        yield return Press(Key.Space);
        Assert.IsTrue(hero.CampRolling);
        Assert.AreSame(first,run.Camp);
        Assert.AreEqual(0,run.RoomIndex);
    }

    IEnumerator Clear()
    {
        var deadline=Time.time+18;
        while(!run.Open && Time.time<deadline)
        {
            Assert.LessOrEqual(Enemy.Alive.Count,ZoneRules.MaxAlive);
            foreach (var enemy in Enemy.Alive.ToArray()) enemy.TakeHit(9999,Vector2.zero);
            yield return null;
        }
        Assert.IsTrue(run.Open,run.CurrentKind.ToString());
        yield return new WaitForSeconds(.4f);
        Assert.IsFalse(run.ChoosingReward);
        foreach (var item in run.CurrentDrops.Where(d=>d.Relic.HasValue).ToArray())
        {
            Assert.AreEqual(Relics.Grade(item.Relic.Value),item.Grade);
            hero.transform.position=item.Position;
            yield return null;
        Assert.IsTrue(run.InspectingLoot);
        yield return Press(Key.F);
            Assert.IsTrue(hero.HasRelic(item.Relic.Value));
            Assert.IsFalse(run.CurrentDrops.Contains(item));
            Assert.IsFalse(run.ChoosingReward);
        }
    }

    IEnumerator Travel(int id)
    {
        int door=System.Array.IndexOf(run.Map.Rooms[run.RoomIndex].Doors,id);
        Assert.GreaterOrEqual(door,0);
        hero.transform.position=run.Openings[door];
        yield return null;
        Assert.AreEqual(id,run.RoomIndex);
        yield return Clear();
    }

    [UnityTest]
    public IEnumerator SmithRefusesDebtKeepsTheHandAndDoesNotChargeTwice()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        yield return Travel(1);
        yield return Travel(2);
        var target=new[]{3,5,7,8}.Single(i=>run.Map.Rooms[i].Site==ForestSite.Forge);
        for(int id=target<=5?3:7;id<=target;id++)yield return Travel(id);
        var room=run.Map.Rooms[target];
        run.Rewards.FindCoins(19-run.Rewards.Gold);
        hero.transform.position=run.Camp.SitePoint;
        yield return null;
        yield return Press(Key.F);
        Assert.IsTrue(room.SiteFound && run.ReadingSite && run.Camp.Paused);
        var offer=run.ForgeOption(1);
        yield return Press(Key.RightArrow);
        Assert.AreEqual(1,run.SiteFocus);
        yield return Press(Key.Enter);
        Assert.IsTrue(run.ReadingSite);
        Assert.AreEqual(19,run.Rewards.Gold);
        Assert.IsFalse(room.SiteUsed || hero.Forged(offer));
        yield return Press(Key.Escape);
        Assert.IsFalse(run.ReadingSite || run.Camp.Paused || run.CampMenuOpen);
        run.Rewards.FindCoins(1);
        yield return new WaitForSeconds(.36f);
        yield return Press(Key.F);
        Assert.AreEqual(offer,run.ForgeOption(1));
        yield return Press(Key.D);
        yield return Press(Key.Enter);
        Assert.AreEqual(0,run.Rewards.Gold);
        Assert.IsTrue(room.SiteUsed && run.Rewards.Paid(0) && hero.Forged(offer));
        Assert.AreEqual(ForgeArts.Name(offer),hero.Engraving);
        run.Rewards.FindCoins(50);
        yield return new WaitForSeconds(.36f);
        yield return Press(Key.F);
        Assert.IsFalse(run.ReadingSite);
        Assert.AreEqual(50,run.Rewards.Gold);
        yield return Press(Key.M);
        var labels=Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None);
        Assert.IsTrue(labels.Any(t=>t.text.Contains("각성 완료")));
        Assert.IsTrue(labels.Any(t=>t.text.Contains(hero.Engraving)));
        yield return Press(Key.Escape);
    }

    [UnityTest]
    public IEnumerator SupperIsOptionalAndCanOnlyBeEatenOnce()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        foreach(int id in new[]{1,2,7,8,9})yield return Travel(id);
        var hp=hero.MaxHp;
        Assert.AreEqual(ForestSite.Cottage,run.Camp.Site);
        hero.transform.position=run.Camp.SitePoint;
        yield return null;
        yield return Press(Key.F);
        Assert.IsTrue(run.ReadingSite);
        yield return Press(Key.Escape);
        Assert.AreEqual(hp,hero.MaxHp);
        yield return new WaitForSeconds(.36f);
        yield return Press(Key.F);
        yield return Press(Key.Enter);
        Assert.AreEqual(hp+6,hero.MaxHp);
        yield return new WaitForSeconds(.36f);
        yield return Travel(8);
        yield return Travel(9);
        hero.transform.position=run.Camp.SitePoint;
        yield return null;
        yield return Press(Key.F);
        Assert.IsFalse(run.ReadingSite);
        Assert.AreEqual(hp+6,hero.MaxHp);
    }

    [UnityTest]
    public IEnumerator ChainHitsOnlyTheFirstWaveAndDropsARealManualPickup()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        foreach(int id in new[]{1,2,3,4,5})yield return Travel(id);
        int gate=System.Array.IndexOf(run.Map.Rooms[5].Doors,6);
        hero.transform.position=run.Openings[gate];
        yield return null;
        Assert.AreEqual(ForestSite.Abattoir,run.Camp.Site);
        hero.transform.position=run.Camp.SitePoint;
        yield return new WaitForSeconds(.38f);
        yield return Press(Key.F);
        Assert.IsTrue(run.ReadingSite);
        float clock=Time.time;
        yield return null;
        Assert.AreEqual(clock,Time.time);
        yield return Press(Key.Enter);
        Assert.IsFalse(run.ReadingSite);
        Assert.IsFalse(run.Open);
        var drop=run.CurrentDrops.Single();
        Assert.AreEqual(LootGrade.Rare,drop.Grade);
        Assert.IsFalse(drop.Relic.HasValue);
        hero.transform.position=drop.Position;
        yield return new WaitForSeconds(.92f);
        Assert.IsTrue(run.InspectingLoot);
        Assert.AreEqual(3,Enemy.Alive.Count);
        foreach(var e in Enemy.Alive)Assert.AreEqual(e.MaxHp-32,e.Hp,.01f);
        yield return Press(Key.Enter);
        Assert.AreEqual(1,run.CurrentDrops.Count);
        yield return Press(Key.F);
        Assert.IsEmpty(run.CurrentDrops);
        Assert.IsTrue(hero.KnowsRSkill(drop.Skill));
        Assert.IsNull(run.SiteHint);
        foreach(var e in Enemy.Alive.ToArray())e.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(1.3f);
        Assert.IsNotEmpty(Enemy.Alive);
        foreach(var e in Enemy.Alive)Assert.AreEqual(e.MaxHp,e.Hp,.01f);
        Assert.IsFalse(run.Open);
        yield return Clear();
    }

    [UnityTest]
    public IEnumerator AbattoirChainAndCoinsLeaveTheSameThreeChestDrops()
    {
        foreach(bool chain in new[]{false,true})
        {
            yield return StartJourney(8);
            yield return ReachCampApproach(false);
            hero.transform.position=run.Camp.SitePoint;
            yield return null;
            yield return Press(Key.F);
            Assert.IsTrue(run.ReadingSite);
            if(!chain) yield return Press(Key.RightArrow);
            yield return Press(Key.Enter);
            Assert.IsTrue(run.Map.Rooms[6].SiteUsed);
            if(chain)
            {
                var manual=run.CurrentDrops.Single();
                Assert.AreEqual(LootGrade.Rare,manual.Grade);
                Assert.AreEqual(RSkillKind.Fork,manual.Skill);
            }
            else Assert.AreEqual(60,run.Rewards.Gold);
            yield return new WaitForSeconds(.4f);
            var expected=new[]{RSkillKind.Fork,RSkillKind.Ring,RSkillKind.Dash};
            for(int i=0;i<3;i++)
            {
                if(i>0) yield return Travel(6-i);
                var field=run.Camp;
                var box=field.GrowthBox;
                var before=run.CurrentDrops.ToArray();
                field.Strike(box.Center-Vector2.up,Vector2.up,1.4f,1.1f,true,20,1,byPlayer:true);
                var drop=run.CurrentDrops.Except(before).Single();
                Assert.AreEqual(expected[i],drop.Skill,$"chain={chain} chest={i+1}");
                Assert.AreEqual(LootGrade.Common,drop.Grade);
                yield return Clear();
            }
        }
    }

    [UnityTest]
    public IEnumerator ChestSkillWaitsForPickupAndRemainsLearnedAcrossRooms()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        yield return Travel(1);
        var chest=run.Camp.GrowthBox;
        Assert.NotNull(chest);
        run.Camp.Strike(chest.Center-Vector2.up,Vector2.up,1.4f,1.1f,true,20,1,byPlayer:true);
        Assert.IsTrue(chest.Broken);
        var drop=run.CurrentDrops.Single();
        Assert.IsNull(drop.Relic);
        Assert.AreNotEqual(RSkillKind.Strike,drop.Skill);
        Assert.IsFalse(hero.KnowsRSkill(drop.Skill));
        hero.transform.position=Vector2.zero;
        yield return Clear();
        yield return Travel(0);
        Assert.IsEmpty(run.CurrentDrops);
        Assert.AreSame(drop,run.DropsIn(1).Single());
        yield return Press(Key.M);
        Assert.IsTrue(run.MapOpen);
        Assert.IsTrue(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
            .Any(label=>label.text=="남은 전리품    1"));
        yield return Press(Key.Escape);
        yield return null;
        yield return Travel(1);
        Assert.IsFalse(hero.OwnedRSkills.Contains(drop.Skill));
        hero.transform.position=drop.Position;
        yield return null;
        Assert.IsTrue(run.InspectingLoot);
        yield return Press(Key.F);
        Assert.IsEmpty(run.CurrentDrops);
        Assert.IsTrue(hero.OwnedRSkills.Contains(drop.Skill));
        yield return Press(Key.M);
        Assert.IsTrue(run.MapOpen);
        Assert.IsTrue(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
            .Any(label=>label.text=="남은 전리품 없음"));
        yield return Press(Key.Escape);
        yield return null;
        Assert.AreEqual(drop.Grade,hero.RItemGrade(drop.Skill));
        Assert.AreEqual(RSkillKind.Strike,hero.RSkill);
        yield return Travel(0);
        yield return Travel(1);
        Assert.IsEmpty(run.CurrentDrops);
        Assert.AreEqual(2,hero.OwnedRSkills.Count);
        Assert.AreEqual(5,run.Rewards.Gold);
    }

    IEnumerator ReachCampApproach(bool detour)
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        yield return Travel(1);
        yield return Travel(2);
        var m=run.Map;
        int target=m.Rooms[2].Doors.First(n=>n>=0 && m.Rooms[n].Kind==(detour?RoomKind.Elite:RoomKind.Armor));
        int previous=2;
        while(m.Rooms[target].Kind!=RoomKind.Rally)
        {
            yield return Travel(target);
            // Keep this test on the full cottage route so both purchases
            // are funded, even though the river path now closes a loop.
            int next=m.Rooms[target].Doors.Single(n=>n>=0 && n!=previous &&
                !(m.Rooms[target].Kind==RoomKind.Ambush && detour && m.Rooms[n].Kind==RoomKind.Patrol) &&
                !(m.Rooms[target].Kind==RoomKind.Patrol && detour && m.Rooms[n].Kind==RoomKind.Ambush));
            previous=target;
            target=next;
        }
        yield return Travel(target);
    }

    IEnumerator ReachShop(bool detour)
    {
        yield return ReachCampApproach(detour);
        yield return Travel(run.Map.Camp);
        Assert.AreEqual(detour?75:50,run.Rewards.Gold);
        Assert.AreEqual(detour?3:2,hero.Relics.Count);
        yield return Travel(run.Map.Shop);
        Assert.IsTrue(run.AtShop);
        Assert.IsEmpty(Enemy.Alive);
        hero.transform.position=ZoneRun.CounterPoint;
        yield return Press(Key.F);
        yield return new WaitForSeconds(.35f);
        Assert.IsTrue(run.ChoosingReward);
    }

    [UnityTest]
    public IEnumerator ShortcutThroughTheClearingRequiresFreshInputAtTheKingGate()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        foreach(int room in new[]{1,2,7,8,11,6,run.Map.Camp}) yield return Travel(room);
        Assert.AreEqual(60,run.Rewards.Gold);
        Assert.IsFalse(run.Map.Rooms[9].Seen);
        var rooms=run.Map.Rooms;
        int crossing=rooms[run.Map.Camp].Doors.Single(id=>id>=0 && rooms[id].Kind==RoomKind.Crossing);
        yield return Travel(crossing);
        int clearing=Enumerable.Range(0,rooms.Count).Single(id=>rooms[id].Quiet);
        yield return FollowDoors(clearing);
        Assert.IsEmpty(Enemy.Alive);
        Assert.NotNull(run.Camp.GrowthBox);
        Assert.AreEqual(60,run.Rewards.Gold);
        int approach=rooms[run.Map.Boss].Doors.Single(id=>id>=0);
        yield return FollowDoors(approach);
        Assert.IsTrue(run.Map.OnMap(run.Map.Boss));
        int side=System.Array.IndexOf(rooms[approach].Doors,run.Map.Boss);
        hero.transform.position=Vector2.zero;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
        yield return null;
        hero.transform.position=run.Openings[side];
        yield return new WaitForSeconds(.4f);
        Assert.IsFalse(run.InBossRoom);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;
        yield return Press(Key.F);
        Assert.IsTrue(run.InBossRoom);
        Assert.IsTrue(Enemy.Alive.Any(e=>e.King));
        Assert.IsFalse(run.Open);
        Assert.IsNull(run.Camp.GrowthBox);
    }

    IEnumerator FollowDoors(int target)
    {
        // Walk the graph through the room transitions, never load the destination directly.
        var queue=new System.Collections.Generic.Queue<int>();
        int[] next=Enumerable.Repeat(-1,run.Map.Rooms.Count).ToArray();
        queue.Enqueue(target);
        next[target]=target;
        while(queue.Count>0 && next[run.RoomIndex]<0)
        {
            int room=queue.Dequeue();
            foreach(int id in run.Map.Rooms[room].Doors)
            {
                if(id<0 || next[id]>=0 || id==run.Map.Boss) continue;
                next[id]=room;
                queue.Enqueue(id);
            }
        }
        Assert.GreaterOrEqual(next[run.RoomIndex],0);
        while(run.RoomIndex!=target) yield return Travel(next[run.RoomIndex]);
    }

    [UnityTest]
    public IEnumerator ShortPath_FullHealthRejectsTonic_ShopRemembersRelicAndBudget()
    {
        yield return ReachShop(false);
        yield return Press(Key.F);
        Assert.AreEqual(50,run.Rewards.Gold);
        Assert.IsFalse(run.Rewards.TonicSold);
        yield return Press(Key.RightArrow);
        yield return Press(Key.Enter);
        Assert.IsTrue(hero.HasRelic(run.Rewards.Stock));
        Assert.AreEqual(5,run.Rewards.Gold);
        yield return Press(Key.F);
        Assert.AreEqual(3,hero.Relics.Count);
        yield return Press(Key.Escape);
        yield return new WaitForSeconds(.4f);
        yield return Travel(run.Map.Camp);
        yield return Travel(run.Map.Shop);
        Assert.IsTrue(run.Rewards.RelicSold);
        Assert.AreEqual(5,run.Rewards.Gold);
        Assert.AreEqual(3,hero.Relics.Count);
        hero.SetHpRatio(.5f);
        Assert.IsFalse(run.Rewards.Buy(0,hero));
        Assert.AreEqual(5,run.Rewards.Gold);
    }

    [UnityTest]
    public IEnumerator LongPath_SharedHealthAndBothPurchases_ResetOnNewRun()
    {
        yield return ReachShop(true);
        hero.SetHpRatio(.5f);
        // Reopen to refresh the price tags after simulating missing health.
        yield return Press(Key.Escape);
        yield return new WaitForSeconds(.4f);
        yield return Press(Key.F);
        yield return new WaitForSeconds(.4f);
        float before=hero.Hp;
        yield return Press(Key.F);
        Assert.AreEqual(before+WoodsRewards.TonicHealth,hero.Hp,.01f);
        Assert.IsTrue(run.Rewards.TonicSold);
        yield return Press(Key.F);
        Assert.AreEqual(45,run.Rewards.Gold);
        yield return Press(Key.D);
        yield return Press(Key.F);
        Assert.AreEqual(0,run.Rewards.Gold);
        Assert.AreEqual(4,hero.Relics.Distinct().Count());
        yield return Press(Key.Escape);
        yield return new WaitForSeconds(.4f);
        hero.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(3.4f);
        Assert.AreEqual("TrialHall",SceneManager.GetActiveScene().name);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        var next=Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsFalse(next.Rewards.TonicSold || next.Rewards.RelicSold);
        Assert.AreEqual(0,next.Rewards.Gold);
        Assert.IsEmpty(Object.FindFirstObjectByType<Player>().Relics);
    }

    IEnumerator CollectOnce(int expected)
    {
        Assert.IsTrue(run.FangDrop.HasValue);
        Assert.AreEqual(expected-1,hero.FangTier);
        hero.transform.position=run.FangDrop.Value;
        yield return null;
        Assert.IsTrue(run.InspectingLoot);
        yield return Press(Key.F);
        Assert.IsNull(run.FangDrop);
        Assert.AreEqual(expected,hero.FangTier);
        yield return new WaitForSeconds(.6f);
        Assert.AreEqual(expected,hero.FangTier);
    }

    [UnityTest]
    public IEnumerator LeaveDropComeBackAndEvolveOnlyOnce()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        yield return Travel(1);
        yield return Travel(2);
        var m=run.Map;
        int Neighbor(int id,RoomKind kind) => m.Rooms[id].Doors.Single(i=>i>=0 && m.Rooms[i].Kind==kind);
        int armor=Neighbor(2,RoomKind.Armor);
        int ambush=Neighbor(armor,RoomKind.Ambush);
        yield return Travel(armor);
        yield return Travel(ambush);
        var dropped=run.FangDrop;
        Assert.IsTrue(dropped.HasValue);
        yield return Travel(armor);
        Assert.IsNull(run.FangDrop);
        yield return Travel(ambush);
        Assert.AreEqual(dropped,run.FangDrop);
        yield return CollectOnce(1);
        int patrol=Neighbor(ambush,RoomKind.Patrol);
        yield return Travel(patrol);
        yield return Travel(ambush);
        Assert.IsNull(run.FangDrop);
        yield return Travel(patrol);
        yield return Travel(Neighbor(patrol,RoomKind.Rally));
        yield return Travel(m.Camp);
        yield return CollectOnce(2);
        int crossing=Neighbor(m.Camp,RoomKind.Crossing);
        yield return Travel(crossing);
        int trail=m.Rooms[crossing].Doors[1];
        yield return Travel(trail);
        yield return Travel(Neighbor(trail,RoomKind.Armor));
        yield return CollectOnce(3);
        Assert.AreEqual(2,hero.Relics.Count,"Fang does not consume an ordinary relic slot.");
        hero.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(3.4f);
        Assert.AreEqual("TrialHall",SceneManager.GetActiveScene().name);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        Assert.AreEqual(0,Object.FindFirstObjectByType<Player>().FangTier);
    }

    [UnityTest]
    public IEnumerator StandingInClosedDoorOnLastKillWaitsForDirection()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        int door=System.Array.IndexOf(run.Map.Rooms[0].Doors,1);
        Assert.GreaterOrEqual(door,0);
        var until=Time.time+6;
        while(Enemy.Alive.Count==0 && Time.time<until)yield return null;
        Assert.IsNotEmpty(Enemy.Alive);
        hero.transform.position=run.Openings[door];
        foreach(var enemy in Enemy.Alive.ToArray())enemy.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(.8f);
        Assert.IsTrue(run.Open);
        Assert.AreEqual(0,run.RoomIndex);
        yield return Press(new[]{Key.W,Key.D,Key.S,Key.A}[door]);
        Assert.AreEqual(1,run.RoomIndex);
    }

    IEnumerator WalkInto(int id)
    {
        int door=System.Array.IndexOf(run.Map.Rooms[run.RoomIndex].Doors,id);
        Assert.GreaterOrEqual(door,0,$"No path from {run.RoomIndex} to {id} via {string.Join(",",run.Map.Rooms[run.RoomIndex].Doors)}");
        hero.transform.position=run.Openings[door];
        yield return null;
        Assert.AreEqual(id,run.RoomIndex);
        Assert.AreEqual(1f,run.Camp.TravelScale);
    }

    [UnityTest]
    public IEnumerator NestedWolvesAndBannerCannotSkipLivingEnemies()
    {
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return Clear();
        yield return Travel(1);
        yield return Travel(2);
        int Neighbor(int id,RoomKind kind) => run.Map.Rooms[id].Doors.Single(i=>i>=0 && run.Map.Rooms[i].Kind==kind);
        var armor=Neighbor(2,RoomKind.Armor);
        yield return WalkInto(armor);
        var trap=run.Camp.Snares[0];
        hero.transform.position=trap;
        float before=hero.Hp;
        yield return null;
        Assert.AreEqual(before-5,hero.Hp,.01f);
        yield return null;
        Assert.AreEqual(before-5,hero.Hp,.01f);
        yield return Clear();
        int ambush=Neighbor(armor,RoomKind.Ambush);
        yield return Travel(ambush);
        int patrol=Neighbor(ambush,RoomKind.Patrol);
        yield return WalkInto(patrol);
        Assert.IsTrue(run.Camp.Nesting);
        yield return new WaitForSeconds(1.35f);
        foreach(var wolf in Enemy.Alive)wolf.enabled=false;
        yield return new WaitForSeconds(2.7f);
        Assert.GreaterOrEqual(run.Camp.Brood,1);
        int additional=run.Camp.Brood;
        Smash();
        Assert.IsFalse(run.Camp.Nesting);
        yield return new WaitForSeconds(3.15f);
        Assert.AreEqual(additional,run.Camp.Brood);
        Assert.IsFalse(run.Open);
        Assert.IsNotEmpty(Enemy.Alive);
        yield return Clear();
        yield return WalkInto(Neighbor(patrol,RoomKind.Rally));
        Assert.IsTrue(run.Camp.Rallying);
        yield return new WaitForSeconds(.97f);
        Smash();
        Assert.IsNotEmpty(Enemy.Alive);
        Assert.IsFalse(run.Open);
        Assert.IsFalse(run.Camp.Rallying);
        yield return Clear();
        Assert.AreEqual(1.36f,run.Camp.TravelScale,.001f);
        yield return Travel(patrol);
        Assert.IsFalse(run.Camp.Nesting);
        Assert.IsTrue(run.Camp.Objective.Broken);
        Assert.IsEmpty(Enemy.Alive);

        void Smash()
        {
            var center=run.Camp.Objective.Center;
            run.Camp.Strike(center-Vector2.up*.47f,Vector2.up,1,110,false,100,3,true);
        }
    }
}
