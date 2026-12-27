using System.Linq;
using System.Reflection;
using DongHwa.Common;
using DongHwa.Hub;
using DongHwa.Tutorial;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class StoryLayoutTests
{
    static Component Link(SerializedObject host, string path)
    {
        var value=(Component)host.FindProperty(path).objectReferenceValue;
        Assert.IsTrue(value,path);
        Assert.AreEqual(((Component)host.targetObject).gameObject.scene,value.gameObject.scene,path);
        return value;
    }

    static void CheckFade(SerializedObject host)
    {
        using var image=new SerializedObject(Link(host,"fade"));
        Assert.AreEqual(0f,image.FindProperty("m_Color").colorValue.a);
    }

    [Test]
    public void TutorialHasEditableRouteAndPersistentCanopies()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Tutorial.unity");
        try
        {
            var intro=scene.GetRootGameObjects().Select(x=>x.GetComponent<TutorialIntro>()).Single(x=>x);
            using var view=new SerializedObject(intro);
            CheckFade(view);
            foreach(string name in new[]{"cam","moon","trail","startPoint","hero","sightPoint","gate"})
                Link(view,name);
            Assert.AreEqual(Link(view,"gate").transform,Link(view,"gateLight").transform.parent);
            Assert.IsTrue(Link(view,"gate").transform.Find("Entrance"));
            var trees=view.FindProperty("canopy");
            Assert.AreEqual(8,trees.arraySize);
            for(int i=0;i<trees.arraySize;i++)
            {
                var tree=(SpriteRenderer)trees.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(tree && tree.sprite && tree.sprite.texture);
                Assert.IsTrue(EditorUtility.IsPersistent(tree.sprite));
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void HallDealsFromTheEditedCardPositions()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/TrialHall.unity");
        try
        {
            var hall=scene.GetRootGameObjects().Select(x=>x.GetComponent<TrialHall>()).Single(x=>x);
            using var view=new SerializedObject(hall);
            CheckFade(view);
            foreach(string name in new[]{"room","hero","tableStand","table.root","table.headline","table.enter","table.home"})
                Link(view,name);
            var flames=view.FindProperty("atmosphere.flames");
            Assert.AreEqual(14,flames.arraySize);
            for(int i=0;i<flames.arraySize;i++)
            {
                var flame=(SpriteRenderer)flames.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(flame && flame.sprite && flame.sprite.texture);
                Assert.IsTrue(EditorUtility.IsPersistent(flame.sprite));
            }
            var slots=view.FindProperty("table.slots");
            Assert.AreEqual(TrialDeck.Required,slots.arraySize);
            var cards=view.FindProperty("table.rims");
            Assert.AreEqual(TrialDeck.Cards,cards.arraySize);
            for(int i=0;i<cards.arraySize;i++)
            {
                var rim=(Component)cards.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsTrue(rim.gameObject.activeInHierarchy);
                Assert.IsTrue(rim.transform.Find("Face"));
            }

            // Exercise the actual deal on this isolated preview with a designer offset.
            var edited=(RectTransform)((Component)cards.GetArrayElementAtIndex(2).objectReferenceValue).transform;
            var target=edited.anchoredPosition+new Vector2(13,-7);
            edited.anchoredPosition=target;
            var table=typeof(TrialHall).GetField("table",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hall);
            var deck=new TrialDeck(new System.Random(1),true);
            table.GetType().GetMethod("Bind").Invoke(table,new object[]{Link(view,"fade"),deck,true});
            table.GetType().GetMethod("Spread").Invoke(table,new object[]{1f,0f});
            table.GetType().GetMethod("PickMode").Invoke(table,new object[]{null});
            Assert.Less(Vector2.Distance(target,edited.anchoredPosition),.001f);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
}
