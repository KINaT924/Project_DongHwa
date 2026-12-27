using DongHwa.Hub;
using DongHwa.Tutorial;
using DongHwa.Zone;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongHwa.EditorTools
{
    [InitializeOnLoad]
    public sealed class SceneWorkspace : EditorWindow
    {
        const string Folder = "Assets/_Project/Scenes/";
        const string StartupKey = "DongHwa.SceneWorkspace.InitialFrame";
        static readonly (string name, string title)[] Scenes =
        {
            ("Title", "타이틀"),
            ("Tutorial", "서장"),
            ("TrialHall", "카드 테이블"),
            ("Run", "오두막과 숲"),
            ("HuntingCamp", "사냥 캠프")
        };

        static bool Editing => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && PrefabStageUtility.GetCurrentPrefabStage() == null;
        static string PathFor(string name) => Folder + name + ".unity";
        static bool Supported(Scene scene) => scene.isLoaded &&
            System.Array.Exists(Scenes, entry => scene.path == PathFor(entry.name));

        static SceneWorkspace()
        {
            if (Application.isBatchMode) return;
            EditorSceneManager.sceneOpened += (scene, mode) =>
            {
                if (mode == OpenSceneMode.Single) ScheduleFrame();
            };
            EditorSceneManager.activeSceneChangedInEditMode += (before, after) => ScheduleFrame();

            // Restore the user's scene, without resetting their zoom on every script reload.
            if (SessionState.GetBool(StartupKey, false)) return;
            SessionState.SetBool(StartupKey, true);
            ScheduleFrame();
        }

        static void ScheduleFrame()
        {
            EditorApplication.delayCall -= FrameActive;
            EditorApplication.delayCall += FrameActive;
        }

        static T Find<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponentInChildren<T>(true) is T target) return target;
            return null;
        }

        static Camera Lens(Scene scene)
        {
            var main = Camera.main;
            return main && main.gameObject.scene == scene ? main : Find<Camera>(scene);
        }

        static bool TryBounds(Scene scene, out Bounds bounds)
        {
            bounds = default;
            if (scene.name == "Title" && Find<Canvas>(scene) is Canvas canvas)
            {
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
                bounds = new Bounds(corners[0], Vector3.zero);
                for (int i = 1; i < corners.Length; ++i) bounds.Encapsulate(corners[i]);
                if (bounds.size.x > 0 && bounds.size.y > 0) return true;
            }
            var lens = Lens(scene);
            if (!lens || !lens.orthographic) return false;
            float depth = -lens.transform.position.z;
            bounds = new Bounds(lens.ViewportToWorldPoint(new Vector3(0, 0, depth)), Vector3.zero);
            bounds.Encapsulate(lens.ViewportToWorldPoint(new Vector3(0, 1, depth)));
            bounds.Encapsulate(lens.ViewportToWorldPoint(new Vector3(1, 0, depth)));
            bounds.Encapsulate(lens.ViewportToWorldPoint(new Vector3(1, 1, depth)));
            return true;
        }

        static void ViewReady(SceneView view)
        {
            SceneView.duringSceneGui -= ViewReady;
            ScheduleFrame();
        }

        static void FrameActive()
        {
            SceneView.duringSceneGui -= ViewReady;
            var scene = SceneManager.GetActiveScene();
            if (!Editing || !Supported(scene)) return;
            var view = SceneView.lastActiveSceneView;
            if (!view || !view.camera || view.camera.pixelHeight < 1)
            {
                // A restored layout may not have drawn a Scene tab yet.
                SceneView.duringSceneGui += ViewReady;
                return;
            }
            if (!TryBounds(scene, out var bounds)) return;

            // Ortho SceneView.size is the half-extent along the shorter window edge.
            float aspect = Mathf.Max(.01f, view.camera.aspect);
            float size = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect) * Mathf.Min(1, aspect);
            view.in2DMode = true;
            view.LookAt(bounds.center, Quaternion.identity, size * 1.04f, true, true);
            view.Repaint();
        }

        [MenuItem("DongHwa/씬 작업실")]
        static void ShowWorkspace()
        {
            var window = GetWindow<SceneWorkspace>("씬 작업실");
            window.minSize = new Vector2(250, 300);
        }

        static void Open(string path)
        {
            if (SceneManager.GetActiveScene().path != path)
            {
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(path))
                {
                    EditorUtility.DisplayDialog("씬 작업실", "씬 파일을 찾을 수 없습니다.\n" + path, "확인");
                    return;
                }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
            GetWindow<SceneView>().Focus();
            ScheduleFrame();
        }

        static void SelectButton(string caption, Component target)
        {
            if (!target || !GUILayout.Button(caption + "    ·    " + target.name)) return;
            Selection.activeGameObject = target.gameObject;
            EditorGUIUtility.PingObject(target.gameObject);
            if (target.GetComponentInParent<Canvas>(true) is Canvas canvas &&
                canvas.renderMode == RenderMode.ScreenSpaceOverlay && SceneView.lastActiveSceneView is SceneView view)
            {
                Canvas.ForceUpdateCanvases();
                var corners = new Vector3[4];
                ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(corners);
                var bounds = new Bounds(corners[0], Vector3.zero);
                foreach (var corner in corners) bounds.Encapsulate(corner);
                view.in2DMode = true;
                view.Frame(bounds, true);
            }
            else if (target is SpriteRenderer || target is Camera) ScheduleFrame();
        }

        static void DrawTargets(Scene scene)
        {
            SelectButton("카메라", Lens(scene));
            SelectButton("화면 UI", Find<Canvas>(scene));
            if (Find<TitleFolio>(scene) is TitleFolio title)
            {
                if (title.root) SelectButton("배경", title.root.GetComponentInChildren<RawImage>(true));
                if (title.menu) SelectButton("로고", title.menu.GetComponentInChildren<RawImage>(true));
                SelectButton("메뉴", title.menu);
                SelectButton("선택 장식", title.pointer);
                SelectButton("종료 창", title.question);
                SelectButton("타이틀 설정", title);
                return;
            }

            // Follow the same references as the game, even when objects are renamed.
            MonoBehaviour owner = scene.name switch
            {
                "Tutorial" => Find<TutorialIntro>(scene),
                "TrialHall" => Find<TrialHall>(scene),
                _ => Find<ZoneRun>(scene)
            };
            if (!owner) return;
            using var data = new SerializedObject(owner);
            void Link(string caption, string key) =>
                SelectButton(caption, data.FindProperty(key)?.objectReferenceValue as Component);

            SelectButton("씬 설정", owner);
            Link("주인공", owner is ZoneRun ? "player" : "hero");
            switch (scene.name)
            {
                case "Tutorial":
                    Link("숲길", "trail");
                    Link("출발 지점", "startPoint");
                    Link("입구", "gate");
                    Link("말풍선", "bubble");
                    break;
                case "TrialHall":
                    Link("배경", "room");
                    Link("테이블 앞 위치", "tableStand");
                    Link("카드 테이블", "table.root");
                    Link("카드 배치", "table.fan");
                    break;
                case "Run":
                    SelectButton("숲과 왕의 방 미리보기", Find<ForestLayouts>(scene));
                    Link("오두막 배경", "ground");
                    Link("제단과 무기", "furniture");
                    Link("출구", "exit");
                    Link("상태 표시", "hud");
                    break;
                case "HuntingCamp":
                    Link("바닥", "ground");
                    Link("장애물 배치", "sceneryLayout");
                    Link("적 배치", "enemyLayout");
                    break;
            }
        }

        Vector2 scroll;
        void OnHierarchyChange() => Repaint();

        void OnGUI()
        {
            var current = SceneManager.GetActiveScene();
            if (!Editing)
            {
                EditorGUILayout.HelpBox("플레이나 프리팹 편집을 마친 뒤 씬을 열 수 있습니다.", MessageType.Info);
                return;
            }
            using var area = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = area.scrollPosition;
            EditorGUILayout.LabelField("씬 열기", EditorStyles.boldLabel);
            foreach (var entry in Scenes)
            {
                string path = PathFor(entry.name);
                using var disabled = new EditorGUI.DisabledScope(path == current.path);
                if (GUILayout.Button(entry.title + "    ·    " + entry.name, GUILayout.Height(24)))
                {
                    Open(path);
                    GUIUtility.ExitGUI();
                }
            }
            if (!Supported(current)) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(current.name, EditorStyles.boldLabel);
            if (GUILayout.Button("2D 구도 다시 맞추기", GUILayout.Height(26))) Open(current.path);
            EditorGUILayout.HelpBox("씬 뷰만 이동합니다. 아래 항목을 선택하면 계층 창과 인스펙터에서 편집할 수 있습니다.", MessageType.None);
            DrawTargets(current);
        }
    }
}
