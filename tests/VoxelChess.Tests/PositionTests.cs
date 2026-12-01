using VoxelChess.Core;

namespace VoxelChess.Tests;

public class PositionTests
{
    private static long Perft(Position p, int depth)
    {
        if (depth == 0) return 1;
        long n = 0;
        foreach (var m in p.LegalMoves()) n += Perft(p.Apply(m), depth - 1);
        return n;
    }

    [Theory]
    [InlineData("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", 3, 8902)]
    [InlineData("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1", 2, 2039)]
    [InlineData("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1", 3, 2812)]
    public void Perft_MatchesKnownNodeCounts(string fen, int depth, long expected) =>
        Assert.Equal(expected, Perft(Position.FromFen(fen), depth));

    [Fact]
    public void InitialPosition_Has20Moves() =>
        Assert.Equal(20, Position.Initial().LegalMoves().Count);

    [Fact]
    public void FoolsMate_IsCheckmate()
    {
        var g = new Game();
        foreach (var m in new[] { "f2f3", "e7e5", "g2g4", "d8h4" })
            Assert.True(g.TryMove(new Move(Square.Parse(m[..2]), Square.Parse(m[2..]))));
        Assert.Equal(GameStatus.Checkmate, g.Status);
        Assert.False(g.TryMove(new Move(Square.Parse("a2"), Square.Parse("a3"))));
    }

    [Fact]
    public void Stalemate_Detected() =>
        Assert.Equal(GameStatus.Stalemate, Position.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1").Status());

    [Fact]
    public void Castling_MovesRook()
    {
        var p = Position.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        var next = p.Apply(new Move(Square.Parse("e1"), Square.Parse("g1")));
        Assert.Equal(new Piece(PieceColor.White, PieceType.Rook), next[Square.Parse("f1")]);
        Assert.Null(next[Square.Parse("h1")]);
    }

    [Fact]
    public void EnPassant_RemovesCapturedPawn()
    {
        var p = Position.FromFen("4k3/8/8/3pP3/8/8/8/4K3 w - d6 0 1");
        var m = new Move(Square.Parse("e5"), Square.Parse("d6"));
        Assert.True(p.IsLegal(m));
        Assert.Null(p.Apply(m)[Square.Parse("d5")]);
    }

    [Fact]
    public void Promotion_OffersFourChoices()
    {
        var p = Position.FromFen("4k3/P7/8/8/8/8/8/4K3 w - - 0 1");
        Assert.Equal(4, p.LegalMovesFrom(Square.Parse("a7")).Count);
    }

    [Fact]
    public void Undo_RestoresPosition()
    {
        var g = new Game();
        g.TryMove(new Move(Square.Parse("e2"), Square.Parse("e4")));
        Assert.True(g.Undo());
        Assert.Equal(PieceColor.White, g.Position.SideToMove);
        Assert.False(g.Undo());
    }
}
