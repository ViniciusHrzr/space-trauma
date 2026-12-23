using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Lamp : Node3D
{
    private const float Length = 0.3f;

    private readonly Node3D _pivot = new();
    private readonly StandardMaterial3D _bulb = Shapes.Glow("ffd6a0", 3f);
    private readonly OmniLight3D _light = new();
    private Ship _ship = null!;
    private RoomId _room;
    private Vector3 _hang = Vector3.Down;
    private Vector3 _swing;

    public void Build(Ship ship, RoomId room, Vector3 position)
    {
        _ship = ship;
        _room = room;
        Position = position;
        var shell = Shapes.Steel("5a6265", 0.3f, 5f, 5f, anchored: false, rivets: false);
        AddChild(Shapes.Box(new Vector3(0.26f, 0.05f, 0.7f), new Vector3(0f, -0.02f, 0f), shell));
        AddChild(_pivot);
        foreach (var end in new[] { -0.3f, 0.3f })
        {
            _pivot.AddChild(Shapes.Rod(new Vector3(0f, 0f, end * 0.6f), new Vector3(0f, -Length, end), 0.012f, Shapes.Paint("15181a", 0.6f, 0.4f), 5));
        }
        _pivot.AddChild(Shapes.Box(new Vector3(0.34f, 0.07f, 1.1f), new Vector3(0f, -Length, 0f), shell));
        _pivot.AddChild(Shapes.Box(new Vector3(0.2f, 0.02f, 0.94f), new Vector3(0f, -Length - 0.04f, 0f), _bulb));
        foreach (var side in new[] { -1f, 1f })
        {
            var fin = Shapes.Box(new Vector3(0.12f, 0.02f, 1.1f), new Vector3(side * 0.2f, -Length - 0.03f, 0f), shell);
            fin.RotationDegrees = new Vector3(0f, 0f, side * -35f);
            _pivot.AddChild(fin);
        }
        _light.Position = new Vector3(0f, -Length - 0.22f, 0f);
        _light.OmniRange = 9.5f;
        _light.OmniAttenuation = 1.25f;
        _light.ShadowEnabled = true;
        _light.ShadowBias = 0.06f;
        _light.LightVolumetricFogEnergy = 2.2f;
        _light.LightSize = 0.05f;
        _pivot.AddChild(_light);
        _hang = new Vector3(GD.Randf() * 0.2f - 0.1f, -1f, GD.Randf() * 0.2f - 0.1f).Normalized();
    }

    public void Shine(Color color, float energy)
    {
        _light.LightColor = color;
        _light.LightEnergy = energy;
        _bulb.Emission = color;
        _bulb.EmissionEnergyMultiplier = energy * 1.5f;
    }

    public void Kick(Vector3 change) => _swing -= change * 1.6f;

    public override void _PhysicsProcess(double delta)
    {
        var step = (float)delta;
        var wind = _ship.WindAt(_room, GlobalPosition.ToSim()).ToGodot();
        var tremor = new Vector3(GD.Randf() - 0.5f, 0f, GD.Randf() - 0.5f) * 0.5f;
        var force = _ship.GravityIn(_room).ToGodot() + _ship.Drift.ToGodot() + wind * 0.25f + tremor;
        _swing += (force - _hang * force.Dot(_hang)) / Length * step;
        _swing *= 1f - 0.45f * step;
        _hang = (_hang + _swing.LimitLength(6f) * step).Normalized();
        if (_hang.Y > -0.2f)
        {
            _hang.Y = -0.2f;
            _hang = _hang.Normalized();
            _swing *= -0.3f;
        }
        _swing -= _hang * _swing.Dot(_hang);
        _pivot.Basis = Shapes.Facing(-_hang);
    }
}

public partial class Beacon : Node3D
{
    private readonly Node3D _head = new();
    private readonly SpotLight3D[] _beams = [new(), new()];
    private readonly StandardMaterial3D _dome = Shapes.Glow("ff1a0c", 0f);

    public bool Active { get; set; }

    public Beacon()
    {
        AddChild(Shapes.Box(new Vector3(0.34f, 0.08f, 0.24f), new Vector3(0f, 0.12f, 0f), Shapes.Paint("191b19", 0.6f, 0.6f)));
        AddChild(Shapes.Box(new Vector3(0.26f, 0.14f, 0.16f), new Vector3(0f, 0.02f, 0f), _dome));
        AddChild(_head);
        for (var i = 0; i < 2; i++)
        {
            _beams[i].RotationDegrees = new Vector3(-14f, i * 180f, 0f);
            _beams[i].SpotRange = 11f;
            _beams[i].SpotAngle = 27f;
            _beams[i].LightColor = new Color("ff2412");
            _beams[i].LightVolumetricFogEnergy = 5f;
            _head.AddChild(_beams[i]);
        }
    }

    public override void _Process(double delta)
    {
        _head.RotateY((float)delta * 4.4f);
        _dome.EmissionEnergyMultiplier = Active ? 5f : 0f;
        foreach (var beam in _beams)
        {
            beam.LightEnergy = Active ? 9f : 0f;
        }
    }
}
