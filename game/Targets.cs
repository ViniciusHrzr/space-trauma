using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class DoorNode : StaticBody3D
{
    private readonly StandardMaterial3D _light = Shapes.Glow("ff8a2a", 1.6f);
    private MeshInstance3D _leaf = null!;
    private Vector3 _slide;
    private bool _wasOpen;

    public event Action<Vector3>? Moved;

    public Door Door { get; private set; } = null!;

    public void Build(Door door)
    {
        Door = door;
        var def = door.Def;
        var size = def.IsHatch
            ? new Vector3(def.Size.X, 0.16f, def.Size.Y)
            : new Vector3(def.Size.X, def.Size.Y, 0.16f);
        Position = def.Center.ToGodot();
        RotationDegrees = new Vector3(0f, def.Axis == System.Numerics.Vector3.UnitX ? 90f : 0f, 0f);
        CollisionLayer = Shapes.WorldLayer | Shapes.TargetLayer;
        CollisionMask = 0;
        _slide = Vector3.Right * (def.Size.X * 0.93f * (def.IsHatch ? -Mathf.Sign(def.Center.X) : 1f));
        _leaf = Shapes.Box(size, Vector3.Zero, Shapes.Steel("7c8482", 0.3f, 0.7f, 0.74f, anchored: false));
        var hazard = Shapes.Steel("ffffff", 0.5f, 9f, 9f, anchored: false, stripes: true, metal: 0.1f, rivets: false);
        var brace = Shapes.Steel("3a4245", 0.35f, 9f, 9f, anchored: false, rivets: false);
        if (def.IsHatch)
        {
            _leaf.AddChild(Shapes.Box(new Vector3(size.X * 0.96f, 0.2f, 0.12f), new Vector3(0f, 0f, 0.5f), hazard));
            _leaf.AddChild(Shapes.Box(new Vector3(size.X * 0.96f, 0.2f, 0.12f), new Vector3(0f, 0f, -0.5f), hazard));
            _leaf.AddChild(Shapes.Ring(0.2f, 0.26f, Vector3.Up * 0.12f, brace));
        }
        else
        {
            foreach (var height in new[] { -0.8f, 0.05f, 0.85f })
            {
                _leaf.AddChild(Shapes.Box(new Vector3(size.X * 0.98f, 0.12f, 0.22f), new Vector3(0f, height, 0f), brace));
            }
            _leaf.AddChild(Shapes.Box(new Vector3(size.X * 0.9f, 0.18f, 0.19f), new Vector3(0f, -0.98f, 0f), hazard));
            foreach (var side in new[] { -1f, 1f })
            {
                _leaf.AddChild(Shapes.Box(new Vector3(size.X * 0.62f, 0.5f, 0.04f), new Vector3(0f, 0.45f, side * 0.1f), Shapes.Steel("a8602a", 0.35f, 9f, 9f, anchored: false, rivets: false, metal: 0.2f)));
                _leaf.AddChild(Shapes.Box(new Vector3(0.3f, 0.06f, 0.06f), new Vector3(0f, -0.35f, side * 0.13f), brace));
                _leaf.AddChild(Shapes.Box(new Vector3(0.5f, 0.05f, 0.02f), new Vector3(0f, 0.58f, side * 0.13f), _light));
            }
        }
        AddChild(_leaf);
        AddChild(Shapes.BoxCollider(size, Vector3.Zero));
        _wasOpen = door.Open;
        _leaf.Position = door.Open ? _slide : Vector3.Zero;
        ApplyCollision();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_wasOpen != Door.Open)
        {
            _wasOpen = Door.Open;
            Moved?.Invoke(GlobalPosition);
            ApplyCollision();
        }
        _light.Emission = Door.Open ? new Color("49e08a") : new Color("ff8a2a");
        _leaf.Position = _leaf.Position.MoveToward(Door.Open ? _slide : Vector3.Zero, (float)delta * 4f);
    }

    public void Shudder(Vector3 push) => _leaf.Position += push;

    private void ApplyCollision() =>
        CollisionLayer = Door.Open ? Shapes.TargetLayer : Shapes.WorldLayer | Shapes.TargetLayer;
}

public partial class MachineNode : StaticBody3D
{
    private readonly StandardMaterial3D _status = Shapes.Glow("49e08a", 0.9f);
    private readonly List<Node3D> _spinning = [];
    private readonly List<Node3D> _coils = [];
    private readonly List<Node3D> _arcs = [];
    private readonly StandardMaterial3D _plasma = Shapes.Glow("58b8ff", 1f);
    private OmniLight3D? _halo;
    private double _time;
    private Ship _ship = null!;
    private CpuParticles3D _smoke = null!;

    public int Index { get; private set; }
    public ShipSystem System { get; private set; } = null!;

    public string Title => System.Def.Kind switch
    {
        SystemKind.Reactor => "Reator",
        SystemKind.Engine => "Motor",
        SystemKind.LifeSupport => "Suporte de vida",
        SystemKind.Sensors => "Sensores",
        SystemKind.Helm => "Leme",
        _ => "Gerador de gravidade"
    };

    public void Build(Ship ship, ShipSystem system, int index)
    {
        Index = index;
        _ship = ship;
        System = system;
        Position = system.Def.Position.ToGodot();
        CollisionLayer = Shapes.WorldLayer | Shapes.TargetLayer;
        CollisionMask = 0;
        var steel = Shapes.Steel("6a7272", 0.3f, 1.1f, 0.8f, metal: 0.3f);
        var dark = Shapes.Steel("262c30", 0.3f, 2f, 2f, rivets: false);
        var trim = Shapes.Steel("3e474b", 0.35f, 6f, 6f, rivets: false);
        var brass = Shapes.Steel("9aa2a2", 0.25f, 6f, 6f, rivets: false, metal: 0.85f);
        switch (system.Def.Kind)
        {
            case SystemKind.Reactor:
                Solid(new Vector3(2.2f, 0.4f, 2.2f), new Vector3(0f, 0.2f, 0f), dark);
                AddChild(Shapes.Cylinder(0.42f, 1.7f, new Vector3(0f, 1.4f, 0f), _status, 16));
                AddChild(Shapes.Cone(0.6f, 0.95f, 0.45f, new Vector3(0f, 0.6f, 0f), steel, 16));
                AddChild(Shapes.Cone(0.95f, 0.6f, 0.5f, new Vector3(0f, 2.3f, 0f), steel, 16));
                AddChild(Shapes.Cylinder(0.55f, 0.5f, new Vector3(0f, 2.75f, 0f), dark, 16));
                foreach (var height in new[] { 1.05f, 1.4f, 1.75f })
                {
                    AddChild(Shapes.Ring(0.5f, 0.68f, new Vector3(0f, height, 0f), trim));
                }
                for (var i = 0; i < 8; i++)
                {
                    var spoke = new Vector3(Mathf.Cos(i * Mathf.Tau / 8f), 0f, Mathf.Sin(i * Mathf.Tau / 8f));
                    AddChild(Shapes.Rod(spoke * 0.68f + Vector3.Up * 0.7f, spoke * 0.68f + Vector3.Up * 2.2f, 0.045f, dark));
                }
                foreach (var (x, z) in new[] { (0.9f, 0.9f), (-0.9f, 0.9f), (0.9f, -0.9f), (-0.9f, -0.9f) })
                {
                    AddChild(Shapes.Rod(new Vector3(x, 0.3f, z), new Vector3(x, 1.1f, z), 0.1f, trim));
                    AddChild(Shapes.Rod(new Vector3(x, 1.1f, z), new Vector3(x * 0.6f, 1.1f, z * 0.6f), 0.09f, trim));
                }
                _halo = new OmniLight3D { Position = new Vector3(1.3f, 1.5f, 0f), OmniRange = 5f, LightEnergy = 1.4f, LightVolumetricFogEnergy = 2f };
                AddChild(_halo);
                if (ship.Layout == ShipLayout.Manta)
                {
                    Arcs();
                }
                AddChild(Shapes.BoxCollider(new Vector3(1.5f, 2.2f, 1.5f), new Vector3(0f, 1.3f, 0f)));
                break;
            case SystemKind.Engine:
                Solid(new Vector3(3.4f, 1.7f, 3f), new Vector3(0f, 0.85f, 0f), steel);
                var mouth = Shapes.Ring(0.66f, 0.84f, new Vector3(0f, 0.95f, -1.56f), trim);
                mouth.RotationDegrees = new Vector3(90f, 0f, 0f);
                AddChild(mouth);
                var pit = Shapes.Cylinder(0.7f, 0.04f, new Vector3(0f, 0.95f, -1.5f), Shapes.Glow("5a1a06", 0.8f), 18);
                pit.RotationDegrees = new Vector3(90f, 0f, 0f);
                AddChild(pit);
                var turbine = new Node3D { Position = new Vector3(0f, 0.95f, -1.6f), RotationDegrees = new Vector3(90f, 0f, 0f) };
                turbine.AddChild(Shapes.Cylinder(0.16f, 0.22f, Vector3.Zero, brass));
                for (var i = 0; i < 9; i++)
                {
                    var blade = new Node3D { RotationDegrees = new Vector3(0f, i * 40f, 0f) };
                    var sheet = Shapes.Box(new Vector3(0.5f, 0.03f, 0.17f), new Vector3(0.4f, 0f, 0f), Shapes.Paint("7c8280", 0.85f, 0.35f));
                    sheet.RotationDegrees = new Vector3(38f, 0f, 0f);
                    blade.AddChild(sheet);
                    turbine.AddChild(blade);
                }
                AddChild(turbine);
                _spinning.Add(turbine);
                var core = Shapes.Cylinder(0.24f, 2.7f, new Vector3(0f, 2.05f, 0f), _plasma, 14);
                core.RotationDegrees = new Vector3(90f, 0f, 0f);
                AddChild(core);
                for (var i = 0; i < 5; i++)
                {
                    var coil = Shapes.Ring(0.3f, 0.44f, new Vector3(0f, 2.05f, -1.1f + i * 0.55f), i % 2 == 0 ? brass : dark);
                    coil.RotationDegrees = new Vector3(90f, 0f, 0f);
                    AddChild(coil);
                    _coils.Add(coil);
                }
                foreach (var z in new[] { -1.38f, 1.38f })
                {
                    AddChild(Shapes.Box(new Vector3(1.05f, 0.95f, 0.2f), new Vector3(0f, 2.05f, z), steel));
                }
                foreach (var x in new[] { -1.3f, 1.3f })
                {
                    AddChild(Shapes.Box(new Vector3(0.5f, 0.5f, 2.6f), new Vector3(x, 1.92f, 0f), dark));
                    AddChild(Shapes.Rod(new Vector3(x, 1.95f, 0.6f), new Vector3(x * 0.3f, 2.1f, 0.6f), 0.06f, trim));
                    AddChild(Shapes.Rod(new Vector3(x, 1.95f, -0.6f), new Vector3(x * 0.3f, 2.1f, -0.6f), 0.06f, trim));
                }
                foreach (var side in new[] { -1f, 1f })
                {
                    AddChild(Shapes.Rod(new Vector3(side * 1.75f, 0.5f, -1.3f), new Vector3(side * 1.75f, 0.5f, 1.3f), 0.14f, trim));
                    AddChild(Shapes.Rod(new Vector3(side * 1.78f, 1.1f, -1.3f), new Vector3(side * 1.78f, 1.1f, 1.3f), 0.08f, brass));
                }
                AddChild(Shapes.Box(new Vector3(0.5f, 0.06f, 0.04f), new Vector3(1.2f, 1.45f, -1.53f), _status));
                break;
            case SystemKind.LifeSupport:
                Solid(new Vector3(1.4f, 1.9f, 2.4f), new Vector3(0f, 0.95f, 0f), steel);
                AddChild(Shapes.Pill(0.3f, 2.2f, new Vector3(0.72f, 1.1f, -0.85f), Shapes.Steel("2c6552", 0.45f, 5f, 5f, rivets: false)));
                AddChild(Shapes.Cylinder(0.32f, 0.07f, new Vector3(0.72f, 0.7f, -0.85f), trim, 12));
                AddChild(Shapes.Cylinder(0.32f, 0.07f, new Vector3(0.72f, 1.5f, -0.85f), trim, 12));
                foreach (var height in new[] { 0.55f, 1.35f })
                {
                    var cowl = Shapes.Ring(0.27f, 0.36f, new Vector3(0.72f, height, 0.45f), trim);
                    cowl.RotationDegrees = new Vector3(0f, 0f, 90f);
                    AddChild(cowl);
                    var fan = new Node3D { Position = new Vector3(0.73f, height, 0.45f), RotationDegrees = new Vector3(0f, 0f, 90f) };
                    for (var i = 0; i < 5; i++)
                    {
                        var blade = new Node3D { RotationDegrees = new Vector3(0f, i * 72f, 0f) };
                        blade.AddChild(Shapes.Box(new Vector3(0.25f, 0.02f, 0.11f), new Vector3(0.14f, 0f, 0f), Shapes.Paint("7c8280", 0.85f, 0.35f)));
                        fan.AddChild(blade);
                    }
                    AddChild(fan);
                    _spinning.Add(fan);
                }
                AddChild(Shapes.Box(new Vector3(0.04f, 0.05f, 0.5f), new Vector3(0.72f, 1.8f, 0.45f), _status));
                break;
            case SystemKind.Sensors:
                Solid(new Vector3(1.6f, 1.1f, 0.9f), new Vector3(0f, 0.55f, 0f), dark);
                AddChild(Shapes.Box(new Vector3(1.5f, 0.95f, 0.14f), new Vector3(0f, 1.55f, -0.12f), dark));
                AddChild(Shapes.Screen(new Vector2(0.78f, 0.78f), new Vector3(-0.3f, 1.55f, -0.04f), "4fe0b0", 2, 2f));
                AddChild(Shapes.Screen(new Vector2(0.5f, 0.36f), new Vector3(0.42f, 1.75f, -0.04f), "4fe0b0", 1, 4f));
                AddChild(Shapes.Screen(new Vector2(0.5f, 0.36f), new Vector3(0.42f, 1.34f, -0.04f), "e0a24f", 0, 5f));
                AddChild(Shapes.Box(new Vector3(0.4f, 0.04f, 0.04f), new Vector3(0f, 1.08f, 0.44f), _status));
                break;
            case SystemKind.Helm:
                Solid(new Vector3(2.2f, 0.9f, 0.8f), new Vector3(0f, 0.45f, 0f), dark);
                AddChild(Shapes.BoxCollider(new Vector3(2.2f, 0.5f, 0.3f), new Vector3(0f, 1.15f, -0.1f)));
                AddChild(Shapes.Box(new Vector3(0.4f, 0.04f, 0.04f), new Vector3(0.7f, 0.94f, 0.38f), _status));
                foreach (var x in new[] { -0.72f, 0.72f })
                {
                    var tilt = new Node3D { Position = new Vector3(x, 1.02f, 0.02f), RotationDegrees = new Vector3(-50f, 0f, 0f) };
                    tilt.AddChild(Shapes.Box(new Vector3(0.66f, 0.46f, 0.12f), Vector3.Zero, dark));
                    tilt.AddChild(Shapes.Screen(new Vector2(0.56f, 0.36f), new Vector3(0f, 0f, 0.065f), x < 0f ? "4fe0b0" : "e0a24f", x < 0f ? 1 : 0, 3f + x));
                    AddChild(tilt);
                }
                foreach (var side in new[] { -0.17f, 0.17f })
                {
                    AddChild(Shapes.Rod(new Vector3(side, 0.88f, 0.26f), new Vector3(side, 1.08f, 0.36f), 0.028f, dark));
                    AddChild(Shapes.Pill(0.032f, 0.15f, new Vector3(side, 1.12f, 0.37f), brass));
                    AddChild(Shapes.Box(new Vector3(0.02f, 0.02f, 0.02f), new Vector3(side, 1.2f, 0.37f), Shapes.Glow("ff7a30", 2f)));
                }
                AddChild(Shapes.Box(new Vector3(0.24f, 0.04f, 0.16f), new Vector3(0f, 0.92f, 0.24f), trim));
                break;
            default:
                Solid(new Vector3(0.7f, 1f, 0.7f), new Vector3(0f, 0.5f, 0f), dark);
                foreach (var (x, z) in new[] { (0.27f, 0.27f), (-0.27f, 0.27f), (0.27f, -0.27f), (-0.27f, -0.27f) })
                {
                    AddChild(Shapes.Rod(new Vector3(x, 1f, z), new Vector3(x, 1.7f, z), 0.035f, trim));
                }
                AddChild(Shapes.Box(new Vector3(0.7f, 0.12f, 0.7f), new Vector3(0f, 1.74f, 0f), dark));
                AddChild(Shapes.Ball(0.1f, new Vector3(0f, 1.34f, 0f), _status));
                var ring = Shapes.Ring(0.17f, 0.23f, new Vector3(0f, 1.34f, 0f), brass);
                ring.RotationDegrees = new Vector3(35f, 0f, 0f);
                AddChild(ring);
                _spinning.Add(ring);
                break;
        }
        _smoke = new CpuParticles3D
        {
            Position = new Vector3(0f, 1.2f, 0f),
            Amount = 24,
            Lifetime = 1.6,
            Emitting = false,
            Gravity = new Vector3(0f, 0.8f, 0f),
            Spread = 60f,
            InitialVelocityMin = 0.3f,
            InitialVelocityMax = 0.8f,
            Mesh = new BoxMesh { Size = Vector3.One * 0.12f, Material = Shapes.Paint("16181a", 0f, 1f) }
        };
        AddChild(_smoke);
    }

    public override void _Process(double delta)
    {
        var working = _ship.Working(System);
        var color = !System.Intact ? new Color("ff2a1a") : !working ? new Color("30261c") : System.Integrity < 0.95f ? new Color("ffb028") : Calm;
        foreach (var arc in _arcs)
        {
            arc.Visible = working && GD.Randf() > 0.6f;
        }
        if (working && System.Def.Kind == SystemKind.Reactor)
        {
            color = color.Lerp(new Color("ff2a1a"), _ship.ReactorHeat);
        }
        _status.Emission = color;
        _status.AlbedoColor = color;
        _smoke.Emitting = !System.Intact;
        _plasma.EmissionEnergyMultiplier = working ? 0.9f + 2.2f * Mathf.Abs(_ship.Voyage.Throttle) + 0.2f * Mathf.Sin((float)_time * 7f) : 0.05f;
        if (_halo is not null)
        {
            _halo.LightColor = color;
            _halo.LightEnergy = working ? 1.3f + 0.25f * Mathf.Sin((float)_time * 2.1f) + 2f * _ship.ReactorHeat : 0.1f;
        }
        if (working)
        {
            var pace = System.Def.Kind == SystemKind.Engine ? 2.5f + 9f * Mathf.Abs(_ship.Voyage.Throttle) : 5f;
            _time += delta * (System.Def.Kind == SystemKind.Engine ? pace * 0.5f : 1f);
            foreach (var part in _spinning)
            {
                part.RotateObjectLocal(Vector3.Up, (float)delta * pace);
            }
            for (var i = 0; i < _coils.Count; i++)
            {
                _coils[i].Position = _coils[i].Position with { Z = -1.1f + i * 0.55f + 0.09f * Mathf.Sin((float)_time * 3f + i * Mathf.Pi * 0.4f) };
            }
        }
    }

    private Color Calm => System.Def.Kind == SystemKind.Reactor && _ship.Layout == ShipLayout.Manta ? new Color("a24dff") : new Color("49e08a");

    private void Arcs()
    {
        for (var i = 0; i < 6; i++)
        {
            var arc = new Node3D { Position = new Vector3(0f, 0.8f, 0f), RotationDegrees = new Vector3(0f, i * 60f + 15f, 0f) };
            var from = new Vector3(0.46f, 0f, 0f);
            for (var step = 1; step <= 6; step++)
            {
                var to = new Vector3(0.5f + 0.14f * GD.Randf(), step * 0.2f, GD.Randf() * 0.3f - 0.15f);
                arc.AddChild(Shapes.Rod(from, to, 0.012f, _status, 4));
                from = to;
            }
            AddChild(arc);
            _arcs.Add(arc);
        }
    }

    private void Solid(Vector3 size, Vector3 position, Material material)
    {
        AddChild(Shapes.Box(size, position, material));
        AddChild(Shapes.BoxCollider(size, position));
    }
}

public partial class BreachNode : Area3D
{
    private readonly StandardMaterial3D _rim = Shapes.Glow("ff6a1a", 5f);
    private CpuParticles3D _air = null!;
    private OmniLight3D _spark = null!;
    private MeshInstance3D _patch = null!;
    private float _heat = 1f;
    private float _welding;

    public Breach Breach { get; private set; } = null!;

    public void Build(Breach breach)
    {
        Breach = breach;
        var normal = ShipLayout.InwardNormal(breach.Face).ToGodot();
        Transform = new Transform3D(Shapes.Facing(normal), breach.Position.ToGodot());
        CollisionLayer = Shapes.TargetLayer;
        CollisionMask = 0;
        Monitoring = false;
        AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = breach.Radius + 0.25f } });
        var space = new StandardMaterial3D { AlbedoColor = Colors.Black, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        AddChild(Shapes.Cylinder(breach.Radius, 0.04f, new Vector3(0f, 0.01f, 0f), space, 9));
        var shard = Shapes.Paint("33383c", 0.8f, 0.4f);
        for (var i = 0; i < 9; i++)
        {
            var angle = Mathf.Tau * i / 9f;
            var length = breach.Radius * (0.45f + 0.35f * GD.Randf());
            var blade = new MeshInstance3D
            {
                Mesh = new PrismMesh { Size = new Vector3(breach.Radius * 0.7f, length, 0.05f) },
                MaterialOverride = i % 3 == 0 ? _rim : shard,
                Transform = new Transform3D(
                    new Basis(Vector3.Up, angle) * new Basis(Vector3.Right, -0.5f - GD.Randf() * 0.6f),
                    new Vector3(Mathf.Sin(angle), 0.1f, Mathf.Cos(angle)) * breach.Radius)
            };
            AddChild(blade);
        }
        _air = new CpuParticles3D
        {
            Amount = 160,
            Lifetime = 0.7,
            LocalCoords = true,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(2f, 1.3f, 2f),
            Position = new Vector3(0f, 1.5f, 0f),
            Direction = Vector3.Down,
            Spread = 5f,
            Gravity = Vector3.Down * 6f,
            RadialAccelMin = -14f,
            RadialAccelMax = -8f,
            Mesh = new BoxMesh
            {
                Size = new Vector3(0.012f, 0.16f, 0.012f),
                Material = new StandardMaterial3D
                {
                    AlbedoColor = new Color(0.85f, 0.92f, 1f, 0.35f),
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
                }
            }
        };
        AddChild(_air);
        _spark = new OmniLight3D { Position = new Vector3(0f, 0.4f, 0f), OmniRange = 5f, LightColor = new Color("ff7a2a"), LightEnergy = 4f };
        AddChild(_spark);
        _patch = Shapes.Cylinder(breach.Radius * 1.15f, 0.08f, new Vector3(0f, 0.05f, 0f), Shapes.Paint("59605f", 0.8f, 0.4f), 6);
        _patch.Visible = false;
        AddChild(_patch);
    }

    public void ShowWelding() => _welding = 0.12f;

    public void Seal()
    {
        CollisionLayer = 0;
        _air.Emitting = false;
        _patch.Visible = true;
        _patch.Scale = Vector3.One;
    }

    public override void _Process(double delta)
    {
        _heat = Mathf.Max(0f, _heat - (float)delta / 6f);
        _welding = Mathf.Max(0f, _welding - (float)delta);
        _rim.EmissionEnergyMultiplier = 5f * _heat;
        _spark.LightColor = _welding > 0f ? new Color("9fd4ff") : new Color("ff7a2a");
        _spark.LightEnergy = _welding > 0f ? 3f + GD.Randf() * 5f : 4f * _heat;
        if (Breach.Sealed)
        {
            return;
        }
        _patch.Visible = Breach.WeldProgress > 0.02f;
        _patch.Scale = new Vector3(Breach.WeldProgress, 1f, Breach.WeldProgress).Clamp(Vector3.One * 0.02f, Vector3.One);
        _air.Emitting = Breach.VolumetricFlow > 0.2f;
    }
}

public partial class ConsoleNode : StaticBody3D
{
    public void Build(Vector3 position)
    {
        Position = position;
        CollisionLayer = Shapes.WorldLayer | Shapes.TargetLayer;
        CollisionMask = 0;
        AddChild(Shapes.Box(new Vector3(0.8f, 1.1f, 0.5f), new Vector3(0f, 0.55f, 0f), Shapes.Paint("202428", 0.5f, 0.6f)));
        AddChild(Shapes.Screen(new Vector2(0.7f, 0.45f), new Vector3(0f, 1.35f, 0.03f), "8fd0ff", 0, 8f, 2f));
        AddChild(Shapes.BoxCollider(new Vector3(0.8f, 1.6f, 0.5f), new Vector3(0f, 0.8f, 0f)));
    }
}

public partial class FireNode : Area3D
{
    private readonly CpuParticles3D _flame = new();
    private readonly CpuParticles3D _foam = new();
    private readonly OmniLight3D _glow = new();
    private float _foaming;

    public Fire Fire { get; private set; } = null!;

    public void Build(Fire fire)
    {
        Fire = fire;
        Position = fire.Position.ToGodot();
        CollisionLayer = Shapes.TargetLayer;
        CollisionMask = 0;
        Monitoring = false;
        AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius = 0.6f, Height = 1.6f }, Position = new Vector3(0f, 0.8f, 0f) });
        var colors = new Gradient();
        colors.SetColor(0, new Color(1f, 0.45f, 0.08f, 0.4f));
        colors.SetColor(1, new Color(0.12f, 0.03f, 0.01f, 0f));
        _flame.Amount = 48;
        _flame.Lifetime = 0.8;
        _flame.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
        _flame.EmissionBoxExtents = new Vector3(0.4f, 0.05f, 0.4f);
        _flame.Direction = Vector3.Up;
        _flame.Spread = 12f;
        _flame.Gravity = Vector3.Up * 2f;
        _flame.InitialVelocityMin = 0.8f;
        _flame.InitialVelocityMax = 1.7f;
        _flame.ColorRamp = colors;
        _flame.Mesh = Puff(0.2f, BaseMaterial3D.BlendModeEnum.Add);
        AddChild(_flame);
        _foam.Amount = 30;
        _foam.Lifetime = 0.6;
        _foam.Emitting = false;
        _foam.Position = new Vector3(0f, 0.6f, 0f);
        _foam.Spread = 180f;
        _foam.InitialVelocityMin = 0.6f;
        _foam.InitialVelocityMax = 1.4f;
        _foam.Color = new Color(0.8f, 0.86f, 0.9f, 0.35f);
        _foam.Mesh = Puff(0.22f, BaseMaterial3D.BlendModeEnum.Mix);
        AddChild(_foam);
        _glow.Position = new Vector3(0f, 0.9f, 0f);
        _glow.OmniRange = 6f;
        _glow.LightColor = new Color("ff8a2e");
        AddChild(_glow);
    }

    public void ShowFoam() => _foaming = 0.15f;

    public override void _Process(double delta)
    {
        _foaming = Mathf.Max(0f, _foaming - (float)delta);
        _foam.Emitting = _foaming > 0f;
        var size = 0.35f + 0.65f * Fire.Intensity;
        _flame.Scale = Vector3.One * size;
        _glow.LightEnergy = (1.5f + GD.Randf() * 0.9f) * size * 1.6f;
    }

    private static QuadMesh Puff(float size, BaseMaterial3D.BlendModeEnum blend)
    {
        var mist = Shapes.Mist(Colors.White);
        mist.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        mist.BlendMode = blend;
        return new QuadMesh { Size = Vector2.One * size * 3f, Material = mist };
    }
}

public partial class Crate : RigidBody3D
{
    public static readonly Vector3 Dimensions = Vector3.One * 0.6f;

    private readonly StandardMaterial3D _tag = Shapes.Glow("ffb030", 1.6f);
    private Ship _ship = null!;
    private PhysicsBody3D? _carrier;

    public int Id { get; private set; }
    public int Holder => Cargo.Holder;
    public bool Lost => Cargo.Lost;
    private Cargo Cargo => _ship.Cargo[Id];

    public void Build(Ship ship, int id)
    {
        _ship = ship;
        Id = id;
        Position = Cargo.Position.ToGodot();
        Mass = 15f;
        GravityScale = 0f;
        CanSleep = false;
        ContinuousCd = true;
        LinearDamp = 0.05f;
        AngularDamp = 0.2f;
        ShowLost();
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.35f, Bounce = 0.1f };
        var coat = Shapes.Steel(id % 2 == 0 ? "b0682c" : "8a918c", 0.3f, 5f, 5f, anchored: false, rivets: false, metal: 0.25f);
        var frame = Shapes.Steel("343b3e", 0.35f, 5f, 5f, anchored: false, rivets: false);
        AddChild(Shapes.Box(Dimensions * 0.95f, Vector3.Zero, coat));
        foreach (var (a, b) in new[] { (-1f, -1f), (-1f, 1f), (1f, -1f), (1f, 1f) })
        {
            AddChild(Shapes.Box(new Vector3(0.6f, 0.07f, 0.07f), new Vector3(0f, a * 0.268f, b * 0.268f), frame));
            AddChild(Shapes.Box(new Vector3(0.07f, 0.6f, 0.07f), new Vector3(a * 0.268f, 0f, b * 0.268f), frame));
            AddChild(Shapes.Box(new Vector3(0.07f, 0.07f, 0.6f), new Vector3(a * 0.268f, b * 0.268f, 0f), frame));
        }
        AddChild(Shapes.Stencil($"ST-{id + 1:00}", new Vector3(0f, 0.02f, 0.288f), Vector3.Zero, 34, "1a140a"));
        AddChild(Shapes.Stencil($"ST-{id + 1:00}", new Vector3(0.288f, 0.02f, 0f), new Vector3(0f, 90f, 0f), 34, "1a140a"));
        foreach (var side in new[] { -0.302f, 0.302f })
        {
            AddChild(Shapes.Box(new Vector3(0.26f, 0.03f, 0.012f), new Vector3(0f, 0.268f, side), _tag));
            AddChild(Shapes.Box(new Vector3(0.012f, 0.03f, 0.26f), new Vector3(side, 0.268f, 0f), _tag));
        }
        AddChild(Shapes.Stencil("FRÁGIL", new Vector3(0f, -0.12f, 0.288f), Vector3.Zero, 20, "5a120a"));
        AddChild(Shapes.BoxCollider(Dimensions, Vector3.Zero));
    }

    public void Paint(Color color)
    {
        _tag.AlbedoColor = color;
        _tag.Emission = color;
    }

    public void Report()
    {
        Cargo.Position = GlobalPosition.ToSim();
        Cargo.Turn = GlobalBasis.GetRotationQuaternion().ToSim();
    }

    public void Follow(PhysicsBody3D? carrier)
    {
        if (_carrier == carrier)
        {
            return;
        }
        if (IsInstanceValid(_carrier))
        {
            RemoveCollisionExceptionWith(_carrier);
        }
        _carrier = carrier;
        if (carrier is not null)
        {
            AddCollisionExceptionWith(carrier);
        }
    }

    public void ReturnHome() => Place(_ship.Layout.DockSpots[Id].ToGodot());

    public void Place(Vector3 position)
    {
        GlobalTransform = new Transform3D(Basis.Identity, position);
        LinearVelocity = Vector3.Zero;
        AngularVelocity = Vector3.Zero;
    }

    public void BecomeMirror()
    {
        FreezeMode = FreezeModeEnum.Kinematic;
        Freeze = true;
    }

    private void ShowLost()
    {
        Visible = !Lost;
        CollisionLayer = Lost ? 0 : Shapes.LooseLayer | Shapes.TargetLayer;
        CollisionMask = Lost ? 0 : Shapes.Hard | Shapes.LooseLayer | Shapes.PlayerLayer | Shapes.DebrisLayer;
        if (Lost)
        {
            LinearVelocity = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Visible == Lost)
        {
            ShowLost();
        }
        if (!Freeze || Lost)
        {
            return;
        }
        var goal = Cargo.Position.ToGodot();
        var weight = GlobalPosition.DistanceTo(goal) > 3f ? 1f : Mathf.Min(1f, (float)delta * 18f);
        GlobalTransform = new Transform3D(
            new Basis(GlobalBasis.GetRotationQuaternion().Slerp(Cargo.Turn.ToGodot(), weight)),
            GlobalPosition.Lerp(goal, weight));
    }
}
