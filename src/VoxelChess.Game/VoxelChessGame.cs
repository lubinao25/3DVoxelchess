using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using VoxelChess.Core;
using CoreGame = VoxelChess.Core.Game;

namespace VoxelChess.Game;

public sealed class VoxelChessGame : Microsoft.Xna.Framework.Game
{
    private static readonly Color LightSquare = new(226, 196, 146);
    private static readonly Color DarkSquare = new(140, 96, 62);
    private static readonly Color FrameColor = new(84, 54, 36);

    private readonly GraphicsDeviceManager _graphics;
    private readonly CoreGame _game = new();
    private readonly OrbitCamera _camera = new();
    private readonly MeshBuilder _highlights = new();
    private BasicEffect _effect = null!;
    private VertexPositionColor[] _boardMesh = [];

    private Square? _selected;
    private List<Move> _selectedMoves = [];
    private MouseState _prevMouse;
    private KeyboardState _prevKeys;

    public VoxelChessGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1100,
            PreferredBackBufferHeight = 760,
            PreferMultiSampling = true,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void LoadContent()
    {
        _effect = new BasicEffect(GraphicsDevice) { VertexColorEnabled = true, LightingEnabled = false };
        _boardMesh = BuildBoard();
        UpdateTitle();
    }

    // World mapping: file -> x, rank -> -z, so white starts on the side nearest the default camera.
    private static Vector3 SquareCenter(Square s) => new(s.File - 3.5f, 0, 3.5f - s.Rank);

    private static VertexPositionColor[] BuildBoard()
    {
        var b = new MeshBuilder();
        for (int r = 0; r < 8; r++)
            for (int f = 0; f < 8; f++)
            {
                var c = SquareCenter(new Square(f, r));
                var color = (f + r) % 2 == 0 ? DarkSquare : LightSquare;
                b.AddBox(new Vector3(c.X - 0.5f, -0.3f, c.Z - 0.5f), new Vector3(1, 0.3f, 1), color);
            }
        const float t = 0.35f;
        b.AddBox(new Vector3(-4 - t, -0.3f, -4 - t), new Vector3(8 + 2 * t, 0.12f, t), FrameColor);
        b.AddBox(new Vector3(-4 - t, -0.3f, 4), new Vector3(8 + 2 * t, 0.12f, t), FrameColor);
        b.AddBox(new Vector3(-4 - t, -0.3f, -4), new Vector3(t, 0.12f, 8), FrameColor);
        b.AddBox(new Vector3(4, -0.3f, -4), new Vector3(t, 0.12f, 8), FrameColor);
        b.AddBox(new Vector3(-4 - t, -0.5f, -4 - t), new Vector3(8 + 2 * t, 0.2f, 8 + 2 * t), FrameColor);
        return b.ToArray();
    }

    protected override void Update(GameTime gameTime)
    {
        var mouse = Mouse.GetState();
        var keys = Keyboard.GetState();

        if (keys.IsKeyDown(Keys.Escape)) Exit();

        if (IsActive)
        {
            HandleCamera(mouse, keys);
            if (Pressed(keys, Keys.U) && _game.Undo()) ClearSelection();
            if (Pressed(keys, Keys.R)) { _game.Reset(); ClearSelection(); }
            if (mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released)
                HandleClick(mouse, keys);
            UpdateTitle();
        }

        _prevMouse = mouse;
        _prevKeys = keys;
        base.Update(gameTime);
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);

    private void HandleCamera(MouseState mouse, KeyboardState keys)
    {
        if (mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Pressed)
            _camera.Rotate(-(mouse.X - _prevMouse.X) * 0.008f, (mouse.Y - _prevMouse.Y) * 0.008f);
        if (keys.IsKeyDown(Keys.Left)) _camera.Rotate(-0.03f, 0);
        if (keys.IsKeyDown(Keys.Right)) _camera.Rotate(0.03f, 0);
        if (keys.IsKeyDown(Keys.Up)) _camera.Rotate(0, 0.02f);
        if (keys.IsKeyDown(Keys.Down)) _camera.Rotate(0, -0.02f);
        _camera.Zoom(-(mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue) * 0.004f);
    }

    private void HandleClick(MouseState mouse, KeyboardState keys)
    {
        if (_game.IsOver || PickSquare(mouse.Position) is not { } square) return;

        var targetMoves = _selectedMoves.Where(m => m.To == square).ToList();
        if (targetMoves.Count > 0)
        {
            var promotion = PromotionChoice(keys);
            var move = targetMoves.Any(m => m.Promotion == promotion)
                ? targetMoves.First(m => m.Promotion == promotion)
                : targetMoves[0];
            _game.TryMove(move);
            ClearSelection();
            return;
        }

        if (_game.Position[square] is { } p && p.Color == _game.Position.SideToMove)
        {
            _selected = square;
            _selectedMoves = _game.Position.LegalMovesFrom(square);
        }
        else ClearSelection();
    }

    // Hold N / B / R while clicking a promotion square to underpromote; queen by default.
    private static PieceType? PromotionChoice(KeyboardState keys) =>
        keys.IsKeyDown(Keys.N) ? PieceType.Knight :
        keys.IsKeyDown(Keys.B) ? PieceType.Bishop :
        keys.IsKeyDown(Keys.R) ? PieceType.Rook : PieceType.Queen;

    private void ClearSelection()
    {
        _selected = null;
        _selectedMoves = [];
    }

    private Square? PickSquare(Point mouse)
    {
        var vp = GraphicsDevice.Viewport;
        var view = _camera.View;
        var proj = OrbitCamera.Projection(vp.AspectRatio);
        var near = vp.Unproject(new Vector3(mouse.X, mouse.Y, 0), proj, view, Matrix.Identity);
        var far = vp.Unproject(new Vector3(mouse.X, mouse.Y, 1), proj, view, Matrix.Identity);
        var dir = far - near;
        if (MathF.Abs(dir.Y) < 1e-6f) return null;
        float t = -near.Y / dir.Y;
        if (t < 0) return null;
        var hit = near + dir * t;
        int file = (int)MathF.Floor(hit.X + 4);
        int rank = 7 - (int)MathF.Floor(hit.Z + 4);
        var square = new Square(file, rank);
        return square.IsValid ? square : null;
    }

    private void UpdateTitle()
    {
        string side = _game.Position.SideToMove == PieceColor.White ? "White" : "Black";
        string winner = _game.Position.SideToMove == PieceColor.White ? "Black" : "White";
        string state = _game.Status switch
        {
            GameStatus.Check => $"{side} to move - CHECK",
            GameStatus.Checkmate => $"CHECKMATE - {winner} wins (R = new game)",
            GameStatus.Stalemate => "Draw - stalemate (R = new game)",
            GameStatus.DrawFiftyMoves => "Draw - fifty-move rule (R = new game)",
            GameStatus.DrawInsufficientMaterial => "Draw - insufficient material (R = new game)",
            _ => $"{side} to move",
        };
        Window.Title = $"3D Voxel Chess - {state}   [LMB move | RMB/arrows orbit | wheel zoom | U undo | R reset]";
    }

    private void BuildHighlights()
    {
        _highlights.Clear();
        void Tile(Square s, Color c)
        {
            var center = SquareCenter(s);
            _highlights.AddBox(new Vector3(center.X - 0.5f, 0, center.Z - 0.5f), new Vector3(1, 0.03f, 1), c);
        }

        if (_game.Moves.Count > 0)
        {
            var last = _game.Moves[^1];
            Tile(last.From, new Color(200, 190, 90));
            Tile(last.To, new Color(220, 210, 100));
        }
        if (_game.Position.IsInCheck(_game.Position.SideToMove) && _game.Position.FindKing(_game.Position.SideToMove) is { } king)
            Tile(king, new Color(200, 50, 50));
        if (_selected is { } sel) Tile(sel, new Color(70, 130, 220));
        foreach (var m in _selectedMoves.Select(m => m.To).Distinct())
            Tile(m, _game.Position[m] is null ? new Color(90, 190, 90) : new Color(220, 120, 60));
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(34, 40, 56));
        GraphicsDevice.DepthStencilState = DepthStencilState.Default;
        GraphicsDevice.RasterizerState = RasterizerState.CullNone;

        _effect.View = _camera.View;
        _effect.Projection = OrbitCamera.Projection(GraphicsDevice.Viewport.AspectRatio);
        _effect.World = Matrix.Identity;
        _effect.CurrentTechnique.Passes[0].Apply();
        Draw(_boardMesh);

        BuildHighlights();
        if (_highlights.VertexCount > 0) Draw(_highlights.ToArray());

        foreach (var (square, piece) in _game.Position.Pieces())
        {
            _effect.World = Matrix.CreateTranslation(SquareCenter(square) + new Vector3(0, 0.03f, 0));
            _effect.CurrentTechnique.Passes[0].Apply();
            Draw(PieceModels.Mesh(piece));
        }
        base.Draw(gameTime);
    }

    private void Draw(VertexPositionColor[] verts) =>
        GraphicsDevice.DrawUserPrimitives(PrimitiveType.TriangleList, verts, 0, verts.Length / 3);
}
