using DongHwa.Zone;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class TitleLayoutTests
{
    [Test]
    public void TitleIsEditableBeforeEnteringPlayMode()
    {
        var scene=EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Title.unity");
        try
        {
            var roots=scene.GetRootGameObjects();
            var host=System.Array.Find(roots,go=>go.GetComponent<TitleFolio>());
            Assert.IsNotNull(host);
            Assert.IsNotNull(host.GetComponent<Camera>());
            Assert.IsNotNull(host.GetComponent<AudioListener>());
            using var title=new SerializedObject(host.GetComponent<TitleFolio>());
            foreach(string key in new[]{"root","menu","pointer","question","quit","stay","shade","lens"})
                Assert.IsNotNull(title.FindProperty(key).objectReferenceValue,key);
            var labels=title.FindProperty("labels");
            Assert.AreEqual(5,labels.arraySize);
            for(int i=0;i<labels.arraySize;i++)
            {
                var label=(Component)labels.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.IsNotNull(label);
                Assert.IsInstanceOf<RectTransform>(label.transform);
                Assert.AreEqual(scene,label.gameObject.scene);
            }
            var root=(RectTransform)title.FindProperty("root").objectReferenceValue;
            foreach(string path in new[]{"The keeper","Contents/동화","Candlelight/Flame 1"})
            {
                var picture=root.Find(path).GetComponent("RawImage");
                using var image=new SerializedObject(picture);
                Assert.IsTrue(EditorUtility.IsPersistent(image.FindProperty("m_Texture").objectReferenceValue),path);
            }
        }
        finally {EditorSceneManager.ClosePreviewScene(scene);}
    }
}
