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
                Assert.That(combo.Advance, Is.EqualTo(DaggerCombo.Distance(combo.Step)).Within(0.0001f));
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
    public void OnlyOpeningCutTravelsAndFollowupsUseMeleeRange()
    {
        for(int step=1;step<=5;step++)
        {
            var end=Vector2.right*DaggerCombo.Distance(step);
            bool Hit(Vector2 point) => DaggerCombo.InReach(step,Vector2.zero,end,Vector2.right,point,1.5f,120);
            if(step>1)
            {
                Assert.AreEqual(Vector2.zero,end);
                Assert.IsTrue(Hit(Vector2.right*1.35f));
                Assert.IsFalse(Hit(Vector2.right*1.6f));
                Assert.IsFalse(Hit(Vector2.left));
                continue;
            }
            Assert.IsTrue(Hit(end*.5f+Vector2.up*.55f));
            Assert.IsTrue(Hit(end+Vector2.right*.9f));
            Assert.IsFalse(Hit(end+Vector2.right*1.2f));
            Assert.IsFalse(Hit(end*.5f+Vector2.up*1.2f));
            Assert.IsFalse(Hit(Vector2.left));
        }
        Assert.AreEqual(0,DaggerCombo.Drive(Vector2.left,Vector2.right));
        Assert.AreEqual(.5f,DaggerCombo.Drive(Vector2.up,Vector2.right));
        Assert.AreEqual(1,DaggerCombo.Drive(Vector2.zero,Vector2.right));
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
            foreach (string key in new[] { "player", "hud", "enemyPrefab", "bossPrefab", "zoneHero", "exit", "ground", "woods", "cottage", "sword", "gate", "hood", "wolf", "clearing", "discovery", "wolfAtlas", "footShadow" })
                Assert.IsNotNull(zone.FindProperty(key).objectReferenceValue, key);
            var terrain = (Sprite)zone.FindProperty("woods").objectReferenceValue;
            var ground = (SpriteRenderer)zone.FindProperty("ground").objectReferenceValue;
            Assert.AreEqual(terrain, ground.sprite);
            Assert.AreEqual("DongHwa/Living Woods", ground.sharedMaterial.shader.name);
            Assert.IsNotNull(ground.GetComponent<ForestSurface>());
            Assert.IsFalse(((SpriteRenderer)zone.FindProperty("exit").objectReferenceValue).enabled);
            var hero = Find<Player>();
            Assert.IsTrue(ForestMap.CanStand(hero.transform.position));
            Assert.AreEqual(Color.white, hero.transform.Find("Body").GetComponent<SpriteRenderer>().color);
            var camera = Find<Camera>();
            Assert.AreEqual(ZoneRun.CameraPosition(hero.transform.position, terrain.pixelsPerUnit,
                camera.orthographicSize), camera.transform.position);
            Assert.AreEqual(new Vector2(80,45),(Vector2)terrain.bounds.size);
            Assert.AreEqual(2960,terrain.texture.width);
            Assert.AreEqual(FilterMode.Point,terrain.texture.filterMode);
            var atlas = (Texture2D)zone.FindProperty("wolfAtlas").objectReferenceValue;
            Assert.AreEqual(320,atlas.width);
            Assert.AreEqual(256,atlas.height);
            Assert.IsTrue(Find<RunHud>().IsComplete);
            var slash = AssetDatabase.LoadAssetAtPath<SkillData>("Assets/_Project/Data/Skills/Hero_Slash.asset");
            Assert.IsNotNull(slash.hudIcon);
            var hud = new SerializedObject(Find<RunHud>());
            var icon = new SerializedObject(hud.FindProperty("skillIcon").objectReferenceValue);
            Assert.AreEqual(slash.hudIcon, icon.FindProperty("m_Sprite").objectReferenceValue);
            Assert.IsNull(Find<AudioSource>());
            var player = new SerializedObject(Find<Player>());
            Assert.IsNotNull(player.FindProperty("baseCharacter").objectReferenceValue);
            foreach (string key in new[] { "combatSheets", "heroFrames" })
            {
                var list = player.FindProperty(key);
                Assert.AreEqual(key == "combatSheets" ? 8 : 104, list.arraySize);
                for (int i = 0; i < list.arraySize; i++)
                {
                    var asset = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(asset, key + i);
                    if (asset is Texture2D tex)
                    {
                        Assert.AreEqual(1600, tex.width);
                        Assert.AreEqual(FilterMode.Point, tex.filterMode);
                    }
                }
            }
            var layout=((TextAsset)player.FindProperty("combatLayout").objectReferenceValue).bytes;
            const int pageSize=4*(96+12+3)+6;
            Assert.AreEqual((8*pageSize+32*24)*8,layout.Length);
            int offset=0;
            for(int page=0;page<=8;page++)
            {
                var texture=(Texture2D)(page==8 ? player.FindProperty("crimsonSheet") :
                    player.FindProperty("combatSheets").GetArrayElementAtIndex(page)).objectReferenceValue;
                Assert.AreEqual(FilterMode.Point,texture.filterMode);
                int count=page==8 ? 32*24 : pageSize;
                for(int frame=0;frame<count;frame++,offset+=8)
                {
                    int x=layout[offset]+256*layout[offset+1], y=layout[offset+2]+256*layout[offset+3];
                    int w=layout[offset+4], h=layout[offset+5];
                    Assert.IsTrue(w>0 && h>0 && x+w<=texture.width && y+h<=texture.height
                        && layout[offset+6]<=w && layout[offset+7]<=h, $"page {page} frame {frame}");
                }
            }
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
}
