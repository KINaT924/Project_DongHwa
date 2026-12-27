using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class MapLayoutTests
{
    [TestCase("Title")]
    [TestCase("Tutorial")]
    [TestCase("TrialHall")]
    [TestCase("Run")]
    [TestCase("HuntingCamp")]
    public void AuthoredScenesHaveLiveCamerasAndNoMissingBehaviours(string name)
    {
        var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/{name}.unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var lens = roots.SelectMany(x=>x.GetComponentsInChildren<Camera>()).Single(c=>c.enabled);
            Assert.IsTrue(lens.orthographic);
            foreach (var child in roots.SelectMany(x=>x.GetComponentsInChildren<Transform>(true)))
                Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),child.name);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void AltarMovesApproachAndOfferingsWithTheTable()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Run.unity");
        try
        {
            var roots=scene.GetRootGameObjects();
            Assert.IsTrue(roots.SelectMany(x=>x.GetComponentsInChildren<ForestLayouts>()).Single().enabled);
            var table=roots.SelectMany(x=>x.GetComponentsInChildren<CottageFurniture>()).Single();
            Assert.IsTrue(table.closedEyes && table.discovery);
            Assert.AreEqual(3,table.offerings.Length);
            Assert.AreEqual(2,table.candles.Length);
            Vector2 before=table.Front;
            var positions=table.offerings.Select(s=>s.transform.position).ToArray();
            table.transform.position+=Vector3.right;
            Assert.AreEqual(before+Vector2.right,table.Front);
            foreach(var item in table.offerings.Concat(table.candles))
                Assert.IsTrue(item.enabled && item.sprite && item.sprite.texture && EditorUtility.IsPersistent(item.sprite));
            for(int i=0;i<positions.Length;i++)
                Assert.Less((table.offerings[i].transform.position-positions[i]-Vector3.right).magnitude,.001f);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void CampUsesEditedFootprintsAndContainsPlayableEnemyPlacements()
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/HuntingCamp.unity");
        try
        {
            var roots=scene.GetRootGameObjects();
            using var zone = new SerializedObject(roots.SelectMany(x=>x.GetComponentsInChildren<ZoneRun>()).Single());
            Transform Layout(string name)=>(Transform)zone.FindProperty(name).objectReferenceValue;
            var props=Layout("sceneryLayout").GetComponentsInChildren<CampObstacle>();
            var spawns=Layout("enemyLayout").GetComponentsInChildren<CampSpawn>();
            var field=new CampField(props);
            Assert.IsNotEmpty(props);
            Assert.IsTrue(spawns.Any(s=>s.role==PackRole.Commander));
            foreach(var entry in spawns)
            {
                Assert.IsTrue(field.Stand(entry.transform.position,0),entry.name);
                Assert.IsTrue(entry.GetComponent<SpriteRenderer>().sprite.texture);
            }
            var item=props[0];
            var original=field.Props[0];
            item.transform.position+=Vector3.right;
            item.transform.localScale*=1.5f;
            var moved=new CampField(props).Props[0];
            Assert.AreEqual(original.Center+Vector2.right,moved.Center);
            Assert.Less((original.Size*1.5f-moved.Size).magnitude,.001f);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
