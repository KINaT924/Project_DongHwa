using System.Collections;
using System.Linq;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GrowthPursuitPlayTests
{
    Player hero;
    ZoneRun run;
    float originalDelta,originalScale;
    int ordinary,pursuers;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        originalDelta=Time.captureDeltaTime;
        originalScale=Time.timeScale;
        Time.captureDeltaTime=1f/30;
        Time.timeScale=1;
        var deck=new TrialDeck(new System.Random(387),true);
        deck.Draw(2);
        deck.Draw(0);
        deck.Draw(4);
        int seed=Enumerable.Range(0,1000).First(s=>WoodsPursuit.Roll(s,1)==20);
        TrialJourney.Begin(deck,true,seed);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        hero=Object.FindFirstObjectByType<Player>();
        run=Object.FindFirstObjectByType<ZoneRun>();
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        Assert.IsNull(run.Camp.GrowthBox);
        yield return FinishCombat();
        ordinary=pursuers=0;
        yield return Travel(1);
        Assert.AreEqual(20,run.Camp.PursuitSize);
        Assert.IsFalse(run.PursuitActive);
        Assert.Zero(run.RallyCount);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.captureDeltaTime=originalDelta;
        Time.timeScale=originalScale;
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("TrialHall");
    }

    IEnumerator Travel(int id)
    {
        int side=System.Array.IndexOf(run.Map.Rooms[run.RoomIndex].Doors,id);
        Assert.GreaterOrEqual(side,0);
        hero.transform.position=run.Openings[side];
        yield return null;
        Assert.AreEqual(id,run.RoomIndex);
    }

    IEnumerator FinishCombat()
    {
        var deadline=Time.time+15;
        while(!run.Open && Time.time<deadline)
        {
            Assert.LessOrEqual(Enemy.Alive.Count,ZoneRules.MaxAlive);
            foreach(var unit in Enemy.Alive.ToArray())
            {
                if(unit.Pursuing) pursuers++; else ordinary++;
                unit.TakeHit(9999,Vector2.zero);
            }
            yield return null;
        }
        Assert.IsTrue(run.Open);
        Assert.IsFalse(run.PursuitActive);
        Assert.Zero(run.PackRemaining);
        yield return new WaitForSeconds(.41f);
    }

    void StrikeBox()
    {
        var box=run.Camp.GrowthBox;
        run.Camp.Strike(box.Center-Vector2.up,Vector2.up,1.4f,1.1f,true,20,1,byPlayer:true);
        Assert.IsTrue(box.Broken);
    }

    [UnityTest]
    public IEnumerator ChestAfterClearSealsTheRoomWithoutPayingTwice()
    {
        yield return FinishCombat();
        Assert.AreEqual(4,ordinary);
        Assert.AreEqual(5,run.Rewards.Gold);
        var field=run.Camp;
        Assert.AreEqual(1.36f,field.TravelScale,.001f);
        StrikeBox();
        Assert.AreEqual(1f,field.TravelScale);
        Assert.IsTrue(run.Map.Rooms[1].Cleared);
        Assert.IsFalse(run.Open);
        Assert.IsTrue(run.PursuitActive);
        Assert.AreEqual(20,run.PackRemaining);
        Assert.AreEqual(1,run.RallyCount);
        hero.transform.position=run.Openings[2];
        yield return null;
        Assert.AreEqual(1,run.RoomIndex);
        hero.transform.position=Vector2.zero;
        yield return FinishCombat();
        Assert.AreEqual(20,pursuers);
        Assert.AreEqual(1.36f,run.Camp.TravelScale,.001f);
        Assert.AreEqual(4,ordinary);
        Assert.AreEqual(5,run.Rewards.Gold);
        yield return Travel(0);
        yield return new WaitForSeconds(.42f);
        yield return Travel(1);
        Assert.AreSame(field,run.Camp);
        Assert.IsTrue(run.Camp.GrowthBox.Broken);
        StrikeBox();
        Assert.IsTrue(run.Open);
        Assert.IsFalse(run.PursuitActive);
        Assert.IsEmpty(Enemy.Alive);
    }

    [UnityTest]
    public IEnumerator BreakingDuringAnEncounterDoesNotReplaceTheOriginalPack()
    {
        yield return new WaitForSeconds(.65f);
        Assert.IsNotEmpty(Enemy.Alive);
        StrikeBox();
        Assert.IsTrue(run.PursuitActive);
        float side=Mathf.Sign(run.RallyPoint(0).x);
        yield return new WaitForSeconds(1.95f);
        Assert.Zero(run.Rewards.Gold);
        Assert.Greater(Enemy.Alive.Count,4);
        foreach(var unit in Enemy.Alive)
            if(unit.Pursuing) Assert.Greater(unit.transform.position.x*side,0);
        yield return FinishCombat();
        Assert.AreEqual(20,pursuers);
        Assert.AreEqual(4,ordinary);
        Assert.AreEqual(5,run.Rewards.Gold);
    }
}
