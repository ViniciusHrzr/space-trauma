using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class TurretView : Node3D
{
    private readonly Node3D _ring = new();
    private readonly Node3D _cradle = new();
    private readonly Node3D[] _barrels = [new(), new()];
    private readonly MeshInstance3D[] _flashes = new MeshInstance3D[2];
    private readonly float[] _kick = new float[2];
    private Ship _ship = null!;
    private float _yaw;
    private float _pitch;
    private int _fired;

    public Vector3? Held { get; set; }
    public event Action? Fired;

    public void Build(Ship ship)
    {
        _ship = ship;
        _fired = ship.Turret.Fired;
        Position = ship.Layout.Turret.ToGodot();
        var plate = Shapes.Steel("5a6b80", 0.35f, 3f, 3f, rivets: false);
        var dark = Shapes.Steel("262c32", 0.5f, 4f, 3f, rivets: false);
        AddChild(Shapes.Cylinder(1.5f, 0.5f, new Vector3(0f, -2.35f, 0f), dark, 20));
        AddChild(Shapes.Cone(0.75f, 1.2f, 1.2f, new Vector3(0f, -1.5f, 0f), plate, 16));
        AddChild(_ring);
        _ring.AddChild(Shapes.Cylinder(0.95f, 0.3f, new Vector3(0f, -0.85f, 0f), dark, 16));
        _ring.AddChild(_cradle);
        _cradle.AddChild(Shapes.Box(new Vector3(1.1f, 0.35f, 1.3f), new Vector3(0f, -0.62f, 0.2f), plate));
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            _cradle.AddChild(_barrels[i]);
            _barrels[i].Position = new Vector3(side * Tuning.CannonGauge, -0.55f, 0f);
            _barrels[i].AddChild(Shapes.Box(new Vector3(0.3f, 0.42f, 6f), new Vector3(0f, 0f, -2.2f), plate));
            _barrels[i].AddChild(Shapes.Box(new Vector3(0.4f, 0.52f, 1.2f), new Vector3(0f, 0f, 0.3f), dark));
            _flashes[i] = Shapes.Ball(0.32f, new Vector3(0f, 0f, -5.4f), Shapes.Glow("ffd890", 8f), 8);
            _flashes[i].Scale = new Vector3(1f, 1f, 2.4f);
            _flashes[i].Visible = false;
            _barrels[i].AddChild(_flashes[i]);
        }
        foreach (var part in FindChildren("*", "GeometryInstance3D", true, false).Cast<GeometryInstance3D>())
        {
            part.Layers = HullView.HullLayer;
        }
    }

    public override void _Process(double delta)
    {
        var step = (float)delta;
        var turret = _ship.Turret;
        var facing = Held ?? (turret.Gunner == 0
            ? Vector3.Forward
            : Turret.Reach(System.Numerics.Vector3.Transform(turret.Aim, System.Numerics.Quaternion.Conjugate(_ship.Voyage.Attitude))).ToGodot());
        var weight = Held is not null ? 1f : Mathf.Min(1f, step * (turret.Gunner == 0 ? 1.5f : 12f));
        _yaw = Mathf.LerpAngle(_yaw, Mathf.Atan2(-facing.X, -facing.Z), weight);
        _pitch = Mathf.Lerp(_pitch, Mathf.Asin(Mathf.Clamp(facing.Y, -1f, 1f)), weight);
        _ring.Rotation = new Vector3(0f, _yaw, 0f);
        _cradle.Rotation = new Vector3(_pitch, 0f, 0f);
        if (turret.Fired != _fired)
        {
            if (turret.Fired > _fired)
            {
                _kick[(turret.Fired + 1) % 2] = 1f;
                Fired?.Invoke();
            }
            _fired = turret.Fired;
        }
        for (var i = 0; i < 2; i++)
        {
            _kick[i] = Mathf.MoveToward(_kick[i], 0f, step * 5f);
            _barrels[i].Position = _barrels[i].Position with { Z = _kick[i] * _kick[i] * 0.5f };
            _flashes[i].Visible = _kick[i] > 0.7f;
        }
    }
}
