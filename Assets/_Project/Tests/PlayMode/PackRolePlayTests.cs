using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PackRolePlayTests
{
    readonly List<Enemy> pack = new();
    readonly Sprite[] frames = new Sprite[16];
    Player player;
    Enemy prefab;
    float previousStep, previousScale;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        previousStep = Time.captureDeltaTime;
        previousScale = Time.timeScale;
        Time.timeScale = 1;
        Time.captureDeltaTime = 1f / 60;
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player = Object.FindFirstObjectByType<Player>();
        Assert.IsTrue(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsEmpty(Enemy.Alive);
        prefab = System.Array.Find(Resources.FindObjectsOfTypeAll<Enemy>(),
            e => !e.gameObject.scene.IsValid() && e.gameObject.name == "Enemy");
        Assert.IsNotNull(prefab);
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i=0; i<frames.Length; i++)
        {
            string name = $"Wolf_{i:00}";
            frames[i] = System.Array.Find(sprites, s => s.name == name);
            Assert.IsNotNull(frames[i], name);
        }
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var wolf in pack)
        {
            Enemy.Alive.Remove(wolf);
            if (wolf) Object.Destroy(wolf.gameObject);
        }
        pack.Clear();
        TrialJourney.Reset();
        Time.captureDeltaTime = previousStep;
        Time.timeScale = previousScale;
    }

    Enemy Spawn(PackRole role, float offset, System.Func<Vector2, Enemy> summon = null, CampField field = null)
    {
        var pos = player.transform.position + Vector3.right*offset;
        var wolf = Object.Instantiate(prefab,pos,Quaternion.identity);
        pack.Add(wolf);
        wolf.Field = field;
        wolf.WalkBounds = field==null ? player.WalkBounds : CampField.Bounds;
        wolf.Init(player, 300, 5);
        wolf.SetWolf(frames, false);
        wolf.SetPackRole(role, summon);
        return wolf;
    }

    static SpriteRenderer Lane(Enemy wolf) =>
        wolf.transform.Find("Claw reach").GetComponent<SpriteRenderer>();

    // Isolate one encounter in the Run scene so tests need neither live
    // input nor any assumptions about the camp's starting formation.
    CampField FieldAt(float x=0,float y=-1.15f)
    {
        player.transform.position = new Vector2(x,y);
        player.InStory=true;
        player.WalkBounds=CampField.Bounds;
        return player.Field=new CampField();
    }

    [UnityTest]
    public IEnumerator Camp_HunterBitesWithinReachThenMakesRoom()
    {
        var field=FieldAt();
        var hunter=Spawn(PackRole.Hunter,1.34f,field:field);
        Vector2 origin=player.transform.position;
        for(int i=0;i<100 && !hunter.FinishedOpening;i++)
        {
            yield return null;
            Assert.Greater(Vector2.Distance(origin,hunter.transform.position),.88f);
        }
        Assert.IsTrue(hunter.FinishedOpening);
        Assert.AreEqual(player.MaxHp-5,player.Hp);
        for(int i=0;i<30;i++) yield return null;
        Assert.Greater(Vector2.Distance(player.transform.position,hunter.transform.position),1.9f);
    }

    [UnityTest]
    public IEnumerator Camp_OverlappingMeleeBodiesSeparateBeforeFirstTell()
    {
        var field=FieldAt();
        var hunter=Spawn(PackRole.Hunter,1.55f,field:field);
        var elite=Spawn(PackRole.Elite,1.55f,field:field);
        for(int i=0;i<31;i++) yield return null;
        Assert.IsFalse(hunter.WindingUp || elite.WindingUp);
        Assert.Greater(Vector2.Distance(hunter.transform.position,elite.transform.position),1.22f);
        Assert.Greater(Vector2.Distance(player.transform.position,elite.transform.position),1.55f);
    }

    [UnityTest]
    public IEnumerator Camp_TwoWarningsCanOverlapButContactsAreSpaced()
    {
        var field=FieldAt();
        var hunter=Spawn(PackRole.Hunter,1.35f,field:field);
        var archer=Spawn(PackRole.Archer,-5f,field:field);
        var moments=new List<float>();
        field.Wounded+=(unit,amount,direction)=>{ if(unit==player) moments.Add(Time.time); };
        bool paired=false;
        for(int i=0;i<135 && moments.Count<2;i++)
        {
            yield return null;
            paired |= hunter.WindingUp && archer.WindingUp;
        }
        Assert.IsTrue(paired);
        Assert.AreEqual(2,moments.Count);
        Assert.GreaterOrEqual(moments[1]-moments[0],.47f);
    }

    [UnityTest]
    public IEnumerator Camp_LeavingViewCancelsTheShotAndRequiresANewWarning()
    {
        var field=FieldAt();
        var archer=Spawn(PackRole.Archer,-5,field:field);
        var eye=new GameObject("Camp test camera").AddComponent<Camera>();
        eye.enabled=false;
        eye.orthographic=true;
        eye.orthographicSize=5;
        eye.aspect=2;
        field.View=eye;
        try
        {
            for(int i=0;i<60 && !archer.WindingUp;i++) yield return null;
            Assert.IsTrue(archer.WindingUp);
            eye.transform.position=new Vector3(11,0,-10);
            for(int i=0;i<65;i++)
            {
                yield return null;
                Assert.IsFalse(archer.WindingUp || archer.Leaping);
            }
            eye.transform.position=new Vector3(0,0,-10);
            for(int i=0;i<60 && !archer.WindingUp;i++) yield return null;
            Assert.IsTrue(archer.WindingUp);
            for(int i=0;i<38;i++) yield return null;
            Assert.IsTrue(archer.WindingUp);
            Assert.AreEqual(player.MaxHp,player.Hp);
        }
        finally
        {
            Object.Destroy(eye.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator Camp_ArrowStopsAtFenceWhenPlayerTakesCover()
    {
        var field=FieldAt(4,-1);
        var archer=Spawn(PackRole.Archer,0,field:field);
        archer.transform.position=new Vector2(4,2);
        for(int i=0;i<80 && !archer.WindingUp;i++) yield return null;
        Assert.IsTrue(archer.WindingUp);
        yield return null;
        Assert.IsTrue(archer.transform.Find("Arrow path").GetComponent<SpriteRenderer>().enabled);
        player.transform.position=new Vector2(4,-3);
        for(int i=0;i<105 && !archer.FinishedOpening;i++) yield return null;
        Assert.IsTrue(archer.FinishedOpening);
        Assert.AreEqual(player.MaxHp,player.Hp);
    }

    [UnityTest]
    public IEnumerator Camp_BruteCrashesIntoTheFenceAfterAMiss()
    {
        var field=FieldAt(1.3f,-2);
        var brute=Spawn(PackRole.Brute,-1.3f,field:field);
        for(int i=0;i<80 && !brute.WindingUp;i++) yield return null;
        Assert.IsTrue(brute.WindingUp);
        player.transform.position=new Vector2(1.3f,-4);
        for(int i=0;i<100 && !brute.FinishedOpening;i++) yield return null;
        Assert.IsTrue(brute.Staggered);
        Assert.Less(brute.transform.position.x,2.5f);
        Assert.IsTrue(field.Clear(Vector2.zero,new Vector2(5,-2)));
        Assert.AreEqual(player.MaxHp,player.Hp);
    }

    [UnityTest]
    public IEnumerator Camp_EliteHitsOnlyAtTheMarkedLandings()
    {
        var field=FieldAt();
        var elite=Spawn(PackRole.Elite,3.2f,field:field);
        for(int i=0;i<80 && !elite.WindingUp;i++) yield return null;
        yield return null;
        var mark=elite.transform.Find("Landing radius").GetComponent<SpriteRenderer>();
        Assert.IsTrue(mark.enabled);
        Assert.Less(Vector2.Distance(mark.transform.position,player.transform.position),.05f);
        player.transform.position=new Vector2(2f,-1.15f);
        for(int i=0;i<95 && !elite.FollowingUp;i++) yield return null;
        Assert.IsTrue(elite.WindingUp && elite.FollowingUp);
        Assert.AreEqual(player.MaxHp,player.Hp);
        yield return null;
        Assert.Less(Vector2.Distance(mark.transform.position,player.transform.position),.05f);
        for(int i=0;i<95 && !elite.FinishedOpening;i++) yield return null;
        Assert.AreEqual(player.MaxHp-5,player.Hp);
    }

    [UnityTest]
    public IEnumerator Camp_HornWaitsForActivePlayAndAllowsASeventhWolf()
    {
        var field=FieldAt();
        field.Paused=true;
        int calls=0;
        var leader=Spawn(PackRole.Commander,3.3f,point=>
        {
            calls++;
            var reinforcement=Spawn(PackRole.Hunter,2,field:field);
            reinforcement.transform.position=point;
            return reinforcement;
        },field);
        for(int i=0;i<5;i++)
            Spawn(PackRole.Hunter,-i-1,field:field).Stun(15);
        for(int i=0;i<150;i++) yield return null;
        Assert.IsFalse(leader.Calling);
        field.Paused=false;
        for(int i=0;i<115;i++)
        {
            yield return null;
            Assert.IsFalse(leader.Calling);
        }
        for(int i=0;i<40 && !leader.Calling;i++) yield return null;
        Assert.IsTrue(leader.Calling);
        for(int i=0;i<145 && leader.Calling;i++) yield return null;
        Assert.AreEqual(1,calls);
        Assert.AreEqual(7,Enemy.Alive.Count);
    }

    [UnityTest]
    public IEnumerator Camp_FinisherFreezesBeforeDrivingEnemyIntoTimber()
    {
        var field=FieldAt(0,-2);
        var hunter=Spawn(PackRole.Hunter,1.1f,field:field);
        var before=hunter.transform.position;
        hunter.TakeHit(4,Vector2.right);
        hunter.CampImpact(Vector2.right,3,.1f);
        for(int i=0;i<4;i++) yield return null;
        Assert.AreEqual(before,hunter.transform.position);
        for(int i=0;i<20;i++) yield return null;
        Assert.IsTrue(hunter.Staggered);
        Assert.That(hunter.transform.position.x,Is.InRange(2f,2.25f));
        Assert.IsTrue(field.Clear(Vector2.zero,new Vector2(5,-2)));
    }

    [UnityTest]
    public IEnumerator Flanker_RunsAcrossTheApproachBeforeLockingTheLane()
    {
        var wolf = Spawn(PackRole.Flanker, 2.6f);
        float startY = wolf.transform.position.y;
        for (int i=0; i<16; i++) yield return null;
        Assert.IsFalse(wolf.WindingUp);
        Assert.Greater(Mathf.Abs(wolf.transform.position.y-startY), .35f);
        for (int i=0; i<90 && !wolf.WindingUp; i++) yield return null;
        Assert.IsTrue(wolf.WindingUp);
        yield return null;
        Assert.IsTrue(Lane(wolf).enabled);
        Assert.Greater(Mathf.Abs(Lane(wolf).transform.right.y), .25f);
    }

    [UnityTest]
    public IEnumerator Brute_ArmourProtectsTheWarningButNotAgainstParry()
    {
        var brute = Spawn(PackRole.Brute, 3.5f);
        for (int i=0; i<10 && !brute.WindingUp; i++) yield return null;
        Assert.IsTrue(brute.WindingUp);
        yield return null;
        var lane = Lane(brute);
        Assert.Greater(lane.size.y*lane.transform.lossyScale.y, 2.2f);
        Vector3 start = brute.transform.position;
        brute.TakeHit(10, Vector2.right);
        brute.Recoil(Vector2.right, 8, 1, .5f);
        yield return null;
        Assert.AreEqual(290,brute.Hp);
        Assert.AreEqual(start,brute.transform.position);
        Assert.IsTrue(brute.WindingUp);
        for (int i=0; i<65 && !brute.Leaping; i++) yield return null;
        Assert.IsTrue(brute.Leaping);
        brute.Deflect(Vector2.right);
        yield return null;
        Assert.IsFalse(brute.Leaping || brute.WindingUp || lane.enabled);
        Assert.AreEqual(player.MaxHp, player.Hp);
    }

    [UnityTest]
    public IEnumerator Brute_TheFirstPartOfTheChargeStillHitsAtPointBlank()
    {
        var brute = Spawn(PackRole.Brute, .12f);
        for (int i=0; i<68 && !brute.Leaping; i++) yield return null;
        Assert.IsTrue(brute.Leaping);
        Assert.AreEqual(player.MaxHp,player.Hp);
        for (int i=0; i<25 && !brute.FinishedOpening; i++) yield return null;
        Assert.IsTrue(brute.FinishedOpening);
        Assert.AreEqual(player.MaxHp-5, player.Hp);
    }

    [UnityTest]
    public IEnumerator Elite_ReturnsAcrossTheHeroWithANewWarning()
    {
        var elite = Spawn(PackRole.Elite, 2.4f);
        for (int i=0; i<10 && !elite.WindingUp; i++) yield return null;
        yield return null;
        Assert.Less(Lane(elite).transform.right.x,-.95f);
        var sign = elite.transform.Find("Next lunge").GetComponent<SpriteRenderer>();
        Assert.IsTrue(sign.enabled);
        var pair = sign.sprite;
        for (int i=0; i<75 && !elite.FollowingUp; i++) yield return null;
        Assert.IsTrue(elite.WindingUp && elite.FollowingUp);
        yield return null;
        Assert.IsTrue(Lane(elite).enabled);
        Assert.Greater(Lane(elite).transform.right.x,.95f);
        Assert.IsTrue(sign.enabled);
        Assert.AreNotSame(pair,sign.sprite);
        float first = player.Hp;
        for (int i=0; i<30; i++) yield return null;
        Assert.AreEqual(first,player.Hp);
        Assert.IsTrue(elite.WindingUp);
        for (int i=0; i<36 && !elite.FinishedOpening; i++) yield return null;
        Assert.IsTrue(elite.FinishedOpening);
        Assert.AreEqual(player.MaxHp-10, player.Hp);
        Assert.IsFalse(sign.enabled);
    }

    [UnityTest]
    public IEnumerator Commander_DamageInterruptsTheCallAndConsumesTheAttempt()
    {
        int calls = 0;
        var leader = Spawn(PackRole.Commander, 2.55f, pos => { calls++; return null; });
        for (int i=0; i<45 && !leader.Calling; i++) yield return null;
        Assert.IsTrue(leader.Calling);
        Assert.IsFalse(leader.FinishedOpening);
        var flanker = Spawn(PackRole.Flanker, -3.5f);
        for (int i=0; i<30; i++) yield return null;
        Assert.IsTrue(flanker.FollowingOrder);
        Assert.Greater(leader.CallProgress, .20f);
        var mark = leader.transform.Find("Reinforcement mark").GetComponent<SpriteRenderer>();
        Assert.IsTrue(mark.enabled);
        leader.TakeHit(1, Vector2.right);
        Assert.IsFalse(leader.Calling || flanker.FollowingOrder);
        yield return null;
        Assert.IsFalse(mark.enabled);
        for (int i=0; i<21; i++)
        {
            yield return null;
            Assert.IsFalse(flanker.WindingUp || flanker.Leaping);
        }
        for (int i=0; i<134; i++) yield return null;
        Assert.IsFalse(leader.Calling);
        Assert.AreEqual(0, calls);
    }

    [UnityTest]
    public IEnumerator Commander_FullPackFormsPincerAndAttacksInTurnWithoutAddingAFifth()
    {
        int reinforcements = 0;
        var leader = Spawn(PackRole.Commander, 4.9f, pos => { reinforcements++; return null; });
        var first = Spawn(PackRole.Hunter, 4.3f);
        var second = Spawn(PackRole.Flanker, -4.3f);
        var third = Spawn(PackRole.Hunter, 5.5f);
        for (int i=0; i<90 && !leader.Calling; i++) yield return null;
        Assert.IsTrue(leader.Calling);
        var mark = leader.transform.Find("Reinforcement mark").GetComponent<SpriteRenderer>();
        for (int i=0; i<78; i++)
        {
            yield return null;
            Assert.IsFalse(mark.enabled);
            Assert.IsTrue(first.FollowingOrder && second.FollowingOrder && third.FollowingOrder);
            foreach (var wolf in pack) Assert.IsFalse(wolf.WindingUp || wolf.Leaping);
        }
        Assert.Less(first.transform.position.y,player.transform.position.y-.4f);
        Assert.Greater(second.transform.position.y,player.transform.position.y+.4f);
        bool seenScout = false;
        for (int i=0; i<150; i++)
        {
            yield return null;
            int attacks = 0;
            foreach(var wolf in pack)
            {
                if (!wolf.WindingUp && !wolf.Leaping) continue;
                if (wolf != leader) seenScout = true;
                attacks++;
            }
            Assert.LessOrEqual(attacks,1);
        }
        Assert.IsTrue(seenScout);
        Assert.IsFalse(leader.Calling);
        Assert.AreEqual(0,reinforcements);
        Assert.AreEqual(4,Enemy.Alive.Count);
    }

    [UnityTest]
    public IEnumerator Commander_UnbrokenCallSpawnsOnceAtTheMarker()
    {
        int calls = 0;
        Vector2 landed = default;
        var leader = Spawn(PackRole.Commander, 2.55f, pos =>
        {
            calls++;
            landed = pos;
            var summoned = Spawn(PackRole.Hunter, 4f);
            summoned.transform.position = pos;
            return summoned;
        });
        for (int i=0; i<125 && !leader.Calling; i++) yield return null;
        Assert.IsTrue(leader.Calling);
        yield return null;
        var mark = leader.transform.Find("Reinforcement mark").GetComponent<SpriteRenderer>();
        var position = (Vector2)mark.transform.position;
        for (int i=0; i<115; i++) yield return null;
        Assert.IsFalse(leader.Calling || mark.enabled);
        Assert.AreEqual(1, calls);
        Assert.AreEqual(2, Enemy.Alive.Count);
        Assert.AreEqual(position, landed);
    }
}
