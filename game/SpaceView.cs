using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class SpaceView : Node3D
{
    public const uint SpaceLayer = 2;
    private const float DustRange = 170f;
    private const float ArrivalSeconds = 6f;
    private const int DustCount = 320;
    private const int GatesShown = 7;

    private readonly Node3D _sky = new();
    private readonly Node3D _world = new();
    private readonly Node3D _seeded = new();
    private readonly List<MeshInstance3D> _gates = [];
    private readonly List<MeshInstance3D> _shells = [];
    private readonly List<(Node3D Node, Vector3 Place)> _stations = [];
    private readonly List<Node3D> _meteors = [];
    private Aabb _clear;
    private readonly Vector3[] _motes = new Vector3[DustCount];
    private readonly float[] _dust = new float[DustCount * 12];
    private readonly MultiMesh _dustMesh = new();
    private readonly StandardMaterial3D _next = Beam("ffb52e", 3.2f);
    private readonly StandardMaterial3D _later = Beam("2f9fb8", 0.9f);
    private readonly StandardMaterial3D _stone = Matter("54535c", 0.95f);
    private Ship _ship = null!;
    private int _seed = int.MinValue;
    private Vector3 _position;
    private Quaternion _attitude = Quaternion.Identity;
    private Vector3 _arrivalPosition;
    private Quaternion _arrivalAttitude = Quaternion.Identity;
    private float _arrival = ArrivalSeconds;
    private Stage _stage;

    public CombatView Combat { get; } = new();
    public Quaternion Attitude => _attitude;

    public void Build(Ship ship)
    {
        _ship = ship;
        AddChild(_sky);
        AddChild(_world);
        _world.AddChild(_seeded);
        _world.AddChild(Combat);
        Combat.Build(ship);
        BuildSun();
        BuildStars();
        BuildStation(Vector3.Zero);
        BuildStation(Course.Destination.ToGodot());
        BuildDust();
        Fit();
        for (var i = 0; i < 5; i++)
        {
            var meteor = new Node3D { Visible = false };
            meteor.AddChild(Mark(new MeshInstance3D { Mesh = Boulder(5), MaterialOverride = _stone, Scale = Vector3.One * 0.9f }));
            var tail = Shapes.Cone(0f, 0.7f, 14f, new Vector3(0f, 7f, 0f), Beam("ff6a2a", 2.4f), 7);
            meteor.AddChild(Mark(tail));
            AddChild(meteor);
            _meteors.Add(meteor);
        }
    }

    public void Fit()
    {
        var layout = _ship.Layout;
        var berth = layout.Room(RoomId.Dock).Center - ShipLayout.Freighter.Room(RoomId.Dock).Center - layout.Pivot;
        foreach (var (node, place) in _stations)
        {
            node.Position = place + berth.ToGodot();
        }
        var low = layout.Rooms.Select(room => room.Min.ToGodot()).Aggregate((a, b) => a.Min(b)) - new Vector3(2.5f, 2.3f, 1f);
        var high = layout.Rooms.Select(room => room.Max.ToGodot()).Aggregate((a, b) => a.Max(b)) + new Vector3(2.5f, 2.4f, 3f);
        _clear = new Aabb(low, high - low);
    }

    public Vector3 Locate(Vector3 point) =>
        _ship.Layout.Pivot.ToGodot() + new Basis(_attitude).Inverse() * (point - _position);

    public override void _Process(double delta)
    {
        var voyage = _ship.Voyage;
        if (_seed != voyage.Seed)
        {
            _seed = voyage.Seed;
            BuildCourse(voyage.Course);
        }
        Follow(voyage, (float)delta);
        var turn = new Basis(_attitude).Inverse();
        _sky.Basis = turn;
        _world.Transform = new Transform3D(turn, _ship.Layout.Pivot.ToGodot() - turn * _position);
        foreach (var shell in _shells)
        {
            shell.Visible = voyage.Stage == Stage.Travel;
        }
        for (var i = 0; i < _gates.Count; i++)
        {
            _gates[i].Visible = i >= voyage.Gate && i < voyage.Gate + GatesShown;
            _gates[i].MaterialOverride = i == voyage.Gate ? _next : _later;
        }
        ShowMeteors();
        MoveDust(voyage, turn);
    }

    private void Follow(Voyage voyage, float delta)
    {
        var place = voyage.Position.ToGodot();
        var turn = new Quaternion(voyage.Attitude.X, voyage.Attitude.Y, voyage.Attitude.Z, voyage.Attitude.W);
        if (_stage == Stage.Travel && voyage.Stage == Stage.Unloading)
        {
            (_arrivalPosition, _arrivalAttitude, _arrival) = (_position, _attitude, 0f);
        }
        _stage = voyage.Stage;
        if (_arrival < ArrivalSeconds)
        {
            _arrival += delta;
            var share = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, _arrival / ArrivalSeconds));
            _position = _arrivalPosition.Lerp(place, share);
            _attitude = _arrivalAttitude.Slerp(turn, share);
            return;
        }
        if (voyage.Docked || _position.DistanceTo(place) > 60f)
        {
            (_position, _attitude) = (place, turn);
            return;
        }
        var spin = voyage.Spin.ToGodot() * delta;
        if (spin.Length() > 0.00001f)
        {
            _attitude = (_attitude * new Quaternion(spin.Normalized(), spin.Length())).Normalized();
        }
        _position += voyage.Velocity.ToGodot() * delta;
        var weight = 1f - Mathf.Exp(-delta * 14f);
        _position = _position.Lerp(place, weight);
        _attitude = _attitude.Slerp(turn, weight).Normalized();
    }

    private void ShowMeteors()
    {
        for (var i = 0; i < _meteors.Count; i++)
        {
            var shown = i < _ship.Meteors.Count;
            _meteors[i].Visible = shown;
            if (!shown)
            {
                continue;
            }
            var meteor = _ship.Meteors[i];
            var outward = -ShipLayout.InwardNormal(meteor.Face).ToGodot();
            var aside = new Vector3(outward.Y, outward.Z, outward.X) * 0.45f;
            var path = (outward + aside).Normalized();
            _meteors[i].Transform = new Transform3D(Shapes.Facing(path), meteor.Target.ToGodot() + path * (1.5f + Mathf.Max(0f, meteor.Remaining) * 60f));
        }
    }

    private void MoveDust(Voyage voyage, Basis turn)
    {
        var velocity = voyage.Velocity.ToGodot();
        var speed = velocity.Length();
        var lengthwise = turn * (speed > 0.5f ? Shapes.Facing(velocity / speed) : Basis.Identity);
        var stretch = 1f + speed * 0.35f;
        for (var i = 0; i < DustCount; i++)
        {
            var offset = _motes[i] - _position;
            offset = new Vector3(Wrap(offset.X), Wrap(offset.Y), Wrap(offset.Z));
            var place = _ship.Layout.Pivot.ToGodot() + turn * offset;
            var clear = !_clear.HasPoint(place);
            var size = clear ? 0.035f + 0.05f * (i % 7) / 7f : 0f;
            var x = lengthwise.X * size;
            var y = lengthwise.Y * (size * stretch);
            var z = lengthwise.Z * size;
            var at = i * 12;
            (_dust[at], _dust[at + 1], _dust[at + 2], _dust[at + 3]) = (x.X, y.X, z.X, place.X);
            (_dust[at + 4], _dust[at + 5], _dust[at + 6], _dust[at + 7]) = (x.Y, y.Y, z.Y, place.Y);
            (_dust[at + 8], _dust[at + 9], _dust[at + 10], _dust[at + 11]) = (x.Z, y.Z, z.Z, place.Z);
        }
        _dustMesh.Buffer = _dust;
    }

    private static float Wrap(float value) => Mathf.PosMod(value + DustRange * 0.5f, DustRange) - DustRange * 0.5f;

    private void BuildDust()
    {
        var random = new Random(5);
        for (var i = 0; i < DustCount; i++)
        {
            _motes[i] = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * DustRange;
        }
        _dustMesh.TransformFormat = MultiMesh.TransformFormatEnum.Transform3D;
        _dustMesh.Mesh = new BoxMesh { Size = Vector3.One, Material = Beam("aab4c0", 0.25f) };
        _dustMesh.InstanceCount = DustCount;
        AddChild(Mark(new MultiMeshInstance3D
        {
            Multimesh = _dustMesh,
            CustomAabb = new Aabb(Vector3.One * -DustRange, Vector3.One * DustRange * 2f)
        }));
    }

    private void BuildCourse(Course course)
    {
        foreach (var child in _seeded.GetChildren())
        {
            _seeded.RemoveChild(child);
            child.QueueFree();
        }
        _gates.Clear();
        var random = new Random(course.Seed);
        var shapes = Enumerable.Range(0, 4).Select(Boulder).ToArray();
        for (var kind = 0; kind < shapes.Length; kind++)
        {
            var rocks = course.Rocks.Where((_, index) => index % shapes.Length == kind).ToArray();
            var crowd = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = shapes[kind], InstanceCount = rocks.Length };
            for (var i = 0; i < rocks.Length; i++)
            {
                var axis = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() + 0.01f).Normalized();
                var basis = new Basis(axis, random.NextSingle() * Mathf.Tau).Scaled(Vector3.One * rocks[i].Radius);
                crowd.SetInstanceTransform(i, new Transform3D(basis, rocks[i].Position.ToGodot()));
            }
            _seeded.AddChild(Mark(new MultiMeshInstance3D { Multimesh = crowd, MaterialOverride = _stone }));
        }
        foreach (var gate in course.Gates)
        {
            var ring = Mark(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = Tuning.GateRadius - 0.35f, OuterRadius = Tuning.GateRadius + 0.35f, Rings = 56, RingSegments = 8 },
                Transform = new Transform3D(Shapes.Facing(gate.Direction.ToGodot()), gate.Position.ToGodot()),
                Visible = false
            });
            _seeded.AddChild(ring);
            _gates.Add(ring);
        }
        BuildPlanet(course.Planet);
        foreach (var cloud in course.Clouds)
        {
            BuildCloud(cloud, random);
        }
    }

    private void BuildPlanet(Rock planet)
    {
        var place = planet.Position.ToGodot();
        var sphere = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = planet.Radius, Height = planet.Radius * 2f, RadialSegments = 72, Rings = 36 },
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/planet.gdshader") },
            Position = place,
            RotationDegrees = new Vector3(18f, 0f, 24f)
        };
        _seeded.AddChild(Mark(sphere));
        var belt = Matter("a07468", 1f);
        belt.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        belt.AlbedoColor = belt.AlbedoColor with { A = 0.35f };
        foreach (var (inner, outer) in new[] { (1.45f, 1.7f), (1.76f, 2.05f) })
        {
            _seeded.AddChild(Mark(new MeshInstance3D
            {
                Mesh = new TorusMesh { InnerRadius = planet.Radius * inner, OuterRadius = planet.Radius * outer, Rings = 96, RingSegments = 4 },
                MaterialOverride = belt,
                Position = place,
                RotationDegrees = sphere.RotationDegrees,
                Scale = new Vector3(1f, 0.01f, 1f)
            }));
        }
    }

    private void BuildCloud(Rock cloud, Random random)
    {
        foreach (var (color, amount) in new[] { ("7a2f2a", 14), ("2a6a70", 9) })
        {
            var mist = new StandardMaterial3D
            {
                AlbedoColor = new Color(color) with { A = 0.3f },
                AlbedoTexture = Shapes.SoftDot(),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                BillboardKeepScale = true,
                DisableFog = true,
                DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha,
                DistanceFadeMinDistance = 15f,
                DistanceFadeMaxDistance = 120f
            };
            for (var i = 0; i < amount; i++)
            {
                var aside = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * (cloud.Radius * 1.5f);
                var size = cloud.Radius * (0.7f + random.NextSingle() * 0.8f);
                _seeded.AddChild(Mark(new MeshInstance3D
                {
                    Mesh = new QuadMesh { Size = Vector2.One * size },
                    MaterialOverride = mist,
                    Position = cloud.Position.ToGodot() + aside
                }));
            }
        }
    }

    private void BuildSun()
    {
        var angle = new Vector3(-30f, 28f, 0f);
        _sky.AddChild(new DirectionalLight3D
        {
            RotationDegrees = angle,
            LightColor = new Color("ffe6cc"),
            LightEnergy = 1.5f,
            LightCullMask = SpaceLayer,
            LightVolumetricFogEnergy = 0f
        });
        _sky.AddChild(new DirectionalLight3D
        {
            RotationDegrees = angle,
            LightColor = new Color("ffe6cc"),
            LightEnergy = 1.5f,
            LightCullMask = ~SpaceLayer,
            LightVolumetricFogEnergy = 0.6f,
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 70f
        });
        var toward = Basis.FromEuler(angle * (Mathf.Pi / 180f)).Z;
        _sky.AddChild(Mark(Shapes.Ball(420f, toward * 26000f, Beam("fff0d8", 9f), 20)));
    }

    private void BuildStars()
    {
        var random = new Random(17);
        foreach (var (color, energy, amount) in new[] { ("cfe0ff", 1.3f, 1500), ("ffd9b0", 1.2f, 500), ("ffffff", 3f, 120) })
        {
            var stars = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = new BoxMesh { Size = Vector3.One * 26f, Material = Beam(color, energy) },
                InstanceCount = amount
            };
            for (var i = 0; i < amount; i++)
            {
                var direction = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f);
                if (i % 3 == 0)
                {
                    direction.Y = direction.X * 0.5f + direction.Y * 0.18f;
                }
                direction = direction.Normalized();
                var scale = Basis.Identity.Scaled(Vector3.One * (0.6f + random.NextSingle() * 0.9f));
                stars.SetInstanceTransform(i, new Transform3D(scale, direction * 25000f));
            }
            _sky.AddChild(Mark(new MultiMeshInstance3D { Multimesh = stars }));
        }
    }

    private void BuildStation(Vector3 place)
    {
        var station = new Node3D();
        _world.AddChild(station);
        _stations.Add((station, place));
        var hull = Matter("4a535c", 0.7f);
        var dark = Matter("2a2f35", 0.8f);
        var window = Beam("ffd08a", 1.6f);
        var beacon = Beam("ff3a20", 5f);
        var shell = Shapes.Box(new Vector3(8.9f, 3.9f, 11.6f), new Vector3(0f, 1.5f, -21.9f), hull);
        _shells.Add(shell);
        var parts = new List<MeshInstance3D>
        {
            shell,
            Shapes.Cylinder(1.8f, 44f, new Vector3(0f, -22.8f, -22f), dark, 10),
            Shapes.Cylinder(46f, 12f, new Vector3(0f, -50f, -22f), hull, 24),
            Shapes.Cylinder(30f, 22f, new Vector3(0f, -52f, -22f), dark, 16),
            Shapes.Cylinder(12f, 90f, new Vector3(0f, -100f, -22f), hull, 12),
            Shapes.Box(new Vector3(180f, 5f, 9f), new Vector3(0f, -92f, -22f), dark),
            Shapes.Box(new Vector3(48f, 1f, 30f), new Vector3(78f, -92f, -22f), hull),
            Shapes.Box(new Vector3(48f, 1f, 30f), new Vector3(-78f, -92f, -22f), hull),
            Shapes.Ring(58f, 64f, new Vector3(0f, -50f, -22f), hull)
        };
        for (var i = 0; i < 4; i++)
        {
            var spoke = Shapes.Box(new Vector3(122f, 3f, 3f), new Vector3(0f, -50f, -22f), dark);
            spoke.RotationDegrees = new Vector3(0f, i * 45f, 0f);
            parts.Add(spoke);
        }
        for (var i = 0; i < 40; i++)
        {
            var angle = i * Mathf.Tau / 40f;
            if (i % 5 == 0)
            {
                continue;
            }
            parts.Add(Shapes.Box(new Vector3(1.8f, 1.2f, 1.8f), new Vector3(Mathf.Sin(angle) * 45.6f, -48f - i % 3 * 2f, -22f + Mathf.Cos(angle) * 45.6f), window));
        }
        foreach (var side in new[] { -1f, 1f })
        {
            parts.Add(Shapes.Ball(0.3f, new Vector3(side * 4.6f, 3.5f, -27.8f), beacon, 6));
            parts.Add(Shapes.Ball(1.4f, new Vector3(side * 61f, -46f, -22f), beacon, 6));
        }
        foreach (var part in parts)
        {
            station.AddChild(Mark(part));
        }
    }

    private static ArrayMesh Boulder(int seed)
    {
        var random = new Random(seed * 7 + 3);
        var lumps = Enumerable.Range(0, 7).Select(_ =>
            (new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f).Normalized(), 0.12f + random.NextSingle() * 0.25f)).ToArray();
        var arrays = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 9, Rings = 5 }.GetMeshArrays();
        var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < indices.Length; i += 3)
        {
            var a = Dent(points[indices[i]], lumps);
            var b = Dent(points[indices[i + 1]], lumps);
            var c = Dent(points[indices[i + 2]], lumps);
            var normal = (c - a).Cross(b - a);
            if (normal.LengthSquared() < 0.0000001f)
            {
                continue;
            }
            tool.SetNormal(normal.Normalized());
            tool.AddVertex(a);
            tool.AddVertex(b);
            tool.AddVertex(c);
        }
        return tool.Commit();
    }

    private static Vector3 Dent(Vector3 point, (Vector3 Direction, float Depth)[] lumps)
    {
        var size = 1.02f;
        foreach (var (direction, depth) in lumps)
        {
            size -= Mathf.Max(0f, point.Dot(direction) - 0.55f) * depth * 2.2f;
        }
        return point * size;
    }

    public static T Mark<T>(T part) where T : GeometryInstance3D
    {
        part.Layers = SpaceLayer;
        part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return part;
    }

    public static StandardMaterial3D Matter(string color, float roughness) => new()
    {
        AlbedoColor = new Color(color),
        Roughness = roughness,
        Metallic = 0f,
        DisableFog = true
    };

    public static StandardMaterial3D Beam(string color, float energy) => new()
    {
        AlbedoColor = Colors.Black,
        EmissionEnabled = true,
        Emission = new Color(color),
        EmissionEnergyMultiplier = energy,
        DisableFog = true
    };
}
