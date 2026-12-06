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

        public int StageIndex { get; private set; }
        // 도전할 수 있는 가장 높은 스테이지(최전선). 그 아래는 모두 클리어한 스테이지.
        public int Frontier { get; private set; }
        // true면 클리어해도 다음으로 넘어가지 않고 같은 스테이지를 반복한다.
        public bool Farming { get; private set; }

        Camera cam;
        InputAction move, attack, dodge;
        int spawned, killed;
        float nextSpawn;
        bool transitioning;

        public static Vector2 ClampToField(Vector2 p) =>
            new(Mathf.Clamp(p.x, Field.xMin, Field.xMax), Mathf.Clamp(p.y, Field.yMin, Field.yMax));

        void Awake()
        {
            if (!player || !hud || !enemyPrefab || !bossPrefab)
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
            attack = new InputAction("Attack", InputActionType.Button);
            attack.AddBinding(FieldHud.AttackPath);
            attack.AddBinding("<Keyboard>/j");
            dodge = new InputAction("Dodge", InputActionType.Button);
            dodge.AddBinding(FieldHud.DodgePath);
            dodge.AddBinding("<Keyboard>/k");
            move.Enable(); attack.Enable(); dodge.Enable();

            player.BindInput(move, attack, dodge);
            player.Died += OnPlayerDied;
        }

        void Start() => StartStage(0, false);

        void OnDestroy()
        {
            move?.Dispose(); attack?.Dispose(); dodge?.Dispose();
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
            if (killed < StageRules.MonsterCount(StageIndex)) return;

            Frontier = Mathf.Max(Frontier, StageIndex + 1);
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
