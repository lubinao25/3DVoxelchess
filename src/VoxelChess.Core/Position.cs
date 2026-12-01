namespace VoxelChess.Core;

/// <summary>Immutable-by-convention chess position with full rules (castling, en passant, promotion).</summary>
public sealed class Position
{
    private readonly Piece?[] _squares = new Piece?[64];

    public PieceColor SideToMove { get; private set; } = PieceColor.White;
    public bool WhiteCanCastleKingside { get; private set; } = true;
    public bool WhiteCanCastleQueenside { get; private set; } = true;
    public bool BlackCanCastleKingside { get; private set; } = true;
    public bool BlackCanCastleQueenside { get; private set; } = true;
    public Square? EnPassantTarget { get; private set; }
    public int HalfmoveClock { get; private set; }
    public int FullmoveNumber { get; private set; } = 1;

    public Piece? this[Square s]
    {
        get => _squares[s.Rank * 8 + s.File];
        private set => _squares[s.Rank * 8 + s.File] = value;
    }

    public static Position Initial()
    {
        var p = new Position();
        PieceType[] back = [PieceType.Rook, PieceType.Knight, PieceType.Bishop, PieceType.Queen,
                            PieceType.King, PieceType.Bishop, PieceType.Knight, PieceType.Rook];
        for (int f = 0; f < 8; f++)
        {
            p[new Square(f, 0)] = new Piece(PieceColor.White, back[f]);
            p[new Square(f, 1)] = new Piece(PieceColor.White, PieceType.Pawn);
            p[new Square(f, 6)] = new Piece(PieceColor.Black, PieceType.Pawn);
            p[new Square(f, 7)] = new Piece(PieceColor.Black, back[f]);
        }
        return p;
    }

    /// <summary>Parses a FEN string.</summary>
    public static Position FromFen(string fen)
    {
        var parts = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var p = new Position();
        var ranks = parts[0].Split('/');
        for (int i = 0; i < 8; i++)
        {
            int rank = 7 - i, file = 0;
            foreach (char c in ranks[i])
            {
                if (char.IsDigit(c)) { file += c - '0'; continue; }
                var color = char.IsUpper(c) ? PieceColor.White : PieceColor.Black;
                PieceType type = char.ToLower(c) switch
                {
                    'p' => PieceType.Pawn, 'n' => PieceType.Knight, 'b' => PieceType.Bishop,
                    'r' => PieceType.Rook, 'q' => PieceType.Queen, 'k' => PieceType.King,
                    _ => throw new FormatException($"Bad FEN piece '{c}'"),
                };
                p[new Square(file++, rank)] = new Piece(color, type);
            }
        }
        p.SideToMove = parts.Length > 1 && parts[1] == "b" ? PieceColor.Black : PieceColor.White;
        string castling = parts.Length > 2 ? parts[2] : "-";
        p.WhiteCanCastleKingside = castling.Contains('K');
        p.WhiteCanCastleQueenside = castling.Contains('Q');
        p.BlackCanCastleKingside = castling.Contains('k');
        p.BlackCanCastleQueenside = castling.Contains('q');
        if (parts.Length > 3 && parts[3] != "-") p.EnPassantTarget = Square.Parse(parts[3]);
        if (parts.Length > 4) p.HalfmoveClock = int.Parse(parts[4]);
        if (parts.Length > 5) p.FullmoveNumber = int.Parse(parts[5]);
        return p;
    }

    public Position Clone()
    {
        var c = new Position();
        Array.Copy(_squares, c._squares, 64);
        c.SideToMove = SideToMove;
        c.WhiteCanCastleKingside = WhiteCanCastleKingside;
        c.WhiteCanCastleQueenside = WhiteCanCastleQueenside;
        c.BlackCanCastleKingside = BlackCanCastleKingside;
        c.BlackCanCastleQueenside = BlackCanCastleQueenside;
        c.EnPassantTarget = EnPassantTarget;
        c.HalfmoveClock = HalfmoveClock;
        c.FullmoveNumber = FullmoveNumber;
        return c;
    }

    public IEnumerable<(Square Square, Piece Piece)> Pieces()
    {
        for (int r = 0; r < 8; r++)
            for (int f = 0; f < 8; f++)
            {
                var s = new Square(f, r);
                if (this[s] is { } piece) yield return (s, piece);
            }
    }

    public Square? FindKing(PieceColor color)
    {
        foreach (var (s, p) in Pieces())
            if (p.Type == PieceType.King && p.Color == color) return s;
        return null;
    }

    public bool IsInCheck(PieceColor color) =>
        FindKing(color) is { } king && IsAttacked(king, Opponent(color));

    public static PieceColor Opponent(PieceColor c) => c == PieceColor.White ? PieceColor.Black : PieceColor.White;

    /// <summary>True if <paramref name="target"/> is attacked by any piece of color <paramref name="by"/>.</summary>
    public bool IsAttacked(Square target, PieceColor by)
    {
        int pawnDir = by == PieceColor.White ? 1 : -1;
        foreach (int df in new[] { -1, 1 })
        {
            var s = new Square(target.File + df, target.Rank - pawnDir);
            if (s.IsValid && this[s] is { } p && p.Color == by && p.Type == PieceType.Pawn) return true;
        }
        foreach (var (df, dr) in KnightSteps)
        {
            var s = new Square(target.File + df, target.Rank + dr);
            if (s.IsValid && this[s] is { } p && p.Color == by && p.Type == PieceType.Knight) return true;
        }
        foreach (var (df, dr) in KingSteps)
        {
            var s = new Square(target.File + df, target.Rank + dr);
            if (s.IsValid && this[s] is { } p && p.Color == by && p.Type == PieceType.King) return true;
        }
        foreach (var (df, dr) in KingSteps)
        {
            bool diagonal = df != 0 && dr != 0;
            var s = new Square(target.File + df, target.Rank + dr);
            while (s.IsValid)
            {
                if (this[s] is { } p)
                {
                    if (p.Color == by && (p.Type == PieceType.Queen ||
                        (diagonal ? p.Type == PieceType.Bishop : p.Type == PieceType.Rook))) return true;
                    break;
                }
                s = new Square(s.File + df, s.Rank + dr);
            }
        }
        return false;
    }

    private static readonly (int, int)[] KnightSteps =
        [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];
    private static readonly (int, int)[] KingSteps =
        [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)];

    public List<Move> LegalMoves()
    {
        var result = new List<Move>();
        foreach (var m in PseudoLegalMoves())
        {
            var next = Apply(m);
            if (!next.IsInCheck(SideToMove)) result.Add(m);
        }
        return result;
    }

    public List<Move> LegalMovesFrom(Square from) => LegalMoves().Where(m => m.From == from).ToList();

    private IEnumerable<Move> PseudoLegalMoves()
    {
        foreach (var (from, piece) in Pieces())
        {
            if (piece.Color != SideToMove) continue;
            switch (piece.Type)
            {
                case PieceType.Pawn:
                    foreach (var m in PawnMoves(from)) yield return m;
                    break;
                case PieceType.Knight:
                    foreach (var m in StepMoves(from, KnightSteps)) yield return m;
                    break;
                case PieceType.King:
                    foreach (var m in StepMoves(from, KingSteps)) yield return m;
                    foreach (var m in CastlingMoves(from)) yield return m;
                    break;
                case PieceType.Bishop:
                    foreach (var m in SlideMoves(from, diagonal: true, straight: false)) yield return m;
                    break;
                case PieceType.Rook:
                    foreach (var m in SlideMoves(from, diagonal: false, straight: true)) yield return m;
                    break;
                case PieceType.Queen:
                    foreach (var m in SlideMoves(from, diagonal: true, straight: true)) yield return m;
                    break;
            }
        }
    }

    private IEnumerable<Move> StepMoves(Square from, (int, int)[] steps)
    {
        foreach (var (df, dr) in steps)
        {
            var to = new Square(from.File + df, from.Rank + dr);
            if (to.IsValid && (this[to] is not { } t || t.Color != SideToMove)) yield return new Move(from, to);
        }
    }

    private IEnumerable<Move> SlideMoves(Square from, bool diagonal, bool straight)
    {
        foreach (var (df, dr) in KingSteps)
        {
            bool isDiag = df != 0 && dr != 0;
            if (isDiag ? !diagonal : !straight) continue;
            var to = new Square(from.File + df, from.Rank + dr);
            while (to.IsValid)
            {
                if (this[to] is { } t)
                {
                    if (t.Color != SideToMove) yield return new Move(from, to);
                    break;
                }
                yield return new Move(from, to);
                to = new Square(to.File + df, to.Rank + dr);
            }
        }
    }

    private IEnumerable<Move> PawnMoves(Square from)
    {
        int dir = SideToMove == PieceColor.White ? 1 : -1;
        int startRank = SideToMove == PieceColor.White ? 1 : 6;
        int promoRank = SideToMove == PieceColor.White ? 7 : 0;

        IEnumerable<Move> Expand(Square to)
        {
            if (to.Rank == promoRank)
            {
                foreach (var t in new[] { PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight })
                    yield return new Move(from, to, t);
            }
            else yield return new Move(from, to);
        }

        var one = new Square(from.File, from.Rank + dir);
        if (one.IsValid && this[one] is null)
        {
            foreach (var m in Expand(one)) yield return m;
            var two = new Square(from.File, from.Rank + 2 * dir);
            if (from.Rank == startRank && this[two] is null) yield return new Move(from, two);
        }
        foreach (int df in new[] { -1, 1 })
        {
            var to = new Square(from.File + df, from.Rank + dir);
            if (!to.IsValid) continue;
            if ((this[to] is { } t && t.Color != SideToMove) || to == EnPassantTarget)
                foreach (var m in Expand(to)) yield return m;
        }
    }

    private IEnumerable<Move> CastlingMoves(Square from)
    {
        int rank = SideToMove == PieceColor.White ? 0 : 7;
        if (from != new Square(4, rank)) yield break;
        var enemy = Opponent(SideToMove);
        if (IsAttacked(from, enemy)) yield break;

        bool kingside = SideToMove == PieceColor.White ? WhiteCanCastleKingside : BlackCanCastleKingside;
        bool queenside = SideToMove == PieceColor.White ? WhiteCanCastleQueenside : BlackCanCastleQueenside;
        var rook = new Piece(SideToMove, PieceType.Rook);

        if (kingside && this[new Square(7, rank)] == rook &&
            this[new Square(5, rank)] is null && this[new Square(6, rank)] is null &&
            !IsAttacked(new Square(5, rank), enemy) && !IsAttacked(new Square(6, rank), enemy))
            yield return new Move(from, new Square(6, rank));

        if (queenside && this[new Square(0, rank)] == rook &&
            this[new Square(1, rank)] is null && this[new Square(2, rank)] is null && this[new Square(3, rank)] is null &&
            !IsAttacked(new Square(3, rank), enemy) && !IsAttacked(new Square(2, rank), enemy))
            yield return new Move(from, new Square(2, rank));
    }

    public bool IsLegal(Move move) => LegalMoves().Contains(move);

    /// <summary>Applies a move without legality checking and returns the new position.</summary>
    public Position Apply(Move move)
    {
        var next = Clone();
        var piece = this[move.From]!.Value;
        bool capture = this[move.To] is not null;

        if (piece.Type == PieceType.Pawn && move.To == EnPassantTarget && !capture)
        {
            next[new Square(move.To.File, move.From.Rank)] = null;
            capture = true;
        }

        next[move.From] = null;
        next[move.To] = move.Promotion is { } promo ? new Piece(piece.Color, promo) : piece;

        if (piece.Type == PieceType.King && Math.Abs(move.To.File - move.From.File) == 2)
        {
            bool king = move.To.File == 6;
            var rookFrom = new Square(king ? 7 : 0, move.From.Rank);
            var rookTo = new Square(king ? 5 : 3, move.From.Rank);
            next[rookTo] = next[rookFrom];
            next[rookFrom] = null;
        }

        next.EnPassantTarget = piece.Type == PieceType.Pawn && Math.Abs(move.To.Rank - move.From.Rank) == 2
            ? new Square(move.From.File, (move.From.Rank + move.To.Rank) / 2)
            : null;

        if (piece.Type == PieceType.King)
        {
            if (piece.Color == PieceColor.White) { next.WhiteCanCastleKingside = next.WhiteCanCastleQueenside = false; }
            else { next.BlackCanCastleKingside = next.BlackCanCastleQueenside = false; }
        }
        foreach (var sq in new[] { move.From, move.To })
        {
            if (sq == new Square(0, 0)) next.WhiteCanCastleQueenside = false;
            if (sq == new Square(7, 0)) next.WhiteCanCastleKingside = false;
            if (sq == new Square(0, 7)) next.BlackCanCastleQueenside = false;
            if (sq == new Square(7, 7)) next.BlackCanCastleKingside = false;
        }

        next.HalfmoveClock = piece.Type == PieceType.Pawn || capture ? 0 : HalfmoveClock + 1;
        if (SideToMove == PieceColor.Black) next.FullmoveNumber++;
        next.SideToMove = Opponent(SideToMove);
        return next;
    }

    public GameStatus Status()
    {
        bool inCheck = IsInCheck(SideToMove);
        bool hasMoves = LegalMoves().Count > 0;
        if (!hasMoves) return inCheck ? GameStatus.Checkmate : GameStatus.Stalemate;
        if (InsufficientMaterial()) return GameStatus.DrawInsufficientMaterial;
        if (HalfmoveClock >= 100) return GameStatus.DrawFiftyMoves;
        return inCheck ? GameStatus.Check : GameStatus.InProgress;
    }

    private bool InsufficientMaterial()
    {
        var minors = 0;
        foreach (var (_, p) in Pieces())
        {
            switch (p.Type)
            {
                case PieceType.King: break;
                case PieceType.Knight or PieceType.Bishop: minors++; break;
                default: return false;
            }
        }
        return minors <= 1;
    }
}
