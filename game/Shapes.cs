using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public static class Shapes
{
    public const uint WorldLayer = 1;
    public const uint LooseLayer = 2;
    public const uint PlayerLayer = 4;
    public const uint TargetLayer = 8;

    public static Vector3 ToGodot(this System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);

    public static System.Numerics.Vector3 ToSim(this Vector3 value) => new(value.X, value.Y, value.Z);

    public static StandardMaterial3D Paint(string color, float metallic = 0.3f, float roughness = 0.75f) => new()
    {
        AlbedoColor = new Color(color),
        Metallic = metallic,
        Roughness = roughness
    };

    public static StandardMaterial3D Glow(string color, float energy) => new()
    {
        AlbedoColor = new Color(color),
        EmissionEnabled = true,
        Emission = new Color(color),
        EmissionEnergyMultiplier = energy
    };

    public static MeshInstance3D Box(Vector3 size, Vector3 position, Material material) => new()
    {
        Mesh = new BoxMesh { Size = size },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Cylinder(float radius, float height, Vector3 position, Material material, int sides = 8) => new()
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = sides, Rings = 0 },
        Position = position,
        MaterialOverride = material
    };

    public static CollisionShape3D BoxCollider(Vector3 size, Vector3 position) => new()
    {
        Shape = new BoxShape3D { Size = size },
        Position = position
    };

    public static Basis Facing(Vector3 up)
    {
        var side = Mathf.Abs(up.Dot(Vector3.Up)) > 0.9f ? Vector3.Right : Vector3.Up;
        var x = side.Cross(up).Normalized();
        return new Basis(x, up, x.Cross(up));
    }
}
