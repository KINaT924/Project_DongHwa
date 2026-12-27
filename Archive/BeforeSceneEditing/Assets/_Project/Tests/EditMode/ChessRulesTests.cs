using System.Linq;
using DongHwa.ChessBoard;
using NUnit.Framework;
using UnityEngine;

// 체스판 규칙(ChessRules)의 EditMode 테스트: 기물 이동 칸 수, 뽑기 확률 구간, 판 배치 구성, 칸 닫기.
// 실행: Window > General > Test Runner > EditMode > Run All.
public class ChessRulesTests
{
    [TestCase(Piece.Queen, 16)]
    [TestCase(Piece.Rook, 8)]
    [TestCase(Piece.Bishop, 8)]
    [TestCase(Piece.Knight, 8)]
    [TestCase(Piece.Pawn, 1)]
    public void MovesFromCenter(Piece piece, int expected) =>
        Assert.AreEqual(expected, ChessRules.Moves(piece, ChessRules.Start).Count);

    [Test]
    public void KnightInCorner_HasTwoMoves() =>
        Assert.AreEqual(2, ChessRules.Moves(Piece.Knight, new Vector2Int(0, 0)).Count);

    [Test]
    public void PawnOnTopRow_CannotMove() =>
        Assert.IsEmpty(ChessRules.Moves(Piece.Pawn, new Vector2Int(2, 4)));

    [Test]
    public void MovesStayOnBoard()
    {
        foreach (Piece piece in System.Enum.GetValues(typeof(Piece)))
            for (int x = 0; x < ChessRules.Size; x++)
            for (int y = 0; y < ChessRules.Size; y++)
                Assert.IsTrue(ChessRules.Moves(piece, new Vector2Int(x, y)).All(ChessRules.Inside));
    }

    [TestCase(0.00f, Piece.Pawn)]
    [TestCase(0.39f, Piece.Pawn)]
    [TestCase(0.41f, Piece.Knight)]   // 경계값은 부동소수 오차를 피해 조금 안쪽으로
    [TestCase(0.64f, Piece.Knight)]
    [TestCase(0.66f, Piece.Bishop)]
    [TestCase(0.81f, Piece.Rook)]
    [TestCase(0.96f, Piece.Queen)]
    [TestCase(0.9999f, Piece.Queen)]
    public void Draw_FollowsWeights(float r, Piece expected) =>
        Assert.AreEqual(expected, ChessRules.Draw(r));

    [Test]
    public void Weights_SumToOne() =>
        Assert.AreEqual(1f, ChessRules.Weights.Sum(w => w.weight), 1e-5f);

    [Test]
    public void Generate_PlacesStartShopsRestsAndEveryTale()
    {
        var rng = new System.Random(3);
        for (int n = 0; n < 100; n++)
        {
            var board = ChessRules.Generate(rng);
            Assert.AreEqual(25, board.Length);
            Assert.AreEqual(CellKind.Start, board[ChessRules.Index(ChessRules.Start)].kind);
            Assert.AreEqual(1, board.Count(c => c.kind == CellKind.Start));
            Assert.AreEqual(ChessRules.ShopCells, board.Count(c => c.kind == CellKind.Shop));
            Assert.AreEqual(ChessRules.RestCells, board.Count(c => c.kind == CellKind.Rest));
            var counts = board.Where(c => c.kind == CellKind.Tale).GroupBy(c => c.tale).Select(g => g.Count()).OrderBy(c => c).ToArray();
            CollectionAssert.AreEqual(new[] { 3, 3, 3, 3, 4, 4 }, counts);
        }
    }

    [Test]
    public void Seal_ClosesEveryCellOfThatTale_AndReachableSkipsThem()
    {
        var board = ChessRules.Generate(new System.Random(5));
        var target = ChessRules.Reachable(board, Piece.Queen, ChessRules.Start).First(p => board[ChessRules.Index(p)].kind == CellKind.Tale);
        var tale = board[ChessRules.Index(target)].tale;
        ChessRules.Seal(board, target);
        Assert.IsTrue(board.Where(c => c.kind == CellKind.Tale && c.tale == tale).All(c => c.closed));
        Assert.IsFalse(board.Where(c => c.kind != CellKind.Tale || c.tale != tale).Any(c => c.closed));
        Assert.IsFalse(ChessRules.Reachable(board, Piece.Queen, ChessRules.Start).Any(p => board[ChessRules.Index(p)].closed));
    }

    [Test]
    public void Seal_ShopClosesOnlyThatCell()
    {
        var board = ChessRules.Generate(new System.Random(7));
        int shop = System.Array.FindIndex(board, c => c.kind == CellKind.Shop);
        ChessRules.Seal(board, ChessRules.Pos(shop));
        Assert.AreEqual(1, board.Count(c => c.closed));
    }

    [Test]
    public void Reachable_NeverIncludesStart()
    {
        var board = ChessRules.Generate(new System.Random(9));
        Assert.IsFalse(ChessRules.Reachable(board, Piece.Rook, new Vector2Int(2, 0)).Contains(ChessRules.Start));
    }
}
