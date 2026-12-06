using System.Linq;
using DongHwa.MainField;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DongHwa.EditorTools
{
    // 메뉴 DongHwa > Create Main Field Scene: 카메라, 전역 조명, MainFieldGame만 있는 씬을 만들고 빌드 첫 씬으로 등록한다.
    static class MainFieldSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/MainField.unity";

        [MenuItem("DongHwa/Create Main Field Scene")]
        static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                !EditorUtility.DisplayDialog("Main Field", $"{ScenePath} 이(가) 이미 있습니다. 덮어쓸까요?", "덮어쓰기", "취소"))
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.95f);
            var ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = ProjectSetup.PPU;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            new GameObject("MainField").AddComponent<MainFieldGame>();

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[DongHwa] {ScenePath} created. Press Play.");
        }
    }
}
