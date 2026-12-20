using System.Collections;
using System.IO;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RunEndTests
{
    string directory;
    float oldScale, oldDelta;
    SaveStore saves;
    Player player;
    Enemy boss;

    [UnitySetUp]
    public IEnumerator ReachBoss()
    {
        oldScale = Time.timeScale;
        oldDelta = Time.captureDeltaTime;
        Time.timeScale = 8;
        Time.captureDeltaTime = 1f / 60;
        directory = Path.Combine(Application.temporaryCachePath, "DongHwa-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        saves = new SaveStore(directory);

        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var zone = Object.FindFirstObjectByType<ZoneRun>();
        zone.Saves = saves;
        player = Object.FindFirstObjectByType<Player>();
        player.transform.position = ForestMap.Door;
        float limit = Time.time + 25;
        do { yield return null; } while ((player.InForest || zone.InCottage) && Time.time < limit);
        Assert.IsFalse(zone.InCottage || player.InForest);
        Assert.IsTrue(player.Transformed);

        // 실제 방 생성과 출구를 거친다. 전투 시간만 줄이기 위해 생성 직후 피해를 준다.
        var exit = GameObject.Find("Exit").GetComponent<SpriteRenderer>();
        int room = 0, kills = 0;
        limit = Time.time + 90;
        while (Time.time < limit)
        {
            if (Enemy.Alive.Count > 0)
            {
                var enemy = Enemy.Alive[0];
                if (enemy.MaxHp == ZoneRules.BossHp(room))
                {
                    Assert.That(room, Is.InRange(5, 7));
                    Assert.AreEqual(0, kills);
                    Assert.AreEqual(PackRank.King,enemy.Rank);
                    var body=enemy.GetComponentInChildren<SpriteRenderer>();
                    Assert.AreEqual("Werewolves",body.sprite.texture.name);
                    Assert.AreEqual(1f,body.transform.localScale.y,.001f);
                    boss = enemy;
                    boss.enabled = false;
                    yield break;
                }
                Assert.AreEqual(kills==0 ? PackRank.Commander : PackRank.Wolf,enemy.Rank);
                Assert.AreEqual(ZoneRules.MonsterHp(room), enemy.MaxHp);
                enemy.TakeHit(9999, Vector2.zero);
                kills++;
                bool cleared = kills == ZoneRules.MonsterCount(room);
                Assert.AreEqual(cleared, exit.color == Color.white);
                if (cleared)
                {
                    player.transform.position = exit.transform.position;
                    kills = 0;
                    room++;
                }
            }
            yield return null;
        }
        Assert.Fail("보스방까지 진행되지 않았습니다.");
    }

    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        Time.timeScale = oldScale;
        Time.captureDeltaTime = oldDelta;
        if (SceneManager.GetActiveScene().name == "Run")
            yield return SceneManager.LoadSceneAsync("TrialHall");
        if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    IEnumerator ExpectReturn()
    {
        float limit = Time.realtimeSinceStartup + 15;
        while (SceneManager.GetActiveScene().name == "Run" && Time.realtimeSinceStartup < limit)
            yield return null;
        Assert.AreEqual("TrialHall", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator Victory_CommitsOnlyOnceAndReturnsToHub()
    {
        Assert.IsTrue(saves.RecordClear());
        boss.TakeHit(9999, Vector2.zero);
        yield return null;
        Assert.AreEqual(2, saves.Load().zoneClears);
        Assert.IsFalse(player.SelectSlot(0));
        player.TakeHit(9999, Vector2.zero);
        Assert.IsFalse(player.Dead);
        yield return ExpectReturn();
        Assert.AreEqual(2, saves.Load().zoneClears);
    }

    [UnityTest]
    public IEnumerator BossKilledFirst_DeathInSameFrameCancelsVictory()
    {
        boss.TakeHit(9999, Vector2.zero);
        player.TakeHit(9999, Vector2.zero);
        Assert.IsTrue(player.Dead);
        yield return ExpectReturn();
        Assert.IsNull(saves.Load());
    }

    [UnityTest]
    public IEnumerator Death_ClearsLiveProjectileAndIgnoresLateKill()
    {
        Time.timeScale = 1;
        var previous = InputSystem.settings;
        var settings = Object.Instantiate(previous);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return null;
            yield return null;
            var shot = Object.FindFirstObjectByType<SkillEffect>();
            Assert.IsNotNull(shot);
            player.TakeHit(9999, Vector2.zero);
            Assert.IsTrue(player.Dead);
            Assert.IsFalse(shot.gameObject.activeSelf);
            boss.TakeHit(9999, Vector2.zero);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.Destroy(settings);
        }
        Time.timeScale = 8;
        yield return ExpectReturn();
        Assert.IsNull(saves.Load());
    }

    [UnityTest]
    public IEnumerator FailedWrite_StillReturnsToHub()
    {
        Assert.IsTrue(saves.RecordClear());
        Directory.CreateDirectory(Path.Combine(directory, "save.json.tmp"));
        boss.TakeHit(9999, Vector2.zero);
        yield return ExpectReturn();
        Assert.AreEqual(1, saves.Load().zoneClears);
    }
}
