using System.Collections;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // 시련의 방(TrialHall 씬): 던전에 처음 들어오거나 판(런)이 끝나면 돌아오는 한 화면짜리 방.
    // - 주인공을 직접 움직인다(8방향 걷기). 석판에 가까이 가면 "[F] 읽기"가 뜨고, 읽으면 던전 설명 패널이 열린다.
    // - 위쪽 계단에 오르면 하얗게 페이드아웃하며 체스판(새 판)으로 간다.
    // 좌표는 방 그림(640×360) 기준: 카메라가 (0, 0)에 고정, 1유닛 = 32px.
    public class TrialHall : MonoBehaviour
    {
        // 걸을 수 있는 바닥(발밑 기준): 왼쪽 아래 (-8.4, -4.7)부터 가로 16.8 × 세로 7.1.
        static readonly Rect Floor = new(-8.4f, -4.7f, 16.8f, 7.1f);
        // 계단: 가운데 |x| ≤ 1.1 폭에서만 바닥 위쪽(y 3까지)으로 더 올라갈 수 있고, y ≥ 2.85에 닿으면 입장한다.
        const float StairsHalfWidth = 1.1f, StairsTop = 3f, EnterY = 2.85f;
        const float ReadDistance = 1.4f; // 석판 아래 가운데에서 이 거리 안이면 읽을 수 있다

        [SerializeField] Camera cam;
        [SerializeField] SpriteRenderer hero;
        [Tooltip("방향별 걷기 8장과 마지막 정지 자세 1장")]
        [SerializeField] Sprite[] walkS, walkE, walkN, walkW;
        [SerializeField] Sprite[] walkNE, walkNW, walkSW, walkSE;
        [SerializeField] float speed = 3.5f;   // 초당 이동 거리
        [SerializeField] float walkFps = 16f;  // 걷기 그림이 넘어가는 속도(장/초, 이동 속도 기준)
        [SerializeField] SpriteRenderer tablet;
        [Tooltip("석판 아래쪽에서 주인공이 지나갈 수 없는 두께(유닛)")]
        [SerializeField] float tabletDepth = 0.55f;

        [Header("UI")]
        [SerializeField] RectTransform prompt; // 석판 위에 뜨는 "[F] 읽기"
        [SerializeField] GameObject panel;     // 석판 내용 패널(어둡게 덮는 배경 포함)
        [SerializeField] Text titleText, bodyText;
        [SerializeField] Button closeButton;
        [SerializeField] Image fade;           // 화면 전체를 덮는 페이드용 이미지

        [Header("Tablet")]
        [SerializeField] string title = "시련의 던전";
        [SerializeField, TextArea(4, 8)] string body =
            "재능을 찾아 이 문을 넘은 모험가여,\n" +
            "이곳의 시련은 들어서는 자마다 모습을 바꾼다.\n" +
            "이야기 속 주인공들을 만나 그 힘을 빌려라.\n" +
            "쓰러져도 그대는 다시 이 방에서 눈을 뜨리니,\n" +
            "계단 너머로 나아가 첫 번째 시련에 맞서라.";
        [SerializeField] string nextScene = "ChessBoard";

        InputAction move, interact, cancel;
        Sprite[][] directions; // 8방향 걷기 그림. 순서는 동쪽(0)부터 반시계 45도씩
        int facing = 2;        // 지금 바라보는 방향(0~7). 처음은 북쪽(계단 쪽)
        float walkTime;        // 이번에 걷기 시작한 뒤 지난 시간(멈추면 0)
        bool leaving;          // 계단에 올라 씬을 넘기는 중

        bool Reading => panel.activeSelf;
        Vector2 Feet => hero.transform.position;
        Vector2 TabletBase => tablet.transform.position; // 석판 스프라이트의 피벗 = 아래 가운데
        float HalfTabletWidth => tablet.sprite.bounds.extents.x * tablet.transform.localScale.x;
        bool NearTablet => Vector2.Distance(Feet, TabletBase) < ReadDistance;

        // 입력을 만들고(이동 방향키/왼쪽 스틱, 읽기 F·Enter/패드 A, 닫기 Esc/패드 B),
        // 모든 Text에 한글 글꼴을 넣고, 석판 문구를 채우고, 패널을 닫아 둔 채 시작한다.
        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddBinding("<Gamepad>/leftStick");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            interact = new InputAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/f");
            interact.AddBinding("<Keyboard>/enter");
            interact.AddBinding("<Gamepad>/buttonSouth");
            cancel = new InputAction("Cancel", InputActionType.Button);
            cancel.AddBinding("<Keyboard>/escape");
            cancel.AddBinding("<Gamepad>/buttonEast");
            move.Enable(); interact.Enable(); cancel.Enable();

            var font = KoreanFont.Get(bodyText.fontSize);
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)) t.font = font;
            titleText.text = title;
            bodyText.text = body;
            closeButton.onClick.AddListener(() => panel.SetActive(false));
            panel.SetActive(false);
            directions = new[] { walkE, walkNE, walkN, walkNW, walkW, walkSW, walkS, walkSE };
            hero.sprite = HeroWalk.Idle(walkN);
        }

        // 씬을 떠날 때 코드로 만든 입력을 해제한다.
        void OnDestroy()
        {
            move?.Dispose(); interact?.Dispose(); cancel?.Dispose();
        }

        // 입구의 하얀 빛에서 이어지도록 하얀 화면에서 0.8초 동안 밝아진다.
        void Start() => StartCoroutine(Fade(1, 0, 0.8f));

        // 매 프레임: 패널이 열려 있으면 닫기 입력만 받는다. 석판 근처에서 읽기를 누르면 패널을 연다.
        // 그 외에는 이동하고, 계단 끝(y ≥ 2.85)에 닿으면 체스판으로 떠난다.
        void Update()
        {
            if (leaving) return;

            if (Reading)
            {
                if (interact.WasPressedThisFrame() || cancel.WasPressedThisFrame()) panel.SetActive(false);
                Animate(Vector2.zero);
                return;
            }
            if (NearTablet && interact.WasPressedThisFrame())
            {
                panel.SetActive(true);
                return;
            }

            // 이번 프레임 이동량 = 입력(길이 최대 1) × 속도 × 프레임 시간.
            var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            var step = input * (speed * Time.deltaTime);
            // x와 y를 따로 검사해서, 한 축이 막혀도 다른 축으로는 움직인다(벽·석판을 따라 미끄러짐).
            var p = Feet;
            if (Walkable(new Vector2(p.x + step.x, p.y))) p.x += step.x;
            if (Walkable(new Vector2(p.x, p.y + step.y))) p.y += step.y;
            var displacement = p - Feet;
            hero.transform.position = p;
            Animate(displacement);

            if (p.y >= EnterY) StartCoroutine(Leave());
        }

        void LateUpdate()
        {
            // 탑다운 깊이: 화면 아래(앞)에 있을수록 위에 그린다. 순서 = -(발밑 y × 100). 석판 앞뒤로 지나갈 수 있다.
            hero.sortingOrder = -Mathf.RoundToInt(Feet.y * 100);
            tablet.sortingOrder = -Mathf.RoundToInt(TabletBase.y * 100);

            // "[F] 읽기"는 석판 꼭대기에서 0.15 위에 띄운다. 오버레이 캔버스라 화면 픽셀 좌표로 바꿔 넣는다.
            bool showPrompt = !Reading && !leaving && NearTablet;
            prompt.gameObject.SetActive(showPrompt);
            if (showPrompt)
                prompt.position = cam.WorldToScreenPoint(TabletBase + Vector2.up * (tablet.sprite.bounds.size.y + 0.15f));
        }

        // 발밑 위치 p에 설 수 있는지: (바닥 안 또는 계단 통로 안) 이고 석판 받침 안이 아님.
        // 석판 받침 = 석판 폭 × (석판 아래 0.1 ~ 위로 tabletDepth) 사각형.
        bool Walkable(Vector2 p)
        {
            bool inFloor = Floor.Contains(p) || (Mathf.Abs(p.x) <= StairsHalfWidth && p.y >= Floor.yMin && p.y <= StairsTop);
            bool inTablet = Mathf.Abs(p.x - TabletBase.x) < HalfTabletWidth && p.y >= TabletBase.y - 0.1f && p.y < TabletBase.y + tabletDepth;
            return inFloor && !inTablet;
        }

        // 걷기 그림을 고른다. 움직였으면 이동 방향을 8방향 번호로 바꾸고(각도 / 45 반올림, 음수는 +8),
        // 걸은 시간을 쌓아 걷기 프레임을 넘긴다. 멈추면 그 방향의 정지 자세.
        // walkTime은 "이동 거리 / 속도"로 쌓아서, 벽에 막혀 덜 움직이면 그림도 그만큼 덜 넘어간다.
        void Animate(Vector2 displacement)
        {
            if (displacement.sqrMagnitude > 0f)
            {
                float angle = Mathf.Atan2(displacement.y, displacement.x) * Mathf.Rad2Deg;
                facing = (Mathf.RoundToInt(angle / 45f) + 8) % 8;
                walkTime += displacement.magnitude / speed;
            }
            else walkTime = 0;
            var frames = directions[facing];
            hero.sprite = walkTime > 0 ? HeroWalk.Step(frames, walkTime * walkFps) : HeroWalk.Idle(frames);
        }

        // 계단에 올랐을 때: 0.8초 동안 하얗게 덮은 뒤 다음 씬(체스판)을 연다.
        IEnumerator Leave()
        {
            leaving = true;
            yield return Fade(0, 1, 0.8f);
            SceneManager.LoadScene(nextScene);
        }

        // 하얀 덮개의 투명도를 from에서 to까지 seconds초 동안 직선으로 바꾼다(1 = 완전히 하얌).
        IEnumerator Fade(float from, float to, float seconds)
        {
            var c = Color.white;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                c.a = Mathf.Lerp(from, to, t / seconds);
                fade.color = c;
                yield return null;
            }
            c.a = to;
            fade.color = c;
        }
    }
}
