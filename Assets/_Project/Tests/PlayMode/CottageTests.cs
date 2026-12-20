using System.Collections;
using System.Collections.Generic;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CottageTests
{
    // None plays the whole sequence. Other cases press Skip in the specified beat.
    static readonly CottageBeat[] Cases =
    {
        CottageBeat.None, CottageBeat.Transition, CottageBeat.Discovery, CottageBeat.Approach,
        CottageBeat.Resistance, CottageBeat.Ambush, CottageBeat.FallenSword, CottageBeat.Understanding,
        CottageBeat.Promise, CottageBeat.Assimilation, CottageBeat.Draw, CottageBeat.Gate
    };

    [Test]
    public void MemoryAndDrawingRowsAreAvailable()
    {
        var sheet = Resources.Load<Texture2D>("CottageMemory");
        Assert.IsNotNull(sheet);
        Assert.AreEqual(12*96, sheet.width);
        Assert.AreEqual(2*96, sheet.height);
        Assert.AreEqual(FilterMode.Point, sheet.filterMode);
        Assert.AreEqual(1, sheet.mipmapCount);
    }

    [UnityTest]
    public IEnumerator SameExitAfterSkip([ValueSource(nameof(Cases))] CottageBeat skipAt)
    {
        float scale = Time.timeScale, capture = Time.captureDeltaTime;
        var previous = InputSystem.settings;
        var settings = Object.Instantiate(previous);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keys = InputSystem.AddDevice<Keyboard>();
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            Time.captureDeltaTime = 1f/60;
            Time.timeScale = 3;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            var zone = Object.FindFirstObjectByType<ZoneRun>();
            var hero = Object.FindFirstObjectByType<Player>();
            var forest = Object.FindFirstObjectByType<ForestHud>();
            var hpBar = GameObject.Find("HpBar");
            var body = hero.transform.Find("Body").GetComponent<SpriteRenderer>();
            if (skipAt == CottageBeat.Ambush)
            {
                Enemy.Alive[0].TakeHit(999, Vector2.zero);
                Assert.IsTrue(zone.Detected);
            }
            hero.TakeHit(7, Vector2.zero);
            float hp = hero.Hp;
            hero.transform.position = ForestMap.Door;
            yield return null;
            yield return null;
            Assert.IsTrue(zone.InCottage);
            Assert.IsFalse(forest.gameObject.activeSelf);
            Assert.IsFalse(hpBar.activeSelf);
            Assert.IsEmpty(Enemy.Alive);
            Assert.IsEmpty(Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None));
            Assert.IsFalse(zone.Detected);

            var seen = new HashSet<CottageBeat>();
            float deadline = Time.time + 23;
            float requested = -1;
            int walks = 0, forms = 0, step = 0;
            bool transformed = false;
            Vector2 start = default;
            while (zone.InCottage && Time.time < deadline)
            {
                var beat = zone.CottagePhase;
                bool first = seen.Add(beat);
                Assert.IsTrue(hero.InStory);
                Assert.AreEqual(Player.ActionState.Free, hero.State);
                Assert.IsFalse(hero.SelectSlot(0));
                hero.TakeHit(999, Vector2.right);
                Assert.AreEqual(hp, hero.Hp);
                if (transformed != hero.Transformed) { forms++; transformed = hero.Transformed; }

                if (beat == CottageBeat.Resistance || beat == CottageBeat.Ambush)
                {
                    var girl = GameObject.Find("Silver-haired girl").GetComponent<SpriteRenderer>();
                    Assert.AreEqual("CottageMemory", girl.sprite.texture.name);
                    Assert.AreEqual(96, girl.sprite.rect.y);
                    Assert.IsTrue(girl.enabled && body.forceRenderingOff);
                    Assert.IsFalse(hero.Transformed);
                    Assert.AreEqual(5.625f,Camera.main.orthographicSize,.001f);
                    Assert.IsTrue(GameObject.Find("Grandmother").GetComponent<SpriteRenderer>().enabled);
                    Assert.IsTrue(GameObject.Find("King spear").GetComponent<SpriteRenderer>().enabled);
                    var king = GameObject.Find("Wolf King").GetComponent<SpriteRenderer>();
                    Assert.AreEqual("Werewolves",king.sprite.texture.name);
                    Assert.IsTrue(king.sprite.name.StartsWith("King_"));
                    Assert.IsFalse(GameObject.Find("Old sword").GetComponent<SpriteRenderer>().enabled);
                }
                if (beat == CottageBeat.Draw || beat == CottageBeat.Assimilation)
                {
                    var pose = GameObject.Find("Drawing the sword").GetComponent<SpriteRenderer>();
                    Assert.IsTrue(pose.enabled && body.forceRenderingOff);
                    Assert.AreEqual(0, pose.sprite.rect.y);
                    bool onFloor=GameObject.Find("Old sword").GetComponent<SpriteRenderer>().enabled;
                    Assert.AreEqual(pose.sprite.rect.x<4*96,onFloor);
                }
                if (beat == skipAt && requested < 0)
                {
                    requested = Time.time;
                    if (beat == CottageBeat.Resistance)
                        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.Start));
                    else
                        InputSystem.QueueStateEvent(keys, new KeyboardState(
                            beat == CottageBeat.Promise ? Key.Escape : Key.Space, Key.D, Key.R));
                }
                if (zone.WalkingToGate)
                {
                    if (first)
                    {
                        walks++;
                        start = hero.transform.position;
                        Assert.Less(Vector2.Distance(start, new Vector2(3.86f,-2.25f)), .16f);
                        if (requested >= 0) Assert.Less(Time.time-requested, .9f);
                    }
                    Assert.IsTrue(hero.Transformed);
                    Assert.AreEqual(1, hero.Slots.Heroes.Count);
                    Assert.AreSame(hero.Character, hero.Slots.Heroes[0]);
                    Assert.IsFalse(body.forceRenderingOff);
                    Assert.IsFalse(GameObject.Find("Drawing the sword").GetComponent<SpriteRenderer>().enabled);
                    Assert.IsFalse(GameObject.Find("Old sword").GetComponent<SpriteRenderer>().enabled);
                    Assert.IsTrue(GameObject.Find("Thorn gate").GetComponent<SpriteRenderer>().enabled);
                    Assert.IsFalse(GameObject.Find("Silver-haired girl").GetComponent<SpriteRenderer>().enabled);
                    if (step++%2 == 0)
                        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space,Key.Escape,Key.D,Key.R));
                    else InputSystem.QueueStateEvent(keys, new KeyboardState());
                    if (step > 3) Assert.AreEqual("HoodStride", body.sprite.texture.name);
                }
                else if (step > 0) InputSystem.QueueStateEvent(keys, new KeyboardState());
                yield return null;
            }

            Assert.IsFalse(zone.InCottage || hero.InStory || hero.InForest);
            if (skipAt != CottageBeat.None) Assert.GreaterOrEqual(requested,0);
            else
                foreach (CottageBeat beat in System.Enum.GetValues(typeof(CottageBeat)))
                    if (beat != CottageBeat.None) Assert.Contains(beat, new List<CottageBeat>(seen));
            Assert.AreEqual(1, walks);
            Assert.AreEqual(1, forms);
            Assert.Greater(step, 20, "The walk cannot be skipped.");
            Assert.AreEqual(hp,hero.Hp);
            Assert.AreEqual(0,hero.SkillCooldown01(0));
            Assert.IsTrue(hpBar.activeSelf);
            Assert.IsNull(GameObject.Find("Cottage sequence"));
            Assert.AreEqual(5.625f,Camera.main.orthographicSize,.001f);
            Assert.AreEqual(Vector3.zero,Camera.main.transform.position + Vector3.forward*10);
            Assert.IsTrue(hero.SelectSlot(0), "Input lock must be released.");
        }
        finally
        {
            Time.timeScale = scale;
            Time.captureDeltaTime = capture;
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(pad);
            InputSystem.settings = previous;
            Object.Destroy(settings);
        }
    }
}
