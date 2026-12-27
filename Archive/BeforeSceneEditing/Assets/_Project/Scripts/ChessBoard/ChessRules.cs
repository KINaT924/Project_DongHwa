using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DongHwa.ChessBoard
{
    // 플레이어 말이 될 수 있는 기물. 순서가 그림 배열(pieces, pieceIcons) 순서와 같다.
    public enum Piece { Pawn, Knight, Bishop, Rook, Queen }

    // 동화 6개. 순서가 아이콘·초상화·보스 그림 배열과 RunState 이름 배열, ZoneRun.taleHeroes 순서와 같다.
    public enum Tale { Alice, RedHood, Jack, HanselGretel, Cinderella, PiedPiper }

    // 칸 종류. Start = 가운데 시작 칸(다시 못 감), Tale = 동화 구역 입구, Shop = 상점, Rest = 휴식(체력 회복).
    public enum CellKind { Start, Tale, Shop, Rest }

    // 체스판 칸 하나의 상태.
    [System.Serializable]
    public struct Cell
    {
        public CellKind kind;
        public Tale tale;    // kind == Tale 일 때만 의미가 있다
        public bool closed; // 다녀온 동화의 칸, 들른 상점·휴식 칸. 다시 갈 수 없다

        // 디버그·로그용 이름: 동화 칸이면 동화 이름, 아니면 칸 종류.
        public override string ToString() => kind == CellKind.Tale ? tale.ToString() : kind.ToString();
    }

    // 5×5 체스판 규칙(순수 계산만, 테스트: ChessRulesTests). 화면 연출은 ChessBoardScene이 한다.
    // 판 위에는 플레이어 말 하나만 있고 다른 기물은 없다(지나가는 길이 막히지 않는다).
    // 좌표: x 0~4 = 왼쪽 → 오른쪽, y 0~4 = 아래 → 위. 판 배열의 번호 = y × 5 + x (왼쪽 아래 0, 오른쪽 위 24).
    // 판 진행: 첫 이동은 퀸 확정 → 이후엔 매번 기물을 뽑아 그 기물이 갈 수 있는 칸 중 하나를 고른다.
    public static class ChessRules
    {
        public const int Size = 5;                            // 판 한 변의 칸 수
        public const int ShopCells = 2, RestCells = 2;        // 판마다 상점·휴식 칸 수
        public static readonly Vector2Int Start = new(2, 2);  // 시작 칸 = 가운데

        // 기물 뽑기 확률: 폰 40% · 나이트 25% · 비숍 15% · 룩 15% · 퀸 5% (합 100%).
        public static readonly (Piece piece, float weight)[] Weights =
        {
            (Piece.Pawn, 0.40f), (Piece.Knight, 0.25f), (Piece.Bishop, 0.15f), (Piece.Rook, 0.15f), (Piece.Queen, 0.05f),
        };

        // 확률표대로 기물 하나를 뽑는다. r = 0 이상 1 미만의 난수.
        // 방식: 확률을 0~1 구간에 차례로 이어 붙이고 r이 떨어진 구간의 기물을 고른다.
        // 폰 [0, 0.40) · 나이트 [0.40, 0.65) · 비숍 [0.65, 0.80) · 룩 [0.80, 0.95) · 퀸 [0.95, 1).
        public static Piece Draw(float r)
        {
            foreach (var (piece, weight) in Weights)
            {
                if (r < weight) return piece;
                r -= weight;
            }
            return Piece.Queen; // 부동소수 오차 대비
        }

        // 판(런)마다 새 배치를 만든다. 결과는 25칸 배열(번호 = y × 5 + x).
        // 가운데는 시작 칸, 상점 2칸·휴식 2칸, 나머지 20칸에 동화 6개를 나눈다.
        // 20 ÷ 6 = 3 나머지 2라서, 무작위로 고른 동화 2개가 4칸, 나머지 4개가 3칸을 받는다(4·4·3·3·3·3).
        // 방법: 시작 칸을 뺀 24칸 목록을 만들어 섞은 뒤, 가운데 자리(번호 12)에 시작 칸을 끼워 넣는다.
        public static Cell[] Generate(System.Random rng)
        {
            var tales = (Tale[])System.Enum.GetValues(typeof(Tale));
            var fill = new List<Cell>();
            for (int i = 0; i < ShopCells; i++) fill.Add(new Cell { kind = CellKind.Shop });
            for (int i = 0; i < RestCells; i++) fill.Add(new Cell { kind = CellKind.Rest });
            int taleCells = Size * Size - 1 - fill.Count;
            var order = tales.OrderBy(_ => rng.Next()).ToArray(); // 어느 동화가 한 칸 더 받을지도 무작위
            for (int i = 0; i < taleCells; i++) fill.Add(new Cell { kind = CellKind.Tale, tale = order[i % order.Length] });
            var shuffled = fill.OrderBy(_ => rng.Next()).ToList();
            shuffled.Insert(Index(Start), new Cell { kind = CellKind.Start });
            return shuffled.ToArray();
        }

        // from에 있는 piece가 실제로 내려앉을 수 있는 칸 목록 = 기물 이동 규칙(Moves)의 칸 중
        // 시작 칸도 아니고 닫힌 칸도 아닌 것. 닫힌 칸은 지나갈 수는 있다(내려앉지만 못함). 비어 있으면 다시 뽑는다.
        public static List<Vector2Int> Reachable(Cell[] board, Piece piece, Vector2Int from) =>
            Moves(piece, from).Where(p => board[Index(p)].kind != CellKind.Start && !board[Index(p)].closed).ToList();

        // at 칸에 내려앉은 뒤 칸을 닫는다. 동화 칸이면 같은 동화의 칸을 판 전체에서 모두 닫고(같은 동화는 한 번만),
        // 상점·휴식 칸이면 그 칸 하나만 닫는다.
        public static void Seal(Cell[] board, Vector2Int at)
        {
            var cell = board[Index(at)];
            for (int i = 0; i < board.Length; i++)
                if (i == Index(at) || (cell.kind == CellKind.Tale && board[i].kind == CellKind.Tale && board[i].tale == cell.tale))
                    board[i].closed = true;
        }

        // 체스 기물 이동 규칙으로 from에서 갈 수 있는 판 안의 모든 칸(막는 기물이 없다고 보고).
        // 폰 = 위로 한 칸(전진만), 나이트 = L자 8곳(2칸 + 옆 1칸, 뛰어넘음), 비숍 = 대각선 4방향 끝까지,
        // 룩 = 상하좌우 4방향 끝까지, 퀸 = 비숍 + 룩 8방향 끝까지. 가운데 기준: 폰 1 · 나이트 8 · 비숍 8 · 룩 8 · 퀸 16칸.
        public static List<Vector2Int> Moves(Piece piece, Vector2Int from)
        {
            var result = new List<Vector2Int>();
            switch (piece)
            {
                case Piece.Pawn:
                    Add(result, from + Vector2Int.up);
                    break;
                case Piece.Knight:
                    foreach (var d in new[] { new Vector2Int(1, 2), new(2, 1), new(2, -1), new(1, -2), new(-1, -2), new(-2, -1), new(-2, 1), new(-1, 2) })
                        Add(result, from + d);
                    break;
                case Piece.Bishop: Slide(result, from, true, false); break;
                case Piece.Rook: Slide(result, from, false, true); break;
                case Piece.Queen: Slide(result, from, true, true); break;
            }
            return result;
        }

        // 미끄러지는 기물(비숍·룩·퀸): 8방향(dx, dy ∈ -1~1) 중 허용된 방향으로 판 끝까지 한 칸씩 더한다.
        // diagonal = 대각선 허용(비숍·퀸), straight = 상하좌우 허용(룩·퀸).
        static void Slide(List<Vector2Int> result, Vector2Int from, bool diagonal, bool straight)
        {
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                bool isDiagonal = dx != 0 && dy != 0;
                if (isDiagonal ? !diagonal : !straight) continue;
                for (var p = from + new Vector2Int(dx, dy); Inside(p); p += new Vector2Int(dx, dy)) result.Add(p);
            }
        }

        // p가 판 안이면 목록에 넣는다(폰·나이트용).
        static void Add(List<Vector2Int> result, Vector2Int p)
        {
            if (Inside(p)) result.Add(p);
        }

        // 판 안의 좌표인지(0~4).
        public static bool Inside(Vector2Int p) => p.x >= 0 && p.x < Size && p.y >= 0 && p.y < Size;
        // 좌표 → 배열 번호 = y × 5 + x.
        public static int Index(Vector2Int p) => p.y * Size + p.x;
        // 배열 번호 → 좌표: x = 번호 % 5, y = 번호 / 5(몫).
        public static Vector2Int Pos(int index) => new(index % Size, index / Size);
    }
}
