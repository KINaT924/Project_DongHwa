using System;
using System.Reflection;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public sealed class ForestLayoutTests
{
    ForestLayouts layouts;
    const int Seed = 8;

    [SetUp]
    public void Create() => layouts = new GameObject("Layout test").AddComponent<ForestLayouts>();

    [TearDown]
    public void Clean() => Object.DestroyImmediate(layouts.gameObject);

    static CampField Field(TrialMap map, int index)
    {
        var field = new CampField(Seed, map.Rooms[index].Kind, index);
        field.PrepareHunt(map.Rooms[index]);
        return field;
    }

    ForestLayouts.Room Entry(TrialMap.Node node, CampField field)
    {
        var entry = new ForestLayouts.Room { kind=node.Kind, terrain=field.Terrain, site=field.Site };
        layouts.rooms.Add(entry);
        return entry;
    }

    [Test]
    public void SafeCorrection_MovesFootprintOnceAndRejectsOversizedShift()
    {
        var map = new TrialMap(new System.Random(Seed).Next());
        var field = Field(map, 0);
        var entry = Entry(map.Rooms[0],field);
        entry.moves.Add(new ForestLayouts.Move {kind=CampKind.Stump, offset=Vector2.down});
        entry.moves.Add(new ForestLayouts.Move {kind=CampKind.Tree, offset=10*Vector2.up});
        var stump = field.Props[1];
        var tree = field.Props[3];
        Assert.AreEqual(CampKind.Stump, stump.Kind);
        layouts.ApplyProps(field);
        layouts.ApplyProps(field);
        Assert.AreEqual(stump.Center+Vector2.down, field.Props[1].Center);
        Assert.AreSame(tree, field.Props[3]);
        Assert.IsFalse(field.Stand(stump.Center+Vector2.down, .1f));
        Assert.IsTrue(field.Stand(stump.Center, .1f));
    }

    [Test]
    public void EveryRoom_ProtectsDoorsChestsLandmarksAndCombatObjects()
    {
        var map = new TrialMap(new System.Random(Seed).Next());
        Assert.AreEqual(37,map.Rooms.Count);
        for (int i = 0; i < map.Rooms.Count; i++)
        {
            layouts.rooms.Clear();
            var field = Field(map,i);
            var props = new System.Collections.Generic.List<CampProp>(field.Props);
            var chest = field.GrowthBox;
            var objective = field.Objective;
            var entry = Entry(map.Rooms[i],field);
            foreach (CampProp prop in props)
                entry.moves.Add(new ForestLayouts.Move {kind=prop.Kind,offset=Vector2.right});
            layouts.ApplyProps(field);
            Assert.AreSame(chest, field.GrowthBox);
            Assert.AreSame(objective, field.Objective);
            for (int j = 0; j < props.Count; j++)
                if (!ForestLayouts.Movable(props[j].Kind)) Assert.AreSame(props[j],field.Props[j]);
            foreach (var exit in field.Exits) Assert.IsTrue(field.Stand(exit,.3f), $"Room {i}");
            if (i == map.Boss) Assert.IsEmpty(field.Props);
        }
    }

    [Test]
    public void CrownPreview_UsesCustomFloorAndReleasesTemporaryScene()
    {
        var map = new TrialMap(new System.Random(Seed).Next());
        var field = Field(map,map.Boss);
        Entry(map.Rooms[map.Boss],field).background = Texture2D.whiteTexture;
        var editor = Type.GetType("DongHwa.EditorTools.ForestLayoutEditor, Assembly-CSharp-Editor", true);
        var render = editor.GetMethod("Render", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(render);
        var scene = SceneManager.GetActiveScene();
        bool dirty = scene.isDirty;
        int roots = scene.rootCount, previews = EditorSceneManager.previewSceneCount;
        var image = (Texture2D)render.Invoke(null,new object[]{layouts,map,map.Boss,field});
        try
        {
            Assert.AreEqual(scene,SceneManager.GetActiveScene());
            Assert.AreEqual(dirty,scene.isDirty);
            Assert.AreEqual(roots,scene.rootCount);
            Assert.AreEqual(previews,EditorSceneManager.previewSceneCount);
            Assert.Greater(image.GetPixel(image.width/2,image.height/2).grayscale,.5f);
        }
        finally { if (image) Object.DestroyImmediate(image); }
    }
}
