using System.IO;
using System.Linq;
using DongHwa.ChessBoard;
using DongHwa.MainField;
using UnityEditor;
using UnityEditor.Events;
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
        const string BossPrefabPath = "Assets/_Project/Prefabs/Boss.prefab";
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

            new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;

            // shortcut: 단색 바닥, 동화별 배경 아트가 나오면 교체.
            var field = MainFieldGame.Field;
            var ground = MakeSprite("Ground", null, square, new Color(0.35f, 0.5f, 0.3f));
            ground.transform.position = new Vector2(field.center.x, field.yMin - 2f); // 피벗이 아래라 맵 아래 여백부터 덮는다
            ground.transform.localScale = new Vector3(field.width + 4f, field.height + 4f, 1);
            ground.sortingOrder = -10000;

            var player = new GameObject("Player").AddComponent<Player>();
            player.transform.position = field.center;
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
            FillMissing(game, hud, square, circle);

            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[DongHwa] {ScenePath} created. Press Play.");
        }

        // 메뉴 DongHwa > Update Main Field Scene
        // 열려 있는 메인 필드 씬에서 비어 있는 것만 채운다(프리팹 참조, 새로 생긴 HUD 버튼). 씬에서 수정한 내용은 유지된다.
        [MenuItem("DongHwa/Update Main Field Scene")]
        static void UpdateScene()
        {
            var game = Object.FindAnyObjectByType<MainFieldGame>();
            var hud = Object.FindAnyObjectByType<FieldHud>();
            if (!game || !hud)
            {
                Debug.LogError("[DongHwa] 열린 씬에 MainFieldGame 또는 FieldHud가 없습니다. MainField 씬을 열고 다시 실행하세요.");
                return;
            }
            FillMissing(game, hud, PlaceholderSprite("Square", 32, false), PlaceholderSprite("Circle", 128, true));
            EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
            EditorSceneManager.SaveScene(game.gameObject.scene);
            Debug.Log("[DongHwa] Main field scene updated.");
        }

        static void FillMissing(MainFieldGame game, FieldHud hud, Sprite square, Sprite circle)
        {
            SetIfEmpty(game, "enemyPrefab", LoadOrCreateEnemyPrefab(EnemyPrefabPath, square, new Color(0.9f, 0.3f, 0.3f), new Vector2(1f, 1.2f), null));
            SetIfEmpty(game, "bossPrefab", LoadOrCreateEnemyPrefab(BossPrefabPath, square, new Color(0.6f, 0.25f, 0.8f), new Vector2(1.8f, 2.4f),
                e => { Set(e, "range", 1.8f); Set(e, "windup", 0.8f); }));

            if (!Get(hud, "prevButton")) CreateStageControls(game, hud);

            // 변신 캐릭터·스킬 데이터 (이미 있으면 그대로 사용)
            // shortcut: 주인공 스킬 2개는 임시(기획 미정), 내용이 정해지면 교체.
            var hero = Character("Hero", c =>
            {
                c.displayName = "Hero"; c.color = new Color(0.3f, 0.55f, 1f);
                c.skill1 = Skill("Hero_Slash", square, s =>
                {
                    s.displayName = "Hero Slash"; s.shape = SkillData.Shape.Cone; s.cooldown = 4f; s.damageMultiplier = 2f;
                    s.range = 2.2f; s.arc = 140f; s.effectColor = new Color(1f, 1f, 1f, 0.6f);
                });
                c.skill2 = Skill("Hero_Shockwave", circle, s =>
                {
                    s.displayName = "Shockwave"; s.shape = SkillData.Shape.Circle; s.cooldown = 7f; s.damageMultiplier = 3f;
                    s.range = 0f; s.radius = 2f; s.stun = 0.5f; s.effectColor = new Color(0.4f, 0.6f, 1f, 0.5f);
                });
            });
            // 합류 스테이지: 2챕터(빨간 망토)·3챕터(잭) 중간. shortcut: 챕터별 동화 배정은 임시.
            var redHood = Character("RedHood", c =>
            {
                c.displayName = "Red Hood"; c.unlockStage = 14; c.color = new Color(1f, 0.45f, 0.6f); c.bodySize = new Vector2(0.9f, 1.4f);
                c.moveSpeed = 4.5f; c.attackMultiplier = 0.8f; c.attackRange = 1.3f; c.attackArc = 100f; c.attackCooldown = 0.18f; // 근접 연타
                c.skill1 = Skill("RedHood_Basket", circle, s =>
                {
                    s.displayName = "Basket Throw"; s.shape = SkillData.Shape.Projectile; s.cooldown = 3f; s.damageMultiplier = 2.5f;
                    s.range = 7f; s.radius = 0.35f; s.projectileSpeed = 12f; s.effectColor = new Color(0.8f, 0.6f, 0.3f, 0.9f);
                });
                c.skill2 = Skill("RedHood_HuntersAxe", square, s =>
                {
                    s.displayName = "Hunter's Axe"; s.shape = SkillData.Shape.Cone; s.cooldown = 8f; s.damageMultiplier = 5f;
                    s.range = 2.5f; s.arc = 180f; s.effectColor = new Color(1f, 1f, 1f, 0.6f);
                });
            });
            var jack = Character("Jack", c =>
            {
                c.displayName = "Jack"; c.unlockStage = 24; c.color = new Color(0.2f, 0.85f, 0.8f);
                c.moveSpeed = 5.5f; c.attackRange = 1.6f; // 기동형
                c.skill1 = Skill("Jack_Beanstalk", circle, s =>
                {
                    s.displayName = "Beanstalk"; s.shape = SkillData.Shape.Circle; s.cooldown = 6f; s.damageMultiplier = 1f;
                    s.range = 0f; s.radius = 2.5f; s.stun = 1.5f; s.effectColor = new Color(0.3f, 0.9f, 0.3f, 0.5f);
                });
                c.skill2 = Skill("Jack_GiantsGold", circle, s =>
                {
                    s.displayName = "Giant's Gold"; s.shape = SkillData.Shape.Circle; s.cooldown = 9f; s.damageMultiplier = 3.5f;
                    s.range = 3.5f; s.radius = 2f; s.effectColor = new Color(1f, 0.85f, 0.2f, 0.5f);
                });
            });

            var player = (Player)Get(game, "player");
            SetIfEmpty(player, "baseCharacter", hero);
            var so = new SerializedObject(game);
            var slots = so.FindProperty("slots");
            bool anySlot = false;
            for (int i = 0; i < slots.arraySize; i++)
                if (slots.GetArrayElementAtIndex(i).objectReferenceValue) anySlot = true;
            if (!anySlot) SetArray(game, "slots", new Object[] { hero, redHood, jack, null, null, null });

            if (!Get(hud, "transformCooldown")) CreateSkillControls(game, hud, circle);
            if (!Get(hud, "goldText")) CreateGrowthControls(game, hud);
            if (!Object.FindAnyObjectByType<ChessBoardPanel>(FindObjectsInactive.Include)) CreateChessBoard(game, hud);
        }

        // 오른쪽 위 BOARD 버튼 + 전체 화면 체스판(처음엔 숨김). 왼쪽에 8×8 칸, 오른쪽에 정보·뽑기·닫기.
        static void CreateChessBoard(MainFieldGame game, FieldHud hud)
        {
            var root = (RectTransform)hud.transform;
            const int n = ChessRules.Size;

            var holder = new GameObject("ChessBoard", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(root, false);
            Stretch(holder);
            var board = holder.gameObject.AddComponent<ChessBoardPanel>();

            var open = UiButton(root, "BoardButton", new Vector2(1, 1), new Vector2(-120, -110), new Vector2(200, 60), "BOARD", out var openLabel);
            open.GetComponent<Image>().color = new Color(0.2f, 0.3f, 0.6f, 0.8f);
            UnityEventTools.AddVoidPersistentListener(open.onClick, board.Open);

            var panel = Box(holder, "Panel", null, Vector2.zero, Vector2.zero, 0, new Color(0.05f, 0.05f, 0.1f, 0.95f));
            Stretch(panel);

            var center = new Vector2(0.5f, 0.5f);
            var cells = new Object[n * n];
            var labels = new Object[n * n];
            for (int row = 0; row < n; row++)
            for (int col = 0; col < n; col++)
            {
                int i = row * n + col;
                var pos = new Vector2(-220 + (col - 3.5f) * 72, (row - 3.5f) * 72);
                var cell = UiButton(panel, $"Cell_{(char)('a' + col)}{row + 1}", center, pos, new Vector2(66, 66), "", out var label);
                cell.transition = Selectable.Transition.None; // 색은 ChessBoardPanel이 직접 칠한다
                label.fontSize = 13;
                UnityEventTools.AddIntPersistentListener(cell.onClick, board.SelectCell, i);
                cells[i] = cell;
                labels[i] = label;
            }

            var info = Label(panel, "InfoText", center, new Vector2(370, 60), 26);
            info.rectTransform.sizeDelta = new Vector2(380, 380);
            info.alignment = TextAnchor.UpperLeft;

            var draw = UiButton(panel, "DrawButton", center, new Vector2(370, -220), new Vector2(320, 80), "DRAW PIECE", out var drawLabel);
            draw.GetComponent<Image>().color = new Color(0.3f, 0.6f, 0.3f, 1f);
            UnityEventTools.AddVoidPersistentListener(draw.onClick, board.DrawPiece);

            var close = UiButton(panel, "CloseButton", new Vector2(1, 1), new Vector2(-60, -50), new Vector2(90, 70), "X", out _);
            UnityEventTools.AddVoidPersistentListener(close.onClick, board.Close);

            panel.gameObject.SetActive(false);
            holder.SetAsLastSibling(); // 다른 HUD 위에 그려지도록

            Set(board, "game", game);
            Set(board, "panel", panel.gameObject);
            Set(board, "openButtonLabel", openLabel);
            SetArray(board, "cells", cells);
            SetArray(board, "cellLabels", labels);
            Set(board, "infoText", info);
            Set(board, "drawButton", draw);
            Set(board, "drawLabel", drawLabel);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        // 왼쪽 위 체력바 아래: 골드, 공격력·체력 강화 버튼. 가운데: 오프라인 보상 창(처음엔 숨김).
        static void CreateGrowthControls(MainFieldGame game, FieldHud hud)
        {
            var root = (RectTransform)hud.transform;
            var tl = new Vector2(0, 1);

            var gold = Label(root, "GoldText", tl, new Vector2(200, -80), 28);
            gold.alignment = TextAnchor.MiddleLeft;
            gold.rectTransform.sizeDelta = new Vector2(320, 40);
            gold.color = new Color(1f, 0.85f, 0.3f);
            gold.text = "0 G";

            var atk = UiButton(root, "UpgradeAttackButton", tl, new Vector2(170, -135), new Vector2(260, 50), "ATK", out var atkLabel);
            UnityEventTools.AddVoidPersistentListener(atk.onClick, game.UpgradeAttack);
            var hp = UiButton(root, "UpgradeHpButton", tl, new Vector2(170, -195), new Vector2(260, 50), "HP", out var hpLabel);
            UnityEventTools.AddVoidPersistentListener(hp.onClick, game.UpgradeHp);
            atkLabel.fontSize = hpLabel.fontSize = 22;

            var panel = Box(root, "OfflinePanel", null, new Vector2(0.5f, 0.5f), Vector2.zero, 0, new Color(0, 0, 0, 0.85f));
            panel.sizeDelta = new Vector2(520, 260);
            var text = Label(panel, "Text", new Vector2(0.5f, 0.5f), new Vector2(0, 40), 32);
            text.rectTransform.sizeDelta = new Vector2(480, 120);
            var ok = UiButton(panel, "OkButton", new Vector2(0.5f, 0.5f), new Vector2(0, -75), new Vector2(160, 60), "OK", out _);
            ok.GetComponent<Image>().color = new Color(0.3f, 0.6f, 0.3f, 1f);
            UnityEventTools.AddVoidPersistentListener(ok.onClick, hud.HideOffline);
            panel.gameObject.SetActive(false);

            Set(hud, "goldText", gold);
            SetArray(hud, "upgradeButtons", new Object[] { atk, hp });
            SetArray(hud, "upgradeLabels", new Object[] { atkLabel, hpLabel });
            Set(hud, "offlinePanel", panel.gameObject);
            Set(hud, "offlineText", text);
        }

        [MenuItem("DongHwa/Delete Save")]
        static void DeleteSave()
        {
            if (EditorUtility.DisplayDialog("Delete Save", "저장 파일(골드, 강화, 진행도)을 삭제할까요? 되돌릴 수 없습니다.", "삭제", "취소"))
            {
                SaveSystem.Delete();
                Debug.Log("[DongHwa] Save deleted.");
            }
        }

        // 오른쪽 아래: 스킬 1·2(공격 버튼 위), 변신 버튼(회피 왼쪽), 변신 버튼 위 슬롯 6칸
        static void CreateSkillControls(MainFieldGame game, FieldHud hud, Sprite circle)
        {
            var root = (RectTransform)hud.transform;
            var br = new Vector2(1, 0);

            var s1 = AddButton(root, "Skill1Button", circle, new Vector2(-300, 250), 100, "S1", FieldHud.Skill1Path);
            var s2 = AddButton(root, "Skill2Button", circle, new Vector2(-160, 330), 100, "S2", FieldHud.Skill2Path);

            var trans = UiButton(root, "TransformButton", br, new Vector2(-470, 90), new Vector2(110, 110), "CHG", out _);
            var transImage = trans.GetComponent<Image>();
            transImage.sprite = circle;
            transImage.color = new Color(1f, 0.8f, 0.3f, 0.5f);
            UnityEventTools.AddVoidPersistentListener(trans.onClick, hud.ToggleSlots);

            var panel = Box(root, "SlotPanel", null, br, new Vector2(-640, 200), 0, new Color(0, 0, 0, 0.4f));
            panel.sizeDelta = new Vector2(560, 110);
            var slotButtons = new Object[FieldHud.SlotCount];
            var slotLabels = new Object[FieldHud.SlotCount];
            for (int i = 0; i < FieldHud.SlotCount; i++)
            {
                var slot = UiButton(panel, $"Slot{i + 1}", new Vector2(0.5f, 0.5f), new Vector2((i - 2.5f) * 90, 0), new Vector2(80, 80), "", out var label);
                label.fontSize = 16;
                UnityEventTools.AddIntPersistentListener(slot.onClick, game.TransformToSlot, i);
                slotButtons[i] = slot;
                slotLabels[i] = label;
            }
            panel.gameObject.SetActive(false);

            SetArray(hud, "skillButtons", new Object[] { s1.gameObject, s2.gameObject });
            SetArray(hud, "skillCooldowns", new Object[] { CooldownOverlay(s1, circle), CooldownOverlay(s2, circle) });
            Set(hud, "transformCooldown", CooldownOverlay((RectTransform)trans.transform, circle));
            Set(hud, "slotPanel", panel.gameObject);
            SetArray(hud, "slotButtons", slotButtons);
            SetArray(hud, "slotLabels", slotLabels);
        }

        // 버튼 위를 시계 방향으로 덮는 어두운 원 (fillAmount 1 = 쿨타임 시작, 0 = 사용 가능)
        static Image CooldownOverlay(RectTransform button, Sprite circle)
        {
            var rt = Box(button, "Cooldown", circle, new Vector2(0.5f, 0.5f), Vector2.zero, 0, new Color(0, 0, 0, 0.6f));
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            var img = rt.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillAmount = 0;
            img.raycastTarget = false;
            return img;
        }

        const string DataDir = "Assets/_Project/Data";

        static CharacterData Character(string name, System.Action<CharacterData> init) =>
            LoadOrCreateAsset($"{DataDir}/Characters", name, init);

        static SkillData Skill(string name, Sprite effect, System.Action<SkillData> init) =>
            LoadOrCreateAsset<SkillData>($"{DataDir}/Skills", name, s => { s.effectSprite = effect; init(s); });

        // 이미 있으면 그대로 쓴다(인스펙터에서 조정한 값 유지).
        static T LoadOrCreateAsset<T>(string folder, string name, System.Action<T> init) where T : ScriptableObject
        {
            var path = $"{folder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // 이미 있으면 그대로 쓴다(프리팹에서 조정한 값 유지).
        static Enemy LoadOrCreateEnemyPrefab(string path, Sprite square, Color color, Vector2 size, System.Action<Enemy> tweak)
        {
            if (!AssetDatabase.LoadAssetAtPath<Enemy>(path))
            {
                var enemy = new GameObject(Path.GetFileNameWithoutExtension(path)).AddComponent<Enemy>();
                var body = MakeSprite("Body", enemy.transform, square, color);
                body.transform.localScale = new Vector3(size.x, size.y, 1);
                Set(enemy, "body", body);
                tweak?.Invoke(enemy);
                PrefabUtility.SaveAsPrefabAsset(enemy.gameObject, path);
                Object.DestroyImmediate(enemy.gameObject);
            }
            // 저장 직후 반환값 대신 다시 불러온다: 씬 전환 등으로 메모리에서 내려가면 참조가 비어 저장된다.
            return AssetDatabase.LoadAssetAtPath<Enemy>(path);
        }

        // 위쪽 가운데: < 스테이지 > 와 그 아래 BOSS/GO 버튼, 오른쪽 위: AUTO 버튼
        static void CreateStageControls(MainFieldGame game, FieldHud hud)
        {
            var root = (RectTransform)hud.transform;
            var top = new Vector2(0.5f, 1);

            var prev = UiButton(root, "PrevStageButton", top, new Vector2(-250, -40), new Vector2(70, 60), "<", out _);
            UnityEventTools.AddVoidPersistentListener(prev.onClick, game.PrevStage);
            var next = UiButton(root, "NextStageButton", top, new Vector2(250, -40), new Vector2(70, 60), ">", out _);
            UnityEventTools.AddVoidPersistentListener(next.onClick, game.NextStage);
            var challenge = UiButton(root, "ChallengeButton", top, new Vector2(0, -110), new Vector2(160, 60), "BOSS", out var challengeLabel);
            challenge.GetComponent<Image>().color = new Color(0.8f, 0.2f, 0.3f, 0.8f);
            UnityEventTools.AddVoidPersistentListener(challenge.onClick, game.ChallengeFrontier);
            var auto = UiButton(root, "AutoButton", new Vector2(1, 1), new Vector2(-120, -40), new Vector2(200, 60), "AUTO OFF", out var autoLabel);
            UnityEventTools.AddVoidPersistentListener(auto.onClick, game.ToggleAuto);

            Set(hud, "prevButton", prev);
            Set(hud, "nextButton", next);
            Set(hud, "challengeButton", challenge);
            Set(hud, "challengeLabel", challengeLabel);
            Set(hud, "autoLabel", autoLabel);
        }

        static Button UiButton(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string text, out Text label)
        {
            var rt = Box(parent, name, null, anchor, pos, 0, new Color(0, 0, 0, 0.5f));
            rt.sizeDelta = size;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = rt.GetComponent<Image>(); // 비활성(interactable=false) 시 흐려지도록
            label = Label(rt, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, 28);
            label.text = text;
            label.raycastTarget = false;
            return button;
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

        static RectTransform AddButton(RectTransform parent, string name, Sprite circle, Vector2 pos, float size, string text, string path)
        {
            var rt = Box(parent, name, circle, new Vector2(1, 0), pos, size, new Color(1, 1, 1, 0.3f));
            Set(rt.gameObject.AddComponent<OnScreenButton>(), "m_ControlPath", path);
            var label = Label(rt, "Label", new Vector2(0.5f, 0.5f), Vector2.zero, 28);
            label.text = text;
            label.raycastTarget = false; // 터치는 버튼 이미지가 받는다
            return rt;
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

        static Object Get(Object target, string field) =>
            new SerializedObject(target).FindProperty(field).objectReferenceValue;

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetIfEmpty(Object target, string field, Object value)
        {
            if (!Get(target, field)) Set(target, field, value);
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
