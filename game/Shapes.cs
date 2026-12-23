using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public static class Shapes
{
    public const uint WorldLayer = 1;
    public const uint LooseLayer = 2;
    public const uint PlayerLayer = 4;
    public const uint TargetLayer = 8;
    public const uint DebrisLayer = 16;
    public const uint FurnitureLayer = 32;
    public const uint Hard = WorldLayer | FurnitureLayer;

    private static readonly Dictionary<string, ShaderMaterial> Coats = [];
    private static readonly Dictionary<string, StandardMaterial3D> Paints = [];

    public static Vector3 ToGodot(this System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);

    public static System.Numerics.Vector3 ToSim(this Vector3 value) => new(value.X, value.Y, value.Z);

    public static StandardMaterial3D Paint(string color, float metallic = 0.3f, float roughness = 0.75f)
    {
        var key = $"{color}|{metallic}|{roughness}";
        if (Paints.TryGetValue(key, out var known) && GodotObject.IsInstanceValid(known))
        {
            return known;
        }
        return Paints[key] = new StandardMaterial3D { AlbedoColor = new Color(color), Metallic = metallic, Roughness = roughness };
    }

    public static void Forget()
    {
        Coats.Clear();
        Paints.Clear();
    }

    public static void Merge(Node3D root)
    {
        var groups = new Dictionary<Material, List<(MeshInstance3D Piece, Transform3D Place)>>();
        Collect(root, Transform3D.Identity, groups);
        foreach (var (material, pieces) in groups.Where(group => group.Value.Count > 1))
        {
            var tool = new SurfaceTool();
            foreach (var (piece, place) in pieces)
            {
                tool.AppendFrom(piece.Mesh, 0, place);
                piece.GetParent().RemoveChild(piece);
                piece.Free();
            }
            root.AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = material });
        }
    }

    private static void Collect(Node3D node, Transform3D place, Dictionary<Material, List<(MeshInstance3D, Transform3D)>> groups)
    {
        foreach (var child in node.GetChildren().OfType<Node3D>())
        {
            var at = place * child.Transform;
            if (child is MeshInstance3D { MaterialOverride: { } material } piece && child.GetChildCount() == 0)
            {
                if (!groups.TryGetValue(material, out var list))
                {
                    groups[material] = list = [];
                }
                list.Add((piece, at));
            }
            else if (child.GetType() == typeof(StaticBody3D) || child.GetType() == typeof(Node3D))
            {
                Collect(child, at, groups);
            }
        }
    }

    public static StandardMaterial3D Glow(string color, float energy) => new()
    {
        AlbedoColor = new Color(color),
        EmissionEnabled = true,
        Emission = new Color(color),
        EmissionEnergyMultiplier = energy
    };

    public static ShaderMaterial Steel(
        string color,
        float wear = 0.5f,
        float width = 1.6f,
        float height = 1f,
        bool anchored = true,
        bool tread = false,
        bool stripes = false,
        float metal = 0.55f,
        bool rivets = true)
    {
        var key = $"{color}|{wear}|{width}|{height}|{anchored}|{tread}|{stripes}|{metal}|{rivets}";
        if (Coats.TryGetValue(key, out var known) && GodotObject.IsInstanceValid(known))
        {
            return known;
        }
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/steel.gdshader") };
        material.SetShaderParameter("paint", new Color(color));
        material.SetShaderParameter("wear", wear);
        material.SetShaderParameter("panel", new Vector2(width, height));
        material.SetShaderParameter("anchored", anchored);
        material.SetShaderParameter("tread", tread ? 1f : 0f);
        material.SetShaderParameter("stripes", stripes ? 1f : 0f);
        material.SetShaderParameter("metal", metal);
        material.SetShaderParameter("rivets", rivets ? 1f : 0f);
        Coats[key] = material;
        return material;
    }

    public static MeshInstance3D Screen(Vector2 size, Vector3 position, string color, int kind, float seed, float energy = 1.4f)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/screen.gdshader") };
        material.SetShaderParameter("tint", new Color(color));
        material.SetShaderParameter("kind", kind);
        material.SetShaderParameter("seed", seed);
        material.SetShaderParameter("energy", energy);
        return new MeshInstance3D { Mesh = new QuadMesh { Size = size }, Position = position, MaterialOverride = material };
    }

    public static MeshInstance3D Box(Vector3 size, Vector3 position, Material material) => new()
    {
        Mesh = new BoxMesh { Size = size },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Cylinder(float radius, float height, Vector3 position, Material material, int sides = 10) => new()
    {
        Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = sides, Rings = 0 },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Cone(float top, float bottom, float height, Vector3 position, Material material, int sides = 10) => new()
    {
        Mesh = new CylinderMesh { TopRadius = top, BottomRadius = bottom, Height = height, RadialSegments = sides, Rings = 0 },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Ball(float radius, Vector3 position, Material material, int sides = 12) => new()
    {
        Mesh = new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = sides, Rings = sides / 2 },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Pill(float radius, float height, Vector3 position, Material material) => new()
    {
        Mesh = new CapsuleMesh { Radius = radius, Height = Mathf.Max(height, radius * 2f), RadialSegments = 10, Rings = 3 },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Ring(float inner, float outer, Vector3 position, Material material) => new()
    {
        Mesh = new TorusMesh { InnerRadius = inner, OuterRadius = outer, Rings = 14, RingSegments = 6 },
        Position = position,
        MaterialOverride = material
    };

    public static MeshInstance3D Rod(Vector3 from, Vector3 to, float radius, Material material, int sides = 8)
    {
        var rod = Cylinder(radius, from.DistanceTo(to), (from + to) * 0.5f, material, sides);
        rod.Basis = Facing((to - from).Normalized());
        return rod;
    }

    public static Label3D Stencil(string text, Vector3 position, Vector3 rotation, int size, string color) => new()
    {
        Text = text,
        Position = position,
        RotationDegrees = rotation,
        FontSize = size,
        PixelSize = 0.004f,
        Modulate = new Color(color),
        OutlineSize = 0,
        Shaded = true,
        AlphaCut = Label3D.AlphaCutMode.Disabled
    };

    public static CollisionShape3D BoxCollider(Vector3 size, Vector3 position) => new()
    {
        Shape = new BoxShape3D { Size = size },
        Position = position
    };

    public static CpuParticles3D Burst(int amount, float lifetime, float speed, float size, Material material, Vector3 gravity) => new()
    {
        Amount = amount,
        Lifetime = lifetime,
        Emitting = false,
        OneShot = true,
        Explosiveness = 0.95f,
        Spread = 70f,
        InitialVelocityMin = speed * 0.4f,
        InitialVelocityMax = speed,
        Gravity = gravity,
        Mesh = new BoxMesh { Size = Vector3.One * size, Material = material }
    };

    public static StandardMaterial3D Mist(Color color) => new()
    {
        AlbedoColor = color,
        VertexColorUseAsAlbedo = true,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        AlbedoTexture = SoftDot(),
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        Roughness = 1f
    };

    public static GradientTexture2D SoftDot()
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1f, 1f, 1f, 0f));
        return new GradientTexture2D
        {
            Gradient = gradient,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
            Width = 64,
            Height = 64
        };
    }

    public static Vector3 Within(this RoomDef room, Vector3 place)
    {
        var margin = Vector3.One * 0.4f;
        return place.Clamp(room.Min.ToGodot() + margin, room.Max.ToGodot() - margin);
    }

    public static Basis Facing(Vector3 up)
    {
        var side = Mathf.Abs(up.Dot(Vector3.Up)) > 0.9f ? Vector3.Right : Vector3.Up;
        var x = side.Cross(up).Normalized();
        return new Basis(x, up, x.Cross(up));
    }
}
