using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class CreatureBody : Node3D
{
    private const float Thigh = 0.42f;
    private const float Shin = 0.5f;
    private const float Reach = Thigh + Shin;

    private sealed class Leg
    {
        public required Vector3 Hip { get; init; }
        public required Vector3 Rest { get; init; }
        public required Node3D Upper { get; init; }
        public required Node3D Lower { get; init; }
        public required int Pair { get; init; }
        public Vector3 Foot { get; set; }
        public Vector3 From { get; set; }
        public Vector3 To { get; set; }
        public float Step { get; set; } = 1f;
    }

    private readonly record struct Ring(float Z, float Width, float Height, float Y = 0f);

    private readonly StandardMaterial3D _shell = Shapes.Paint("3a3431", 0.35f, 0.38f);
    private readonly StandardMaterial3D _flesh = (StandardMaterial3D)Shapes.Paint("6b3b37", 0.05f, 0.42f).Duplicate();
    private readonly StandardMaterial3D _bone = Shapes.Paint("a3947a", 0.1f, 0.5f);
    private readonly StandardMaterial3D _maw = Shapes.Glow("7a1710", 0.9f);
    private readonly StandardMaterial3D _eyes = Shapes.Glow("ffc23a", 5f);
    private readonly Feeler _feeler = new();
    private readonly Node3D _rig = new();
    private readonly Node3D _torso = new();
    private readonly Node3D _neck = new();
    private readonly Node3D _skull = new();
    private readonly Node3D _upperJaw = new();
    private readonly Node3D[] _jaws = [new(), new()];
    private readonly List<Node3D> _plates = [];
    private readonly List<Leg> _legs = [];
    private readonly List<Node3D> _tail = [];
    private readonly Vector3[] _spine = new Vector3[6];
    private readonly OmniLight3D _glow = new();
    private readonly CpuParticles3D _embers = new();
    private readonly CpuParticles3D _ichor = new();
    private readonly AudioStreamPlayer3D _voice = new() { Bus = AudioSpace.ShipBus };
    private readonly AudioStreamPlayer3D _steps = new() { Bus = AudioSpace.ShipBus };
    private Creature _creature = null!;
    private Ship _ship = null!;
    private ShipView _view = null!;
    private CreatureMood _mood;
    private Vector3 _lastPosition;
    private Vector3 _motion;
    private int _bites;
    private float _time;
    private float _crouch;
    private float _gape;
    private float _roll;
    private float _snap;
    private float _burning;
    private float _cycle;
    private float _murmur = 3f;
    private bool _struck;

    public void Build(Ship ship, Creature creature, ShipView view)
    {
        _ship = ship;
        _creature = creature;
        _view = view;
        _mood = creature.Mood;
        _bites = creature.Bites;
        AddChild(_rig);
        _rig.AddChild(_torso);
        BuildTorso();
        BuildHead();
        BuildLegs();
        BuildTail();
        BuildEffects();
    }

    public override void _Ready()
    {
        _lastPosition = GlobalPosition;
        ResetPose();
    }

    public override void _ExitTree() => _feeler.Dispose();

    public void ShowBurn() => _burning = 0.15f;

    public void ResetPose()
    {
        for (var i = 0; i < _spine.Length; i++)
        {
            _spine[i] = GlobalTransform * new Vector3(0f, 0.12f, 0.6f + i * 0.17f);
        }
        foreach (var leg in _legs)
        {
            leg.Foot = _rig.GlobalTransform * leg.Rest;
            leg.Step = 1f;
        }
        _lastPosition = GlobalPosition;
    }

    public override void _Process(double delta)
    {
        var step = Mathf.Min((float)delta, 0.05f);
        if (step <= 0f)
        {
            return;
        }
        _time += step;
        if (_creature.Mood == CreatureMood.Outside)
        {
            Prowl(step);
            return;
        }
        var moved = GlobalPosition - _lastPosition;
        _lastPosition = GlobalPosition;
        if (moved.Length() > 1.5f)
        {
            ResetPose();
            _lastPosition = GlobalPosition;
            moved = Vector3.Zero;
        }
        _motion = _motion.Lerp(moved / step, Ease(12f, step));
        NoticeMood();
        PoseTorso(step);
        PoseHead(step);
        PoseLegs(step);
        PoseTail(step);
        ShowDamage(step);
        Murmur(step);
    }

    private void Prowl(float step)
    {
        _murmur -= step;
        if (_murmur > 0f)
        {
            return;
        }
        _murmur = 0.5f + GD.Randf() * 1.1f;
        Sound(_steps, GD.Randf() < 0.5f ? CreatureSounds.Scrape : CreatureSounds.Thud, -4f, 0.7f + GD.Randf() * 0.3f);
    }

    private void NoticeMood()
    {
        if (_creature.Bites != _bites)
        {
            _bites = _creature.Bites;
            _snap = 1f;
            Sound(_voice, CreatureSounds.Bite, 2f, 0.9f + GD.Randf() * 0.2f);
        }
        if (_creature.Mood == _mood)
        {
            return;
        }
        var before = _mood;
        _mood = _creature.Mood;
        _cycle = 0f;
        switch (_mood)
        {
            case CreatureMood.Emerging:
                Sound(_steps, CreatureSounds.Thud, 4f, 0.8f);
                Sound(_voice, CreatureSounds.Screech, 2f, 0.7f);
                break;
            case CreatureMood.Crouching:
                Sound(_voice, CreatureSounds.Hiss, 2f, 1f);
                break;
            case CreatureMood.Leaping:
                Sound(_voice, CreatureSounds.Screech, 0f, 1.15f);
                break;
            case CreatureMood.Stunned:
            case CreatureMood.Fleeing:
                Sound(_voice, CreatureSounds.Screech, 2f, 1.35f);
                break;
            case CreatureMood.Dead:
                Sound(_voice, CreatureSounds.Growl, 3f, 0.6f);
                break;
            case CreatureMood.Stalking when before == CreatureMood.Emerging:
                Sound(_voice, CreatureSounds.Growl, 2f, 1f);
                break;
        }
    }

    private void PoseTorso(float step)
    {
        var dead = _mood == CreatureMood.Dead;
        var local = GlobalBasis.Inverse() * _motion;
        var pace = Mathf.Clamp(local.Length() / 4f, 0f, 1f);
        var walking = _creature.Grounded && !_creature.Loose;
        _crouch = Mathf.Lerp(_crouch, _mood == CreatureMood.Crouching ? 1f : _mood == CreatureMood.Fleeing ? 0.35f : 0f, Ease(9f, step));
        _roll = Mathf.Lerp(_roll, dead ? Mathf.Pi : 0f, Ease(dead ? 3.5f : 9f, step));
        _rig.Rotation = new Vector3(0f, 0f, _roll);
        _rig.Position = new Vector3(0f, dead ? -0.12f * _roll / Mathf.Pi : 0f, 0f);
        var bob = walking ? Mathf.Sin(_time * 15f) * 0.035f * pace : 0f;
        var breath = dead ? 0f : Mathf.Sin(_time * (2.2f + 5f * (1f - _creature.Health))) * 0.012f;
        var shiver = _mood is CreatureMood.Crouching or CreatureMood.Stunned ? Mathf.Sin(_time * 70f) * 0.012f : 0f;
        _torso.Position = new Vector3(shiver, 0.16f + bob + breath - 0.2f * _crouch, 0.14f * _crouch);
        var thrash = _mood is CreatureMood.Emerging or CreatureMood.Stunned ? 1f : 0f;
        _torso.Rotation = new Vector3(
            0.16f * _crouch + (walking ? Mathf.Sin(_time * 7.5f) * 0.04f * pace : Mathf.Clamp(-local.Y * 0.06f, -0.4f, 0.4f) * (dead ? 0f : 1f)),
            Mathf.Sin(_time * 7.5f) * 0.09f * pace + Mathf.Sin(_time * 17f) * 0.22f * thrash,
            Mathf.Cos(_time * 7.5f) * 0.05f * pace + Mathf.Sin(_time * 13f) * 0.25f * thrash);
        for (var i = 0; i < _plates.Count; i++)
        {
            var lift = 0.1f + 0.3f * _crouch + 0.05f * Mathf.Sin(_time * 3f - i * 0.8f);
            _plates[i].Rotation = new Vector3(lift, 0f, 0f);
        }
    }

    private void PoseHead(float step)
    {
        var dead = _mood == CreatureMood.Dead;
        var toward = _torso.GlobalTransform.AffineInverse() * _creature.Goal.ToGodot() - _neck.Position;
        var yaw = dead ? 0.5f : Mathf.Clamp(Mathf.Atan2(-toward.X, -toward.Z), -1f, 1f);
        var pitch = dead ? -0.5f : Mathf.Clamp(Mathf.Atan2(toward.Y, new Vector2(toward.X, toward.Z).Length()), -0.6f, 0.8f);
        var twitch = dead ? 0f : Mathf.Sin(_time * 2.7f) * Mathf.Sin(_time * 6.1f) * 0.18f;
        _neck.Rotation = _neck.Rotation.Lerp(new Vector3(pitch * 0.6f, yaw * 0.6f, 0f), Ease(8f, step));
        _skull.Rotation = _skull.Rotation.Lerp(new Vector3(pitch * 0.4f, yaw * 0.4f, twitch), Ease(10f, step));
        _snap = Mathf.Max(0f, _snap - step * 3.5f);
        var open = _mood switch
        {
            CreatureMood.Leaping => 1f,
            CreatureMood.Crouching => 0.55f,
            CreatureMood.Stunned => 0.8f,
            CreatureMood.Dead => 0.45f,
            CreatureMood.Emerging => 0.7f,
            _ => 0.1f + 0.06f * Mathf.Sin(_time * 3f)
        };
        var push = Attack(step, ref open);
        open = _snap > 0.55f ? 0f : open;
        _gape = Mathf.Lerp(_gape, open, Ease(22f, step));
        _upperJaw.Rotation = new Vector3(0.5f * _gape, 0f, 0f);
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            _jaws[i].Rotation = new Vector3(-0.65f * _gape, -side * 0.6f * _gape, 0f);
        }
        _neck.Position = new Vector3(0f, 0.06f, -0.46f) + Vector3.Forward * push + Vector3.Back * (0.14f * _crouch);
    }

    private float Attack(float step, ref float open)
    {
        if (_mood is not (CreatureMood.Pounding or CreatureMood.Gnawing) || !_creature.Grounded || _motion.Length() > 1f)
        {
            return 0f;
        }
        var pounding = _mood == CreatureMood.Pounding;
        _cycle += step / (pounding ? 0.95f : 0.42f);
        if (_cycle >= 1f)
        {
            _cycle -= 1f;
            _struck = false;
        }
        var push = _cycle < 0.6f ? -0.12f * _cycle / 0.6f : 0.26f * Mathf.Sin((_cycle - 0.6f) / 0.4f * Mathf.Pi);
        open = _cycle < 0.7f ? 0.9f : 0f;
        if (_cycle > 0.78f && !_struck)
        {
            _struck = true;
            Impact(pounding);
        }
        return push;
    }

    private void Impact(bool pounding)
    {
        if (!pounding)
        {
            Sound(_steps, CreatureSounds.Bite, -3f, 0.7f + GD.Randf() * 0.2f);
            _embers.Restart();
            return;
        }
        Sound(_steps, CreatureSounds.Thud, 7f, 0.9f + GD.Randf() * 0.2f);
        var door = _view.Doors.Where(door => !door.Door.Open).MinBy(door => door.GlobalPosition.DistanceSquaredTo(GlobalPosition));
        if (door is not null && door.GlobalPosition.DistanceTo(GlobalPosition) < 2.2f)
        {
            door.Shudder((door.GlobalPosition - GlobalPosition).Project(Vector3.Back).Normalized() * 0.09f);
        }
    }

    private void PoseLegs(float step)
    {
        var planted = _creature.Grounded && !_creature.Loose && _mood != CreatureMood.Leaping;
        var up = GlobalBasis.Y;
        var lead = _motion.Slide(up).LimitLength(4.5f) * 0.11f;
        var speed = _motion.Length();
        var space = GetWorld3D().DirectSpaceState;
        foreach (var leg in _legs)
        {
            var rest = _rig.GlobalTransform * leg.Rest;
            if (!planted)
            {
                var kick = _mood == CreatureMood.Dead ? 0f : Mathf.Sin(_time * 19f + leg.Pair * 2.4f + leg.Hip.X * 5f) * 0.14f;
                var front = leg.Hip.Z < 0f ? -1f : 1f;
                var tuck = _mood == CreatureMood.Dead
                    ? new Vector3(leg.Rest.X * 0.45f, -0.3f, leg.Rest.Z * 0.7f)
                    : _mood == CreatureMood.Leaping
                        ? new Vector3(leg.Rest.X * 0.9f, front < 0f ? 0f : -0.35f, leg.Rest.Z + (front < 0f ? -0.3f : 0.35f))
                        : new Vector3(leg.Rest.X, -0.25f + kick, leg.Rest.Z + kick);
                leg.Foot = leg.Foot.Lerp(_rig.GlobalTransform * tuck, Ease(14f, step));
                leg.Step = 1f;
                PlaceLeg(leg);
                continue;
            }
            var hold = rest + lead;
            hold = _feeler.Touch(space, hold + up * 0.55f, hold - up * 0.45f)?.Point ?? hold;
            if (leg.Step >= 1f && leg.Foot.DistanceTo(hold) > (speed > 0.4f ? 0.26f : 0.16f) &&
                _legs.All(other => other.Pair == leg.Pair || other.Step >= 0.75f))
            {
                leg.Step = 0f;
                leg.From = leg.Foot;
            }
            if (leg.Step < 1f)
            {
                leg.To = hold;
                leg.Step = Mathf.Min(1f, leg.Step + step / Mathf.Clamp(0.42f / Mathf.Max(speed, 0.1f), 0.08f, 0.2f));
                leg.Foot = leg.From.Lerp(leg.To, leg.Step) + up * (Mathf.Sin(leg.Step * Mathf.Pi) * 0.17f);
                if (leg.Step >= 1f)
                {
                    Sound(_steps, CreatureSounds.Claw, -7f, 0.8f + GD.Randf() * 0.4f);
                }
            }
            PlaceLeg(leg);
        }
    }

    private void PlaceLeg(Leg leg)
    {
        var hip = _torso.Transform * leg.Hip;
        var foot = _rig.GlobalTransform.AffineInverse() * leg.Foot;
        var span = foot - hip;
        if (span.Length() > Reach * 0.98f)
        {
            foot = hip + span.Normalized() * (Reach * 0.98f);
            span = foot - hip;
        }
        var length = Mathf.Max(span.Length(), 0.12f);
        var along = Mathf.Clamp((Thigh * Thigh - Shin * Shin + length * length) / (2f * length), -Thigh, Thigh);
        var rise = Mathf.Sqrt(Mathf.Max(0f, Thigh * Thigh - along * along));
        var axis = span.Normalized();
        var pole = new Vector3(Mathf.Sign(leg.Hip.X) * 0.7f, 1f, leg.Hip.Z < 0f ? 0.35f : -0.25f);
        var bend = pole.Slide(axis).Normalized();
        var knee = hip + axis * along + bend * rise;
        leg.Upper.Transform = new Transform3D(Point(knee - hip, bend), hip);
        leg.Lower.Transform = new Transform3D(Point(foot - knee, bend), knee);
    }

    private void PoseTail(float step)
    {
        var root = _torso.GlobalTransform;
        _spine[0] = root * new Vector3(0f, 0.02f, 0.5f);
        var sway = _mood == CreatureMood.Dead ? 0f : 1f;
        for (var i = 1; i < _spine.Length; i++)
        {
            var wave = root.Basis.X * (Mathf.Sin(_time * 5f - i * 0.9f) * 0.05f * i * sway);
            var ideal = root * new Vector3(0f, 0.04f + 0.035f * i * i * 0.4f * sway, 0.5f + i * 0.17f) + wave;
            _spine[i] = _spine[i].Lerp(ideal, Ease(16f - i * 2f, step));
            _spine[i] = _spine[i - 1] + (_spine[i] - _spine[i - 1]).Normalized() * 0.17f;
            _tail[i - 1].GlobalTransform = new Transform3D(Point(_spine[i] - _spine[i - 1], root.Basis.Y), _spine[i - 1]);
        }
    }

    private void ShowDamage(float step)
    {
        _burning = Mathf.Max(0f, _burning - step);
        _embers.Emitting = _burning > 0f;
        var hurt = _creature.Alive ? 1f - _creature.Health : 0.4f;
        _ichor.Emitting = hurt > 0.25f;
        var flash = _burning > 0f ? 0.5f + 0.5f * GD.Randf() : 0f;
        _flesh.EmissionEnabled = flash > 0f;
        _flesh.Emission = new Color("ff5a1a");
        _flesh.EmissionEnergyMultiplier = flash * 1.6f;
        var eyes = _mood == CreatureMood.Dead ? 0.03f : _mood == CreatureMood.Crouching ? 9f : 4f;
        _eyes.EmissionEnergyMultiplier = Mathf.Lerp(_eyes.EmissionEnergyMultiplier, eyes, Ease(5f, step));
        _glow.LightEnergy = _burning > 0f ? 2f + GD.Randf() * 3f : _mood == CreatureMood.Dead ? 0f : 0.35f + 0.5f * _crouch;
        _glow.LightColor = _burning > 0f ? new Color("9fd4ff") : new Color("ffae45");
    }

    private void Murmur(float step)
    {
        _murmur -= step;
        if (_murmur > 0f || _mood is not (CreatureMood.Stalking or CreatureMood.Gnawing))
        {
            return;
        }
        _murmur = 2.5f + GD.Randf() * 4f;
        Sound(_voice, CreatureSounds.Growl, -2f, 0.85f + GD.Randf() * 0.35f);
    }

    private void Sound(AudioStreamPlayer3D player, AudioStream stream, float volume, float pitch)
    {
        var air = Mathf.Clamp(_ship.Room(_creature.Room).Pressure / Tuning.StandardPressure, 0.02f, 1f);
        player.Stream = stream;
        player.VolumeDb = volume + Mathf.LinearToDb(air);
        player.PitchScale = pitch;
        player.Play();
    }

    private void BuildTorso()
    {
        _torso.AddChild(Loft([new(-0.5f, 0.13f, 0.13f, 0.05f), new(-0.32f, 0.25f, 0.22f, 0.04f), new(-0.02f, 0.3f, 0.26f, 0.03f), new(0.28f, 0.22f, 0.2f, 0.02f), new(0.54f, 0.1f, 0.1f, 0.02f)], _flesh, 8));
        for (var i = 0; i < 5; i++)
        {
            var width = new[] { 0.25f, 0.33f, 0.36f, 0.31f, 0.22f }[i];
            var plate = new Node3D { Position = new Vector3(0f, 0.13f + 0.02f * (2 - Mathf.Abs(i - 2)), -0.42f + i * 0.2f) };
            plate.AddChild(Loft([new(-0.05f, width * 0.75f, 0.09f, 0.02f), new(0.1f, width, 0.15f, 0.03f), new(0.26f, width * 0.8f, 0.07f, 0.07f)], _shell, 7));
            foreach (var x in new[] { -0.55f, 0f, 0.55f })
            {
                var spike = Loft([new(0f, 0.035f, 0.035f), new(0.16f, 0.004f, 0.004f, 0.05f)], _bone, 4);
                spike.Position = new Vector3(x * width, x == 0f ? 0.16f : 0.12f, 0.12f);
                spike.Rotation = new Vector3(-0.7f, x * 0.5f, 0f);
                plate.AddChild(spike);
            }
            Shapes.Merge(plate);
            _torso.AddChild(plate);
            _plates.Add(plate);
        }
    }

    private void BuildHead()
    {
        _torso.AddChild(_neck);
        _neck.AddChild(Loft([new(0.14f, 0.15f, 0.15f), new(-0.08f, 0.13f, 0.13f, 0.02f), new(-0.24f, 0.11f, 0.11f, 0.03f)], _flesh, 7));
        _skull.Position = new Vector3(0f, 0.04f, -0.22f);
        _neck.AddChild(_skull);
        _skull.AddChild(Loft([new(0.1f, 0.12f, 0.1f, 0.03f), new(-0.04f, 0.18f, 0.14f, 0.04f), new(-0.16f, 0.13f, 0.09f, 0.03f)], _shell, 7));
        _skull.AddChild(Loft([new(0f, 0.1f, 0.07f, -0.02f), new(-0.17f, 0.07f, 0.05f, -0.02f)], _maw, 6));
        _upperJaw.Position = new Vector3(0f, 0.06f, -0.1f);
        _skull.AddChild(_upperJaw);
        _upperJaw.AddChild(Loft([new(0.06f, 0.14f, 0.07f), new(-0.14f, 0.1f, 0.06f, 0f), new(-0.3f, 0.045f, 0.045f, -0.05f), new(-0.38f, 0.01f, 0.01f, -0.12f)], _bone, 6));
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1f : 1f;
            _jaws[i].Position = new Vector3(side * 0.07f, -0.04f, -0.08f);
            _skull.AddChild(_jaws[i]);
            _jaws[i].AddChild(Loft([new(0.05f, 0.05f, 0.05f), new(-0.14f, 0.05f, 0.04f, -0.02f), new(-0.32f, 0.008f, 0.008f, 0.05f)], _bone, 5));
            for (var tooth = 0; tooth < 3; tooth++)
            {
                var fang = Loft([new(0f, 0.012f, 0.012f), new(-0.07f, 0.002f, 0.002f)], _bone, 4);
                fang.Position = new Vector3(-side * 0.01f, 0.02f, -0.06f - tooth * 0.07f);
                fang.Rotation = new Vector3(1.2f, 0f, 0f);
                _jaws[i].AddChild(fang);
            }
            Shapes.Merge(_jaws[i]);
            foreach (var (size, place) in new[] { (0.034f, new Vector3(0.135f, 0.085f, -0.11f)), (0.02f, new Vector3(0.155f, 0.045f, -0.06f)), (0.016f, new Vector3(0.1f, 0.125f, -0.09f)) })
            {
                _skull.AddChild(Shapes.Box(Vector3.One * size, place * new Vector3(side, 1f, 1f), _eyes));
            }
        }
        _glow.Position = new Vector3(0f, 0.1f, -0.35f);
        _glow.OmniRange = 2.6f;
        _skull.AddChild(_glow);
    }

    private void BuildLegs()
    {
        foreach (var (x, z, pair) in new[] { (-1f, -0.28f, 0), (1f, -0.28f, 1), (-1f, 0.26f, 1), (1f, 0.26f, 0) })
        {
            var upper = new Node3D();
            var lower = new Node3D();
            var bulk = z > 0f ? 1.25f : 1f;
            upper.AddChild(Loft([new(0.04f, 0.06f * bulk, 0.07f * bulk), new(-0.14f, 0.085f * bulk, 0.1f * bulk), new(-Thigh, 0.045f, 0.045f)], _flesh, 6));
            upper.AddChild(Loft([new(-0.06f, 0.05f * bulk, 0.03f, 0.09f * bulk), new(-0.24f, 0.07f * bulk, 0.04f, 0.08f * bulk), new(-Thigh - 0.05f, 0.03f, 0.02f, 0.06f)], _shell, 5));
            lower.AddChild(Loft([new(0.05f, 0.05f, 0.055f), new(-0.2f, 0.036f, 0.045f), new(-Shin + 0.03f, 0.022f, 0.022f)], _shell, 5));
            foreach (var spread in new[] { -0.6f, 0f, 0.6f })
            {
                var claw = Loft([new(0.03f, 0.024f, 0.024f), new(-0.1f, 0.018f, 0.018f, 0.03f), new(-0.19f, 0.003f, 0.003f, -0.01f)], _bone, 4);
                claw.Position = new Vector3(0f, 0f, -Shin + 0.03f);
                claw.Rotation = new Vector3(0.9f, spread, 0f);
                lower.AddChild(claw);
            }
            Shapes.Merge(upper);
            Shapes.Merge(lower);
            _rig.AddChild(upper);
            _rig.AddChild(lower);
            _legs.Add(new Leg
            {
                Hip = new Vector3(x * 0.2f, -0.02f, z),
                Rest = new Vector3(x * 0.52f, -CreatureNode.Radius, z * 1.75f),
                Upper = upper,
                Lower = lower,
                Pair = pair
            });
        }
    }

    private void BuildTail()
    {
        for (var i = 0; i < _spine.Length - 1; i++)
        {
            var size = 0.095f - i * 0.016f;
            var segment = new Node3D();
            segment.AddChild(Loft([new(0.03f, size, size), new(-0.1f, size * 1.15f, size), new(-0.19f, size * 0.75f, size * 0.7f)], i % 2 == 0 ? _shell : _flesh, 6));
            if (i == _spine.Length - 2)
            {
                segment.AddChild(Loft([new(-0.12f, 0.03f, 0.03f), new(-0.42f, 0.003f, 0.003f, 0.08f)], _bone, 4));
            }
            _rig.AddChild(segment);
            _tail.Add(segment);
        }
    }

    private void BuildEffects()
    {
        _embers.Amount = 26;
        _embers.Lifetime = 0.5;
        _embers.Emitting = false;
        _embers.Position = new Vector3(0f, 0.2f, -0.3f);
        _embers.Spread = 180f;
        _embers.Gravity = Vector3.Down * 3f;
        _embers.InitialVelocityMin = 1f;
        _embers.InitialVelocityMax = 3f;
        _embers.Mesh = new BoxMesh { Size = new Vector3(0.018f, 0.018f, 0.05f), Material = Shapes.Glow("ffb45a", 6f) };
        AddChild(_embers);
        _ichor.Amount = 14;
        _ichor.Lifetime = 0.8;
        _ichor.Emitting = false;
        _ichor.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
        _ichor.EmissionBoxExtents = new Vector3(0.2f, 0.1f, 0.35f);
        _ichor.Direction = Vector3.Down;
        _ichor.Spread = 25f;
        _ichor.InitialVelocityMin = 0.2f;
        _ichor.InitialVelocityMax = 0.7f;
        _ichor.Gravity = Vector3.Down * 5f;
        _ichor.Mesh = new BoxMesh { Size = Vector3.One * 0.03f, Material = Shapes.Glow("8fae2a", 0.8f) };
        AddChild(_ichor);
        foreach (var player in new[] { _voice, _steps })
        {
            player.UnitSize = 5f;
            player.MaxDistance = 32f;
            AddChild(player);
        }
    }

    private static float Ease(float rate, float step) => 1f - Mathf.Exp(-rate * step);

    private static Basis Point(Vector3 direction, Vector3 up)
    {
        var back = -direction.Normalized();
        var side = up.Cross(back);
        side = side.LengthSquared() < 0.0001f ? Vector3.Right : side.Normalized();
        return new Basis(side, back.Cross(side), back).Orthonormalized();
    }

    private static MeshInstance3D Loft(Ring[] rings, Material material, int sides)
    {
        var points = new List<Vector3>();
        var normals = new List<Vector3>();
        Vector3 Corner(Ring ring, int i)
        {
            var angle = Mathf.Tau * i / sides + Mathf.Pi / 2f;
            return new Vector3(Mathf.Cos(angle) * ring.Width, Mathf.Sin(angle) * ring.Height + ring.Y, ring.Z);
        }
        var middle = rings.Aggregate(Vector3.Zero, (sum, ring) => sum + new Vector3(0f, ring.Y, ring.Z)) / rings.Length;
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            var normal = (b - a).Cross(c - a);
            if (normal.LengthSquared() < 1e-14f)
            {
                return;
            }
            normal = normal.Normalized();
            if (normal.Dot((a + b + c) / 3f - center) < 0f)
            {
                (b, c, normal) = (c, b, -normal);
            }
            points.AddRange([a, c, b]);
            normals.AddRange([normal, normal, normal]);
        }
        for (var r = 0; r < rings.Length - 1; r++)
        {
            var center = new Vector3(0f, (rings[r].Y + rings[r + 1].Y) * 0.5f, (rings[r].Z + rings[r + 1].Z) * 0.5f);
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (Corner(rings[r], i), Corner(rings[r], i + 1));
                var (c, d) = (Corner(rings[r + 1], i), Corner(rings[r + 1], i + 1));
                Face(a, b, c, center);
                Face(b, d, c, center);
            }
        }
        foreach (var ring in new[] { rings[0], rings[^1] })
        {
            for (var i = 0; i < sides; i++)
            {
                Face(new Vector3(0f, ring.Y, ring.Z), Corner(ring, i), Corner(ring, i + 1), middle);
            }
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return new MeshInstance3D { Mesh = mesh, MaterialOverride = material };
    }
}
