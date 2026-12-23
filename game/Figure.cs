using Godot;

namespace SpaceTrauma.Game;

public enum Stance { Stand, Float, Climb, Hold, Pilot }

public readonly record struct Motion(Vector3 Velocity, Stance Stance, bool Working, bool Carrying, bool Down, float Pitch, bool Armed = false);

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
    private readonly RivetGun _gun = new() { Visible = false, Position = new Vector3(0f, -0.36f, -0.02f), RotationDegrees = new Vector3(-90f, 0f, 0f) };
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
        var cloth = Shapes.Paint("8f9290", 0f, 0.95f);
        var shell = Shapes.Paint("bdbeb6", 0.05f, 0.5f);
        var dark = Shapes.Paint("23282b", 0.1f, 0.8f);
        var steel = Shapes.Paint("5a6367", 0.6f, 0.45f);
        var orange = Shapes.Paint("b0602a", 0.05f, 0.6f);
        var lamp = Shapes.Glow("eaf4ff", 5f);
        var status = Shapes.Glow("58c8d8", 2f);
        var visor = new StandardMaterial3D
        {
            AlbedoColor = new Color("14202a"),
            Metallic = 0.75f,
            Roughness = 0.1f,
            EmissionEnabled = true,
            Emission = new Color("3a6a80"),
            EmissionEnergyMultiplier = 0.18f
        };
        AddChild(_hips);
        _hips.Position = new Vector3(0f, -0.02f, 0f);
        _hips.AddChild(Shapes.Pill(0.185f, 0.42f, Vector3.Zero, cloth));
        _hips.AddChild(Shapes.Cylinder(0.215f, 0.07f, new Vector3(0f, 0.09f, 0f), dark, 12));
        _hips.AddChild(Shapes.Box(new Vector3(0.12f, 0.08f, 0.05f), new Vector3(0f, 0.09f, -0.205f), steel));
        foreach (var side in new[] { -1f, 1f })
        {
            _hips.AddChild(Shapes.Box(new Vector3(0.08f, 0.16f, 0.17f), new Vector3(side * 0.215f, 0f, 0f), shell));
        }
        _hips.AddChild(_spine);
        _spine.Position = new Vector3(0f, 0.12f, 0f);
        _spine.AddChild(Shapes.Pill(0.2f, 0.56f, new Vector3(0f, 0.2f, 0f), cloth));
        _spine.AddChild(Shapes.Box(new Vector3(0.43f, 0.3f, 0.34f), new Vector3(0f, 0.31f, -0.01f), shell));
        var chest = Shapes.Box(new Vector3(0.36f, 0.2f, 0.08f), new Vector3(0f, 0.34f, -0.185f), shell);
        chest.RotationDegrees = new Vector3(12f, 0f, 0f);
        _spine.AddChild(chest);
        _spine.AddChild(Shapes.Box(new Vector3(0.22f, 0.13f, 0.07f), new Vector3(0f, 0.2f, -0.2f), dark));
        _spine.AddChild(Shapes.Box(new Vector3(0.09f, 0.05f, 0.01f), new Vector3(-0.04f, 0.215f, -0.238f), status));
        _spine.AddChild(Shapes.Box(new Vector3(0.025f, 0.025f, 0.01f), new Vector3(0.05f, 0.215f, -0.238f), Shapes.Glow("ff7a30", 2f)));
        _spine.AddChild(Shapes.Box(new Vector3(0.44f, 0.035f, 0.345f), new Vector3(0f, 0.43f, -0.01f), orange));
        _spine.AddChild(Shapes.Box(new Vector3(0.4f, 0.52f, 0.17f), new Vector3(0f, 0.25f, 0.255f), shell));
        _spine.AddChild(Shapes.Box(new Vector3(0.3f, 0.4f, 0.05f), new Vector3(0f, 0.25f, 0.35f), steel));
        _spine.AddChild(Shapes.Box(new Vector3(0.41f, 0.06f, 0.18f), new Vector3(0f, 0.05f, 0.255f), orange));
        _spine.AddChild(Shapes.Box(new Vector3(0.18f, 0.02f, 0.01f), new Vector3(0f, 0.38f, 0.38f), status));
        for (var i = 0; i < 3; i++)
        {
            _spine.AddChild(Shapes.Box(new Vector3(0.22f, 0.02f, 0.02f), new Vector3(0f, 0.16f + i * 0.055f, 0.378f), dark));
        }
        foreach (var side in new[] { -1f, 1f })
        {
            _spine.AddChild(Shapes.Rod(new Vector3(side * 0.14f, 0.12f, 0.2f), new Vector3(side * 0.12f, 0.2f, -0.2f), 0.02f, dark));
        }
        _spine.AddChild(Shapes.Cylinder(0.19f, 0.06f, new Vector3(0f, 0.49f, 0f), steel, 16));
        _spine.AddChild(_neck);
        _neck.Position = new Vector3(0f, 0.5f, 0f);
        _neck.AddChild(Shapes.Ball(0.2f, new Vector3(0f, 0.16f, 0.015f), shell, 18));
        var frame = Shapes.Ball(0.186f, new Vector3(0f, 0.165f, -0.028f), dark, 18);
        frame.Scale = new Vector3(0.98f, 0.76f, 1f);
        _neck.AddChild(frame);
        var glass = Shapes.Ball(0.18f, new Vector3(0f, 0.165f, -0.046f), visor, 18);
        glass.Scale = new Vector3(0.94f, 0.68f, 1f);
        _neck.AddChild(glass);
        _neck.AddChild(Shapes.Box(new Vector3(0.05f, 0.02f, 0.3f), new Vector3(0f, 0.355f, 0.02f), orange));
        foreach (var side in new[] { -1f, 1f })
        {
            _neck.AddChild(Shapes.Box(new Vector3(0.05f, 0.09f, 0.13f), new Vector3(side * 0.195f, 0.2f, 0f), steel));
            _neck.AddChild(Shapes.Box(new Vector3(0.035f, 0.035f, 0.01f), new Vector3(side * 0.195f, 0.215f, -0.068f), lamp));
        }
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            _hips.AddChild(_thighs[i]);
            _thighs[i].Position = new Vector3(side * 0.12f, -0.08f, 0f);
            _thighs[i].AddChild(Shapes.Pill(0.103f, 0.44f, new Vector3(0f, -0.17f, 0f), cloth));
            _thighs[i].AddChild(Shapes.Box(new Vector3(0.13f, 0.17f, 0.05f), new Vector3(0f, -0.16f, -0.09f), shell));
            _thighs[i].AddChild(_shins[i]);
            _shins[i].Position = new Vector3(0f, -0.36f, 0f);
            _shins[i].AddChild(Shapes.Ball(0.098f, Vector3.Zero, dark, 10));
            _shins[i].AddChild(Shapes.Box(new Vector3(0.12f, 0.1f, 0.05f), new Vector3(0f, 0f, -0.085f), steel));
            _shins[i].AddChild(Shapes.Pill(0.088f, 0.4f, new Vector3(0f, -0.16f, 0f), cloth));
            _shins[i].AddChild(Shapes.Cylinder(0.105f, 0.14f, new Vector3(0f, -0.24f, 0f), shell, 10));
            _shins[i].AddChild(Shapes.Cylinder(0.108f, 0.03f, new Vector3(0f, -0.185f, 0f), orange, 10));
            _shins[i].AddChild(_feet[i]);
            _feet[i].Position = new Vector3(0f, -0.34f, 0f);
            _feet[i].AddChild(Shapes.Box(new Vector3(0.17f, 0.12f, 0.31f), new Vector3(0f, 0.005f, -0.05f), shell));
            _feet[i].AddChild(Shapes.Box(new Vector3(0.19f, 0.04f, 0.34f), new Vector3(0f, -0.048f, -0.05f), dark));
            _spine.AddChild(_arms[i]);
            _arms[i].Position = new Vector3(side * 0.29f, 0.36f, 0f);
            _arms[i].AddChild(Shapes.Ball(0.115f, Vector3.Zero, shell, 12));
            _arms[i].AddChild(Shapes.Pill(0.076f, 0.36f, new Vector3(0f, -0.13f, 0f), cloth));
            _arms[i].AddChild(Shapes.Cylinder(0.081f, 0.04f, new Vector3(0f, -0.15f, 0f), orange, 10));
            _arms[i].AddChild(_elbows[i]);
            _elbows[i].Position = new Vector3(0f, -0.28f, 0f);
            _elbows[i].AddChild(Shapes.Ball(0.074f, Vector3.Zero, dark, 8));
            _elbows[i].AddChild(Shapes.Pill(0.068f, 0.33f, new Vector3(0f, -0.12f, 0f), cloth));
            _elbows[i].AddChild(Shapes.Cylinder(0.08f, 0.12f, new Vector3(0f, -0.17f, 0f), shell, 10));
            _elbows[i].AddChild(Shapes.Ball(0.074f, new Vector3(0f, -0.29f, 0f), dark, 8));
        }
        _elbows[1].AddChild(_torch);
        _torch.Position = new Vector3(0f, -0.33f, -0.03f);
        _torch.AddChild(Shapes.Cylinder(0.03f, 0.3f, new Vector3(0f, -0.1f, 0f), steel));
        _torch.AddChild(Shapes.Cone(0.03f, 0.012f, 0.1f, new Vector3(0f, -0.29f, 0f), dark));
        _torch.Visible = false;
        _elbows[1].AddChild(_gun);
    }

    public Vector3 Muzzle => _gun.Muzzle;

    public void Kick() => _gun.Kick();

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
        _gun.Visible = motion.Armed;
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
        if (motion.Armed)
        {
            arm = i == 1 ? new Vector3(1.45f + motion.Pitch, 0f, 0.02f) : new Vector3(1.25f + motion.Pitch, 0f, 0.42f);
            elbow = i == 1 ? new Vector3(0.12f, 0f, 0f) : new Vector3(0.45f, 0f, 0.3f);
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
