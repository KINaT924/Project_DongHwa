using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DongHwa.EditorTools
{
    // 프로젝트 초기 설정: 가로 방향, 픽셀 퍼펙트 카메라, 폴더, Cinemachine, Android 전환.
    // 프로젝트마다 한 번 자동 실행되고, 메뉴 DongHwa > Apply Project Setup 으로 다시 실행할 수 있다.
    static class ProjectSetup
    {
        public const int PPU = 32;
        const int RefWidth = 640, RefHeight = 360;
        const string SampleScene = "Assets/Scenes/SampleScene.unity";
        static string DoneKey => "DongHwa.ProjectSetup.v2:" + Application.dataPath;

        [InitializeOnLoadMethod]
        static void AutoRun()
        {
            if (!EditorPrefs.GetBool(DoneKey)) EditorApplication.delayCall += Apply;
        }

        [MenuItem("DongHwa/Apply Project Setup")]
        static void Apply()
        {
            SetLandscape();
            CreateFolders();
            SetupPixelCamera();
            AddPackage("com.unity.cinemachine");
            AssetDatabase.SaveAssets();
            EditorPrefs.SetBool(DoneKey, true);

            // 마지막에 실행: 플랫폼 전환은 전체 재임포트를 일으킨다.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTargetAsync(BuildTargetGroup.Android, BuildTarget.Android);

            Debug.Log("[DongHwa] Project setup applied.");
        }

        static void SetLandscape()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // 세터만으로는 변경 표시가 안 돼 SaveAssets가 ProjectSettings.asset을 건너뛴다.
            EditorUtility.SetDirty(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        }

        static void CreateFolders()
        {
            foreach (var name in new[] { "Art", "Scripts", "Prefabs", "Data", "Scenes" })
                if (!AssetDatabase.IsValidFolder("Assets/_Project/" + name))
                    AssetDatabase.CreateFolder("Assets/_Project", name);
        }

        static void SetupPixelCamera()
        {
            var scene = EditorSceneManager.GetActiveScene();
            // 사용자가 작업 중인 다른 씬이나 저장 안 된 변경은 건드리지 않는다.
            if (scene.path != SampleScene || scene.isDirty)
            {
                Debug.LogWarning($"[DongHwa] Pixel Perfect Camera skipped: open {SampleScene} with no unsaved changes and run the menu again.");
                return;
            }
            var cam = Camera.main;
            if (cam == null) { Debug.LogWarning("[DongHwa] No Main Camera in SampleScene."); return; }

            // ?? 대신 TryGetComponent: 에디터의 GetComponent는 가짜 null을 돌려줄 수 있다.
            if (!cam.TryGetComponent<PixelPerfectCamera>(out var ppc))
                ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PPU;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void AddPackage(string id)
        {
            if (File.ReadAllText("Packages/manifest.json").Contains($"\"{id}\"")) return;
            Client.Add(id); // 에디터 버전에 맞는 최신 호환 버전으로 설치된다.
        }
    }
}
