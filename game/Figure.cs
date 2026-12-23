using Godot;

namespace SpaceTrauma.Game;

public enum Stance { Stand, Float, Climb, Hold, Pilot }

public readonly record struct Motion(Vector3 Velocity, Stance Stance, bool Working, bool Carrying, bool Down, float Pitch);

public partial class Figure : Node3D
{
    private readonly Node3D _hips = new();
    private readonly Node3D _spine = new();
    private readonly Node3D _neck = new();
    private readonly Node3D[] _thighs = [new(), new()];
    private readonly Node3D[] _shins = [new(), new()];
    private readonly Node3D[] _feet = [new(), new()];
    private readonly Node3D[] _arms = [new(), new()];
    private readonly Node3D[] _elbows = [new(), new()];
    private readonly Node3D _torch = new();
    private float _phase;
    private float _idle;
    private float _stride;
    private float _fallen;
    private float _lean;

    public event Action? Stepped;

    public float Phase => _phase;
    public float Stride => _stride;

    public Figure()
    {
        var suit = Shapes.Steel("7a4a22", 0.34f, 9f, 9f, anchored: false, metal: 0f, rivets: false);
        var dark = Shapes.Paint("1d1c19", 0.1f, 0.85f);
        var brass = Shapes.Steel("8a6a34", 0.45f, 9f, 9f, anchored: false, metal: 0.85f, rivets: false);
        var steel = Shapes.Steel("4c524e", 0.5f, 9f, 9f, anchored: false, metal: 0.7f, rivets: false);
        var visor = new StandardMaterial3D
        {
            AlbedoColor = new Color("0b1a18"),
            Metallic = 0.4f,
            Roughness = 0.08f,
            EmissionEnabled = true,
            Emission = new Color("2f8f78"),
            EmissionEnergyMultiplier = 0.35f
        };
        AddChild(_hips);
        _hips.Position = new Vector3(0f, -0.02f, 0f);
        _hips.AddChild(Shapes.Pill(0.19f, 0.42f, new Vector3(0f, 0f, 0f), suit));
        _hips.AddChild(Shapes.Cylinder(0.215f, 0.09f, new Vector3(0f, 0.08f, 0f), dark, 12));
        _hips.AddChild(Shapes.Box(new Vector3(0.12f, 0.13f, 0.08f), new Vector3(0.2f, 0.04f, -0.08f), dark));
        _hips.AddChild(Shapes.Box(new Vector3(0.12f, 0.13f, 0.08f), new Vector3(-0.2f, 0.04f, -0.08f), dark));
        _hips.AddChild(_spine);
        _spine.Position = new Vector3(0f, 0.12f, 0f);
        _spine.AddChild(Shapes.Pill(0.225f, 0.58f, new Vector3(0f, 0.2f, 0f), suit));
        _spine.AddChild(Shapes.Box(new Vector3(0.36f, 0.26f, 0.12f), new Vector3(0f, 0.27f, -0.17f), steel));
        _spine.AddChild(Shapes.Cylinder(0.045f, 0.03f, new Vector3(0.09f, 0.3f, -0.235f), brass));
        _spine.AddChild(Shapes.Box(new Vector3(0.05f, 0.025f, 0.02f), new Vector3(-0.09f, 0.32f, -0.235f), Shapes.Glow("ffb030", 2.5f)));
        foreach (var side in new[] { -1f, 1f })
        {
            _spine.AddChild(Shapes.Pill(0.1f, 0.6f, new Vector3(side * 0.115f, 0.22f, 0.26f), brass));
            _spine.AddChild(Shapes.Ball(0.13f, new Vector3(side * 0.27f, 0.38f, 0f), steel, 10));
            _spine.AddChild(Shapes.Rod(new Vector3(side * 0.13f, 0.5f, 0.26f), new Vector3(side * 0.15f, 0.62f, 0.05f), 0.025f, dark));
        }
        _spine.AddChild(Shapes.Ring(0.13f, 0.22f, new Vector3(0f, 0.49f, 0f), brass));
        _spine.AddChild(_neck);
        _neck.Position = new Vector3(0f, 0.5f, 0f);
        _neck.AddChild(Shapes.Ball(0.205f, new Vector3(0f, 0.15f, 0f), brass, 14));
        _neck.AddChild(Shapes.Ball(0.14f, new Vector3(0f, 0.15f, -0.095f), visor, 14));
        var frame = Shapes.Ring(0.12f, 0.155f, new Vector3(0f, 0.15f, -0.145f), steel);
        frame.RotationDegrees = new Vector3(90f, 0f, 0f);
        _neck.AddChild(frame);
        _neck.AddChild(Shapes.Box(new Vector3(0.015f, 0.26f, 0.02f), new Vector3(0f, 0.15f, -0.24f), steel));
        var light = Shapes.Cylinder(0.045f, 0.09f, new Vector3(0.17f, 0.3f, -0.05f), steel);
        light.RotationDegrees = new Vector3(90f, 0f, 0f);
        _neck.AddChild(light);
        _neck.AddChild(Shapes.Ball(0.036f, new Vector3(0.17f, 0.3f, -0.1f), Shapes.Glow("eaf4ff", 5f), 8));
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            _hips.AddChild(_thighs[i]);
            _thighs[i].Position = new Vector3(side * 0.12f, -0.08f, 0f);
            _thighs[i].AddChild(Shapes.Pill(0.105f, 0.44f, new Vector3(0f, -0.17f, 0f), suit));
            _thighs[i].AddChild(_shins[i]);
            _shins[i].Position = new Vector3(0f, -0.36f, 0f);
            _shins[i].AddChild(Shapes.Ball(0.1f, Vector3.Zero, steel, 8));
            _shins[i].AddChild(Shapes.Pill(0.09f, 0.4f, new Vector3(0f, -0.16f, 0f), suit));
            _shins[i].AddChild(_feet[i]);
            _feet[i].Position = new Vector3(0f, -0.34f, 0f);
            _feet[i].AddChild(Shapes.Box(new Vector3(0.17f, 0.12f, 0.32f), new Vector3(0f, 0.005f, -0.05f), dark));
            _feet[i].AddChild(Shapes.Box(new Vector3(0.19f, 0.035f, 0.35f), new Vector3(0f, -0.05f, -0.05f), steel));
            _spine.AddChild(_arms[i]);
            _arms[i].Position = new Vector3(side * 0.29f, 0.36f, 0f);
            _arms[i].AddChild(Shapes.Pill(0.078f, 0.36f, new Vector3(0f, -0.13f, 0f), suit));
            _arms[i].AddChild(_elbows[i]);
            _elbows[i].Position = new Vector3(0f, -0.28f, 0f);
            _elbows[i].AddChild(Shapes.Pill(0.07f, 0.33f, new Vector3(0f, -0.12f, 0f), suit));
            _elbows[i].AddChild(Shapes.Cylinder(0.083f, 0.05f, new Vector3(0f, -0.23f, 0f), brass));
            _elbows[i].AddChild(Shapes.Ball(0.078f, new Vector3(0f, -0.29f, 0f), dark, 8));
        }
        _elbows[1].AddChild(_torch);
        _torch.Position = new Vector3(0f, -0.33f, -0.03f);
        _torch.AddChild(Shapes.Cylinder(0.03f, 0.3f, new Vector3(0f, -0.1f, 0f), steel));
        _torch.AddChild(Shapes.Cone(0.03f, 0.012f, 0.1f, new Vector3(0f, -0.29f, 0f), brass));
        _torch.Visible = false;
    }

    public void Animate(Motion motion, float delta)
    {
        _idle += delta;
        var flat = new Vector3(motion.Velocity.X, 0f, motion.Velocity.Z);
        var speed = flat.Length();
        var walking = motion.Stance is Stance.Stand && !motion.Down && speed > 0.25f;
        _stride = Mathf.MoveToward(_stride, walking ? Mathf.Clamp(speed / 3.6f, 0.35f, 1.7f) : 0f, delta * 5f);
        var before = _phase;
        _phase += (motion.Stance == Stance.Climb ? Mathf.Abs(motion.Velocity.Y) * 3.4f : walking ? 4.2f + speed * 1.35f : 0f) * delta;
        if ((int)(before / Mathf.Pi) != (int)(_phase / Mathf.Pi) && (walking || motion.Stance == Stance.Climb))
        {
            Stepped?.Invoke();
        }
        _fallen = Mathf.MoveToward(_fallen, motion.Down ? 1f : 0f, delta * 1.8f);
        var drop = _fallen * _fallen * (3f - 2f * _fallen);
        Rotation = new Vector3(drop * Mathf.Pi * 0.5f, 0f, drop * 0.25f);
        Position = new Vector3(0f, -0.5f * drop, 0f);
        var running = Mathf.Clamp((_stride - 1f) / 0.55f, 0f, 1f);
        var backwards = motion.Velocity.Z > 0.3f && Mathf.Abs(motion.Velocity.Z) > Mathf.Abs(motion.Velocity.X) ? -1f : 1f;
        _lean = Mathf.Lerp(_lean, motion.Stance == Stance.Float ? 0.35f : (0.05f * _stride + 0.24f * running) * backwards, Mathf.Min(1f, delta * 6f));
        var side = Mathf.Clamp(motion.Velocity.X / 4f, -1f, 1f);
        var breath = Mathf.Sin(_idle * 1.7f);
        _hips.Position = new Vector3(0f, -0.02f + Mathf.Abs(Mathf.Sin(_phase)) * 0.055f * _stride - 0.05f * running, 0f);
        Turn(_hips, new Vector3(-_lean * 0.4f, Mathf.Sin(_phase) * 0.12f * _stride, -side * 0.06f + Mathf.Cos(_phase) * 0.035f * _stride), delta);
        Turn(_spine, new Vector3(-_lean * 0.7f - breath * 0.012f, -Mathf.Sin(_phase) * 0.2f * _stride, 0f), delta);
        Turn(_neck, new Vector3(Mathf.Clamp(motion.Pitch * 0.75f + _lean * 0.8f, -0.8f, 0.9f), 0f, 0f), delta);
        _torch.Visible = motion.Working;
        for (var i = 0; i < 2; i++)
        {
            Limbs(i, motion, running, backwards, breath, delta);
        }
    }

    private void Limbs(int i, Motion motion, float running, float backwards, float breath, float delta)
    {
        var side = i == 0 ? -1f : 1f;
        var swing = Mathf.Sin(_phase * backwards + (i == 0 ? 0f : Mathf.Pi));
        var lift = Mathf.Max(0f, Mathf.Cos(_phase * backwards + (i == 0 ? 0f : Mathf.Pi)));
        var reach = 0.42f * _stride + 0.2f * running;
        var thigh = new Vector3(swing * reach, 0f, side * 0.03f);
        var shin = new Vector3(-(0.1f + lift * (0.75f + 0.75f * running)) * Mathf.Min(1f, _stride * 1.2f) - 0.03f, 0f, 0f);
        var foot = new Vector3(-swing * 0.25f * _stride, 0f, 0f);
        var arm = new Vector3(-swing * reach * 0.95f + breath * 0.02f, 0f, side * (0.12f + 0.05f * running));
        var elbow = new Vector3(0.22f + 0.25f * _stride + 0.75f * running, 0f, 0f);
        switch (motion.Stance)
        {
            case Stance.Float:
                var wave = Mathf.Sin(_idle * 1.1f + i * 1.9f);
                thigh = new Vector3(0.35f + wave * 0.22f, 0f, side * 0.16f);
                shin = new Vector3(-0.75f + wave * 0.25f, 0f, 0f);
                foot = new Vector3(-0.5f, 0f, 0f);
                arm = new Vector3(0.55f + Mathf.Sin(_idle * 0.9f + i * 2.6f) * 0.4f, 0f, side * (0.7f + wave * 0.2f));
                elbow = new Vector3(0.6f + wave * 0.2f, 0f, 0f);
                break;
            case Stance.Climb:
                thigh = new Vector3(0.75f + swing * 0.5f, 0f, side * 0.1f);
                shin = new Vector3(-1.1f - swing * 0.35f, 0f, 0f);
                arm = new Vector3(2.2f - swing * 0.55f, 0f, side * 0.08f);
                elbow = new Vector3(0.55f + swing * 0.4f, 0f, 0f);
                break;
            case Stance.Hold:
                thigh = new Vector3(0.5f + i * 0.35f, 0f, side * 0.12f);
                shin = new Vector3(-0.9f, 0f, 0f);
                arm = new Vector3(1.75f, 0f, side * 0.35f);
                elbow = new Vector3(0.35f, 0f, 0f);
                break;
            case Stance.Pilot:
                arm = new Vector3(0.95f + Mathf.Sin(_idle * 2.3f + i * 2f) * 0.05f, 0f, side * 0.1f);
                elbow = new Vector3(0.55f, 0f, -side * 0.15f);
                break;
        }
        if (motion.Carrying)
        {
            arm = new Vector3(0.95f + motion.Pitch * 0.6f, 0f, side * 0.06f);
            elbow = new Vector3(0.7f, 0f, -side * 0.12f);
        }
        if (motion.Working)
        {
            var shake = Mathf.Sin(_idle * 41f) * 0.015f;
            arm = i == 1 ? new Vector3(1.2f + motion.Pitch * 0.8f + shake, 0f, 0.05f) : new Vector3(1f + motion.Pitch * 0.7f, 0f, 0.32f);
            elbow = i == 1 ? new Vector3(0.35f, 0f, 0f) : new Vector3(0.65f, 0f, 0.35f);
        }
        if (motion.Down)
        {
            thigh = new Vector3(0.1f + i * 0.3f, 0f, side * 0.15f);
            shin = new Vector3(-0.2f - i * 0.5f, 0f, 0f);
            arm = new Vector3(i * 1.4f, 0f, side * 0.6f);
            elbow = new Vector3(0.3f, 0f, 0f);
        }
        Turn(_thighs[i], thigh, delta);
        Turn(_shins[i], shin, delta);
        Turn(_feet[i], foot, delta);
        Turn(_arms[i], arm, delta);
        Turn(_elbows[i], elbow, delta);
    }

    private static void Turn(Node3D joint, Vector3 goal, float delta) =>
        joint.Rotation = joint.Rotation.Lerp(goal, Mathf.Min(1f, delta * 16f));
}
