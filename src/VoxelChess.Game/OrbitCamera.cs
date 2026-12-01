using Microsoft.Xna.Framework;

namespace VoxelChess.Game;

public sealed class OrbitCamera
{
    public float Yaw { get; set; }
    public float Pitch { get; set; } = 0.9f;
    public float Distance { get; set; } = 11f;
    public Vector3 Target { get; } = new(0, 0.4f, 0);

    public void Rotate(float dYaw, float dPitch)
    {
        Yaw += dYaw;
        Pitch = MathHelper.Clamp(Pitch + dPitch, 0.15f, 1.5f);
    }

    public void Zoom(float delta) => Distance = MathHelper.Clamp(Distance + delta, 5f, 20f);

    public Vector3 Position => Target + Distance * new Vector3(
        MathF.Sin(Yaw) * MathF.Cos(Pitch), MathF.Sin(Pitch), MathF.Cos(Yaw) * MathF.Cos(Pitch));

    public Matrix View => Matrix.CreateLookAt(Position, Target, Vector3.Up);

    public static Matrix Projection(float aspect) =>
        Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(45), aspect, 0.1f, 100f);
}
