using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    // 메인 필드 진행
    // - 스테이지마다 정해진 수의 몬스터가 리젠되고, 모두 처치하면 다음 스테이지로 넘어간다.
    // - 챕터 마지막 스테이지는 보스전. 보스에게 지면 바로 이전 스테이지를 반복(파밍)한다.
    // - 반복 중에는 BOSS/GO 버튼으로 최전선 스테이지에 다시 도전하고, < > 로 열린 스테이지를 골라 파밍한다.
    public class MainFieldGame : MonoBehaviour
    {
        // 3/4 탑다운 맵 영역. 카메라 한 화면(20×11.25)보다 넓어 카메라가 따라다닌다.
        public static readonly Rect Field = new(-15f, -10f, 30f, 20f);
        const float CameraHalfWidth = 10f;     // 640px / 32PPU / 2
        const float CameraHalfHeight = 5.625f; // 360px / 32PPU / 2

        [SerializeField] Player player;
        [SerializeField] FieldHud hud;
        [SerializeField] Enemy enemyPrefab;
        [SerializeField] Enemy bossPrefab;
        [SerializeField] float spawnInterval = 0.8f;
        [Tooltip("변신 슬롯 6칸에 들어갈 보유 캐릭터. 빈 칸은 비활성으로 표시된다.")]
        [SerializeField] CharacterData[] slots = new CharacterData[FieldHud.SlotCount];

        public int StageIndex { get; private set; }
        // 도전할 수 있는 가장 높은 스테이지(최전선). 그 아래는 모두 클리어한 스테이지.
        public int Frontier { get; private set; }
        // true면 클리어해도 다음으로 넘어가지 않고 같은 스테이지를 반복한다.
        public bool Farming { get; private set; }

        Camera cam;
        InputAction move, attack, dodge, skill1, skill2;
        int spawned, killed;
        float nextSpawn;
        bool transitioning;

        // 골드·강화 레벨·진행도. 10초마다, 강화·변신 시, 앱이 백그라운드로 갈 때 저장한다.
        SaveData save = new();
        bool loaded; // 불러오기 전(참조 누락으로 꺼진 경우 포함)에는 저장하지 않는다
        float nextAutoSave;
        const float AutoSaveInterval = 10f;

        public static Vector2 ClampToField(Vector2 p) =>
            new(Mathf.Clamp(p.x, Field.xMin, Field.xMax), Mathf.Clamp(p.y, Field.yMin, Field.yMax));

        void Awake()
        {
            if (!player || !hud || !enemyPrefab || !bossPrefab || !hud.IsComplete)
            {
                Debug.LogError("[DongHwa] MainFieldGame 참조가 비어 있습니다. 메뉴 DongHwa > Update Main Field Scene 으로 채우거나 인스펙터에서 연결하세요.", this);
                enabled = false;
                return;
            }
            cam = Camera.main;

            move = new InputAction("Move", InputActionType.Value);
            move.AddBinding(FieldHud.StickPath);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.Enable();
            attack = ButtonAction("Attack", FieldHud.AttackPath, "j");
            dodge = ButtonAction("Dodge", FieldHud.DodgePath, "k");
            skill1 = ButtonAction("Skill1", FieldHud.Skill1Path, "u");
            skill2 = ButtonAction("Skill2", FieldHud.Skill2Path, "i");

            player.BindInput(move, attack, dodge, skill1, skill2);
            player.Died += OnPlayerDied;
        }

        // 온스크린 버튼(가상 게임패드)과 에디터 테스트용 키보드 키를 함께 받는다.
        static InputAction ButtonAction(string name, string gamepadPath, string key)
        {
            var a = new InputAction(name, InputActionType.Button);
            a.AddBinding(gamepadPath);
            a.AddBinding("<Keyboard>/" + key);
            a.Enable();
            return a;
        }

        void Start()
        {
            var data = SaveSystem.Load();
            if (data != null)
            {
                save = data;
                Frontier = save.frontier;

                double away = SaveSystem.SecondsSince(save);
                double reward = GrowthRules.OfflineGold(Frontier - 1, away);
                if (reward > 0)
                {
                    save.gold += reward;
                    var t = System.TimeSpan.FromSeconds(System.Math.Min(away, GrowthRules.OfflineMaxSeconds));
                    hud.ShowPopup($"AWAY {(int)t.TotalHours}h {t.Minutes}m\n+{GrowthRules.Format(reward)} GOLD");
                }
            }
            loaded = true;
            ApplyGrowth();
            StartStage(Frontier, false);
            Save();
        }

        void Save()
        {
            if (!loaded) return;
            save.frontier = Frontier;
            SaveSystem.Save(save);
            nextAutoSave = Time.time + AutoSaveInterval;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        // 체스판 등 다른 화면이 같은 저장 데이터를 읽고 고친 뒤 저장할 때 쓴다.
        public SaveData Data => save;
        public void Persist() => Save();
        public int BestClearedStage => Frontier - 1;

        void ApplyGrowth() => player.SetStats(GrowthRules.Attack(save.attackLevel), GrowthRules.MaxHp(save.hpLevel));

        // ---- 강화 (HUD 버튼) ----

        public void UpgradeAttack() => TryUpgrade(ref save.attackLevel);
        public void UpgradeHp() => TryUpgrade(ref save.hpLevel);

        void TryUpgrade(ref int level)
        {
            double cost = GrowthRules.UpgradeCost(level);
            if (save.gold < cost) return;
            save.gold -= cost;
            level++;
            ApplyGrowth();
            Save();
        }

        void OnDestroy()
        {
            move?.Dispose(); attack?.Dispose(); dodge?.Dispose(); skill1?.Dispose(); skill2?.Dispose();
        }

        // ---- HUD 버튼 (씬의 Button.onClick에 연결됨) ----

        public void PrevStage()
        {
            if (StageIndex > 0) StartStage(StageIndex - 1, true);
        }

        public void NextStage()
        {
            int next = StageIndex + 1;
            if (next <= Frontier) StartStage(next, next < Frontier);
        }

        public void ChallengeFrontier() => StartStage(Frontier, false);

        public void ToggleAuto() => player.Auto = !player.Auto;

        public void TransformToSlot(int index)
        {
            if (index < 0 || index >= slots.Length || !CanPick(slots[index])) return;
            var c = slots[index];
            if (!player.TransformTo(c, GrowthRules.TransformDuration(save.FragmentsOf(c.name)))) return;
            hud.ShowSlots(false);
        }

        bool CanPick(CharacterData c) => c && c.IsUnlocked(Frontier) && c != player.Character && c != player.BaseCharacter;

        // 오토 변신: 슬롯 순서대로 돌아가며 고른다.
        // shortcut: 순서 규칙은 기획 미정, 정해지면 교체.
        int autoSlot = -1;

        void AutoTransform()
        {
            for (int n = 1; n <= slots.Length; n++)
            {
                int i = (autoSlot + n) % slots.Length;
                if (!CanPick(slots[i])) continue;
                autoSlot = i;
                TransformToSlot(i);
                return;
            }
        }

        // 최전선이 넘어가며 합류한 캐릭터를 알린다(스토리 합류 연출 자리).
        void AnnounceJoins(int oldFrontier)
        {
            foreach (var c in slots)
                if (c && c != player.BaseCharacter && !c.IsUnlocked(oldFrontier) && c.IsUnlocked(Frontier))
                    hud.ShowPopup($"{c.displayName} JOINED!\nTransform unlocked");
        }

        // ---- 진행 ----

        void StartStage(int index, bool farm)
        {
            StopAllCoroutines();
            StageIndex = index;
            Farming = farm;
            spawned = killed = 0;
            nextSpawn = Time.time + 0.5f;
            foreach (var e in Enemy.Alive.ToArray()) Destroy(e.gameObject);
            Enemy.Alive.Clear();
            player.transform.position = Field.center;
            player.Revive();
            transitioning = false;
        }

        void OnKilled(Enemy _)
        {
            killed++;
            save.gold += GrowthRules.GoldPerKill(StageIndex);
            if (killed < StageRules.MonsterCount(StageIndex)) return;

            int oldFrontier = Frontier;
            Frontier = Mathf.Max(Frontier, StageIndex + 1);
            if (Frontier != oldFrontier) AnnounceJoins(oldFrontier);
            if (Farming) StartCoroutine(Transition(StageIndex, true, 0.5f));
            else StartCoroutine(Transition(StageIndex + 1, false, 1f));
        }

        void OnPlayerDied()
        {
            if (StageRules.IsBoss(StageIndex) && !Farming)
                StartCoroutine(Transition(Mathf.Max(0, StageIndex - 1), true, 1.5f)); // 보스 실패 → 이전 스테이지 반복
            else
                StartCoroutine(Transition(StageIndex, Farming, 1.5f));
        }

        IEnumerator Transition(int index, bool farm, float delay)
        {
            if (transitioning) yield break;
            transitioning = true;
            yield return new WaitForSeconds(delay);
            StartStage(index, farm);
        }

        void Update()
        {
            int total = StageRules.MonsterCount(StageIndex);
            if (!transitioning && !player.Dead && spawned < total
                && Enemy.Alive.Count < StageRules.MaxAlive && Time.time >= nextSpawn)
            {
                Spawn();
                nextSpawn = Time.time + spawnInterval;
            }

            hud.SetHp(player.Hp / player.MaxHp);
            hud.SetStage(StageRules.Label(StageIndex), killed, total, Farming);
            hud.SetNavigation(StageIndex > 0, StageIndex < Frontier);
            hud.SetChallenge(Farming || StageIndex < Frontier, StageRules.IsBoss(Frontier));
            hud.SetAuto(player.Auto);
            hud.SetSkill(0, player.Skill(0), player.SkillCooldown01(0));
            hud.SetSkill(1, player.Skill(1), player.SkillCooldown01(1));
            hud.SetTransform(player.TransformCooldown01);
            hud.SetSlots(slots, CanPick, Frontier);
            if (player.Auto && !player.Transformed && player.CanTransform && Enemy.Alive.Count > 0) AutoTransform();

            hud.SetGold(GrowthRules.Format(save.gold));
            double atkCost = GrowthRules.UpgradeCost(save.attackLevel), hpCost = GrowthRules.UpgradeCost(save.hpLevel);
            hud.SetUpgrade(0, $"ATK {GrowthRules.Attack(save.attackLevel):0}  {GrowthRules.Format(atkCost)}G", save.gold >= atkCost);
            hud.SetUpgrade(1, $"HP {GrowthRules.MaxHp(save.hpLevel):0}  {GrowthRules.Format(hpCost)}G", save.gold >= hpCost);

            if (Time.time >= nextAutoSave) Save();
        }

        void LateUpdate()
        {
            var p = player.transform.position;
            var goal = new Vector3(
                Mathf.Clamp(p.x, Field.xMin + CameraHalfWidth, Field.xMax - CameraHalfWidth),
                Mathf.Clamp(p.y, Field.yMin + CameraHalfHeight, Field.yMax - CameraHalfHeight),
                cam.transform.position.z);
            cam.transform.position = Vector3.Lerp(cam.transform.position, goal, 8f * Time.deltaTime);
        }

        void Spawn()
        {
            bool boss = StageRules.IsBoss(StageIndex);
            // 화면 바로 바깥 테두리의 임의 지점에서 등장, 보스는 화면 위쪽에서
            var c = (Vector2)cam.transform.position;
            var half = new Vector2(CameraHalfWidth + 1, CameraHalfHeight + 1);
            Vector2 offset;
            if (boss) offset = new Vector2(0, half.y);
            else if (Random.value < 0.5f) offset = new Vector2(Random.value < 0.5f ? -half.x : half.x, Random.Range(-half.y, half.y));
            else offset = new Vector2(Random.Range(-half.x, half.x), Random.value < 0.5f ? -half.y : half.y);
            var pos = ClampToField(c + offset);
            var enemy = Instantiate(boss ? bossPrefab : enemyPrefab, pos, Quaternion.identity);
            if (boss) enemy.Init(player, StageRules.BossHp(StageIndex), StageRules.BossDamage(StageIndex));
            else enemy.Init(player, StageRules.MonsterHp(StageIndex), StageRules.MonsterDamage(StageIndex));
            enemy.Killed += OnKilled;
            spawned++;
        }

        // 씬 뷰에서 이동 영역을 보여준다.
        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Field.center, Field.size);
        }
    }
}
