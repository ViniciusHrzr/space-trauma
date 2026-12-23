using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class CombatView : Node3D
{
    private readonly Dictionary<int, Raider> _raiders = [];
    private readonly Dictionary<int, MeshInstance3D> _bolts = [];
    private readonly StandardMaterial3D _ours = SpaceView.Beam("ffe27a", 5f);
    private readonly StandardMaterial3D _theirs = SpaceView.Beam("ff3a28", 6f);
    private Ship _ship = null!;

    public int Raiders => _raiders.Count;
    public int Bolts => _bolts.Count;
    public event Action? Burst;

    public void Build(Ship ship) => _ship = ship;

    public Vector3? Place(int id) => _raiders.TryGetValue(id, out var raider) ? raider.Position : null;

    public override void _Process(double delta)
    {
        var step = (float)delta;
        foreach (var hostile in _ship.Hostiles)
        {
            if (!_raiders.TryGetValue(hostile.Id, out var raider))
            {
                raider = new Raider();
                raider.Build(hostile);
                AddChild(raider);
                _raiders[hostile.Id] = raider;
            }
            if (raider.Follow(hostile, _ship.Voyage.Position.ToGodot(), step))
            {
                Burst?.Invoke();
            }
        }
        foreach (var id in _raiders.Keys.Where(id => _ship.Hostiles.All(hostile => hostile.Id != id)).ToArray())
        {
            _raiders[id].QueueFree();
            _raiders.Remove(id);
        }
        foreach (var shot in _ship.Shots)
        {
            var place = shot.Position.ToGodot();
            if (!_bolts.TryGetValue(shot.Id, out var bolt))
            {
                bolt = SpaceView.Mark(Shapes.Box(shot.Hostile ? new Vector3(0.45f, 4f, 0.45f) : new Vector3(0.22f, 5f, 0.22f), place, shot.Hostile ? _theirs : _ours));
                AddChild(bolt);
                _bolts[shot.Id] = bolt;
            }
            var next = bolt.Position + shot.Velocity.ToGodot() * step;
            var along = shot.Velocity - _ship.Voyage.Velocity;
            bolt.Transform = new Transform3D(
                Shapes.Facing(along.LengthSquared() > 1f ? along.ToGodot().Normalized() : Vector3.Up),
                next.DistanceTo(place) > 40f ? place : next.Lerp(place, Mathf.Min(1f, step * 10f)));
        }
        foreach (var id in _bolts.Keys.Where(id => _ship.Shots.All(shot => shot.Id != id)).ToArray())
        {
            _bolts[id].QueueFree();
            _bolts.Remove(id);
        }
    }
}

public partial class Raider : Node3D
{
    private readonly Node3D _body = new();
    private readonly StandardMaterial3D _heart = SpaceView.Beam("ff3422", 5f);
    private readonly StandardMaterial3D _shell = SpaceView.Matter("8c1428", 0.55f);
    private readonly OmniLight3D _glow = new() { OmniRange = 30f, LightEnergy = 3f, LightColor = new Color("ff4030"), LightCullMask = SpaceView.SpaceLayer };
    private readonly MeshInstance3D _blast = SpaceView.Mark(Shapes.Ball(1f, Vector3.Zero, SpaceView.Beam("ffb060", 9f), 14));
    private readonly CpuParticles3D _debris = Shapes.Burst(46, 1.5f, 34f, 0.55f, SpaceView.Beam("ff7a3a", 5f), Vector3.Zero);
    private float _health = 1f;
    private float _flash;
    private float _death;
    private double _time;

    public void Build(Hostile hostile)
    {
        Position = hostile.Position.ToGodot();
        _shell.EmissionEnabled = true;
        _shell.Emission = new Color("c01830");
        _shell.EmissionEnergyMultiplier = 0.12f;
        AddChild(_body);
        var hull = Shapes.Ball(1.9f, Vector3.Zero, _shell, 9);
        hull.Scale = new Vector3(1f, 0.82f, 1.15f);
        var tail = Shapes.Cone(0.25f, 1.45f, 3.4f, new Vector3(0f, -0.1f, 2.4f), _shell, 6);
        tail.RotationDegrees = new Vector3(90f, 0f, 0f);
        var eye = Shapes.Ball(0.95f, new Vector3(0f, 0.1f, -1.55f), _heart, 14);
        eye.Scale = new Vector3(1.15f, 0.75f, 0.8f);
        foreach (var part in new[] { hull, tail, eye })
        {
            _body.AddChild(part);
        }
        for (var i = 0; i < 5; i++)
        {
            var around = i * Mathf.Tau / 5f + 0.3f;
            var out0 = new Vector3(Mathf.Cos(around), Mathf.Sin(around), 0f);
            _body.AddChild(Shapes.Rod(out0 * 1.3f + Vector3.Back * 0.9f, out0 * 2.5f + Vector3.Back * 4.6f, 0.16f, _shell, 5));
        }
        foreach (var part in _body.GetChildren().OfType<GeometryInstance3D>())
        {
            SpaceView.Mark(part);
        }
        _body.AddChild(_glow);
        _blast.Visible = false;
        AddChild(_blast);
        _debris.Spread = 180f;
        AddChild(SpaceView.Mark(_debris));
    }

    public bool Follow(Hostile hostile, Vector3 prey, float step)
    {
        _time += step;
        var place = hostile.Position.ToGodot();
        var next = Position + hostile.Velocity.ToGodot() * step;
        Position = next.DistanceTo(place) > 40f ? place : next.Lerp(place, Mathf.Min(1f, step * 10f));
        if (hostile.Health < _health)
        {
            _flash = 1f;
        }
        _health = hostile.Health;
        _flash = Mathf.MoveToward(_flash, 0f, step * 6f);
        _heart.EmissionEnergyMultiplier = 4f + Mathf.Sin((float)_time * 5f) + _flash * 14f;
        _shell.EmissionEnergyMultiplier = 0.12f + _flash * 3f;
        if (hostile.Alive)
        {
            var toward = prey - Position;
            if (toward.LengthSquared() > 1f)
            {
                var up = Mathf.Abs(toward.Normalized().Y) > 0.98f ? Vector3.Right : Vector3.Up;
                _body.Quaternion = _body.Quaternion.Slerp(Basis.LookingAt(toward, up).GetRotationQuaternion(), Mathf.Min(1f, step * 5f)).Normalized();
            }
            return false;
        }
        var began = _death == 0f;
        if (began)
        {
            _body.Visible = false;
            _debris.Emitting = true;
            _blast.Visible = true;
        }
        _death += step;
        var size = 9f * Mathf.Sqrt(Mathf.Min(1f, _death / 0.35f)) * Mathf.Max(0f, 1f - Mathf.Max(0f, _death - 0.2f) / 0.4f);
        _blast.Scale = Vector3.One * Mathf.Max(0.01f, size);
        _blast.Visible = size > 0.05f;
        return began;
    }
}
