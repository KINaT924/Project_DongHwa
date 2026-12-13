using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongHwa.ChessBoard
{
    // 체스판 씬(ChessBoard)의 연출과 진행: 다음에 들어갈 동화를 고른다.
    // 규칙 계산은 ChessRules, 씬을 넘어 이어지는 판 상태는 RunState가 맡고, 이 스크립트는 화면에 보여 주고 입력을 받는다.
    // 칸·말·손·커서 같은 움직이는 그림은 실행 중에 코드로 만들고(MakeSprite), 배경·패널·글자는 씬에 미리 놓여 있다.
    // 연출 순서(기획서 "체스판 연출"):
    //  1 판 공개 → 2 손이 퀸을 시작 칸에 놓음(첫 이동) / 8 손 위 기물 뽑기(두 번째부터) → 9 갈 곳 없으면 기물이 부서지고 다시 뽑기
    //  → 3 갈 수 없는 칸은 어두워지고 갈 수 있는 칸은 솟아오름 → 4 커서와 칸 정보 → 5 손이 말을 옮김
    //  → 동화 칸이면 6 동화책 전환 후 구역 입장 / 상점·휴식이면 효과 뒤 다시 뽑기. 7 구역을 마치고 오면 그 동화의 칸이 봉인된다.
    // 좌표는 640×360 그림의 픽셀(위에서부터)로 적고 PixelToWorld로 바꾼다. 카메라는 (0, 0) 고정.
    public class ChessBoardScene : MonoBehaviour
    {
        // 판 배치(그림 픽셀): 첫 칸(왼쪽 위 칸)의 왼쪽 위 = (200, 118), 칸 그림 48×46, 줄 간격 38.
        // 칸 그림 높이(46)보다 줄 간격(38)이 작아서 아래 줄이 위 줄의 옆면 8px를 덮는다(입체감).
        const float BoardLeft = 200, BoardTop = 118, CellW = 48, RowStep = 38, TileH = 46;
        const float RaisePx = 8;                              // 갈 수 있는 칸이 솟아오르는 높이(px)
        static readonly Vector2 DrawWindowPx = new(112, 216); // 왼쪽 뽑기 패널 창 가운데
        static readonly Vector2 HandParkPx = new(320, -80);   // 손이 쉬는 곳: 화면 위 바깥

        [Header("Board")]
        [SerializeField] Sprite tileSealed;     // 닫힌 칸
        [SerializeField] Sprite[] sealFrames;   // 칸이 봉인되는 애니메이션
        [Tooltip("동화 순서(Tale)대로 6개: 문양이 그려진 동화 칸")]
        [SerializeField] Sprite[] taleTiles;
        [SerializeField] Sprite shopTile, restTile, startTile;

        [Header("Pieces")]
        [Tooltip("Piece 순서(폰, 나이트, 비숍, 룩, 퀸)")]
        [SerializeField] Sprite[] pieces;      // 판 위의 말 그림
        [SerializeField] Sprite[] pieceIcons;  // 뽑기 패널의 기물 아이콘
        [SerializeField] Sprite[] pieceBreak;  // 갈 곳 없는 기물이 부서지는 애니메이션
        [SerializeField] Sprite shadow;        // 말 발밑 그림자

        [Header("Hand / FX")]
        [Tooltip("손이 쥐는 동작(펼침 → 쥠)")]
        [SerializeField] Sprite[] handGrip;
        // 커서 반짝임 / 착지 먼지 / 칸 솟음 빛 / 퀸 뽑힘 빛 / 동화책 전환(화면 전체)
        [SerializeField] Sprite[] cursorFrames, landFrames, riseFrames, queenFlash, taleEnter;
        [SerializeField] Sprite pathDot;       // 말이 지나간 길 점, 정보 패널 반짝이로도 쓴다

        [Header("Panels")]
        [SerializeField] SpriteRenderer infoPanel; // 오른쪽 정보 패널(씬에 놓인 그림은 상점·휴식용 기본 패널)
        [Tooltip("동화 순서(Tale)대로 6개: 커서가 동화 칸 위에 있을 때 정보 패널 자리에 보이는 동화책 표지")]
        [SerializeField] Sprite[] bindings;
        [SerializeField] Sprite progressEmpty, progressDone, progressFinal; // 위쪽 진행 표시: 남은 구역 / 마친 구역 / 최종 시련
        [SerializeField] Text infoTitle, infoBody, message; // 정보 제목 / 정보 본문 / 아래 가운데 안내
        [SerializeField] Image fade;                        // 화면 전체 페이드

        [Header("Scenes")]
        [SerializeField] string zoneScene = "Run";
        [SerializeField] string hubScene = "TrialHall";

        // 칸 하나의 화면 오브젝트.
        class TileView
        {
            public SpriteRenderer tile, side; // tile = 칸 윗면 그림(솟을 때 움직임), side = 솟았을 때 아래로 드러나는 옆면(제자리)
            public Vector3 home;              // 솟지 않았을 때 칸 위치
            public bool dim;                  // 이번 선택에서 갈 수 없어 어두워진 칸
        }

        readonly TileView[] tiles = new TileView[ChessRules.Size * ChessRules.Size];
        SpriteRenderer piece, pieceShadow, hand, cursor, drawIcon;
        Sprite utilityPanel; // 씬에 놓인 기본 정보 패널 그림(상점·휴식 때 다시 쓴다)
        readonly SpriteRenderer[] motes = new SpriteRenderer[12]; // 동화책 표지 위에 떠다니는 반짝이 12개
        readonly SpriteRenderer[] progress = new SpriteRenderer[RunState.ZonesToFinal + 1];
        InputAction navigate, confirm, point, click;
        readonly System.Random rng = new();

        Cell[] Board => RunState.Board;

        // 그림 픽셀 좌표(640×360, 왼쪽 위가 (0, 0), 아래로 갈수록 y 증가) → 월드 좌표(가운데가 (0, 0), 위로 갈수록 y 증가).
        // x = (픽셀 x - 320) / 32, y = (180 - 픽셀 y) / 32. 32 = 1월드 단위당 픽셀(PPU).
        public static Vector3 PixelToWorld(float x, float y) => new((x - 320f) / 32f, (180f - y) / 32f);
        // 칸 (x, y)의 그림 가운데(월드). 판 좌표의 y는 아래가 0이고 그림은 위가 첫 줄이라 줄 번호 = 4 - y.
        // 픽셀 x = 200 + 48 × x + 24, 픽셀 y = 118 + 38 × (4 - y) + 23.
        static Vector3 CellCenter(Vector2Int p) =>
            PixelToWorld(BoardLeft + CellW * p.x + CellW / 2, BoardTop + RowStep * (ChessRules.Size - 1 - p.y) + TileH / 2);
        // 말이 서는 자리(발밑 기준) = 칸 그림 가운데에서 2px 아래(칸 윗면 가운데).
        static Vector3 PieceSpot(Vector2Int p) => CellCenter(p) + new Vector3(0, -2f / 32f);
        // 칸 그리기 순서 = (5 - y) × 10. 화면 아래 줄(y 작음)일수록 크게 해서 위 줄을 덮는다. 10씩 띄워 사이에 옆면·효과를 끼운다.
        static int RowOrder(int y) => (ChessRules.Size - y) * 10;

        // 입력을 만들고(방향 WASD·화살표/패드 방향키·왼쪽 스틱, 확정 Space·Enter·F/패드 A, 마우스 위치·왼쪽 클릭),
        // 글자에 한글 글꼴을 넣고 비워 둔다.
        void Awake()
        {
            navigate = new InputAction("Navigate", InputActionType.Value);
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            navigate.AddBinding("<Gamepad>/dpad");
            navigate.AddBinding("<Gamepad>/leftStick");
            confirm = new InputAction("Confirm", InputActionType.Button);
            confirm.AddBinding("<Keyboard>/space");
            confirm.AddBinding("<Keyboard>/enter");
            confirm.AddBinding("<Keyboard>/f");
            confirm.AddBinding("<Gamepad>/buttonSouth");
            point = new InputAction("Point", InputActionType.Value, "<Pointer>/position");
            click = new InputAction("Click", InputActionType.Button, "<Mouse>/leftButton");
            navigate.Enable(); confirm.Enable(); point.Enable(); click.Enable();

            var font = KoreanFont.Get(infoTitle.fontSize);
            infoTitle.font = infoBody.font = message.font = font;
            infoTitle.text = infoBody.text = message.text = "";
        }

        // 씬을 떠날 때 코드로 만든 입력을 해제한다.
        void OnDestroy()
        {
            navigate?.Dispose(); confirm?.Dispose(); point?.Dispose(); click?.Dispose();
        }

        // 씬 전체 진행(코루틴). 위의 연출 순서를 반복하다가 동화 칸에 들어가면 Run 씬으로 넘어간다.
        // - 판이 없으면(시련의 방에서 옴) 새 판을 만들고 판 공개 연출, 있으면(구역에서 돌아옴) 바로 보여 준다.
        // - 구역을 3개 마쳤으면 최종 시련 안내 후 판을 끝내고 시련의 방으로.
        // - 구역을 막 마치고 왔으면 그 동화의 칸을 봉인하는 연출.
        IEnumerator Start()
        {
            bool newRun = !RunState.Active;
            if (newRun) RunState.Begin(rng);

            BuildViews();
            UpdateProgress();
            StartCoroutine(Fade(fade.color, 0, 0.6f));

            if (RunState.ZonesCleared >= RunState.ZonesToFinal)
            {
                // shortcut: 최종 시련은 아직 없다, 최종 보스를 만들 때 이 자리에서 최종 시련 씬으로 보낸다.
                yield return Say("세 개의 이야기를 모두 넘어섰다.\n최종 시련은 아직 열리지 않았다.", 3.5f);
                RunState.End();
                yield return Leave(hubScene);
                yield break;
            }

            if (newRun) yield return Reveal();
            else ShowAll();
            if (RunState.JustCleared)
            {
                RunState.JustCleared = false;
                yield return SealTale(RunState.CurrentTale);
            }

            while (true)
            {
                Piece kind;
                List<Vector2Int> reachable;
                if (RunState.MovesMade == 0)
                {
                    kind = Piece.Queen;
                    SetPiece(kind);
                    drawIcon.sprite = pieceIcons[(int)kind];
                    yield return PlaceFirstPiece();
                    reachable = ChessRules.Reachable(Board, kind, RunState.Position);
                }
                else
                {
                    piece.enabled = pieceShadow.enabled = true;
                    while (true)
                    {
                        kind = ChessRules.Draw((float)rng.NextDouble());
                        yield return Roulette(kind);
                        reachable = ChessRules.Reachable(Board, kind, RunState.Position);
                        if (reachable.Count > 0) break;
                        yield return BreakPiece();
                    }
                    SetPiece(kind);
                }

                yield return ShowReachable(reachable);
                var chosen = new Vector2Int(-1, -1);
                yield return Choose(reachable, p => chosen = p);
                yield return HideReachable();
                yield return MovePiece(kind, chosen);

                var cell = Board[ChessRules.Index(chosen)];
                RunState.Position = chosen;
                RunState.MovesMade++;
                ChessRules.Seal(Board, chosen);

                if (cell.kind == CellKind.Tale)
                {
                    RunState.CurrentTale = cell.tale;
                    yield return EnterTale();
                    yield break;
                }

                // 상점·휴식: 구역으로 치지 않고, 효과 뒤 그 칸만 닫고 다시 뽑는다. 휴식 = 체력 비율 + 0.3(최대 1).
                if (cell.kind == CellKind.Rest)
                {
                    RunState.HpRatio = Mathf.Min(1f, RunState.HpRatio + 0.3f);
                    yield return Say("휴식: 체력을 30% 회복했다.", 2f);
                }
                else yield return Say("상점은 아직 준비 중이다.", 2f); // shortcut: 골드·상점 아이템이 생기는 빌드 단계에서 상점 화면으로 교체
                yield return SealCell(chosen);
            }
        }

        // ---- 판 그리기 ----

        // 판의 화면 오브젝트를 모두 만든다: 칸 25개(옆면 + 윗면), 말과 그림자, 손, 커서, 뽑기 아이콘, 반짝이, 진행 표시.
        // 닫힌 칸은 처음부터 봉인 그림. 말은 이미 한 번 이상 움직였을 때만 보인다(첫 이동은 손이 퀸을 들고 온다).
        void BuildViews()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                var p = ChessRules.Pos(i);
                var c = Board[i];
                var v = tiles[i] = new TileView { home = CellCenter(p) };
                int order = RowOrder(p.y);
                v.side = MakeSprite($"Side{p}", Plinth(c), v.home, order - 2);
                v.tile = MakeSprite($"Tile{p}", c.closed ? tileSealed : Plinth(c), v.home, order);
                v.side.enabled = false;
            }
            pieceShadow = MakeSprite("PieceShadow", shadow, PieceSpot(RunState.Position), 300);
            piece = MakeSprite("Piece", pieces[(int)Piece.Queen], PieceSpot(RunState.Position), 301);
            piece.enabled = pieceShadow.enabled = RunState.MovesMade > 0;
            hand = MakeSprite("Hand", handGrip[0], PixelToWorld(HandParkPx.x, HandParkPx.y), 600);
            cursor = MakeSprite("Cursor", cursorFrames[0], Vector3.zero, 0);
            cursor.enabled = false;
            drawIcon = MakeSprite("DrawIcon", null, PixelToWorld(DrawWindowPx.x, DrawWindowPx.y), -790);
            drawIcon.transform.localScale = Vector3.one * 2; // 32px 아이콘을 2배로(정수배라 픽셀이 고르다)
            utilityPanel = infoPanel.sprite;
            infoPanel.enabled = false;
            for (int i = 0; i < motes.Length; i++)
            {
                motes[i] = MakeSprite($"Glimmer{i}", pathDot, infoPanel.transform.position, -790);
                motes[i].enabled = false;
            }
            for (int i = 0; i < progress.Length; i++)
                progress[i] = MakeSprite($"Progress{i}", null, PixelToWorld(284 + 24 * i, 92), -790);
        }

        // 칸 종류에 맞는 칸 그림(동화 칸은 동화별 문양).
        Sprite Plinth(Cell c) => c.kind switch
        {
            CellKind.Tale => taleTiles[(int)c.tale],
            CellKind.Shop => shopTile,
            CellKind.Rest => restTile,
            _ => startTile,
        };

        // 위쪽 진행 표시 4개: 0~2번 = 구역(마친 수만큼 완료 그림), 3번 = 최종 시련.
        void UpdateProgress()
        {
            for (int i = 0; i < progress.Length; i++)
                progress[i].sprite = i == RunState.ZonesToFinal ? progressFinal : i < RunState.ZonesCleared ? progressDone : progressEmpty;
        }

        // 이 오브젝트 아래에 스프라이트 오브젝트를 하나 만든다(월드 위치 pos, 그리기 순서 order).
        SpriteRenderer MakeSprite(string name, Sprite s, Vector3 pos, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.position = pos;
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        // 판 위 말의 그림을 kind 기물로 바꾼다.
        void SetPiece(Piece kind) => piece.sprite = pieces[(int)kind];

        // 1 판 공개: 모든 칸을 검게 꺼 둔 뒤, 아래 줄부터 한 줄씩 0.18초 동안 밝아진다(5줄 = 약 0.9초 + 0.3초 대기).
        IEnumerator Reveal()
        {
            foreach (var v in tiles) SetTint(v, 0);
            for (int y = 0; y < ChessRules.Size; y++)
            {
                for (float t = 0; t < 1; t += Time.deltaTime / 0.18f)
                {
                    for (int x = 0; x < ChessRules.Size; x++) SetTint(tiles[ChessRules.Index(new Vector2Int(x, y))], t);
                    yield return null;
                }
                for (int x = 0; x < ChessRules.Size; x++) SetTint(tiles[ChessRules.Index(new Vector2Int(x, y))], 1);
            }
            yield return new WaitForSeconds(0.3f);
        }

        // 판 공개 연출 없이 모든 칸을 원래 밝기로.
        void ShowAll()
        {
            foreach (var v in tiles) SetTint(v, 1);
        }

        static readonly Color Dim = new(0.48f, 0.48f, 0.55f); // 갈 수 없는 칸의 색(약 절반 밝기, 살짝 푸른빛)

        // 칸 밝기를 정한다. light 0 = 꺼짐(검정), 1 = 원래 밝기. 색 = 검정과 목표색 사이를 light 비율로 섞음.
        // 목표색은 평소 흰색(그림 그대로), 어두워진 칸은 Dim. 옆면은 항상 같은 보랏빛 회색.
        static void SetTint(TileView v, float light)
        {
            var c = Color.Lerp(Color.black, v.dim ? Dim : Color.white, light);
            v.tile.color = c;
            v.side.color = new Color(0.55f, 0.52f, 0.64f);
        }

        // ---- 손 ----

        // 말 발밑이 pieceFeet일 때 손이 있어야 할 위치. 손 그림의 기준점이 손 아래 가운데라서,
        // 말 높이 40px에서 14px 내린 곳(말 머리 부분)에 손가락이 오도록 (40 - 14)px 위에 둔다.
        // HandOver(0)은 손과 말 사이 간격으로 쓴다(말 위치 = 손 위치 - HandOver(0)).
        Vector3 HandOver(Vector3 pieceFeet) => pieceFeet + new Vector3(0, (40 - 14) / 32f);

        // 손을 to까지 seconds초 동안 옮긴다. SmoothStep으로 처음과 끝이 느리고 가운데가 빠르다.
        // carry면 말도 손에 붙어 같이 움직인다.
        IEnumerator MoveHand(Vector3 to, float seconds, bool carry)
        {
            var from = hand.transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime / seconds)
            {
                hand.transform.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));
                if (carry) piece.transform.position = hand.transform.position - (HandOver(Vector3.zero));
                yield return null;
            }
            hand.transform.position = to;
            if (carry) piece.transform.position = to - HandOver(Vector3.zero);
        }

        // 손 쥐기 애니메이션: close면 펼침 → 쥠, 아니면 쥠 → 펼침. 한 장에 0.04초(5장 = 0.2초).
        IEnumerator Grip(bool close)
        {
            for (int i = 0; i < handGrip.Length; i++)
            {
                hand.sprite = handGrip[close ? i : handGrip.Length - 1 - i];
                yield return new WaitForSeconds(0.04f);
            }
        }

        // 손이 쉬는 위치(화면 위 바깥, 월드).
        Vector3 HandPark => PixelToWorld(HandParkPx.x, HandParkPx.y);

        // 2 첫 기물: 쥔 손이 퀸을 들고 화면 위에서 0.6초 동안 내려와 시작 칸에 놓고, 손을 펴고 0.5초 동안 올라간다.
        IEnumerator PlaceFirstPiece()
        {
            var spot = PieceSpot(RunState.Position);
            hand.sprite = handGrip[^1];
            hand.transform.position = HandPark;
            piece.transform.position = HandPark - HandOver(Vector3.zero);
            piece.sortingOrder = 500;
            piece.enabled = true;
            yield return MoveHand(HandOver(spot), 0.6f, true);
            yield return Land(spot);
            yield return Grip(false);
            yield return MoveHand(HandPark, 0.5f, false);
        }

        // 5 이동: 손이 내려와(0.45초) 말을 쥐고 0.3 들어 올린 뒤 목적지 위로 옮겨(이동 시간 = 0.35 + 0.08 × 거리초)
        // 내려놓는다. 나이트는 포물선(높이 = sin(진행도 × π) × 1.2, 가운데에서 가장 높음)으로 뛰어넘고,
        // 나머지는 미끄러지며 진행도 12%마다 지나간 길에 점을 남긴다(착지 후 지움).
        IEnumerator MovePiece(Piece kind, Vector2Int to)
        {
            var from = PieceSpot(RunState.Position);
            var target = PieceSpot(to);
            hand.sprite = handGrip[0];
            yield return MoveHand(HandOver(from), 0.45f, false);
            yield return Grip(true);
            pieceShadow.enabled = false;
            piece.sortingOrder = 500;
            yield return MoveHand(HandOver(from) + new Vector3(0, 0.3f), 0.15f, true);

            var dots = new List<GameObject>();
            float seconds = 0.35f + 0.08f * Vector3.Distance(from, target);
            var start = hand.transform.position;
            var end = HandOver(target) + new Vector3(0, 0.3f);
            float nextDot = 0;
            for (float t = 0; t < 1; t += Time.deltaTime / seconds)
            {
                float s = Mathf.SmoothStep(0, 1, t);
                var pos = Vector3.Lerp(start, end, s);
                if (kind == Piece.Knight) pos.y += Mathf.Sin(s * Mathf.PI) * 1.2f;
                else if (s >= nextDot && pathDot)
                {
                    dots.Add(MakeSprite("PathDot", pathDot, Vector3.Lerp(from, target, s), 290).gameObject);
                    nextDot += 0.12f;
                }
                hand.transform.position = pos;
                piece.transform.position = pos - HandOver(Vector3.zero);
                yield return null;
            }
            yield return MoveHand(HandOver(target), 0.12f, true);
            yield return Land(target);
            yield return Grip(false);
            foreach (var d in dots) Destroy(d);
            yield return MoveHand(HandPark, 0.45f, false);
        }

        // 말을 spot에 내려놓는다: 그림자를 켜고, 착지 먼지를 재생하고, 칸을 1px 0.08초 눌렀다 놓는다.
        IEnumerator Land(Vector3 spot)
        {
            piece.transform.position = spot;
            piece.sortingOrder = 301;
            pieceShadow.transform.position = spot;
            pieceShadow.enabled = true;
            StartCoroutine(PlayOnce(landFrames, spot + new Vector3(0, 2f / 32f), 302, 0.05f));
            // 칸이 살짝 눌린다.
            var v = tiles[ChessRules.Index(SpotToCell(spot))];
            var down = new Vector3(0, -1f / 32f);
            MoveTile(v, v.home + down);
            yield return new WaitForSeconds(0.08f);
            MoveTile(v, v.home);
        }

        // 말 위치(월드)가 어느 칸인지 찾는다(각 칸의 말 자리와 0.1 이내). 못 찾으면 시작 칸.
        static Vector2Int SpotToCell(Vector3 spot)
        {
            for (int i = 0; i < ChessRules.Size * ChessRules.Size; i++)
                if (Vector3.Distance(PieceSpot(ChessRules.Pos(i)), spot) < 0.1f) return ChessRules.Pos(i);
            return ChessRules.Start;
        }

        // 칸 윗면 그림만 pos로 옮긴다(옆면은 제자리에 남아 솟은 높이만큼 드러난다).
        void MoveTile(TileView v, Vector3 pos)
        {
            v.tile.transform.position = pos;
        }

        // ---- 8 뽑기, 9 갈 곳 없음 ----

        // 8 뽑기 룰렛: 아이콘을 차례로 바꾸며 돌린다. 첫 간격 0.04초에서 매번 1.15배씩 느려지다가 0.22초를 넘으면 멈춤
        // (13번, 약 1.4초). 멈추면 결과 기물을 보여 주고, 퀸이면 빛 효과를 낸다.
        IEnumerator Roulette(Piece result)
        {
            float delay = 0.04f;
            int i = rng.Next(pieceIcons.Length);
            while (delay < 0.22f)
            {
                drawIcon.sprite = pieceIcons[i++ % pieceIcons.Length];
                yield return new WaitForSeconds(delay);
                delay *= 1.15f;
            }
            drawIcon.sprite = pieceIcons[(int)result];
            if (result == Piece.Queen) yield return PlayOnce(queenFlash, drawIcon.transform.position, -780, 0.06f);
            else yield return new WaitForSeconds(0.3f);
        }

        // 9 갈 곳 없음: 안내 문구를 띄우고, 뽑기 아이콘 자리에서 부서지는 애니메이션을 두 번 재생한 뒤 문구를 지운다.
        IEnumerator BreakPiece()
        {
            yield return Say("이 기물로는 갈 곳이 없다. 다시 뽑는다.", 1.2f, false);
            drawIcon.sprite = null;
            yield return PlayOnce(pieceBreak, drawIcon.transform.position, -780, 0.07f, 2);
            message.text = "";
        }

        // ---- 3 갈 수 있는 칸, 4 고르기 ----

        // 3 갈 수 있는 칸 보여 주기: 갈 수 있는 칸은 빛 효과와 함께 0.2초 동안 8px 솟아오르고, 나머지 칸은 어두워진다.
        IEnumerator ShowReachable(List<Vector2Int> reachable)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                bool ok = reachable.Contains(ChessRules.Pos(i));
                tiles[i].dim = !ok;
                if (ok) StartCoroutine(PlayOnce(riseFrames, tiles[i].home, tiles[i].tile.sortingOrder + 3, 0.05f));
            }
            for (float t = 0; t <= 1; t += Time.deltaTime / 0.2f)
            {
                for (int i = 0; i < tiles.Length; i++)
                {
                    var v = tiles[i];
                    if (!v.dim) SetRaise(v, t);
                    SetTint(v, 1);
                }
                yield return null;
            }
            foreach (var v in tiles) if (!v.dim) SetRaise(v, 1);
        }

        // 선택이 끝나면: 커서와 정보를 숨기고, 솟은 칸을 0.15초 동안 내리고, 모든 칸을 원래 밝기로.
        IEnumerator HideReachable()
        {
            cursor.enabled = false;
            ShowInfo(null);
            for (float t = 1; t >= 0; t -= Time.deltaTime / 0.15f)
            {
                foreach (var v in tiles) if (!v.dim) SetRaise(v, t);
                yield return null;
            }
            foreach (var v in tiles)
            {
                SetRaise(v, 0);
                v.dim = false;
                SetTint(v, 1);
            }
        }

        // 칸을 솟은 정도 t(0 = 제자리, 1 = 8px 위)만큼 올린다. 솟은 동안에는 옆면을 보인다.
        void SetRaise(TileView v, float t)
        {
            v.side.enabled = t > 0;
            MoveTile(v, v.home + new Vector3(0, RaisePx * t / 32f));
        }

        // 4 칸 고르기: 플레이어가 갈 수 있는 칸 중 하나를 확정할 때까지 기다리고, 고른 칸을 done으로 넘긴다.
        // 처음 커서는 바로 위 칸(갈 수 있으면), 아니면 목록 첫 칸. 커서가 옮겨질 때마다 오른쪽 정보 패널을 바꾼다.
        // 마우스는 움직이거나 클릭했을 때만 커서를 옮겨서, 키보드로 옮긴 커서를 가만히 있는 마우스가 되돌리지 않게 한다.
        IEnumerator Choose(List<Vector2Int> reachable, System.Action<Vector2Int> done)
        {
            var current = reachable.Contains(Vector2Int.up + RunState.Position) ? Vector2Int.up + RunState.Position : reachable[0];
            int displayed = -1;
            var lastPointer = point.ReadValue<Vector2>();
            bool stickHeld = false;
            float frame = 0;
            while (true)
            {
                // 마우스: 칸 위에 올리면 고르고, 누르면 확정
                var pointer = point.ReadValue<Vector2>();
                if ((pointer - lastPointer).sqrMagnitude > 1 || click.WasPressedThisFrame())
                {
                    lastPointer = pointer;
                    var hit = CellAt(Camera.main.ScreenToWorldPoint(pointer));
                    if (hit.HasValue && reachable.Contains(hit.Value))
                    {
                        current = hit.Value;
                        if (click.WasPressedThisFrame()) break;
                    }
                }
                // 키보드·게임패드: 누른 방향에서 가장 가까운 갈 수 있는 칸으로. 누르고 있어도 한 번만 움직인다(stickHeld).
                var dir = navigate.ReadValue<Vector2>();
                if (dir.sqrMagnitude > 0.5f)
                {
                    if (!stickHeld) current = Step(reachable, current, dir);
                    stickHeld = true;
                }
                else stickHeld = false;
                if (confirm.WasPressedThisFrame()) break;

                var v = tiles[ChessRules.Index(current)];
                cursor.enabled = true;
                cursor.transform.position = v.tile.transform.position + Vector3.up * (4f / 32f);
                cursor.sortingOrder = 280;
                frame += Time.deltaTime * 8; // 커서 반짝임: 초당 8장
                cursor.sprite = cursorFrames[(int)frame % cursorFrames.Length];
                int index = ChessRules.Index(current);
                if (displayed != index)
                {
                    displayed = index;
                    ShowInfo(Board[index]);
                }
                if (Board[index].kind == CellKind.Tale) AnimateBinding((int)Board[index].tale);
                yield return null;
            }
            done(current);
        }

        // 키보드·패드로 커서를 옮길 칸: dir 방향 ±60도 안(내적 ≥ 0.5)에 있는 갈 수 있는 칸 중
        // 점수 = 거리 - 방향 일치도(내적)가 가장 작은 칸. 즉 가깝고 방향이 잘 맞는 칸. 없으면 제자리.
        static Vector2Int Step(List<Vector2Int> reachable, Vector2Int from, Vector2 dir)
        {
            var d = dir.normalized;
            Vector2Int best = from;
            float bestScore = float.MaxValue;
            foreach (var p in reachable)
            {
                Vector2 delta = p - from;
                if (delta == Vector2.zero || Vector2.Dot(delta.normalized, d) < 0.5f) continue;
                float score = delta.magnitude - Vector2.Dot(delta.normalized, d);
                if (score < bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        // 마우스 위치(월드)가 가리키는 갈 수 있는 칸. 판정 영역 = 칸 윗면 그림의 지금 위치(솟았으면 솟은 곳) 기준
        // 가로 48px × 세로 38px. 어두워진 칸은 건너뛴다. 아무 칸도 아니면 null.
        Vector2Int? CellAt(Vector3 world)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                var v = tiles[i];
                if (v.dim) continue;
                var center = v.tile.transform.position + Vector3.up * (4f / 32f);
                if (Mathf.Abs(world.x - center.x) <= CellW / 64f && Mathf.Abs(world.y - center.y) <= RowStep / 64f)
                    return ChessRules.Pos(i);
            }
            return null;
        }

        // 오른쪽 정보 패널을 칸 cell에 맞춰 바꾼다. null이면 패널을 숨긴다.
        // 동화 칸 = 그 동화의 책 표지 + 금빛 제목 + 반짝이, 상점·휴식 = 기본 패널 + 제목 + 설명.
        void ShowInfo(Cell? cell)
        {
            infoTitle.text = infoBody.text = "";
            infoPanel.enabled = cell.HasValue;
            foreach (var mote in motes) mote.enabled = false;
            if (cell is not Cell c) return;
            if (c.kind == CellKind.Tale)
            {
                infoPanel.sprite = bindings[(int)c.tale];
                infoTitle.color = new Color32(255, 235, 182, 255);
                infoTitle.text = RunState.KoreanNames[(int)c.tale];
                foreach (var mote in motes) mote.enabled = true;
                return;
            }

            infoPanel.sprite = utilityPanel;
            infoTitle.color = new Color(0.14f, 0.29f, 0.32f);
            bool shop = c.kind == CellKind.Shop;
            infoTitle.text = shop ? "상점" : "휴식";
            infoBody.text = (shop ? "물건을 산다." : "체력을 30% 회복한다.") + "\n구역으로 치지 않고\n기물을 한 번 더 뽑는다.";
        }

        // 동화책 표지 위 반짝이 12개를 움직인다(매 프레임). 반짝이마다:
        // - u = 0~1을 반복하는 진행도(속도 0.20~0.27, 시작 위치를 황금비 0.618씩 엇갈려 동시에 깜빡이지 않게).
        // - 밝기·크기 = sin(u × π): 나타나서 커졌다가 사라진다. 크기 0.25~0.7배, 투명도 = 밝기² × 0.85.
        // - x = 반짝이마다 흩어진 자리(-55~55px) + 좌우 흔들림 5px, y = 20~67px을 따라 위로 떠오른다.
        // - 빨간 망토·헨젤과 그레텔은 아래로 내려오고, 피리 부는 사나이는 물결치며, 빨간 망토는 붉은빛.
        // - 짝수 번 반짝이는 87px 아래로 보내 제목 위아래에만 빛을 띄워 글자를 가리지 않는다.
        // 위치는 1px 단위로 반올림해서 픽셀이 흐려지지 않게 한다.
        void AnimateBinding(int tale)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                float u = Mathf.Repeat(Time.time * (0.20f + 0.035f * (i % 3)) + i * 0.618f, 1);
                float pulse = Mathf.Sin(u * Mathf.PI);
                float x = ((i * 43) % 111) - 55 + 5 * Mathf.Sin(u * 6.28f + i);
                float y = 20 + 47 * u;
                if (tale == 1 || tale == 3) y = 87 - y;
                if (tale == 5) y += Mathf.Sin(x * 0.1f + Time.time * 2) * 5;
                if (i % 2 == 0) y -= 87;
                var mote = motes[i];
                mote.transform.position = infoPanel.transform.position + new Vector3(Mathf.Round(x), Mathf.Round(y)) / 32f;
                mote.transform.localScale = Vector3.one * (0.25f + pulse * 0.45f);
                mote.color = new Color(1, tale == 1 ? 0.48f : 1, 1, pulse * pulse * 0.85f);
            }
        }

        // ---- 6 입장, 7 봉인 ----

        // 6 동화 입장: 화면 전체에 동화책이 펼쳐지는 전환(8장, 장당 0.08초)을 재생하고 구역(Run 씬)으로 간다.
        IEnumerator EnterTale()
        {
            var book = MakeSprite("TaleEnter", null, Vector3.zero, 1000);
            yield return PlayOnce(taleEnter, Vector3.zero, 1000, 0.08f, 1, book);
            SceneManager.LoadScene(zoneScene);
        }

        // 7 동화 봉인: 그 동화의 칸을 모두 동시에 봉인 애니메이션하고 끝날 때까지(장 수 × 0.08 + 0.4초) 기다린다.
        IEnumerator SealTale(Tale tale)
        {
            var cells = new List<Vector2Int>();
            for (int i = 0; i < Board.Length; i++)
                if (Board[i].kind == CellKind.Tale && Board[i].tale == tale) cells.Add(ChessRules.Pos(i));
            foreach (var p in cells) StartCoroutine(SealCell(p, false));
            yield return new WaitForSeconds(0.08f * sealFrames.Length + 0.4f);
        }

        // 칸 하나를 봉인 그림으로 바꾸고 봉인 애니메이션을 재생한다. wait면 끝난 뒤 0.2초 더 기다린다.
        IEnumerator SealCell(Vector2Int p) => SealCell(p, true);

        IEnumerator SealCell(Vector2Int p, bool wait)
        {
            var v = tiles[ChessRules.Index(p)];
            v.tile.sprite = tileSealed;

            var fx = MakeSprite("Seal", null, v.home, v.tile.sortingOrder + 1);
            yield return PlayOnce(sealFrames, v.home, v.tile.sortingOrder + 1, 0.08f, 1, fx);
            if (wait) yield return new WaitForSeconds(0.2f);
        }

        // ---- 공용 ----

        // 프레임을 한 번(또는 loops번) 재생하고 지운다. target을 주면 그 렌더러를 쓴다.
        IEnumerator PlayOnce(Sprite[] frames, Vector3 pos, int order, float frameTime, int loops = 1, SpriteRenderer target = null)
        {
            if (frames == null || frames.Length == 0) yield break;
            var sr = target ? target : MakeSprite("FX", null, pos, order);
            for (int l = 0; l < loops; l++)
                foreach (var f in frames)
                {
                    sr.sprite = f;
                    yield return new WaitForSeconds(frameTime);
                }
            // 동화책 전환은 마지막 장면(화면을 덮은 상태)을 남긴 채 씬을 바꾼다.
            if (frames != taleEnter) Destroy(sr.gameObject);
        }

        // 아래 가운데에 안내 문구를 seconds초 보여 준다. clear가 false면 지우지 않고 남긴다.
        IEnumerator Say(string text, float seconds, bool clear = true)
        {
            message.text = text;
            yield return new WaitForSeconds(seconds);
            if (clear) message.text = "";
        }

        // 0.6초 동안 검게 페이드아웃한 뒤 scene을 연다.
        IEnumerator Leave(string scene)
        {
            yield return Fade(new Color(0, 0, 0, 0), 1, 0.6f);
            SceneManager.LoadScene(scene);
        }

        // 화면 덮개를 color의 지금 투명도에서 to까지 seconds초 동안 직선으로 바꾼다.
        IEnumerator Fade(Color color, float to, float seconds)
        {
            float from = color.a;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                color.a = Mathf.Lerp(from, to, t / seconds);
                fade.color = color;
                yield return null;
            }
            color.a = to;
            fade.color = color;
        }
    }
}
