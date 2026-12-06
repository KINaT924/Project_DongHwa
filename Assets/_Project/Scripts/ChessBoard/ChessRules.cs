using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.ChessBoard
{
    public enum Piece { Pawn, Knight, Bishop, Rook, Queen }

    // 칸마다 열리는 일일 던전 종류 (보상으로 성장 재화권을 준다)
    public enum Tile { Empty, Gold, CharacterTicket, RelicTicket, CardTicket }

    // 8×8 체스판 규칙. 플레이어 말 하나만 있고, 다른 기물은 없다(막히는 칸 없음).
    // 좌표: col 0~7 왼→오, row 0~7 아래→위. 폰은 위로 한 칸.
    public static class ChessRules
    {
        public const int Size = 8;
        public const int MovesPerDay = 5;
        public static readonly Vector2Int Start = new(3, 3); // 중앙(d4)

        // 폰 40% · 나이트 25% · 비숍 15% · 룩 15% · 퀸 5%
        public static readonly (Piece piece, float weight)[] Weights =
        {
            (Piece.Pawn, 0.40f), (Piece.Knight, 0.25f), (Piece.Bishop, 0.15f), (Piece.Rook, 0.15f), (Piece.Queen, 0.05f),
        };

        // r: 0 이상 1 미만의 난수
        public static Piece Draw(float r)
        {
            foreach (var (piece, weight) in Weights)
            {
                if (r < weight) return piece;
                r -= weight;
            }
            return Piece.Queen; // 부동소수 오차 대비
        }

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

        static void Add(List<Vector2Int> result, Vector2Int p)
        {
            if (Inside(p)) result.Add(p);
        }

        public static bool Inside(Vector2Int p) => p.x >= 0 && p.x < Size && p.y >= 0 && p.y < Size;
        public static int Index(Vector2Int p) => p.y * Size + p.x;

        // 날짜(yyyyMMdd)로 정해지는 하루 배치. 같은 날에는 다시 열어도 같다. 시작 칸은 비워 둔다.
        // shortcut: 칸 비율(골드 40%, 나머지 각 20%)은 임시값.
        public static Tile[] Layout(int daySeed)
        {
            var rng = new System.Random(daySeed);
            var tiles = new Tile[Size * Size];
            for (int i = 0; i < tiles.Length; i++)
            {
                double r = rng.NextDouble();
                tiles[i] = r < 0.4 ? Tile.Gold : r < 0.6 ? Tile.CharacterTicket : r < 0.8 ? Tile.RelicTicket : Tile.CardTicket;
            }
            tiles[Index(Start)] = Tile.Empty;
            return tiles;
        }
    }
}
