using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class HullView
{
    private const float DockEdge = 2.4f;

    private readonly Node3D _flank = new();

    private void BuildManta()
    {
        var plate = Shapes.Steel("a9b1b9", 0.22f, 3f, 2f, metal: 0.4f);
        var pale = Shapes.Steel("c0c7cd", 0.2f, 2.4f, 2f, metal: 0.4f, rivets: false);
        var dark = Shapes.Steel("2a3036", 0.4f, 4f, 3f, rivets: false);
        var cyan = Shapes.Glow("48d8ff", 3f);
        var purple = Shapes.Glow("7a1cff", 2.6f);
        var glass = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.04f, 0.16f, 0.3f, 0.75f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Metallic = 0.6f,
            Roughness = 0.08f
        };
        AddChild(_flank);
        var body = new[]
        {
            Section(-19.5f, (0f, 0.35f), (0.3f, 0.32f), (0.6f, 0.25f), (0.8f, 0.1f), (0.5f, -0.1f), (0f, -0.15f)),
            Section(-16f, (0f, 0.6f), (1.5f, 0.55f), (2.4f, 0.4f), (3.1f, 0.05f), (2f, -0.5f), (0f, -0.6f)),
            Section(-12.2f, (0f, 0.75f), (3.4f, 0.75f), (4.8f, 0.6f), (5.8f, 0.15f), (4.2f, -0.7f), (0f, -0.9f)),
            Section(-8f, (0f, 1f), (3.5f, 1f), (7.4f, 0.9f), (9.4f, 0.35f), (7f, -0.8f), (0f, -1f)),
            Section(-5.8f, (0f, 1.8f), (3.8f, 1.8f), (9.9f, 1.6f), (12f, 0.8f), (10f, -0.9f), (0f, -1.1f)),
            Section(-4.1f, (0f, 4.2f), (4.2f, 3.9f), (11.1f, 3.55f), (13f, 1.3f), (11.1f, -0.6f), (0f, -1.1f)),
            Section(DockEdge, (0f, 4.5f), (4.2f, 4.1f), (11.1f, 3.6f), (13.2f, 1.3f), (11.1f, -0.6f), (0f, -1.1f)),
            Section(11f, (0f, 4.3f), (4.2f, 3.95f), (11.1f, 3.55f), (13f, 1.3f), (11.1f, -0.6f), (0f, -1.1f)),
            Section(14f, (0f, 3.9f), (4.4f, 3.6f), (8.6f, 2.6f), (10f, 1.2f), (8f, -0.4f), (0f, -1f)),
            Section(15.4f, (0f, 3.2f), (4f, 2.9f), (7f, 2f), (7.8f, 1.1f), (6.4f, 0f), (0f, -0.5f))
        };
        Loft(body, plate, (ring, edge) => (ring, edge) switch
        {
            (>= 2 and <= 4, 0 or 9) => null,
            (>= 2 and <= 5, 2 or 3) => _flank,
            _ => this
        });
        Cap(body[^1], dark);
        var arch = new[]
        {
            new Vector3[] { new(1.5f, 0.55f, -16f), new(1.3f, 0.66f, -16f), new(0.9f, 0.72f, -16f), new(-0.9f, 0.72f, -16f), new(-1.3f, 0.66f, -16f), new(-1.5f, 0.55f, -16f) },
            [new(3.4f, 0.7f, -12.4f), new(3.65f, 2f, -12.4f), new(2.9f, 3.45f, -12.4f), new(-2.9f, 3.45f, -12.4f), new(-3.65f, 2f, -12.4f), new(-3.4f, 0.7f, -12.4f)],
            [new(3.5f, 0.95f, -8f), new(3.95f, 2.3f, -8f), new(3.2f, 3.65f, -8f), new(-3.2f, 3.65f, -8f), new(-3.95f, 2.3f, -8f), new(-3.5f, 0.95f, -8f)],
            [new(4.2f, 1.8f, -4.1f), new(4.3f, 3f, -4.1f), new(3.4f, 4.1f, -4.1f), new(-3.4f, 4.1f, -4.1f), new(-4.3f, 3f, -4.1f), new(-4.2f, 1.8f, -4.1f)]
        };
        Loft(arch, glass, (ring, edge) => edge < 5 && ring < 2 ? this : null);
        Loft(arch, pale, (ring, edge) => edge < 5 && ring == 2 ? this : null);
        for (var ring = 0; ring < 3; ring++)
        {
            for (var i = 0; i < 6; i++)
            {
                if (ring < 2)
                {
                    AddChild(Shapes.Rod(arch[ring][i], arch[ring + 1][i], 0.08f, pale, 6));
                }
                if (ring > 0 && i < 5)
                {
                    AddChild(Shapes.Rod(arch[ring][i], arch[ring][i + 1], 0.08f, pale, 6));
                }
            }
        }
        Loft(
        [
            Hump(-5.4f, 1.1f, 3.7f, 4f),
            Hump(-2f, 1.8f, 3.9f, 5f),
            Hump(7f, 1.8f, 3.9f, 5.3f),
            Hump(14.6f, 1.2f, 3f, 4.2f)
        ], pale, (_, _) => this);
        Cap(Hump(14.6f, 1.2f, 3f, 4.2f), dark);
        AddChild(Shapes.Box(new Vector3(4f, 2.6f, 2.2f), new Vector3(0f, 1.6f, 15.8f), dark));
        for (var i = 0; i < 5; i++)
        {
            AddChild(Shapes.Box(new Vector3(3.4f, 0.12f, 0.1f), new Vector3(0f, 0.7f + i * 0.45f, 16.95f), plate));
        }
        foreach (var side in new[] { -1f, 1f })
        {
            Nacelle(side, pale, dark, purple);
            Wing(side, plate, pale, cyan);
            Nozzle(new Vector3(side * 4.6f, 1.4f, 15.6f), 1.75f, dark, pale);
            foreach (var (x, y, z) in new[] { (3.4f, 0.35f, -15f), (12.2f, 2.5f, 4.2f), (10.6f, 2.8f, 12f) })
            {
                Thruster(new Vector3(side * x, y, z), side, dark, pale);
            }
            var edge = body.Select(ring => (side > 0f ? ring[3] : ring[7]) + new Vector3(side * 0.02f, 0.05f, 0f)).ToArray();
            for (var i = 1; i < 3; i++)
            {
                (side > 0f && i > 1 ? _flank : this).AddChild(Shapes.Rod(edge[i], edge[i + 1], 0.05f, cyan, 6));
            }
            AddChild(Shapes.Box(new Vector3(0.7f, 0.04f, 0.25f), new Vector3(side * 2.2f, 0.62f, -14.2f), Shapes.Glow("ff5a20", 1.2f)));
            AddChild(Shapes.Box(new Vector3(0.25f, 0.04f, 1.1f), new Vector3(side * 10.2f, 3.68f, 3f), Shapes.Glow("e03018", 1f)));
            AddChild(Shapes.Ball(0.16f, new Vector3(side * 21.6f, -1.7f, 14.8f), side < 0f ? _red : _green, 8));
        }
        Hatch(dark, pale);
        foreach (var part in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    private void Nacelle(float side, Material pale, Material dark, Material purple)
    {
        var rings = new[] { Pod(-1.5f, 0.9f, 3.9f, 3.45f), Pod(0.8f, 1.6f, 5f, 3.45f), Pod(9.5f, 1.6f, 5.2f, 3.45f), Pod(13.4f, 1.1f, 4.1f, 2.6f) };
        Loft(rings, pale, (_, _) => this);
        Cap(rings[^1], purple);
        AddChild(Shapes.Box(new Vector3(1.7f, 0.1f, 6.6f), new Vector3(side * 7.8f, 5.16f, 5.2f), dark));
        for (var i = 0; i < 9; i++)
        {
            AddChild(Shapes.Box(new Vector3(1.4f, 0.08f, 0.32f), new Vector3(side * 7.8f, 5.2f, 2.4f + i * 0.7f), purple));
        }
        foreach (var flank in new[] { -1f, 1f })
        {
            for (var i = 0; i < 4; i++)
            {
                AddChild(Shapes.Box(new Vector3(0.08f, 0.28f, 1f), new Vector3(side * 7.8f + flank * 1.58f, 4.25f, 2.6f + i * 1.5f), purple));
            }
        }

        Vector3[] Pod(float z, float half, float top, float low) =>
        [
            new(side * 7.8f + half, low, z), new(side * 7.8f + half, top - 0.5f, z), new(side * 7.8f + half * 0.65f, top, z),
            new(side * 7.8f - half * 0.65f, top, z), new(side * 7.8f - half, top - 0.5f, z), new(side * 7.8f - half, low, z)
        ];
    }

    private void Wing(float side, Material plate, Material pale, Material cyan)
    {
        var root = Blade(12.4f, 1.5f, 2.6f, 12.4f, 0.45f);
        var tip = Blade(19.6f, 0.7f, 10f, 15.2f, 0.18f);
        var end = Blade(21.6f, -1.7f, 13f, 16.4f, 0.08f);
        Loft([root, tip], plate, (_, _) => this);
        Loft([tip, end], pale, (_, _) => this);
        Cap(end, pale);
        AddChild(Shapes.Rod(root[0], tip[0], 0.05f, cyan, 6));

        Vector3[] Blade(float x, float y, float front, float back, float half) =>
        [
            new(side * x, y, front), new(side * x, y + half, float.Lerp(front, back, 0.35f)), new(side * x, y, back),
            new(side * x, y - half, float.Lerp(front, back, 0.35f))
        ];
    }

    private void Thruster(Vector3 place, float side, Material dark, Material pale)
    {
        AddChild(Shapes.Box(new Vector3(0.7f, 0.5f, 1f), place, pale));
        foreach (var aim in new[] { Vector3.Up, Vector3.Right * side, Vector3.Forward, Vector3.Back })
        {
            var from = place + aim * new Vector3(0.35f, 0.25f, 0.5f);
            var bell = Shapes.Cone(0.17f, 0.08f, 0.2f, from + aim * 0.1f, dark, 8);
            bell.Basis = Shapes.Facing(aim);
            AddChild(bell);
        }
    }

    private void Hatch(Material dark, Material pale)
    {
        var blue = Shapes.Glow("3a9cff", 3f);
        _flank.AddChild(Shapes.Rod(new Vector3(11.5f, 1.2f, 0f), new Vector3(13.7f, 1.2f, 0f), 1.3f, pale, 20));
        _flank.AddChild(Shapes.Rod(new Vector3(13.7f, 1.2f, 0f), new Vector3(13.78f, 1.2f, 0f), 1f, dark, 20));
        foreach (var (x, inner) in new[] { (13.3f, 1.28f), (13.75f, 0.98f) })
        {
            var ring = Shapes.Ring(inner, inner + 0.12f, new Vector3(x, 1.2f, 0f), blue);
            ring.RotationDegrees = new Vector3(0f, 0f, 90f);
            _flank.AddChild(ring);
        }
    }

    private static Vector3[] Section(float z, params (float X, float Y)[] half) =>
        half.Select(point => new Vector3(point.X, point.Y, z))
            .Concat(half.Skip(1).SkipLast(1).Reverse().Select(point => new Vector3(-point.X, point.Y, z))).ToArray();

    private static Vector3[] Hump(float z, float half, float low, float high) =>
        Section(z, (0f, high), (half * 0.6f, high - 0.15f), (half, low + (high - low) * 0.5f), (half, low), (0f, low));

    private static void Loft(Vector3[][] rings, Material material, Func<int, int, Node3D?> owner)
    {
        var tools = new Dictionary<Node3D, SurfaceTool>();
        for (var ring = 0; ring < rings.Length - 1; ring++)
        {
            var (near, far) = (rings[ring], rings[ring + 1]);
            var core = (Middle(near) + Middle(far)) * 0.5f;
            for (var edge = 0; edge < near.Length; edge++)
            {
                if (owner(ring, edge) is not { } parent)
                {
                    continue;
                }
                var next = (edge + 1) % near.Length;
                var tool = ToolFor(tools, parent);
                Triangle(tool, near[edge], near[next], far[next], core);
                Triangle(tool, near[edge], far[next], far[edge], core);
            }
        }
        foreach (var (parent, tool) in tools)
        {
            parent.AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = material });
        }
    }

    private void Cap(Vector3[] ring, Material material)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var middle = Middle(ring);
        for (var i = 0; i < ring.Length; i++)
        {
            Triangle(tool, middle, ring[i], ring[(i + 1) % ring.Length], middle with { X = middle.X * 0.9f, Z = middle.Z - 1f });
        }
        AddChild(new MeshInstance3D { Mesh = tool.Commit(), MaterialOverride = material });
    }

    private static SurfaceTool ToolFor(Dictionary<Node3D, SurfaceTool> tools, Node3D parent)
    {
        if (!tools.TryGetValue(parent, out var tool))
        {
            tools[parent] = tool = new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
        }
        return tool;
    }

    private static Vector3 Middle(Vector3[] ring) => ring.Aggregate((a, b) => a + b) / ring.Length;

    private static void Triangle(SurfaceTool tool, Vector3 a, Vector3 b, Vector3 c, Vector3 core)
    {
        var normal = (b - a).Cross(c - a);
        if (normal.LengthSquared() < 1e-8f)
        {
            return;
        }
        if (normal.Dot((a + b + c) / 3f - core) < 0f)
        {
            (b, c) = (c, b);
            normal = -normal;
        }
        foreach (var point in new[] { a, c, b })
        {
            tool.SetNormal(normal.Normalized());
            tool.AddVertex(point);
        }
    }
}
