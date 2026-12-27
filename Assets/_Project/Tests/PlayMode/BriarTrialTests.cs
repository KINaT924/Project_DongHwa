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

public class BriarTrialTests
{
    float delta,scale;
    InputSettings original,local;
    Keyboard keyboard;

    [SetUp]
    public void Prepare()
    {
        original=InputSystem.settings;
        local=Object.Instantiate(original);
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=local;
        keyboard=InputSystem.AddDevice<Keyboard>();
        delta=Time.captureDeltaTime;
        scale=Time.timeScale;
        Time.captureDeltaTime=1f/30;
        Time.timeScale=1;
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("TrialHall");
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings=original;
        Object.Destroy(local);
        Time.captureDeltaTime=delta;
        Time.timeScale=scale;
    }

    static TrialDeck Deal(int seed,bool demo)
    {
        var deck=new TrialDeck(new System.Random(seed),demo);
        for(int i=0;i<TrialDeck.Required;i++) deck.Draw(i);
        return deck;
    }

    void KeyState(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));

    [UnityTest]
    public IEnumerator OtherStoryHousesDoNotOfferRedHoodWeapons()
    {
        var visited=new HashSet<StoryId>();
        for(int seed=0;seed<120 && visited.Count<5;seed++)
        {
            var deck=Deal(seed,false);
            if(deck.Order[0]==StoryId.RedHood || !visited.Add(deck.Order[0])) continue;
            TrialJourney.Begin(deck,false,seed);
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            var hero=Object.FindFirstObjectByType<Player>();
            Assert.IsTrue(hero.Transformed);
            Assert.AreEqual(SkillData.Shape.Circle,hero.Skill(0).shape);
            Assert.IsNull(GameObject.Find("Choose steel"));
            KeyState(Key.C);
            yield return null;
            KeyState();
            hero.ChooseBlade(1);
            Assert.AreEqual(0,hero.BladeStyle);
            Assert.IsFalse(hero.Parrying);
        }
        Assert.AreEqual(5,visited.Count);
    }

    [UnityTest]
    public IEnumerator ABarbedBargainLeavesOneHpAndCannotBeTriggeredAgain()
    {
        // Seed 2 gives the health cost at the first elite's grave.
        TrialJourney.Begin(Deal(2,true),true,2);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        var run=Object.FindFirstObjectByType<ZoneRun>();
        var hero=Object.FindFirstObjectByType<Player>();
        foreach(int next in new[]{0,1,2,7})
        {
            hero.transform.position=next==0?ZoneRun.CottageExit:run.Openings[
                System.Array.IndexOf(run.Map.Rooms[run.RoomIndex].Doors,next)];
            yield return null;
            Assert.AreEqual(next,run.RoomIndex);
            for(int f=0;f<200 && !run.Open;f++)
            {
                foreach(var enemy in Enemy.Alive.ToArray()) enemy.TakeHit(9999,Vector2.left);
                yield return null;
            }
            Assert.IsTrue(run.Open);
            yield return new WaitForSeconds(.48f);
        }
        Assert.IsTrue(run.OmenPosition.HasValue);
        hero.transform.position=run.OmenPosition.Value;
        yield return null;
        if(run.InspectingLoot)
        {
            KeyState(Key.F);
            yield return null;
            KeyState();
            yield return null;
        }
        Assert.IsTrue(run.OmenPosition.HasValue);
        hero.SetHpRatio(.04f);
        Assert.Greater(hero.Hp,1);
        KeyState(Key.F);
        yield return null;
        Assert.IsFalse(run.OmenPosition.HasValue);
        Assert.AreEqual(1,hero.Hp,.001f);
        Assert.IsFalse(hero.Dead);
        KeyState();
        yield return null;
        KeyState(Key.F);
        yield return null;
        Assert.AreEqual(1,hero.Hp,.001f);
    }
}
