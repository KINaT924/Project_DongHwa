using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.MainField
{
    // 메인 필드 진행: 스테이지마다 정해진 수의 몬스터가 리젠되고, 모두 처치하면 다음 스테이지로 넘어간다.
    // 플레이어가 쓰러지면 같은 스테이지를 처음부터 다시 한다. (보스전과 실패 처리는 다음 단계)
    public class MainFieldGame : MonoBehaviour
    {
        // 벨트스크롤 이동 영역: x는 좌우, y는 깊이(위로 갈수록 화면 안쪽).
        public static readonly Rect Field = new(-15f, -4.5f, 30f, 3f);
        public static Sprite Square { get; private set; }

        const float CameraHalfWidth = 10f; // 640px / 32PPU / 2

        public int StageIndex { get; private set; }

        Player player;
        FieldHud hud;
        Camera cam;
        InputAction move, attack, dodge;
        int spawned, killed;
        float nextSpawn;
        bool transitioning;

        public static Vector2 ClampToField(Vector2 p) =>
            new(Mathf.Clamp(p.x, Field.xMin, Field.xMax), Mathf.Clamp(p.y, Field.yMin, Field.yMax));

        void Awake()
        {
            Square = MakeSprite(32, false);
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

            BuildBackdrop();
            player = new GameObject("Player").AddComponent<Player>();
            player.Init(move, attack, dodge);
            player.Died += () => StartCoroutine(Transition(StageIndex, 1.5f));
            hud = FieldHud.Create(MakeSprite(128, true));

            StartStage(0);
        }

        void OnDestroy()
        {
            move.Dispose(); attack.Dispose(); dodge.Dispose();
        }

        void StartStage(int index)
        {
            StageIndex = index;
            spawned = killed = 0;
            nextSpawn = Time.time + 0.5f;
            foreach (var e in Enemy.Alive.ToArray()) Destroy(e.gameObject);
            Enemy.Alive.Clear();
            player.transform.position = new Vector2(Field.xMin + 3, Field.center.y);
            player.Revive();
            transitioning = false;
        }

        void Update()
        {
            int total = StageRules.MonsterCount(StageIndex);
            if (!transitioning && !player.Dead && spawned < total
                && Enemy.Alive.Count < StageRules.MaxAlive && Time.time >= nextSpawn)
            {
                Spawn();
                nextSpawn = Time.time + 0.8f;
            }

            hud.SetHp(player.Hp / player.MaxHp);
            hud.SetStage($"{StageRules.Label(StageIndex)}   {killed}/{total}");
        }

        void LateUpdate()
        {
            var p = cam.transform.position;
            float x = Mathf.Clamp(player.transform.position.x, Field.xMin + CameraHalfWidth, Field.xMax - CameraHalfWidth);
            cam.transform.position = new Vector3(Mathf.Lerp(p.x, x, 8f * Time.deltaTime), p.y, p.z);
        }

        void Spawn()
        {
            // 화면 바로 바깥 좌우 중 한쪽에서 등장
            float side = Random.value < 0.5f ? -1 : 1;
            var pos = ClampToField(new Vector2(cam.transform.position.x + side * (CameraHalfWidth + 1),
                                               Random.Range(Field.yMin, Field.yMax)));
            var enemy = new GameObject("Enemy").AddComponent<Enemy>();
            enemy.transform.position = pos;
            enemy.Init(player, StageRules.MonsterHp(StageIndex), StageRules.MonsterDamage(StageIndex));
            enemy.Killed += OnKilled;
            spawned++;
        }

        void OnKilled(Enemy _)
        {
            killed++;
            if (killed >= StageRules.MonsterCount(StageIndex)) StartCoroutine(Transition(StageIndex + 1, 1f));
        }

        IEnumerator Transition(int nextIndex, float delay)
        {
            if (transitioning) yield break;
            transitioning = true;
            yield return new WaitForSeconds(delay);
            StartStage(nextIndex);
        }

        void BuildBackdrop()
        {
            // shortcut: 단색 바닥, 동화별 배경 아트가 나오면 교체.
            var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
            ground.sprite = Square;
            ground.color = new Color(0.35f, 0.5f, 0.3f);
            ground.transform.position = new Vector2(Field.center.x, Field.yMin - 1f);
            ground.transform.localScale = new Vector3(Field.width + 2 * CameraHalfWidth, Field.height + 2.5f, 1);
            ground.sortingOrder = -10000;
        }

        // pivot을 발밑(아래 가운데)에 둔 단색 사각형 또는 원 스프라이트.
        static Sprite MakeSprite(int size, bool circle)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inside = !circle || new Vector2(x + 0.5f - r, y + 0.5f - r).sqrMagnitude <= r * r;
                pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), circle ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f), size);
        }
    }
}
