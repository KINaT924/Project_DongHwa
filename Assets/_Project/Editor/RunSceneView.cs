using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongHwa.EditorTools
{
    [InitializeOnLoad]
    static class RunSceneView
    {
        const string Path = "Assets/_Project/Scenes/Run.unity";
        const string Menu = "DongHwa/Run/시작 위치에 카메라 맞추기";

        static RunSceneView()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (mode == OpenSceneMode.Single && scene.path == Path)
                    EditorApplication.delayCall += Focus;
            };
        }

        [MenuItem(Menu, true)]
        static bool EditingRun() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            SceneManager.GetActiveScene().path == Path;

        static T Find<T>() where T : Component
        {
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if (root.GetComponentInChildren<T>() is T component) return component;
            return null;
        }

        static void Focus()
        {
            if (!EditingRun() || !SceneView.lastActiveSceneView) return;
            var camera = Find<Camera>();
            if (!camera) return;
            Vector3 center = camera.transform.position;
            center.z = 0;
            SceneView.lastActiveSceneView.Frame(new Bounds(center,
                new Vector3(16f/9,1,0) * (2 * camera.orthographicSize)), true);
        }

        [MenuItem(Menu)]
        static void Align()
        {
            var camera = Find<Camera>();
            if (!camera) return;
            Undo.RecordObject(camera.transform, "오두막 중앙에 카메라 맞추기");
            camera.transform.position = new Vector3(0,0,-10);
            Focus();
        }
    }
}
