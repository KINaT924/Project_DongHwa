using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class DaggerComboTests
{
    [TestCase(15)]
    [TestCase(60)]
    [TestCase(144)]
    public void HoldingCyclesFiveStepsWithOneContactEach(int fps)
    {
        var combo = new DaggerCombo();
        int hits = 0;
        for (int i = 0; i < fps * 4 && hits < 6; i++)
        {
            float now = i / (float)fps;
            if (combo.Tick(now))
            {
                Assert.That(combo.Step, Is.EqualTo(hits % 5 + 1));
                if (combo.Step == 5) Assert.That(combo.Advance, Is.EqualTo(44f / 32f).Within(0.0001f));
                hits++;
            }
            combo.TryStart(now, false, true, 0.3f);
            Assert.That(combo.Frame, Is.InRange(0, 95));
        }
        Assert.That(hits, Is.EqualTo(6));
    }

    [Test]
    public void TapBuffersOnlyOneStepAndCancelClearsIt()
    {
        var combo = new DaggerCombo();
        Assert.IsTrue(combo.TryStart(0, true, false, 0.3f));
        Assert.IsFalse(combo.TryStart(0.05f, true, false, 0.3f));
        Assert.IsFalse(combo.TryStart(0.08f, true, false, 0.3f));
        Assert.IsTrue(combo.Tick(0.14f));
        Assert.IsFalse(combo.Tick(0.32f));
        Assert.IsTrue(combo.TryStart(0.32f, false, false, 0.3f));
        Assert.That(combo.Step, Is.EqualTo(2));
        combo.Tick(0.48f);
        combo.Tick(0.65f);
        Assert.IsFalse(combo.TryStart(0.65f, false, false, 0.3f));
        combo.TryStart(1, true, false, 0.3f);
        Assert.That(combo.Step, Is.EqualTo(1));
        combo.TryStart(1.05f, true, false, 0.3f);
        combo.Cancel();
        Assert.IsFalse(combo.Tick(1.25f));
        Assert.IsFalse(combo.TryStart(1.25f, false, false, 0.3f));
    }

    [Test]
    public void SpinHitsBehindAndFinisherCoversThePath()
    {
        bool Hit(int step, Vector2 target) => DaggerCombo.InReach(step, Vector2.zero,
            step == 5 ? Vector2.right * 1.375f : Vector2.zero, Vector2.right, target, 1.5f, 120);
        Assert.IsFalse(Hit(2, Vector2.left));
        Assert.IsTrue(Hit(4, Vector2.left));
        Assert.IsFalse(Hit(4, Vector2.up * 2));
        Assert.IsTrue(Hit(5, Vector2.right * 0.5f));
        Assert.IsTrue(Hit(5, Vector2.right * 2.7f));
        Assert.IsFalse(Hit(5, Vector2.right * 3));
        Assert.IsFalse(Hit(5, Vector2.up));
    }

    [Test]
    public void RunSceneHasCombatData()
    {
        const string path = "Assets/_Project/Scenes/Run.unity";
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            T Find<T>() where T : Component
            {
                foreach (var root in scene.GetRootGameObjects())
                    if (root.GetComponentInChildren<T>() is T component) return component;
                return null;
            }
            var zone = new SerializedObject(Find<ZoneRun>());
            foreach (string key in new[] { "player", "hud", "enemyPrefab", "bossPrefab", "zoneHero", "exit" })
                Assert.IsNotNull(zone.FindProperty(key).objectReferenceValue, key);
            Assert.IsTrue(Find<RunHud>().IsComplete);
            Assert.IsNotNull(Find<AudioListener>());
            var player = new SerializedObject(Find<Player>());
            Assert.IsNotNull(player.FindProperty("baseCharacter").objectReferenceValue);
            foreach (string key in new[] { "combatSheets", "heroFrames", "swingSounds", "hitSounds" })
            {
                var list = player.FindProperty(key);
                Assert.AreEqual(key == "combatSheets" ? 8 : key == "heroFrames" ? 104 : 5, list.arraySize);
                for (int i = 0; i < list.arraySize; i++)
                {
                    var asset = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(asset, key + i);
                    if (asset is Texture2D tex)
                    {
                        Assert.AreEqual(1600, tex.width);
                        Assert.AreEqual(1760, tex.height);
                        Assert.AreEqual(FilterMode.Point, tex.filterMode);
                    }
                }
            }
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
