using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RoyalArenaPlayTests
{
    readonly List<Enemy> enemies=new();
    readonly Sprite[] wolves=new Sprite[16];
    Player hero;
    CampField arena;
    Enemy king,scout;
    float previousDelta,previousScale;
    int calls;

    [UnitySetUp]
    public IEnumerator Prepare()
    {
        previousDelta=Time.captureDeltaTime;
        previousScale=Time.timeScale;
        Time.captureDeltaTime=1f/60;
        Time.timeScale=1;
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        var run=Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(run.InCottage);
        run.enabled=false;
        arena=new CampField(482,RoomKind.Crown,31);
        hero=Object.FindFirstObjectByType<Player>();
        hero.InStory=true;
        hero.Field=arena;
        hero.WalkBounds=CampField.Bounds;
        hero.transform.position=new Vector2(0,-4.15f);
        var prefabs=Resources.FindObjectsOfTypeAll<Enemy>();
        scout=System.Array.Find(prefabs,e=>!e.gameObject.scene.IsValid() && e.name=="Enemy");
        var boss=System.Array.Find(prefabs,e=>!e.gameObject.scene.IsValid() && e.name=="Boss");
        var sprites=Resources.FindObjectsOfTypeAll<Sprite>();
        for(int i=0;i<wolves.Length;i++)
        {
            string name=$"Wolf_{i:00}";
            wolves[i]=System.Array.Find(sprites,s=>s.name==name);
            Assert.NotNull(wolves[i]);
        }
        calls=0;
        king=Object.Instantiate(boss,new Vector2(0,2.25f),Quaternion.identity);
        enemies.Add(king);
        king.WalkBounds=CampField.Bounds;
        king.Field=arena;
        king.Init(hero,1200,18);
        king.SetKing(BringScout);
    }

    Enemy BringScout(Vector2 at)
    {
        Assert.IsTrue(arena.Stand(at,.3f));
        Assert.Greater(Vector2.Distance(at,hero.transform.position),3);
        calls++;
        var wolf=Object.Instantiate(scout,at,Quaternion.identity);
        enemies.Add(wolf);
        wolf.Field=arena;
        wolf.WalkBounds=CampField.Bounds;
        wolf.Init(hero,44,5);
        wolf.SetWolf(wolves,false);
        wolf.SetPackRole(PackRole.Hunter);
        return wolf;
    }

    [TearDown]
    public void Finish()
    {
        foreach(var unit in enemies)
        {
            Enemy.Alive.Remove(unit);
            if(unit) Object.Destroy(unit.gameObject);
        }
        enemies.Clear();
        Time.captureDeltaTime=previousDelta;
        Time.timeScale=previousScale;
        TrialJourney.Reset();
    }

    IEnumerator FirstWarning()
    {
        for(int i=0;i<100 && !king.WindingUp;i++) yield return null;
        Assert.IsTrue(king.WindingUp);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Royal_ThrustReachesAnExpandedArenaWithoutPushingItsOwnTell()
    {
        var at=king.transform.position;
        yield return FirstWarning();
        var tell=GameObject.Find("King's reach").GetComponent<SpriteRenderer>();
        Assert.AreEqual("Royal thrust",tell.sprite.name);
        Assert.That(tell.bounds.size.y,Is.InRange(7.2f,7.45f));
        Assert.AreEqual(at,tell.transform.position);
        king.TakeHit(55,Vector2.right);
        king.CampImpact(Vector2.right,3,.1f);
        yield return null;
        Assert.Greater(king.transform.Find("Body").localPosition.x,0);
        yield return new WaitForSeconds(.7f);
        Assert.AreEqual(at,king.transform.position);
        Assert.AreEqual(at,tell.transform.position);
        Assert.IsFalse(king.Staggered);
        Assert.IsTrue(king.WindingUp);
        Time.captureDeltaTime=1f/30;
        yield return new WaitForSeconds(.95f);
        Assert.Less(king.transform.position.y,at.y-4.6f);
        Assert.AreEqual(0,king.transform.position.x,.001f);
        Assert.AreEqual(hero.MaxHp-18,hero.Hp);
        for(int i=0;i<70 && !king.WindingUp;i++) yield return null;
        yield return null;
        Assert.AreEqual("Royal sweep",tell.sprite.name);
        Assert.AreEqual(3.65f,tell.bounds.size.y,.02f);
    }

    [UnityTest]
    public IEnumerator Royal_SecondExchangeHonoursTheParryThenChangesTheLineOfAttack()
    {
        yield return FirstWarning();
        for(int i=0;i<200 && hero.Hp==hero.MaxHp;i++) yield return null;
        Assert.AreEqual(hero.MaxHp-18,hero.Hp);
        for(int i=0;i<180 && !king.WindingUp;i++) yield return null;
        yield return null;
        var tell=GameObject.Find("King's reach").GetComponent<SpriteRenderer>();
        Assert.IsTrue(king.WindingUp);
        Assert.AreEqual("Royal sweep",tell.sprite.name);
        for(int i=0;i<90 && !king.Leaping;i++) yield return null;
        Assert.IsTrue(king.Leaping);
        king.Deflect(Vector2.up);
        var at=king.transform.position;
        Assert.IsTrue(king.Staggered);
        yield return new WaitForSeconds(1.17f);
        Assert.IsTrue(king.Staggered);
        Assert.AreEqual(at,king.transform.position);
        Assert.IsFalse(tell.enabled);
        Vector2 previous=at;
        for(int i=0;i<100 && !king.WindingUp;i++)
        {
            yield return null;
            Assert.Less(Vector2.Distance(king.transform.position,previous),.28f);
            Assert.IsTrue(arena.Stand(king.transform.position,.3f));
            previous=king.transform.position;
        }
        yield return null;
        Assert.IsTrue(king.WindingUp);
        Assert.AreEqual("Royal thrust",tell.sprite.name);
        Assert.Greater(Mathf.Abs(king.transform.position.x-at.x),4);
        Assert.Greater(Vector2.Distance(king.transform.position,hero.transform.position),5);
        Assert.Greater(Mathf.Abs(tell.transform.right.x),.65f);
        Assert.AreEqual(king.transform.position,tell.transform.position);
        Assert.AreEqual(hero.MaxHp-18,hero.Hp);
    }

    [UnityTest]
    public IEnumerator Royal_ThrustStillHitsAtTheExactArenaBoundary()
    {
        king.transform.position=new Vector2(8.19f,0);
        hero.transform.position=new Vector2(CampField.Bounds.xMax,0);
        yield return FirstWarning();
        var tell=GameObject.Find("King's reach").GetComponent<SpriteRenderer>();
        Assert.AreEqual(CampField.Bounds.xMax,tell.bounds.max.x,.002f);
        yield return new WaitForSeconds(1.6f);
        Assert.AreEqual(hero.MaxHp-18,hero.Hp);
        Assert.IsTrue(arena.Stand(king.transform.position,.3f));
    }

    [UnityTest]
    public IEnumerator Royal_SummonsAndSpearDoNotShareAnAttackWindow()
    {
        king.TakeHit(530,Vector2.left);
        bool kingCommitted=false;
        for(int i=0;i<720 && !kingCommitted;i++)
        {
            yield return null;
            int threats=0;
            foreach(var enemy in enemies)
                if(enemy && (enemy.WindingUp || enemy.Leaping)) threats++;
            Assert.LessOrEqual(threats,1);
            kingCommitted=king.Leaping;
        }
        Assert.AreEqual(2,calls);
        Assert.IsTrue(kingCommitted);
    }

    [UnityTest]
    public IEnumerator Royal_LeavingTheViewCancelsTheLockedLunge()
    {
        var eye=Camera.main;
        eye.orthographicSize=6.75f;
        eye.transform.position=new Vector3(0,0,-10);
        arena.View=eye;
        yield return FirstWarning();
        yield return new WaitForSeconds(.64f);
        Assert.IsTrue(king.WindingUp);
        eye.transform.position=new Vector3(0,-10,-10);
        yield return new WaitForSeconds(.76f);
        Assert.IsFalse(king.Leaping || king.WindingUp);
        Assert.AreEqual(hero.MaxHp,hero.Hp);
    }

    [UnityTest]
    public IEnumerator Royal_DistantScoutFallsAlongTheCutAndLeavesPlayImmediately()
    {
        Vector2 at=new(-3.4f,-1.15f);
        var wolf=BringScout(at);
        wolf.TakeHit(50,Vector2.right);
        wolf.CampImpact(Vector2.right,2,.033f);
        Assert.IsTrue(wolf.Dead);
        Assert.IsFalse(Enemy.Alive.Contains(wolf));
        yield return new WaitForSeconds(.21f);
        Assert.Greater(wolf.transform.position.x,at.x+.45f);
        Assert.IsTrue(arena.Stand(wolf.transform.position,.3f));
    }

    IEnumerator WaitForRift()
    {
        // Remove each scout as it arrives to isolate the king's contact.
        for (int i=0;i<360 && !(king.WindingUp && king.RoyalCue=="지면 파열");i++)
        {
            yield return null;
            foreach (var unit in enemies)
                if (unit && unit!=king && !unit.Dead) unit.TakeHit(unit.Hp,Vector2.up);
        }
        Assert.AreEqual(2,calls);
        Assert.IsTrue(king.WindingUp);
        Assert.AreEqual("지면 파열",king.RoyalCue);
        yield return null;
    }

    IEnumerator WaitForContact()
    {
        for(int i=0;i<100 && !king.Leaping;i++) yield return null;
        Assert.IsTrue(king.Leaping);
    }

    IEnumerator WaitForRecovery()
    {
        for(int i=0;i<90 && king.Leaping;i++) yield return null;
        Assert.IsFalse(king.Leaping);
    }

    IEnumerator WaitForCharge(int index)
    {
        for(int i=0;i<240 && !king.WindingUp;i++) yield return null;
        Assert.IsTrue(king.WindingUp);
        yield return null;
        Assert.AreEqual($"연속 돌진  {index} / 2",king.RoyalCue);
        Assert.AreEqual("Royal thrust",GameObject.Find("King's reach").GetComponent<SpriteRenderer>().sprite.name);
    }

    [UnityTest]
    public IEnumerator Hunt_AtSixtyPercentHonoursLockedStrikeAndStaggerBeforeTheRupture()
    {
        yield return FirstWarning();
        yield return new WaitForSeconds(.62f);
        king.TakeHit(479,Vector2.up);
        Assert.AreEqual(1,king.RoyalPhase);
        king.TakeHit(1,Vector2.up);
        Assert.AreEqual(2,king.RoyalPhase);
        Assert.IsTrue(king.WindingUp);
        yield return WaitForContact();
        king.Deflect(Vector2.up);
        yield return new WaitForSeconds(1.17f);
        Assert.AreEqual(0,calls);
        Assert.IsTrue(king.Staggered);
        yield return WaitForRift();
        var ring=GameObject.Find("King's rupture").GetComponent<SpriteRenderer>();
        Assert.IsTrue(ring.enabled);
        Assert.AreEqual(king.transform.position,ring.transform.position);
        Assert.AreEqual(13.6f,ring.bounds.size.x,.01f);
        Assert.IsFalse(GameObject.Find("King's reach").GetComponent<SpriteRenderer>().enabled);
        hero.transform.position=king.transform.position+Vector3.right*7.2f;
        Assert.IsNull(king.IncomingRift);
        hero.transform.position=king.transform.position+Vector3.right*3.1f;
        Assert.Greater(king.IncomingRift.Value,1);
        yield return WaitForContact();
        Assert.That(king.IncomingRift.Value,Is.InRange(.30f,.40f));
        Assert.AreEqual(hero.MaxHp,hero.Hp);
        Time.captureDeltaTime=1f/12;
        yield return new WaitForSeconds(1.02f);
        Assert.AreEqual(hero.MaxHp-16,hero.Hp);
        Assert.IsNull(king.IncomingRift);
        Assert.IsFalse(ring.enabled);
    }

    [UnityTest]
    public IEnumerator Burst_StillGetsBothScoutsThenBrokenCrownAndTwoSeparateSpearLines()
    {
        king.TakeHit(980,Vector2.up);
        Assert.AreEqual(220,king.Hp);
        Assert.AreEqual(2,king.RoyalPhase);
        yield return WaitForRift();
        yield return WaitForContact();
        king.Deflect(Vector2.up);
        Assert.IsTrue(king.Staggered);
        Assert.AreEqual(3,king.RoyalPhase);
        Assert.IsTrue(king.BreakingCrown);
        yield return null;
        Assert.IsTrue(king.transform.Find("Body/Broken crown"));
        Assert.IsFalse(GameObject.Find("King's rupture").GetComponent<SpriteRenderer>().enabled);
        yield return WaitForCharge(1);
        Assert.IsFalse(king.BreakingCrown);
        var line=GameObject.Find("King's reach").transform;
        Vector3 direction=line.right;
        yield return WaitForContact();
        yield return WaitForRecovery();
        Assert.AreEqual(hero.MaxHp-18,hero.Hp);
        yield return WaitForCharge(2);
        Assert.Less(Vector3.Dot(direction,line.right),.82f);
        yield return WaitForContact();
        yield return WaitForRecovery();
        Assert.AreEqual(hero.MaxHp-36,hero.Hp);
        Assert.AreEqual(2,calls);
    }

    [UnityTest]
    public IEnumerator Rupture_MissesBeyondRing_ParryAtQuarterHealthStopsThePair()
    {
        king.TakeHit(480,Vector2.up);
        yield return WaitForRift();
        hero.transform.position=king.transform.position+Vector3.right*6.9f;
        yield return WaitForContact();
        yield return WaitForRecovery();
        Assert.AreEqual(hero.MaxHp,hero.Hp);
        king.TakeHit(419,Vector2.right);
        Assert.AreEqual(2,king.RoyalPhase);
        king.TakeHit(1,Vector2.right);
        Assert.AreEqual(3,king.RoyalPhase);
        yield return WaitForCharge(1);
        yield return WaitForContact();
        king.Deflect(Vector2.up);
        var position=king.transform.position;
        yield return new WaitForSeconds(1.17f);
        Assert.IsTrue(king.Staggered);
        Assert.AreEqual(position,king.transform.position);
        yield return WaitForRift();
        Assert.AreEqual(hero.MaxHp,hero.Hp);
    }

    [UnityTest]
    public IEnumerator FatalStrike_DuringRuptureAlwaysKillsAndClearsTheGround()
    {
        king.TakeHit(920,Vector2.up);
        yield return WaitForRift();
        var ring=GameObject.Find("King's rupture").GetComponent<SpriteRenderer>();
        Assert.IsTrue(ring.enabled);
        king.TakeHit(king.Hp,Vector2.right);
        Assert.IsTrue(king.Dead);
        Assert.IsFalse(king.WindingUp || king.Leaping || ring.enabled);
        Assert.IsNull(king.RoyalCue);
        yield return new WaitForSeconds(1.3f);
        Assert.IsFalse(ring);
        Assert.AreEqual(hero.MaxHp,hero.Hp);
    }

    IEnumerator WatchPage(int phase)
    {
        // Exercise the same ownership as the zone: the menu takes priority
        // until closed, then the zone freezes both actors and its own clock.
        arena.Paused=true;
        Assert.IsFalse(king.TryBeginRoyalScene());
        arena.Paused=false;
        Assert.IsTrue(king.TryBeginRoyalScene());
        Assert.IsTrue(king.RoyalScenePlaying);
        Assert.IsFalse(king.TryBeginRoyalScene());
        arena.Paused=true;
        float before=Time.time;
        float remaining=king.Hp;
        var feet=king.transform.position;
        Time.timeScale=0;
        var folio=GameObject.Find("Royal folio");
        Assert.IsNotNull(folio);
        var picture=folio.GetComponentInChildren<UnityEngine.UI.RawImage>();
        Assert.AreEqual(320,picture.texture.width);
        Assert.AreEqual(180,picture.texture.height);
        var words=folio.GetComponentInChildren<UnityEngine.UI.Text>();
        StringAssert.Contains(phase==2 ? "붉은 달" : "왕관",words.text);
        hero.TakeHit(hero.MaxHp,Vector2.down);
        king.TakeHit(remaining,Vector2.up);
        Assert.AreEqual(remaining,king.Hp);
        Assert.AreEqual(hero.MaxHp,hero.Hp);
        bool visible=false,finished=false;
        float timeout=Time.realtimeSinceStartup+6f;
        while (!finished && Time.realtimeSinceStartup<timeout)
        {
            yield return null;
            finished=king.TickRoyalScene();
            visible|=folio.GetComponent<CanvasGroup>().alpha>.95f;
        }
        Assert.IsTrue(visible && finished);
        Assert.IsFalse(king.RoyalScenePlaying || folio.activeSelf);
        Assert.AreEqual(before,Time.time,.02f);
        Assert.AreEqual(feet,king.transform.position);
        Time.timeScale=1;
        arena.Paused=false;
        Assert.IsFalse(king.TryBeginRoyalScene());
    }

    [UnityTest]
    public IEnumerator Folio_PlaysOncePerPhaseAndRestoresTheParryWindow()
    {
        Assert.IsFalse(king.TryBeginRoyalScene());
        yield return FirstWarning();
        king.TakeHit(480,Vector2.up);
        Assert.IsFalse(king.TryBeginRoyalScene());
        yield return WaitForContact();
        Assert.IsFalse(king.TryBeginRoyalScene());
        king.Deflect(Vector2.up);
        yield return WatchPage(2);
        yield return new WaitForSeconds(1.14f);
        Assert.IsTrue(king.Staggered);
        yield return WaitForRift();
        yield return WaitForContact();
        king.Deflect(Vector2.up);
        king.TakeHit(420,Vector2.up);
        Assert.AreEqual(3,king.RoyalPhase);
        yield return WatchPage(3);
        Assert.IsTrue(king.Staggered);
        king.TakeHit(10,Vector2.up);
        Assert.AreEqual(290,king.Hp);
    }
}
