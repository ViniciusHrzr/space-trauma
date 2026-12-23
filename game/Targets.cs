using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class DoorNode : StaticBody3D
{
    private MeshInstance3D _leaf = null!;
    private Vector3 _slide;
    private bool _wasOpen;

    public Door Door { get; private set; } = null!;

    public void Build(Door door)
    {
        Door = door;
        var def = door.Def;
        var size = def.IsHatch
            ? new Vector3(def.Size.X, 0.16f, def.Size.Y)
            : new Vector3(def.Size.X, def.Size.Y, 0.16f);
        Position = def.Center.ToGodot();
        CollisionLayer = Shapes.WorldLayer | Shapes.TargetLayer;
        CollisionMask = 0;
        _slide = Vector3.Right * (def.Size.X * 0.93f * (def.IsHatch ? -Mathf.Sign(def.Center.X) : 1f));
        _leaf = Shapes.Box(size, Vector3.Zero, Shapes.Paint("7a5a22", 0.6f, 0.5f));
        _leaf.AddChild(Shapes.Box(size * new Vector3(0.9f, def.IsHatch ? 1.2f : 0.08f, def.IsHatch ? 0.08f : 1.2f), Vector3.Zero, Shapes.Paint("1b1b1b")));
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
            ApplyCollision();
        }
        _leaf.Position = _leaf.Position.MoveToward(Door.Open ? _slide : Vector3.Zero, (float)delta * 4f);
    }

    private void ApplyCollision() =>
        CollisionLayer = Door.Open ? Shapes.TargetLayer : Shapes.WorldLayer | Shapes.TargetLayer;
}

public partial class MachineNode : StaticBody3D
{
    private readonly StandardMaterial3D _status = Shapes.Glow("49e08a", 2f);
    private readonly List<Node3D> _spinning = [];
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
        var steel = Shapes.Paint("4a4f52", 0.7f, 0.5f);
        var dark = Shapes.Paint("202428", 0.5f, 0.6f);
        switch (system.Def.Kind)
        {
            case SystemKind.Reactor:
                Solid(new Vector3(2.2f, 0.4f, 2.2f), new Vector3(0f, 0.2f, 0f), dark);
                AddChild(Shapes.Cylinder(0.75f, 2.1f, new Vector3(0f, 1.35f, 0f), steel));
                AddChild(Shapes.Cylinder(0.8f, 0.25f, new Vector3(0f, 1.4f, 0f), _status));
                AddChild(Shapes.BoxCollider(new Vector3(1.5f, 2.2f, 1.5f), new Vector3(0f, 1.3f, 0f)));
                break;
            case SystemKind.Engine:
                Solid(new Vector3(3.4f, 1.7f, 3f), new Vector3(0f, 0.85f, 0f), steel);
                var turbine = Shapes.Cylinder(0.6f, 0.3f, new Vector3(0f, 1f, -1.6f), dark, 6);
                turbine.RotationDegrees = new Vector3(90f, 0f, 0f);
                AddChild(turbine);
                _spinning.Add(turbine);
                AddChild(Shapes.Box(new Vector3(2.4f, 0.1f, 0.1f), new Vector3(0f, 1.75f, -1.4f), _status));
                break;
            case SystemKind.LifeSupport:
                Solid(new Vector3(1.4f, 1.9f, 2.4f), new Vector3(0f, 0.95f, 0f), steel);
                AddChild(Shapes.Cylinder(0.35f, 2.2f, new Vector3(0.75f, 1.1f, -0.7f), dark));
                AddChild(Shapes.Box(new Vector3(0.06f, 0.1f, 1f), new Vector3(0.72f, 1.5f, 0.5f), _status));
                break;
            case SystemKind.Sensors:
                Solid(new Vector3(1.6f, 1.1f, 0.9f), new Vector3(0f, 0.55f, 0f), dark);
                AddChild(Shapes.Box(new Vector3(1.3f, 0.7f, 0.05f), new Vector3(0f, 1.5f, -0.1f), _status));
                break;
            case SystemKind.Helm:
                Solid(new Vector3(2.2f, 0.9f, 0.8f), new Vector3(0f, 0.45f, 0f), dark);
                AddChild(Shapes.Box(new Vector3(1.8f, 0.05f, 0.4f), new Vector3(0f, 0.95f, 0f), _status));
                break;
            default:
                Solid(new Vector3(0.7f, 1f, 0.7f), new Vector3(0f, 0.5f, 0f), dark);
                var ring = Shapes.Cylinder(0.28f, 0.12f, new Vector3(0f, 1.15f, 0f), _status, 6);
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
        var color = !System.Intact ? new Color("ff2a1a") : !working ? new Color("30261c") : System.Integrity < 0.95f ? new Color("ffb028") : new Color("49e08a");
        if (working && System.Def.Kind == SystemKind.Reactor)
        {
            color = color.Lerp(new Color("ff2a1a"), _ship.ReactorHeat);
        }
        _status.Emission = color;
        _status.AlbedoColor = color;
        _smoke.Emitting = !System.Intact;
        if (working)
        {
            foreach (var part in _spinning)
            {
                part.RotateObjectLocal(Vector3.Up, (float)delta * 5f);
            }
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
        AddChild(Shapes.Box(new Vector3(0.7f, 0.45f, 0.05f), new Vector3(0f, 1.35f, 0f), Shapes.Glow("8fd0ff", 2f)));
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

    private static BoxMesh Puff(float size, BaseMaterial3D.BlendModeEnum blend) => new()
    {
        Size = Vector3.One * size,
        Material = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            BlendMode = blend
        }
    };
}

public partial class Crate : RigidBody3D
{
    public static readonly Vector3 Dimensions = Vector3.One * 0.6f;

    private Vector3 _goal;
    private Quaternion _turn = Quaternion.Identity;
    private Vector3 _home;

    public int Id { get; private set; }
    public int Holder { get; set; }
    public bool Lost { get; private set; }

    public void Build(int id, Vector3 position)
    {
        Id = id;
        _home = position;
        _goal = position;
        Position = position;
        Mass = 15f;
        GravityScale = 0f;
        CanSleep = false;
        ContinuousCd = true;
        LinearDamp = 0.05f;
        AngularDamp = 0.2f;
        SetLost(false);
        PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.35f, Bounce = 0.1f };
        AddChild(Shapes.Box(Dimensions, Vector3.Zero, Shapes.Paint("6d5b32", 0.2f, 0.8f)));
        AddChild(Shapes.Box(Dimensions * new Vector3(1.03f, 0.16f, 1.03f), Vector3.Zero, Shapes.Paint("23211d")));
        AddChild(Shapes.BoxCollider(Dimensions, Vector3.Zero));
    }

    public void SetLost(bool lost)
    {
        Lost = lost;
        Visible = !lost;
        CollisionLayer = lost ? 0 : Shapes.LooseLayer | Shapes.TargetLayer;
        CollisionMask = lost ? 0 : Shapes.WorldLayer | Shapes.LooseLayer | Shapes.PlayerLayer;
        if (lost)
        {
            Holder = 0;
            LinearVelocity = Vector3.Zero;
            AngularVelocity = Vector3.Zero;
        }
    }

    public void ReturnHome()
    {
        SetLost(false);
        Holder = 0;
        GlobalTransform = new Transform3D(Basis.Identity, _home);
        LinearVelocity = Vector3.Zero;
        AngularVelocity = Vector3.Zero;
    }

    public void BecomeMirror()
    {
        FreezeMode = FreezeModeEnum.Kinematic;
        Freeze = true;
    }

    public void Mirror(Vector3 position, Quaternion turn, int holder, bool lost)
    {
        _goal = position;
        _turn = turn;
        Holder = holder;
        if (lost != Lost)
        {
            SetLost(lost);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Freeze || Lost)
        {
            return;
        }
        var weight = GlobalPosition.DistanceTo(_goal) > 3f ? 1f : Mathf.Min(1f, (float)delta * 18f);
        GlobalTransform = new Transform3D(
            new Basis(GlobalBasis.GetRotationQuaternion().Slerp(_turn, weight)),
            GlobalPosition.Lerp(_goal, weight));
    }
}
