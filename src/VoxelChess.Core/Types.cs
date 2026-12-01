namespace VoxelChess.Core;

public enum PieceColor { White, Black }

public enum PieceType { Pawn, Knight, Bishop, Rook, Queen, King }

public readonly record struct Piece(PieceColor Color, PieceType Type);

/// <summary>Board square; File 0..7 = a..h, Rank 0..7 = 1..8.</summary>
public readonly record struct Square(int File, int Rank)
{
    public bool IsValid => File is >= 0 and < 8 && Rank is >= 0 and < 8;
    public override string ToString() => $"{(char)('a' + File)}{Rank + 1}";

    public static Square Parse(string s) => new(s[0] - 'a', s[1] - '1');
}

public readonly record struct Move(Square From, Square To, PieceType? Promotion = null)
{
    public override string ToString() => $"{From}{To}{(Promotion is { } p ? PromotionChar(p) : "")}";

    private static char PromotionChar(PieceType t) => t switch
    {
        PieceType.Knight => 'n',
        PieceType.Bishop => 'b',
        PieceType.Rook => 'r',
        _ => 'q',
    };
}

public enum GameStatus { InProgress, Check, Checkmate, Stalemate, DrawFiftyMoves, DrawInsufficientMaterial }
