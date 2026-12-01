using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using VoxelChess.Core;

namespace VoxelChess.Game;

/// <summary>Voxel models of the chess pieces, built from 5x5 layers (bottom to top).</summary>
public static class PieceModels
{
    public const float VoxelSize = 0.16f;

    private static readonly string[] Full = ["#####", "#####", "#####", "#####", "#####"];
    private static readonly string[] Mid = [".....", ".###.", ".###.", ".###.", "....."];
    private static readonly string[] Dot = [".....", ".....", "..#..", ".....", "....."];
    private static readonly string[] Plus = [".....", "..#..", ".###.", "..#..", "....."];
    private static readonly string[] Crenel = ["#.#.#", ".....", "#...#", ".....", "#.#.#"];
    private static readonly string[] Crown = ["#.#.#", ".###.", "#.#.#", ".###.", "#.#.#"];

    // Knight faces towards row 0 (flipped for the other colour).
    private static readonly string[] HeadLow = [".....", "..#..", ".###.", ".###.", "....."];
    private static readonly string[] HeadHigh = ["..#..", ".###.", ".###.", "..#..", "....."];
    private static readonly string[] Ears = [".#.#.", ".###.", "..#..", ".....", "....."];

    private static readonly Dictionary<PieceType, string[][]> Layers = new()
    {
        [PieceType.Pawn] = [Mid, Dot, Dot, Plus, Dot],
        [PieceType.Rook] = [Full, Mid, Mid, Mid, Full, Crenel],
        [PieceType.Knight] = [Full, Mid, Mid, HeadLow, HeadHigh, Ears],
        [PieceType.Bishop] = [Full, Mid, Dot, Dot, Plus, Plus, Dot],
        [PieceType.Queen] = [Full, Mid, Dot, Dot, Dot, Plus, Crown, Dot],
        [PieceType.King] = [Full, Mid, Dot, Dot, Dot, Plus, Mid, Dot, Plus, Dot],
    };

    private static readonly Dictionary<Piece, VertexPositionColor[]> Cache = [];

    public static Color BaseColor(PieceColor color) =>
        color == PieceColor.White ? new Color(236, 226, 200) : new Color(62, 52, 60);

    /// <summary>Returns cached geometry centred on the square origin, standing on y = 0.</summary>
    public static VertexPositionColor[] Mesh(Piece piece)
    {
        if (Cache.TryGetValue(piece, out var cached)) return cached;

        var voxels = new HashSet<(int X, int Y, int Z)>();
        var layers = Layers[piece.Type];
        bool flip = piece.Color == PieceColor.Black;
        for (int y = 0; y < layers.Length; y++)
            for (int z = 0; z < 5; z++)
                for (int x = 0; x < 5; x++)
                {
                    int row = flip ? 4 - z : z;
                    if (layers[y][row][x] == '#') voxels.Add((x, y, z));
                }

        var builder = new MeshBuilder();
        var baseColor = BaseColor(piece.Color);
        var size = new Vector3(VoxelSize);
        foreach (var (x, y, z) in voxels)
        {
            var tint = (x + y + z) % 2 == 0 ? 1f : 0.93f;
            var color = new Color((int)(baseColor.R * tint), (int)(baseColor.G * tint), (int)(baseColor.B * tint));
            var min = new Vector3((x - 2.5f) * VoxelSize, y * VoxelSize, (z - 2.5f) * VoxelSize);
            for (int face = 0; face < 6; face++)
            {
                var n = MeshBuilder.Neighbours[face];
                if (!voxels.Contains((x + n.X, y + n.Y, z + n.Z))) builder.AddFace(face, min, size, color);
            }
        }
        return Cache[piece] = builder.ToArray();
    }
}
