using System.IO;
using System.Linq;
using DongHwa.MainField;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace DongHwa.EditorTools
{
    // 메뉴 DongHwa > Create Main Field Scene
    // 메인 필드에 필요한 오브젝트(카메라, 조명, 바닥, 플레이어, HUD)를 씬에 배치하고 몬스터 프리팹을 만든다.
    // 이후 수정은 하이어라키/인스펙터에서 직접 한다. 다시 실행하면 씬을 덮어쓰니 주의.
    static class MainFieldSceneBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/MainField.unity";
        const string EnemyPrefabPath = "Assets/_Project/Prefabs/Enemy.prefab";
        const string ArtDir = "Assets/_Project/Art/Placeholder";

        [MenuItem("DongHwa/Create Main Field Scene")]
        static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                !EditorUtility.DisplayDialog("Main Field", $"{ScenePath} 을(를) 새로 만들까요? 씬에서 수정한 내용은 사라집니다.", "새로 만들기", "취소"))
                return;

            var square = PlaceholderSprite("Square", 32, false);
            var circle = PlaceholderSprite("Circle", 128, true);
            LoadOrCreateEnemyPrefab(square);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene이 방금 만든 프리팹을 메모리에서 내릴 수 있어 씬을 연 뒤 다시 불러온다.
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<Enemy>(EnemyPrefabPath);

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

            new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;

            // shortcut: 단색 바닥, 동화별 배경 아트가 나오면 교체.
            var field = MainFieldGame.Field;
            var ground = MakeSprite("Ground", null, square, new Color(0.35f, 0.5f, 0.3f));
            ground.transform.position = new Vector2(field.center.x, field.yMin - 1f);
            ground.transform.localScale = new Vector3(field.width + 20f, field.height + 2.5f, 1);
            ground.sortingOrder = -10000;

            var player = new GameObject("Player").AddComponent<Player>();
            player.transform.position = new Vector2(field.xMin + 3, field.center.y);
            var body = MakeSprite("Body", player.transform, square, new Color(0.3f, 0.55f, 1f));
            body.transform.localScale = new Vector3(1f, 1.5f, 1);
            var slash = MakeSprite("Slash", player.transform, square, new Color(1, 1, 1, 0.5f));
            slash.enabled = false;
            Set(player, "body", body);
            Set(player, "slash", slash);

            var hud = CreateHud(circle);

            var game = new GameObject("MainField").AddComponent<MainFieldGame>();
            Set(game, "player", player);
            Set(game, "hud", hud);
            Set(game, "enemyPrefab", enemyPrefab);

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[DongHwa] {ScenePath} created. Press Play.");
        }

        static Enemy LoadOrCreateEnemyPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Enemy>(EnemyPrefabPath);
            if (existing) return existing; // 프리팹에서 조정한 값은 유지

            var enemy = new GameObject("Enemy").AddComponent<Enemy>();
            var body = MakeSprite("Body", enemy.transform, square, new Color(0.9f, 0.3f, 0.3f));
            body.transform.localScale = new Vector3(1f, 1.2f, 1);
            Set(enemy, "body", body);
            var prefab = PrefabUtility.SaveAsPrefabAsset(enemy.gameObject, EnemyPrefabPath).GetComponent<Enemy>();
            Object.DestroyImmediate(enemy.gameObject);
            return prefab;
        }

        static FieldHud CreateHud(Sprite circle)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f; // 가로형: 높이 기준
            var root = (RectTransform)go.transform;
            var hud = go.AddComponent<FieldHud>();

            var stickBase = Box(root, "Joystick", circle, new Vector2(0, 0), new Vector2(220, 180), 240, new Color(1, 1, 1, 0.15f));
            var knob = Box(stickBase, "Knob", circle, new Vector2(0.5f, 0.5f), Vector2.zero, 110, new Color(1, 1, 1, 0.5f));
            var stick = knob.gameObject.AddComponent<OnScreenStick>();
            Set(stick, "m_ControlPath", FieldHud.StickPath);
            Set(stick, "m_MovementRange", 70f);

            AddButton(root, "AttackButton", circle, new Vector2(-170, 160), 190, "ATK", FieldHud.AttackPath);
            AddButton(root, "DodgeButton", circle, new Vector2(-330, 90), 110, "DASH", FieldHud.DodgePath);

            var hpBack = Box(root, "HpBar", null, new Vector2(0, 1), new Vector2(200, -40), 0, new Color(0, 0, 0, 0.5f));
            hpBack.sizeDelta = new Vector2(320, 24);
            var hpFill = Box(hpBack, "Fill", null, Vector2.zero, Vector2.zero, 0, new Color(0.3f, 0.9f, 0.4f));
            hpFill.anchorMin = Vector2.zero;
            hpFill.anchorMax = Vector2.one;
            hpFill.sizeDelta = Vector2.zero;

            var stageText = Label(root, "StageText", new Vector2(0.5f, 1), new Vector2(0, -40), 36);
            stageText.text = "1-1";

            Set(hud, "hpFill", hpFill);
            Set(hud, "stageText", stageText);
            return hud;
        }

        static void AddButton(RectTransform parent, string name, Sprite circle, Vector2 pos, float size, string text, string path)
        {
            var rt = Box(parent, name, circle, new Vector2(1, 0), pos, size, new Color(1, 1, 1, 0.3f));
            Set(rt.gameObject.AddComponent<OnScreenButton>(), "m_ControlPath", path);
            var label = Label(rt, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, 28);
            label.text = text;
            label.raycastTarget = false; // 터치는 버튼 이미지가 받는다
        }

        static RectTransform Box(RectTransform parent, string name, Sprite sprite, Vector2 anchor, Vector2 pos, float size, Color color)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return rt;
        }

        static Text Label(RectTransform parent, string name, Vector2 anchor, Vector2 pos, int fontSize)
        {
            var rt = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(400, 60);
            var t = rt.GetComponent<Text>();
            // shortcut: 기본 폰트는 한글이 없다, 한글 UI가 필요해지면 한글 폰트로 교체.
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            return t;
        }

        static SpriteRenderer MakeSprite(string name, Transform parent, Sprite sprite, Color color)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            if (parent) sr.transform.SetParent(parent, false);
            sr.sprite = sprite;
            sr.color = color;
            return sr;
        }

        // 아트가 나오기 전까지 쓰는 흰색 사각형/원 PNG. 사각형은 피벗이 발밑(아래 가운데).
        static Sprite PlaceholderSprite(string name, int size, bool circle)
        {
            var path = $"{ArtDir}/{name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(ArtDir);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = size / 2f;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool inside = !circle || new Vector2(x + 0.5f - r, y + 0.5f - r).sqrMagnitude <= r * r;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path); // PixelArtImporter가 PPU 32, Point로 설정

                if (!circle)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                    var settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    ti.SetTextureSettings(settings);
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // 비공개 [SerializeField] 필드를 에디터에서 채운다.
        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case string s: p.stringValue = s; break;
                case float f: p.floatValue = f; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
