using System.Collections;
using System.Text;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    // 동화 구역 하나를 진행하는 Run 씬의 관리자. 방 진행, 몬스터 생성, 입력 만들기, HUD 갱신, 씬 이동을 맡는다.
    // - 숲 탐색과 오두막 자동 연출 후 기존 전투방으로 이어진다.
    // - 첫 장은 빨간 망토로 고정한다. 다음 장 연결 전에는 승리와 사망 모두 시련의 방으로 돌아간다.
    public class ZoneRun : MonoBehaviour
    {
        // 방 하나의 이동 영역(월드 단위): 왼쪽 아래 (-9, -5)부터 가로 18 × 세로 9.5.
        // 카메라 한 화면(20 × 11.25)보다 조금 작게 잡아 캐릭터가 화면 밖으로 나가지 않는다.
        public static readonly Rect Room = new(-9f, -5f, 18f, 9.5f);
        static readonly Vector2 PlayerStart = new(0, Room.yMin + 1f); // 방에 들어서면 서는 곳: 아래 가운데
        static readonly Vector2 ExitPos = new(0, 3.4f);   // 출구: 위 가운데
        const float ExitReach = 1f;                                   // 출구에서 이 거리 안이면 다음 방으로

        [SerializeField] Player player;
        [SerializeField] RunHud hud;
        [SerializeField] ForestHud forestHud;
        [SerializeField] Enemy enemyPrefab;
        [SerializeField] Enemy bossPrefab;
        [SerializeField] SpriteRenderer exit;
        [Tooltip("이 구역의 주인공. 스토리 방에서 합류한다.")]
        [SerializeField] CharacterData zoneHero;
        [SerializeField] Sprite discovery;
        [SerializeField] float spawnInterval = 0.8f; // 몬스터가 한 마리씩 나오는 간격(초)
        [SerializeField] string hubScene = "TrialHall";

        RoomType[] plan;       // 이번 구역의 방 순서
        int room;              // 지금 방 번호(0부터)
        int spawned, toSpawn;  // 이 방에서 지금까지 나온 몬스터 수 / 나와야 할 전체 수
        float nextSpawn;       // 다음 몬스터가 나올 시각
        bool exitOpen;         // 출구가 열렸는지
        bool ending;           // 구역이 끝나 씬을 넘기는 중인지(중복 처리 방지)
        GameplayInput controls;
        InputAction skip;
        readonly InputAction[] slotKeys = new InputAction[HeroSlots.Max];
        readonly System.Random rng = new();

        RoomType Type => plan[room]; // 지금 방의 종류

        // 위치 p를 방 영역 안으로 자른다. Unit.Move가 모든 이동에 쓴다.
        public static Vector2 ClampToRoom(Vector2 p) =>
            new(Mathf.Clamp(p.x, Room.xMin, Room.xMax), Mathf.Clamp(p.y, Room.yMin, Room.yMax));

        // 시작 준비: 인스펙터 연결을 확인하고(빠졌으면 오류 후 꺼짐), 입력을 만들어 Player에 넘기고, 사망 처리를 연결한다.
        void Awake()
        {
            if (!player || !hud || !hud.IsComplete || !forestHud || !enemyPrefab || !bossPrefab || !exit || !zoneHero || !ground || !woods || !cottage || !gate || !wolf || !hood || !sword || !clearing || !discovery || !wolfAtlas || !footShadow)
            {
                Debug.LogError("[DongHwa] ZoneRun 참조가 비어 있습니다. Run 씬의 ZoneRun 인스펙터에서 연결하세요.", this);
                enabled = false;
                return;
            }

            controls = new GameplayInput();
            skip = controls["Skip"];
            for (int i=0;i<slotKeys.Length;i++) slotKeys[i]=controls[$"Slot{i+1}"];
            player.BindInput(controls,zoneHero);
            player.Died += () => StartCoroutine(EndRun("RUN OVER", 2f, hubScene));
        }

        void OnDestroy()
        {
            hunt?.Dispose();
            ambience?.Dispose();
            if (forestMaterial) Destroy(forestMaterial);
            foreach (var frame in wolfFrames) if (frame) Destroy(frame);
            controls?.Dispose();
        }

        void Start()
        {
            for (int i = 0; i < wolfFrames.Length; i++)
            {
                var rect = new Rect(i % 4 * 80, (3 - i / 4) * 64, 80, 64);
                var frame = Sprite.Create(wolfAtlas, rect, new Vector2(.5f, 3f/64), 32, 0, SpriteMeshType.FullRect);
                frame.name = $"Wolf_{i:00}";
                wolfFrames[i] = frame;
            }
            player.SetShadow(footShadow, .8f);
            ambience = new ForestAmbience(transform);
            // Keep sight cones and alert state local to this run.
            if (ground.sharedMaterial && ground.sharedMaterial.shader.isSupported)
                forestMaterial = new Material(ground.sharedMaterial);
            forestStart = player.transform.position;
            if (!ForestMap.CanStand(forestStart)) forestStart = ForestMap.Start;
            forestZoom = Camera.main ? Camera.main.orthographicSize : 5.625f;
            NewRun();
        }

        [SerializeField] SpriteRenderer ground;
        [SerializeField] Material normalMaterial;
        Material forestMaterial;
        Vector2 forestStart;
        float forestZoom;
        ForestHunt hunt;
        public bool Detected => hunt!=null && hunt.Alert;
        public int Reinforcements => hunt?.Deployed ?? 0;
        public float Suspicion => hunt?.Suspicion ?? 0;
        [SerializeField] Sprite woods, cottage, sword, gate, wolf, hood, clearing;
        [SerializeField] Texture2D wolfAtlas;
        [SerializeField] Sprite footShadow;
        readonly Sprite[] wolfFrames = new Sprite[16];
        ForestAmbience ambience;
        Camera follow;
        SpriteRenderer blade, portal;
        UnityEngine.UI.Image veil;
        bool skipStory;
        public bool InCottage { get; private set; }
        public bool WalkingToGate { get; private set; }

        SpriteRenderer Prop(Sprite art, Vector2 feet, int order)
        {
            var sr = new GameObject(art.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform);
            sr.transform.position = feet;
            sr.sprite = art;
            sr.sortingOrder = order;
            return sr;
        }

        void SetGround(Sprite art)
        {
            ground.sharedMaterial = art == woods && forestMaterial ? forestMaterial : normalMaterial;
            ground.sprite = art;
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = Vector3.one;
            ground.color = Color.white;
            Follow();
        }

        void LateUpdate()
        {
            Follow();
            if (hunt != null && !ending && !player.Dead && player.InForest && !InCottage)
                forestHud.Draw(follow,player.transform.position,Suspicion,Detected);
            if (follow && ambience != null) ambience.Draw(follow.transform.position, !InCottage, player.InForest);
        }

        void Follow()
        {
            if (!follow) return;
            const float aspect = 16f / 9f;
            float window = (float)Screen.width / Mathf.Max(1, Screen.height);
            float w = Mathf.Min(1, aspect / window), h = Mathf.Min(1, window / aspect);
            follow.rect = new Rect((1 - w) / 2, (1 - h) / 2, w, h);
            follow.orthographicSize = player.InForest ? Mathf.Clamp(forestZoom, .1f, 22.5f) : 5.625f;
            var p = player.transform.position;
            if (!player.InForest) p += player.CameraOffset;
            follow.transform.position = CameraPosition(p, ground.sprite.pixelsPerUnit,
                player.InForest ? follow.orthographicSize : 22.5f);
        }

        public static Vector3 CameraPosition(Vector2 p, float pixels, float zoom)
        {
            Vector2 limit = new Vector2(16f/9, 1) * (22.5f - Mathf.Clamp(zoom, .1f, 22.5f));
            return new Vector3(
                Mathf.Clamp(Mathf.Round(p.x * pixels) / pixels, -limit.x, limit.x),
                Mathf.Clamp(Mathf.Round(p.y * pixels) / pixels, -limit.y, limit.y), -10);
        }

        void NewRun()
        {
            ending = false;
            follow = Camera.main;
            player.ResetRun();
            player.HoodSprite = hood;
            player.InForest = true;
            player.transform.position = forestStart;
            player.StoryPose(Vector2.up, false);
            SetGround(woods);
            exit.enabled = false;
            hud.SetRoom("");
            forestHud.Begin();

            Enemy CreateWolf()
            {
                var wolf=Instantiate(enemyPrefab,transform);
                wolf.InForest=true;
                wolf.SetWolf(wolfFrames,false,player);
                wolf.SetShadow(footShadow,1.35f);
                return wolf;
            }
            hunt=new ForestHunt(player,follow,forestMaterial,CreateWolf);
            if (!veil)
            {
                var obj = new GameObject("Transition", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                veil = obj.GetComponent<UnityEngine.UI.Image>();
                veil.rectTransform.SetParent(hud.GetComponentInParent<Canvas>().transform, false);
                veil.rectTransform.anchorMin = Vector2.zero;
                veil.rectTransform.anchorMax = Vector2.one;
                veil.rectTransform.offsetMin = veil.rectTransform.offsetMax = Vector2.zero;
                veil.raycastTarget = false;
                veil.color = Color.clear;
            }
            veil.color = Color.black;
            StartCoroutine(Fade(0,.55f));
        }

        IEnumerator Fade(float to, float duration)
        {
            float from = veil.color.a;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                veil.color = new Color(0,0,0,Mathf.Lerp(from,to,t/duration));
                yield return null;
            }
            veil.color = new Color(0,0,0,to);
        }

        IEnumerator StoryWait(float duration)
        {
            for (float t = 0; !skipStory && t < duration; t += Time.deltaTime) yield return null;
        }

        IEnumerator WalkTo(Vector2 destination)
        {
            while (Vector2.Distance(player.transform.position, destination) > .01f && (!skipStory || WalkingToGate))
            {
                player.StoryPose(destination - (Vector2)player.transform.position, true);
                player.transform.position = Vector2.MoveTowards(player.transform.position, destination, 2.7f * Time.deltaTime);
                yield return null;
            }
            player.transform.position = destination;
            player.StoryPose(Vector2.up, false);
        }

        void ClearEnemies()
        {
            foreach (var e in Enemy.Alive.ToArray())
            {
                e.gameObject.SetActive(false);
                Destroy(e.gameObject);
            }
            Enemy.Alive.Clear();
        }

        IEnumerator CottageSequence()
        {
            InCottage = player.InStory = true;
            forestHud.gameObject.SetActive(false);
            hunt?.Dispose();
            hunt=null;
            skipStory = false;
            player.CancelActions();
            player.ClearRoomEffects();
            player.StopKnockback();
            ClearEnemies();
            hud.SetRoom("");
            hud.Cinematic(true);
            hud.SetStatus("Space / Esc  건너뛰기");
            hud.ShowMessage("",0);
            yield return Fade(1,.25f);
            player.InForest = false;
            player.transform.position = new Vector2(0,-4.7f);
            player.StoryPose(Vector2.up,false);
            SetGround(cottage);
            blade = Prop(sword, new Vector2(4.35f,-1.7f), -500);
            portal = Prop(gate, new Vector2(2.2f,1.1f), -600);
            portal.enabled = false;
            yield return Fade(0,.35f);
            if (!skipStory)
            {
                var reaction = Prop(discovery, (Vector2)player.transform.position + Vector2.up * 2.1f, 1000);
                yield return StoryWait(.85f);
                Destroy(reaction.gameObject);
            }
            Vector2 mark = new(3.65f,-2.15f);
            yield return WalkTo(mark);
            if (!skipStory)
            {
                ground.color = new Color(1,.48f,.42f);
                var memory = Prop(wolf,new Vector2(1,-1.4f),100);
                memory.transform.localScale = Vector3.one * 2;
                memory.flipX = true;
                hud.ShowMessage("늑대 왕이 할머니를 덮쳤다.", 1.7f);
                yield return StoryWait(1.8f);
                if (!skipStory) hud.ShowMessage("끝까지 맞서던 소녀의 검이 떨어졌다.", 2f);
                yield return StoryWait(2.1f);
                Destroy(memory.gameObject);
                ground.color = Color.white;
            }
            if (!skipStory) hud.ShowMessage("..... 그랬구나.",1.45f);
            yield return StoryWait(1.6f);
            if (!skipStory) hud.ShowMessage("... 복수해줄게",1.4f);
            yield return StoryWait(1.5f);
            hud.ShowMessage("",0);
            Destroy(blade.gameObject);
            player.Slots.Join(zoneHero);
            player.SelectSlot(0);
            portal.enabled = true;
            for (float t=0; !skipStory && t<1; t+=Time.deltaTime)
            {
                portal.transform.localScale = new Vector3(1,Mathf.SmoothStep(0,1,t),1);
                yield return null;
            }
            portal.transform.localScale = Vector3.one;
            hud.SetStatus("");
            WalkingToGate = true;
            yield return WalkTo(portal.transform.position);
            yield return Fade(1,.35f);
            Destroy(portal.gameObject);
            SetGround(clearing);
            ground.color = new Color(.65f,.61f,.79f);
            plan = System.Array.FindAll(ZoneRules.Plan(rng), r => r == RoomType.Combat || r == RoomType.Boss);
            exit.enabled = true;
            exit.sprite = gate;
            exit.transform.position = new Vector2(0,3.4f);
            exit.transform.localScale = Vector3.one * .6f;
            EnterRoom(0);
            yield return Fade(0,.35f);
            WalkingToGate = InCottage = player.InStory = false;
            hud.Cinematic(false);
            hud.ShowMessage("늑대 왕을 찾아라",1.4f);
        }

        // index번 방에 들어간다: 남은 몬스터를 지우고, 플레이어를 입구에 세우고, 출구를 닫은 뒤 방 종류별로 준비한다.
        // 2페이즈는 전투방과 마지막 보스방만 사용한다.
        void EnterRoom(int index)
        {
            room = index;
            spawned = toSpawn = 0;
            nextSpawn = Time.time + 0.8f;
            ending = false;
            ClearEnemies();
            player.CancelActions();
            player.ClearRoomEffects();
            player.transform.position = PlayerStart;
            SetExit(false);

            switch (Type)
            {
                case RoomType.Combat: toSpawn = ZoneRules.MonsterCount(room); break;
                case RoomType.Boss: toSpawn = 1; break;
            }
        }

        // 출구를 열거나 닫는다. 열리면 노란색, 닫히면 어두운 갈색.
        void SetExit(bool open)
        {
            exitOpen = open;
            exit.color = open ? Color.white : new Color(.36f, .32f, .42f);
        }

        // 몬스터가 죽을 때마다 불린다. 이 방에 나올 몬스터가 모두 나왔고 살아 있는 몬스터가 없으면 방 클리어.
        // 보스 처치 시 누적 클리어 수를 저장하고 시련의 방으로 돌아간다.
        void OnKilled(Enemy _)
        {
            if (spawned < toSpawn || Enemy.Alive.Count > 0) return;
            if (Type == RoomType.Boss)
            {
                var save = SaveSystem.Load() ?? new SaveData();
                save.zoneClears++;
                SaveSystem.Save(save);
                StartCoroutine(EndRun("ZONE CLEAR!", 3f, hubScene));
            }
            else SetExit(true);
        }

        // 구역을 끝낸다: 가운데 문구를 delay초 보여 준 뒤 nextScene으로 넘어간다.
        // 그 씬이 빌드 목록에 없으면(이 씬만 따로 실행한 테스트) 같은 구역을 처음부터 다시 한다.
        IEnumerator EndRun(string message, float delay, string nextScene)
        {
            forestHud.gameObject.SetActive(false);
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
            hud.SetHp(player.Hp / player.MaxHp);
            if (ending || player.Dead) return;
            if (InCottage)
            {
                if (!WalkingToGate && skip.WasPressedThisFrame()) skipStory = true;
                return;
            }
            if (player.InForest)
            {
                float distance=Vector2.Distance(player.transform.position,ForestMap.Door);
                if(distance<.78f) { StartCoroutine(CottageSequence()); return; }
                hunt.Tick();
                UpdateStatus();
                return;
            }
            for (int i = 0; i < slotKeys.Length; i++)
                if (slotKeys[i].WasPressedThisFrame()) player.SelectSlot(i);

            if (!ending && !player.Dead && spawned < toSpawn && Enemy.Alive.Count < ZoneRules.MaxAlive && Time.time >= nextSpawn)
            {
                Spawn();
                nextSpawn = Time.time + spawnInterval;
            }

            if (exitOpen && !ending && Vector2.Distance(player.transform.position, ExitPos) < ExitReach && room + 1 < plan.Length)
                EnterRoom(room + 1);

            hud.SetRoom($"늑대의 숲    {room + 1} / {plan.Length}    {(exitOpen ? "북쪽 문으로" : Type == RoomType.Boss ? "늑대 왕" : "늑대 처치")}");
            UpdateStatus();
        }

        // HUD 아래 줄 문구를 만든다: 변신 슬롯(지금 변신한 주인공은 *, 쿨타임 중이면 남은 초)과 스킬 상태.

        float nextStatus;
        void UpdateStatus()
        {
            var skill = player.Skill(0);
            float remaining = skill ? player.SkillCooldown01(0) : 0;
            string title = skill ? skill.displayName switch {
                "Hero Slash" => "참격", "Shockwave" => "충격파",
                "Basket Throw" => "바구니 투척", "Hunter's Axe" => "사냥꾼의 도끼",
                _ => skill.displayName
            } : "";
            hud.SetSkill(skill,title,remaining);
            if (Time.time < nextStatus) return;
            nextStatus=Time.time+.1f;
            hud.SetStatus(Status(skill,title,remaining));
        }

        string Status(SkillData skill,string title,float remaining)
        {
            var heroes = player.Slots.Heroes;
            bool textSkill = skill && !skill.hudIcon;
            if (heroes.Count == 0 && !textSkill) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                float wait = player.Slots.Remaining(h, Time.time);
                sb.Append($"[{i + 1}] {(h == zoneHero ? "빨간 망토" : h.displayName)}");
                if (h == player.Character) sb.Append(" *");
                else if (wait > 0) sb.Append($" ({wait:0}s)");
                sb.Append("   ");
            }
            if (textSkill)
            {
                sb.Append($"  <color=#F5CA82>R</color>  {title}");
                if (remaining > 0) sb.Append($"  {remaining*skill.cooldown:0.0}초");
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
            enemy.SetWolf(wolfFrames, boss);
            enemy.SetShadow(footShadow, boss ? 3.2f : 1.35f);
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
