using System.Linq;
using DongHwa.ChessBoard;
using NUnit.Framework;
using UnityEngine;

public class ChessRulesTests
{
    [TestCase(Piece.Queen, 27)]
    [TestCase(Piece.Rook, 14)]
    [TestCase(Piece.Bishop, 13)]
    [TestCase(Piece.Knight, 8)]
    [TestCase(Piece.Pawn, 1)]
    public void MovesFromCenter(Piece piece, int expected) =>
        Assert.AreEqual(expected, ChessRules.Moves(piece, ChessRules.Start).Count);

    [Test]
    public void KnightInCorner_HasTwoMoves() =>
        Assert.AreEqual(2, ChessRules.Moves(Piece.Knight, new Vector2Int(0, 0)).Count);

    [Test]
    public void PawnOnTopRow_CannotMove() =>
        Assert.IsEmpty(ChessRules.Moves(Piece.Pawn, new Vector2Int(4, 7)));

    [Test]
    public void MovesStayOnBoard()
    {
        foreach (Piece piece in System.Enum.GetValues(typeof(Piece)))
            for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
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
    public void Layout_IsSameForSameDay_AndStartIsEmpty()
    {
        CollectionAssert.AreEqual(ChessRules.Layout(20261206), ChessRules.Layout(20261206));
        Assert.AreEqual(Tile.Empty, ChessRules.Layout(20261206)[ChessRules.Index(ChessRules.Start)]);
    }
}
