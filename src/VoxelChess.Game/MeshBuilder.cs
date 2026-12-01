using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VoxelChess.Game;

/// <summary>Accumulates coloured, flat-shaded box geometry.</summary>
public sealed class MeshBuilder
{
    private readonly List<VertexPositionColor> _verts = [];

    private static readonly Vector3[][] FaceCorners =
    [
        [new(1, 0, 0), new(1, 1, 0), new(1, 1, 1), new(1, 0, 1)], // +X
        [new(0, 0, 0), new(0, 0, 1), new(0, 1, 1), new(0, 1, 0)], // -X
        [new(0, 1, 0), new(0, 1, 1), new(1, 1, 1), new(1, 1, 0)], // +Y
        [new(0, 0, 0), new(1, 0, 0), new(1, 0, 1), new(0, 0, 1)], // -Y
        [new(0, 0, 1), new(1, 0, 1), new(1, 1, 1), new(0, 1, 1)], // +Z
        [new(0, 0, 0), new(0, 1, 0), new(1, 1, 0), new(1, 0, 0)], // -Z
    ];

    public static readonly (int X, int Y, int Z)[] Neighbours =
        [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)];

    private static readonly float[] FaceShade = [0.80f, 0.70f, 1.00f, 0.50f, 0.90f, 0.75f];

    public int VertexCount => _verts.Count;

    public void AddFace(int face, Vector3 min, Vector3 size, Color color)
    {
        var c = Shade(color, FaceShade[face]);
        var corners = FaceCorners[face];
        VertexPositionColor V(int i) => new(min + corners[i] * size, c);
        _verts.AddRange([V(0), V(1), V(2), V(0), V(2), V(3)]);
    }

    public void AddBox(Vector3 min, Vector3 size, Color color)
    {
        for (int f = 0; f < 6; f++) AddFace(f, min, size, color);
    }

    public VertexPositionColor[] ToArray() => _verts.ToArray();
    public void Clear() => _verts.Clear();

    private static Color Shade(Color c, float k) =>
        new((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), c.A);
}
