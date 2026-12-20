using DongHwa.Zone;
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
            var player = Find<Player>();
            var camera = Find<Camera>();
            var surface = Find<ForestSurface>();
            if (!player || !camera || !surface) return;
            Vector2 start = player.transform.position;
            if (!ForestMap.CanStand(start))
            {
                Debug.LogWarning("이 위치는 이동할 수 없어 기본 시작 지점을 사용합니다.", player);
                start = ForestMap.Start;
            }
            Undo.RecordObject(camera.transform, "Run 시작 위치에 카메라 맞추기");
            camera.transform.position = ZoneRun.CameraPosition(start,
                surface.GetComponent<SpriteRenderer>().sprite.pixelsPerUnit, camera.orthographicSize);
            Focus();
        }
    }
}
