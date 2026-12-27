using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class DaggerComboTests
{
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void ReleasingGreatsword_NeverShowsAnotherTier(int tier)
    {
        int end = 3 + tier;
        Assert.AreEqual(end, GreatswordCut.HoldPose(tier));
        for (int start = 0; start <= end; start++)
        {
            int last = start;
            for (int tick = 0; tick <= 60; tick++)
            {
                int local = GreatswordCut.ReleasePose(start, tier, tick / 60f) - GreatswordCut.Charge;
                Assert.GreaterOrEqual(local, last);
                if (local >= 4 && local <= 6) Assert.LessOrEqual(local, end);
                last = local;
            }
            Assert.AreEqual(GreatswordCut.Slam, last);
        }
    }

    [TestCase(15)]
    [TestCase(60)]
    [TestCase(144)]
    public void HoldingCyclesThreeStepsWithOneContactEach(int fps)
    {
        var combo = new DaggerCombo();
        int hits = 0;
        for (int i = 0; i < fps * 4 && hits < 6; i++)
        {
            float now = i / (float)fps;
            if (combo.Tick(now))
            {
                Assert.That(combo.Step, Is.EqualTo(hits % 3 + 1));
                Assert.That(combo.Advance, Is.EqualTo(DaggerCombo.Distance(combo.Step)).Within(0.0001f));
                hits++;
            }
            combo.TryStart(now, false, true, 0.3f);
            Assert.That(combo.Frame, Is.InRange(0, 67));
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
        combo.Tick(0.51f);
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
        Assert.AreEqual(3, DaggerCombo.Count);
        Assert.AreEqual(3.15f * (2f/3f), DaggerCombo.Distance(1), .0001f);
        for(int step=1;step<=DaggerCombo.Count;step++)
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
            Assert.IsNull(zone.FindProperty("hood"));
            foreach (string key in new[] { "player", "hud", "enemyPrefab", "bossPrefab", "zoneHero", "exit", "ground", "rooms", "homes", "cottage", "gate", "normalMaterial", "wolfAtlas", "footShadow" })
                Assert.IsNotNull(zone.FindProperty(key).objectReferenceValue, key);
            var terrain = (Sprite)zone.FindProperty("cottage").objectReferenceValue;
            var ground = (SpriteRenderer)zone.FindProperty("ground").objectReferenceValue;
            Assert.AreEqual(terrain, ground.sprite);
            Assert.AreEqual(zone.FindProperty("normalMaterial").objectReferenceValue,ground.sharedMaterial);
            Assert.IsNull(ground.GetComponent<ForestSurface>());
            Assert.IsFalse(((SpriteRenderer)zone.FindProperty("exit").objectReferenceValue).enabled);
            var hero = Find<Player>();
            Assert.AreEqual(new Vector3(0,-1.15f,0),hero.transform.position);
            var body = hero.transform.Find("Body").GetComponent<SpriteRenderer>();
            Assert.AreEqual(Color.white, body.color);
            Assert.AreEqual("RedHoodDown_Idle152_S", body.sprite.name);
            var camera = Find<Camera>();
            Assert.AreEqual(new Vector3(0,0,-10),camera.transform.position);
            Assert.AreEqual(new Vector2(20,11.25f),(Vector2)terrain.bounds.size);
            Assert.AreEqual(640,terrain.texture.width);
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
            Assert.IsNull(player.FindProperty("heroFrames"));
            var daggers = player.FindProperty("combatSheets");
            Assert.AreEqual(8, daggers.arraySize);
            var layout = ((TextAsset)player.FindProperty("combatLayout").objectReferenceValue).bytes;
            const int daggerFrames = 96 + 12 + 3 + 6, swordFrames = 8 * 96, stride = 8;
            Assert.AreEqual((8 * daggerFrames + 2 * swordFrames) * stride, layout.Length);
            int offset = 0;
            for (int page = 0; page < 10; page++)
            {
                var sheet = page < 8 ? daggers.GetArrayElementAtIndex(page)
                    : player.FindProperty(page == 8 ? "crimsonSheet" : "loweredSheet");
                var texture = (Texture2D)sheet.objectReferenceValue;
                string name = page < 8 ? "Dagger_" + Directions[page] : page == 8 ? "Crimson" : "CrimsonDown";
                Assert.AreEqual($"Assets/_Project/Art/Flash/{name}.png", AssetDatabase.GetAssetPath(texture));
                Assert.AreEqual(page < 8 ? 1600 : 4096, texture.width);
                Assert.AreEqual(FilterMode.Point, texture.filterMode);
                Assert.AreEqual(1, texture.mipmapCount);
                int count = page < 8 ? daggerFrames : swordFrames;
                for (int frame = 0; frame < count; frame++, offset += stride)
                {
                    int x = layout[offset] + 256 * layout[offset+1], y = layout[offset+2] + 256 * layout[offset+3];
                    int w = layout[offset+4], h = layout[offset+5];
                    Assert.IsTrue(w > 0 && h > 0 && x+w <= texture.width && y+h <= texture.height
                        && layout[offset+6] <= w && layout[offset+7] <= h, $"{name} frame {frame}");
                }
            }
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    const string Pixel152 = "Assets/_Project/Art/Characters/ScarfHeroine8Way/Pixel152/";
    static readonly string[] Directions = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };
    const int Cell = 152;

    static void CheckCell(SerializedProperty entry, string name, string sheet, int column, int row, int columns, int rows, float ppu)
    {
        var sprite = (Sprite)entry.objectReferenceValue;
        Assert.IsNotNull(sprite, name);
        Assert.AreEqual(name, sprite.name);
        Assert.AreEqual(Pixel152 + sheet + ".png", AssetDatabase.GetAssetPath(sprite), name);
        Assert.AreEqual(new Rect(column * Cell, (rows - row - 1) * Cell, Cell, Cell), sprite.rect, name);
        Assert.AreEqual(76, sprite.pivot.x, .001f, name);
        Assert.AreEqual(16, sprite.pivot.y, .001f, name);
        Assert.AreEqual(ppu, sprite.pixelsPerUnit, .001f, name);
        Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode, name);
        Assert.AreEqual(1, sprite.texture.mipmapCount, name);
        Assert.AreEqual(Cell * columns, sprite.texture.width, name);
        Assert.AreEqual(Cell * rows, sprite.texture.height, name);
    }

    [TestCase("heroine", "Heroine", 83.2f)]
    [TestCase("hoodDown", "RedHoodDown", 64f)]
    [TestCase("hoodUp", "RedHoodUp", 64f)]
    public void CostumeBank_ReferencesEightIdlesThenTwelveIntactStepsPerDirection(string key, string form, float ppu)
    {
        using var bank = new SerializedObject(Resources.Load<DongHwa.Common.HeroineSprites>("HeroineSprites"));
        var poses = bank.FindProperty(key);
        Assert.AreEqual(8 + 8 * 12, poses.arraySize);
        for (int row = 0; row < 8; row++)
        {
            CheckCell(poses.GetArrayElementAtIndex(row), $"{form}_Idle152_{Directions[row]}",
                $"DH_{form}_Idle152", row, 0, 8, 1, ppu);
            for (int step = 0; step < 12; step++)
                CheckCell(poses.GetArrayElementAtIndex(8 + row * 12 + step), $"DH_{form}_Walk152_{Directions[row]}_{step:00}",
                    $"Walk/DH_{form}_Walk152", step, row, 12, 8, ppu);
        }
    }

    [TestCase("injuredIdle", "InjuredIdle", 1)]
    [TestCase("injuredWalk", "InjuredWalk", 12)]
    [TestCase("stagger", "InjuredStagger", 12)]
    [TestCase("push", "GatePush", 16)]
    public void PrologueBank_ReferencesNorthFacingCellsInOrder(string key, string action, int count)
    {
        using var bank = new SerializedObject(Resources.Load<DongHwa.Common.HeroineSprites>("HeroineSprites"));
        var poses = bank.FindProperty(key);
        if (count > 1) Assert.AreEqual(count, poses.arraySize);
        string sheet = $"DH_Heroine_{action}152_N";
        for (int step = 0; step < count; step++)
            CheckCell(count == 1 ? poses : poses.GetArrayElementAtIndex(step), $"{sheet}_{step:00}",
                "Walk/" + sheet, step, 0, count, 1, 83.2f);
    }

    [TestCase("Heroine")]
    [TestCase("RedHoodDown")]
    [TestCase("RedHoodUp")]
    public void WalkAtlas_PreservesTheIdleFaceAndOutlineOnEveryStep(string form)
    {
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            Assert.IsTrue(source.LoadImage(System.IO.File.ReadAllBytes(Pixel152 + $"DH_{form}_Idle152.png")));
            var idle = source.GetPixels32();
            Assert.IsTrue(source.LoadImage(System.IO.File.ReadAllBytes(Pixel152 + $"Walk/DH_{form}_Walk152.png")));
            var walk = source.GetPixels32();
            int width = source.width;
            for (int row = 0; row < 8; row++)
            for (int col = 0; col < 12; col++)
            {
                int origin = (source.height - 1 - row * Cell) * width + col * Cell;
                for (int i = 0; i < Cell; i++)
                    if (walk[origin + i].a != 0 || walk[origin - (Cell-1) * width + i].a != 0 ||
                        walk[origin - i * width].a != 0 || walk[origin - i * width + Cell-1].a != 0)
                        Assert.Fail($"Clipped outline on row {row}, column {col}");

                // The head bobs as a unit. Ignore the scarf and the loose hair at the edges.
                bool Matches(int offset)
                {
                    for (int y = 21; y < 50; y++)
                    for (int x = 56; x < 96; x++)
                    {
                        var a = idle[(Cell - 1 - y) * 8 * Cell + row * Cell + x];
                        var b = walk[origin + offset - y * width + x];
                        if ((a.a != 0 || b.a != 0) && !a.Equals(b)) return false;
                    }
                    return true;
                }
                bool match = false;
                for (int dy = -3; dy <= 3 && !match; dy++)
                for (int dx = -2; dx <= 2 && !match; dx++)
                    match = Matches(dy * width + dx);
                Assert.IsTrue(match, $"Face drift on row {row}, column {col}");
            }
        }
        finally { Object.DestroyImmediate(source); }
    }
}
