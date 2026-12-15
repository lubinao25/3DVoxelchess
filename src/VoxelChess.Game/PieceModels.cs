using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using VoxelChess.Core;

namespace VoxelChess.Game;

/// <summary>Voxel models of the chess pieces, built from 7x7 layers (bottom to top).</summary>
public static class PieceModels
{
    public const int Size = 7;
    public const float VoxelSize = 0.11f;

    private const int C = Size / 2;

    // Round layer with the given radius in voxels (1 = plus, 1.5 = 3x3, 2 = rounded 5x5, 3 = full disc).
    private static string[] Disc(double r) => Layer((x, z) => (x - C) * (x - C) + (z - C) * (z - C) <= r * r);

    private static string[] Box(int half) => Layer((x, z) => Math.Abs(x - C) <= half && Math.Abs(z - C) <= half);

    // Crown points: every other voxel of a ring around the centre.
    private static string[] Spikes() => Layer((x, z) =>
    {
        double d2 = (x - C) * (x - C) + (z - C) * (z - C);
        return d2 == 0 || d2 >= 4 && d2 <= 9 && (x + z) % 2 == 0;
    });

    // Castle battlements: hollow square whose perimeter alternates merlon / gap.
    private static string[] Battlements() => Layer((x, z) =>
        (x == 0 || x == Size - 1 || z == 0 || z == Size - 1) && (x + z) % 2 == 0);

    private static string[] Ring(double outer, double inner) => Layer((x, z) =>
    {
        double d2 = (x - C) * (x - C) + (z - C) * (z - C);
        return d2 <= outer * outer && d2 > inner * inner;
    });

    // Bishop's mitre: a disc with a diagonal slit cut through it.
    private static string[] Mitre(double r) => Layer((x, z) =>
        (x - C) * (x - C) + (z - C) * (z - C) <= r * r && (x - z != 1 || x == C));

    private static string[] Layer(Func<int, int, bool> filled)
    {
        var rows = new string[Size];
        for (int z = 0; z < Size; z++)
            rows[z] = new string(Enumerable.Range(0, Size).Select(x => filled(x, z) ? '#' : '.').ToArray());
        return rows;
    }

    // Knight faces towards row 0 (flipped for the other colour): wide chest, forward-jutting muzzle, ears.
    private static readonly string[][] KnightHead =
    [
        [".......", ".......", ".#####.", ".#####.", ".#####.", ".#####.", "......."],
        [".......", ".......", "..###..", "..###..", "..###..", "..###..", "......."],
        [".......", "..###..", "..###..", "..###..", "..###..", "..###..", "......."],
        ["..###..", "..###..", "..###..", "..###..", "..###..", "..###..", "......."],
        [".......", "..###..", "..###..", "..###..", "..###..", "..###..", "......."],
        [".......", ".......", "..###..", "..###..", "..###..", "..###..", "......."],
        [".......", ".......", ".......", ".......", "..#.#..", "...#...", "......."],
    ];

    private static readonly Dictionary<PieceType, string[][]> Layers = new()
    {
        [PieceType.Pawn] = [Disc(2.3), Disc(1.5), Disc(1), Disc(1), Disc(1.5), Disc(2), Disc(2), Disc(1.5)],
        [PieceType.Rook] =
        [
            Disc(3), Box(2), Box(2), Box(2), Box(2), Box(2), Box(2), Box(3), Battlements(), Battlements(),
        ],
        [PieceType.Knight] = [Disc(3), Disc(2.5), .. KnightHead],
        [PieceType.Bishop] =
        [
            Disc(3), Disc(2.3), Disc(1), Disc(1), Disc(1), Disc(2.3), Mitre(2.3), Mitre(2.3), Mitre(2), Mitre(1.5),
            Disc(1), Disc(1),
        ],
        [PieceType.Queen] =
        [
            Disc(3), Disc(2.3), Disc(1.5), Disc(1), Disc(1), Disc(1), Disc(1.5), Disc(2),
            Disc(3), Ring(3, 1.9), Spikes(), Spikes(), Disc(0.5),
        ],
        [PieceType.King] =
        [
            Disc(3), Disc(2.3), Disc(1.5), Disc(1), Disc(1), Disc(1), Disc(1.5), Disc(2),
            Disc(3), Disc(2.3), Disc(2.3), Disc(1.5),
        ],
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
            for (int z = 0; z < Size; z++)
                for (int x = 0; x < Size; x++)
                {
                    int row = flip ? Size - 1 - z : z;
                    if (layers[y][row][x] == '#') voxels.Add((x, y, z));
                }

        // The king's cross: a vertical post with arms near its top.
        if (piece.Type == PieceType.King)
        {
            int top = layers.Length;
            foreach (var (dx, dz) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) }) voxels.Add((C + dx, top + 1, C + dz));
            voxels.Add((C, top, C));
            voxels.Add((C, top + 1, C));
            voxels.Add((C, top + 2, C));
        }

        var builder = new MeshBuilder();
        var baseColor = BaseColor(piece.Color);
        var size = new Vector3(VoxelSize);
        foreach (var (x, y, z) in voxels)
        {
            var tint = (x + y + z) % 2 == 0 ? 1f : 0.93f;
            var color = new Color((int)(baseColor.R * tint), (int)(baseColor.G * tint), (int)(baseColor.B * tint));
            var min = new Vector3((x - Size / 2f) * VoxelSize, y * VoxelSize, (z - Size / 2f) * VoxelSize);
            for (int face = 0; face < 6; face++)
            {
                var n = MeshBuilder.Neighbours[face];
                if (!voxels.Contains((x + n.X, y + n.Y, z + n.Z))) builder.AddFace(face, min, size, color);
            }
        }
        return Cache[piece] = builder.ToArray();
    }
}
