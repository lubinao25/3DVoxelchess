namespace VoxelChess.Core;

/// <summary>Game session: current position, move history and undo.</summary>
public sealed class Game
{
    private readonly List<Position> _history = [Position.Initial()];
    private readonly List<Move> _moves = [];

    public Position Position => _history[^1];
    public IReadOnlyList<Move> Moves => _moves;
    public GameStatus Status => Position.Status();
    public bool IsOver => Status is not (GameStatus.InProgress or GameStatus.Check);

    /// <summary>Plays the move if legal; returns false otherwise.</summary>
    public bool TryMove(Move move)
    {
        if (IsOver || !Position.IsLegal(move)) return false;
        _history.Add(Position.Apply(move));
        _moves.Add(move);
        return true;
    }

    public bool Undo()
    {
        if (_moves.Count == 0) return false;
        _history.RemoveAt(_history.Count - 1);
        _moves.RemoveAt(_moves.Count - 1);
        return true;
    }

    public void Reset()
    {
        _history.RemoveRange(1, _history.Count - 1);
        _moves.Clear();
    }
}
