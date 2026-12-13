using System.Collections;
using System.Text;
using DongHwa.ChessBoard;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // 동화 구역 하나를 진행하는 Run 씬의 관리자. 방 진행, 몬스터 생성, 입력 만들기, HUD 갱신, 씬 이동을 맡는다.
    // - 방 구성(8~10개)은 ZoneRules.Plan이 정한다.
    // - 방마다 몬스터를 모두 처치하면 위쪽 출구가 열리고, 출구에 닿으면 다음 방으로 간다.
    // - 가운데 스토리 방에서 구역의 주인공이 합류해 변신할 수 있게 된다. 보스 앞은 휴식 방.
    // - 체스판에서 고른 동화(RunState.CurrentTale)의 구역이다. 만난 주인공과 체력은 판(런) 동안 구역을 넘어 이어진다.
    // - 보스를 쓰러뜨리면 체스판(boardScene)으로 돌아가고, 죽으면 판이 끝나 시련의 방(hubScene)으로 간다.
    // - 체스판 없이 이 씬만 실행하면 인스펙터의 zoneHero·zoneName으로 구역 하나를 반복한다(테스트용).
    public class ZoneRun : MonoBehaviour
    {
        // 방 하나의 이동 영역(월드 단위): 왼쪽 아래 (-9, -5)부터 가로 18 × 세로 9.5.
        // 카메라 한 화면(20 × 11.25)보다 조금 작게 잡아 캐릭터가 화면 밖으로 나가지 않는다.
        public static readonly Rect Room = new(-9f, -5f, 18f, 9.5f);
        static readonly Vector2 PlayerStart = new(0, Room.yMin + 1f); // 방에 들어서면 서는 곳: 아래 가운데
        static readonly Vector2 ExitPos = new(0, Room.yMax - 0.3f);   // 출구: 위 가운데
        const float ExitReach = 1f;                                   // 출구에서 이 거리 안이면 다음 방으로

        [SerializeField] Player player;
        [SerializeField] RunHud hud;
        [SerializeField] Enemy enemyPrefab;
        [SerializeField] Enemy bossPrefab;
        [SerializeField] SpriteRenderer exit;
        [Tooltip("이 구역의 주인공. 스토리 방에서 합류한다. 체스판에서 왔으면 taleHeroes에서 고른다")]
        [SerializeField] CharacterData zoneHero;
        [SerializeField] string zoneName = "Red Riding Hood";
        [Tooltip("동화 순서(앨리스, 빨간 망토, 잭, 헨젤과 그레텔, 신데렐라, 피리 부는 사나이)대로 주인공")]
        [SerializeField] CharacterData[] taleHeroes = new CharacterData[6];
        [SerializeField] string boardScene = "ChessBoard";
        [SerializeField] float spawnInterval = 0.8f; // 몬스터가 한 마리씩 나오는 간격(초)
        [SerializeField] string hubScene = "TrialHall";

        RoomType[] plan;       // 이번 구역의 방 순서
        int room;              // 지금 방 번호(0부터)
        int spawned, toSpawn;  // 이 방에서 지금까지 나온 몬스터 수 / 나와야 할 전체 수
        float nextSpawn;       // 다음 몬스터가 나올 시각
        bool exitOpen;         // 출구가 열렸는지
        bool ending;           // 구역이 끝나 씬을 넘기는 중인지(중복 처리 방지)
        InputAction move, attack, dodge, skill1, skill2;
        readonly InputAction[] slotKeys = new InputAction[HeroSlots.Max];
        readonly System.Random rng = new();

        RoomType Type => plan[room]; // 지금 방의 종류

        // 위치 p를 방 영역 안으로 자른다. Unit.Move가 모든 이동에 쓴다.
        public static Vector2 ClampToRoom(Vector2 p) =>
            new(Mathf.Clamp(p.x, Room.xMin, Room.xMax), Mathf.Clamp(p.y, Room.yMin, Room.yMax));

        // 시작 준비: 인스펙터 연결을 확인하고(빠졌으면 오류 후 꺼짐), 입력을 만들어 Player에 넘기고, 사망 처리를 연결한다.
        // 입력(키보드 / 게임패드):
        //   이동 = 방향키 / 왼쪽 스틱, 기본 공격 = A / X, 회피 = S / B, 스킬 1 = Q / Y, 스킬 2 = W / RB,
        //   변신 = 1·2·3 / LB를 누른 채 방향키 왼쪽·위·오른쪽. 변신한 번호를 다시 누르면 기본 캐릭터로 돌아온다(HeroSlots).
        void Awake()
        {
            if (!player || !hud || !hud.IsComplete || !enemyPrefab || !bossPrefab || !exit || !zoneHero)
            {
                Debug.LogError("[DongHwa] ZoneRun 참조가 비어 있습니다. Run 씬의 ZoneRun 인스펙터에서 연결하세요.", this);
                enabled = false;
                return;
            }

            move = new InputAction("Move", InputActionType.Value);
            move.AddBinding("<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.Enable();
            attack = Button("Attack", "<Keyboard>/a", "<Gamepad>/buttonWest");
            dodge = Button("Dodge", "<Keyboard>/s", "<Gamepad>/buttonEast");
            skill1 = Button("Skill1", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            skill2 = Button("Skill2", "<Keyboard>/w", "<Gamepad>/rightShoulder");
            // 게임패드 변신: LB를 누른 채 방향키 왼쪽·위·오른쪽 = 슬롯 1·2·3
            string[] pad = { "dpad/left", "dpad/up", "dpad/right" };
            for (int i = 0; i < slotKeys.Length; i++)
            {
                var a = new InputAction($"Slot{i + 1}", InputActionType.Button);
                a.AddBinding($"<Keyboard>/{i + 1}");
                a.AddCompositeBinding("OneModifier")
                    .With("Modifier", "<Gamepad>/leftShoulder")
                    .With("Binding", $"<Gamepad>/{pad[i]}");
                a.Enable();
                slotKeys[i] = a;
            }

            player.BindInput(move, attack, dodge, skill1, skill2);
            // 죽으면 판(런)이 끝난다: 체스판 상태를 비우고 2초 뒤 시련의 방으로.
            player.Died += () =>
            {
                RunState.End();
                StartCoroutine(EndRun("RUN OVER", 2f, hubScene));
            };
        }

        // 버튼 입력 하나를 만들어 켠다. paths에 키보드·마우스·패드 경로를 여러 개 줄 수 있다.
        static InputAction Button(string name, params string[] paths)
        {
            var a = new InputAction(name, InputActionType.Button);
            foreach (var p in paths) a.AddBinding(p);
            a.Enable();
            return a;
        }

        // 씬을 떠날 때 코드로 만든 입력을 해제한다(남겨 두면 다음 씬에서도 계속 입력을 받는다).
        void OnDestroy()
        {
            move?.Dispose(); attack?.Dispose(); dodge?.Dispose(); skill1?.Dispose(); skill2?.Dispose();
            foreach (var a in slotKeys) a?.Dispose();
        }

        // 체스판에서 왔으면 고른 동화에 맞춰 구역 주인공과 이름을 바꾼 뒤 구역을 시작한다.
        void Start()
        {
            if (RunState.Active)
            {
                int tale = (int)RunState.CurrentTale;
                if (tale < taleHeroes.Length && taleHeroes[tale]) zoneHero = taleHeroes[tale];
                zoneName = RunState.EnglishNames[tale];
            }
            NewRun();
        }

        // 구역을 처음부터 시작한다: 방 순서를 새로 정하고 플레이어를 초기화한다.
        // 체스판 판(런) 중이면 지금까지 만난 주인공과 이전 구역에서 남은 체력 비율을 다시 넣는다.
        void NewRun()
        {
            plan = ZoneRules.Plan(rng);
            player.ResetRun();
            if (RunState.Active)
            {
                foreach (var h in RunState.Heroes) player.Slots.Join(h);
                player.SetHpRatio(RunState.HpRatio);
            }
            hud.ShowMessage(zoneName.ToUpper());
            EnterRoom(0);
        }

        // index번 방에 들어간다: 남은 몬스터를 지우고, 플레이어를 입구에 세우고, 출구를 닫은 뒤 방 종류별로 준비한다.
        // 전투 = 몬스터 (4 + 방 번호)마리, 보스 = 보스 1마리, 휴식 = 최대 체력의 30% 회복 후 출구 열림,
        // 스토리 = 구역 주인공 합류 후 출구 열림. 첫 몬스터는 0.8초 뒤에 나온다.
        void EnterRoom(int index)
        {
            room = index;
            spawned = toSpawn = 0;
            nextSpawn = Time.time + 0.8f;
            ending = false;
            foreach (var e in Enemy.Alive.ToArray()) Destroy(e.gameObject);
            Enemy.Alive.Clear();
            player.CancelActions();
            player.transform.position = PlayerStart;
            SetExit(false);

            switch (Type)
            {
                case RoomType.Combat: toSpawn = ZoneRules.MonsterCount(room); break;
                case RoomType.Boss: toSpawn = 1; break;
                case RoomType.Rest:
                    player.Heal(player.MaxHp * ZoneRules.RestHeal);
                    hud.ShowMessage($"REST\n+{ZoneRules.RestHeal:P0} HP");
                    SetExit(true);
                    break;
                case RoomType.Story:
                    // shortcut: 합류 연출은 안내 문구뿐, 대사·컷신이 나오면 교체.
                    if (player.Slots.Join(zoneHero))
                    {
                        if (RunState.Active) RunState.Heroes.Add(zoneHero);
                        hud.ShowMessage($"{zoneHero.displayName} JOINED!\nPress {player.Slots.Heroes.Count} to transform", 4f);
                    }
                    SetExit(true);
                    break;
            }
        }

        // 출구를 열거나 닫는다. 열리면 노란색, 닫히면 어두운 갈색.
        void SetExit(bool open)
        {
            exitOpen = open;
            exit.color = open ? new Color(1f, 0.85f, 0.3f) : new Color(0.25f, 0.2f, 0.2f);
        }

        // 몬스터가 죽을 때마다 불린다. 이 방에 나올 몬스터가 모두 나왔고 살아 있는 몬스터가 없으면 방 클리어.
        // 보스 방 클리어 = 구역 클리어: 저장 파일의 클리어 수 +1, 체스판 판 중이면 마친 구역 수 +1·봉인 연출 표시·체력 비율 기록,
        // 3초 뒤 체스판으로. 그 밖의 방은 출구만 연다.
        void OnKilled(Enemy _)
        {
            if (spawned < toSpawn || Enemy.Alive.Count > 0) return;
            if (Type == RoomType.Boss)
            {
                var save = SaveSystem.Load() ?? new SaveData();
                save.zoneClears++;
                SaveSystem.Save(save);
                if (RunState.Active)
                {
                    RunState.ZonesCleared++;
                    RunState.JustCleared = true;
                    RunState.HpRatio = player.Hp / player.MaxHp;
                }
                StartCoroutine(EndRun("ZONE CLEAR!", 3f, boardScene));
            }
            else SetExit(true);
        }

        // 구역을 끝낸다: 가운데 문구를 delay초 보여 준 뒤 nextScene으로 넘어간다.
        // 그 씬이 빌드 목록에 없으면(이 씬만 따로 실행한 테스트) 같은 구역을 처음부터 다시 한다.
        IEnumerator EndRun(string message, float delay, string nextScene)
        {
            if (ending) yield break;
            ending = true;
            hud.ShowMessage(message, delay);
            yield return new WaitForSeconds(delay);
            if (Application.CanStreamedLevelBeLoaded(nextScene)) UnityEngine.SceneManagement.SceneManager.LoadScene(nextScene);
            else NewRun();
        }

        // 매 프레임: 변신 키 → 몬스터 생성 → 출구 도착 확인 → HUD 갱신.
        // 몬스터 생성 조건: 끝나는 중이 아님, 플레이어 생존, 나올 몬스터가 남음, 살아 있는 수 < 4, 생성 간격이 지남.
        void Update()
        {
            for (int i = 0; i < slotKeys.Length; i++)
                if (slotKeys[i].WasPressedThisFrame()) player.SelectSlot(i);

            if (!ending && !player.Dead && spawned < toSpawn && Enemy.Alive.Count < ZoneRules.MaxAlive && Time.time >= nextSpawn)
            {
                Spawn();
                nextSpawn = Time.time + spawnInterval;
            }

            if (exitOpen && !ending && Vector2.Distance(player.transform.position, ExitPos) < ExitReach && room + 1 < plan.Length)
                EnterRoom(room + 1);

            hud.SetHp(player.Hp / player.MaxHp);
            hud.SetRoom($"{zoneName}  {room + 1}/{plan.Length}  {Type.ToString().ToUpper()}");
            hud.SetStatus(Status());
        }

        // HUD 아래 줄 문구를 만든다: 변신 슬롯(지금 변신한 주인공은 *, 쿨타임 중이면 남은 초)과 스킬 상태.
        // 예: "[1] Red Hood (12s)   Q Basket Throw 2.1s   W Hunter's Axe ready"
        string Status()
        {
            var sb = new StringBuilder();
            var heroes = player.Slots.Heroes;
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                float wait = player.Slots.Remaining(h, Time.time);
                sb.Append($"[{i + 1}] {h.displayName}");
                if (h == player.Character) sb.Append(" *");
                else if (wait > 0) sb.Append($" ({wait:0}s)");
                sb.Append("   ");
            }
            for (int i = 0; i < 2; i++)
            {
                var s = player.Skill(i);
                if (!s) continue;
                float cd = player.SkillCooldown01(i) * s.cooldown;
                sb.Append($"{(i == 0 ? "Q" : "W")} {s.displayName} {(cd > 0 ? $"{cd:0.0}s" : "ready")}   ");
            }
            return sb.ToString();
        }

        // 몬스터 한 마리를 만든다. 체력·공격력은 방 번호로 ZoneRules 공식에서 계산한다.
        void Spawn()
        {
            bool boss = Type == RoomType.Boss;
            // 보스는 위쪽 가운데, 일반 몬스터는 위쪽 절반의 임의 지점
            var pos = boss ? new Vector2(0, Room.yMax - 2f)
                : new Vector2(Random.Range(Room.xMin + 1, Room.xMax - 1), Random.Range(Room.center.y, Room.yMax - 0.5f));
            var enemy = Instantiate(boss ? bossPrefab : enemyPrefab, pos, Quaternion.identity);
            if (boss) enemy.Init(player, ZoneRules.BossHp(room), ZoneRules.BossDamage(room));
            else enemy.Init(player, ZoneRules.MonsterHp(room), ZoneRules.MonsterDamage(room));
            enemy.Killed += OnKilled;
            spawned++;
        }

        // 씬 뷰에 방 영역을 노란 선으로 그린다(편집용, 게임 화면에는 안 보임).
        void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Room.center, Room.size);
        }
    }
}
