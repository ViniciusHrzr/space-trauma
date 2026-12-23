using System.Numerics;

namespace SpaceTrauma.Sim;

public enum Stage { Loading, Travel, Unloading, Delivered }

public enum Guidance { Automatic, Manual, Blind, Locked }

public sealed class Voyage
{
    private Course _course;
    private float _climb;
    private float _cooldown;
    private Spine[] _spines = [];
    private float _radius;
    private float _span;
    private float _reach;

    public Voyage(int seed, ShipLayout layout)
    {
        Fit(layout);
        _course = new Course(seed);
        Position = Vector3.Zero;
    }

    public int Seed
    {
        get => _course.Seed;
        internal set
        {
            if (_course.Seed != value)
            {
                _course = new Course(value);
            }
        }
    }

    public Course Course => _course;
    public Stage Stage { get; internal set; }
    public Guidance Guidance { get; internal set; }
    public int Pilot { get; internal set; }
    public Vector3 Position { get; internal set; }
    public Vector3 Velocity { get; internal set; }
    public Vector3 Acceleration { get; internal set; }
    public Quaternion Attitude { get; internal set; } = Quaternion.Identity;
    public Vector3 Spin { get; internal set; }
    public Vector3 Twist { get; internal set; }
    public Vector3 Stick { get; internal set; }
    public float Throttle { get; internal set; }
    public int Gate { get; internal set; }
    public float Elapsed { get; internal set; }
    public int Delivered { get; internal set; }
    internal bool Warned { get; set; }
    internal bool Shaken { get; set; }

    public float Speed => Velocity.Length();
    public Vector3 Forward => Vector3.Transform(-Vector3.UnitZ, Attitude);
    public bool Docked => Stage != Stage.Travel;
    public Vector3 Goal => Gate < _course.Gates.Count ? _course.Gates[Gate].Position : Course.Destination;
    public float Remaining => Vector3.Distance(Position, Goal) + _course.After(Gate);
    public bool CanDock => Stage == Stage.Travel && _climb <= 0f && Speed < Tuning.DockSpeed &&
                           Vector3.Distance(Position, Course.Destination) < Tuning.DockDistance;
    public float Turbulence => Stage == Stage.Travel ? _course.TurbulenceAt(Position) : 0f;

    public Vector3 Local(Vector3 point) => Vector3.Transform(point - Position, Quaternion.Conjugate(Attitude));

    internal void Fit(ShipLayout layout)
    {
        _spines = layout.Spines;
        _radius = layout.HullRadius;
        _span = layout.HullSpan;
        _reach = _spines.Max(spine => spine.Center.Length() + spine.Reach.Length());
    }

    internal void Moor()
    {
        Stage = Stage.Loading;
        Guidance = Guidance.Automatic;
        Position = Vector3.Zero;
        Attitude = Quaternion.Identity;
        Halt();
        Gate = 0;
        Elapsed = 0f;
        Delivered = 0;
        Warned = false;
        Shaken = false;
        _climb = 0f;
        _cooldown = 0f;
    }

    internal void Release()
    {
        Moor();
        Stage = Stage.Travel;
        _climb = Tuning.ClimbSeconds;
    }

    internal void Arrive()
    {
        Position = Course.Destination;
        Attitude = Quaternion.Identity;
        Halt();
        Gate = _course.Gates.Count;
    }

    internal void Halt()
    {
        Velocity = Vector3.Zero;
        Acceleration = Vector3.Zero;
        Spin = Vector3.Zero;
        Twist = Vector3.Zero;
        Stick = Vector3.Zero;
        Throttle = 0f;
    }

    internal void PlaceAt(float along)
    {
        Position = _course.PointAt(along);
        Gate = _course.GateAfter(along);
        Attitude = Course.Facing(Goal - Position);
        _climb = 0f;
    }

    internal void Step(float delta, bool engine, bool helm, bool sensors)
    {
        Elapsed += delta;
        _cooldown = MathF.Max(0f, _cooldown - delta);
        Guidance = !helm ? Guidance.Locked : Pilot != 0 ? Guidance.Manual : sensors ? Guidance.Automatic : Guidance.Blind;
        if (Guidance == Guidance.Automatic)
        {
            Navigate();
        }
        else if (Guidance == Guidance.Blind)
        {
            Stick = Vector3.Zero;
        }
        var before = Spin;
        if (helm)
        {
            var wanted = Stick * new Vector3(Tuning.TurnRate, Tuning.TurnRate, Tuning.RollRate);
            Spin += (wanted - Spin) * (1f - MathF.Exp(-delta / Tuning.TurnSeconds));
        }
        Twist = (Spin - before) / delta;
        Turn(Spin * delta);
        var old = Velocity;
        if (_climb > 0f)
        {
            _climb -= delta;
            Velocity = Approach(Vector3.UnitY * Tuning.ClimbSpeed, delta);
        }
        else if (engine)
        {
            Velocity = Approach(Forward * (Throttle * Tuning.CruiseSpeed), delta);
        }
        Acceleration = Vector3.Transform((Velocity - old) / delta, Quaternion.Conjugate(Attitude));
        Position += Velocity * delta;
        while (Gate < _course.Gates.Count && Passed(_course.Gates[Gate]))
        {
            Gate++;
        }
    }

    private bool Passed(Gate gate) =>
        Vector3.Distance(Position, gate.Position) < Tuning.GateReach || Vector3.Dot(Position - gate.Position, gate.Direction) > 0f;

    internal Vector3? Collide()
    {
        foreach (var rock in _course.Near(Position, _reach + _radius))
        {
            if (Touch(rock) is { } contact)
            {
                return contact;
            }
        }
        return Touch(_course.Planet);
    }

    private Vector3? Touch(Rock rock)
    {
        var reach = rock.Radius + _radius;
        if (Vector3.DistanceSquared(rock.Position, Position) > (reach + _reach) * (reach + _reach))
        {
            return null;
        }
        var place = Local(rock.Position);
        var arm = _spines.Select(spine => Nearest(spine, place)).MinBy(point => Vector3.DistanceSquared(point, place));
        var offset = Vector3.Transform(arm - place, Attitude);
        var distance = offset.Length();
        if (distance >= reach)
        {
            return null;
        }
        var normal = distance > 0.01f ? offset / distance : -Forward;
        Position += normal * (reach - distance);
        var closing = Vector3.Dot(Velocity, normal);
        if (closing < 0f)
        {
            Velocity -= normal * (closing * 1.5f);
        }
        if (_cooldown > 0f)
        {
            return null;
        }
        _cooldown = Tuning.CollisionPause;
        var local = Vector3.Transform(-normal, Quaternion.Conjugate(Attitude));
        Spin -= Vector3.Cross(arm, local) * Tuning.CollisionSpin;
        return arm + local * _radius;
    }

    private static Vector3 Nearest(Spine spine, Vector3 place) =>
        spine.Center + spine.Reach * Math.Clamp(Vector3.Dot(place - spine.Center, spine.Reach) / spine.Reach.LengthSquared(), -1f, 1f);

    internal bool RockAhead(float seconds)
    {
        var speed = Speed;
        return speed > 3f && Threat(Velocity / speed, speed * seconds, _span) is not null;
    }

    private Rock? Threat(Vector3 direction, float distance, float margin)
    {
        Rock? found = null;
        var nearest = distance;
        foreach (var rock in _course.Near(Position, distance))
        {
            var offset = rock.Position - Position;
            var along = Vector3.Dot(offset, direction);
            if (along <= 0f || along - rock.Radius >= nearest)
            {
                continue;
            }
            var reach = rock.Radius + margin;
            if ((offset - direction * along).LengthSquared() < reach * reach)
            {
                nearest = along - rock.Radius;
                found = rock;
            }
        }
        return found;
    }

    private void Navigate()
    {
        var path = Goal - Position;
        var distance = path.Length();
        var direction = distance > 0.1f ? path / distance : Forward;
        for (var attempt = 0; attempt < 6; attempt++)
        {
            if (Threat(direction, MathF.Min(distance, Tuning.LookAhead), _span + 5f) is not { } rock)
            {
                break;
            }
            var offset = rock.Position - Position;
            var along = Vector3.Dot(offset, direction);
            var aside = direction * along - offset;
            aside = aside.LengthSquared() > 0.01f ? Vector3.Normalize(aside) : Vector3.UnitY;
            direction = Vector3.Normalize(offset + aside * (rock.Radius + _span + 9f));
        }
        var local = Vector3.Transform(direction, Quaternion.Conjugate(Attitude));
        var up = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(Attitude));
        var yaw = MathF.Atan2(-local.X, -local.Z);
        var pitch = MathF.Atan2(local.Y, MathF.Sqrt(local.X * local.X + local.Z * local.Z));
        var bank = MathF.Atan2(-up.X, up.Y) + Math.Clamp(yaw * 1.3f, -0.6f, 0.6f);
        Stick = Vector3.Clamp(
            new Vector3(pitch / Tuning.TurnRate, yaw / Tuning.TurnRate, bank / Tuning.RollRate) * 1.2f,
            new Vector3(-Tuning.AutopilotStick), new Vector3(Tuning.AutopilotStick));
        var brake = Gate >= _course.Gates.Count ? Math.Clamp(distance / 110f, 0.12f, 1f) : 1f;
        Throttle = brake * Math.Clamp(Vector3.Dot(Forward, direction) * 1.6f - 0.6f, 0.1f, 1f);
    }

    private Vector3 Approach(Vector3 wanted, float delta) =>
        Velocity + (wanted - Velocity) * (1f - MathF.Exp(-delta / Tuning.SpeedSeconds));

    private void Turn(Vector3 angle)
    {
        var amount = angle.Length();
        if (amount > 1e-7f)
        {
            Attitude = Quaternion.Normalize(Attitude * Quaternion.CreateFromAxisAngle(angle / amount, amount));
        }
    }
}

public sealed partial class Ship
{
    public Voyage Voyage { get; }

    public Vector3 Drift => Voyage.Stage == Stage.Travel ? Limit(Voyage.Acceleration * -Tuning.FeltThrust, 1f) : Vector3.Zero;

    public bool CanDepart => Voyage.Stage == Stage.Loading &&
                             _crew.All(member => member.Down || member.Room != RoomId.Dock);

    public Vector3 DriftAt(RoomId room, Vector3 point)
    {
        if (room == RoomId.Dock || Voyage.Stage != Stage.Travel)
        {
            return Vector3.Zero;
        }
        if (GravityIn(room) != Vector3.Zero)
        {
            return Drift;
        }
        var arm = point - Layout.Pivot;
        var spin = Voyage.Spin;
        var thrown = Vector3.Cross(Voyage.Twist, arm) + Vector3.Cross(spin, Vector3.Cross(spin, arm));
        var beat = Voyage.Elapsed * 5f;
        var rattle = new Vector3(MathF.Sin(beat), MathF.Sin(beat * 1.31f + 1f), MathF.Sin(beat * 0.83f + 2f)) * (Voyage.Turbulence * 2f);
        return Limit(Drift - thrown * Tuning.FeltTurn + rattle, Tuning.DriftLimit);
    }

    public void SetPilot(int peer)
    {
        if (Voyage.Pilot == peer)
        {
            return;
        }
        Voyage.Pilot = peer;
        if (Working(SystemKind.Helm))
        {
            Voyage.Stick = Vector3.Zero;
        }
    }

    public void Steer(int peer, float throttle, Vector3 stick)
    {
        if (peer == 0 || peer != Voyage.Pilot || !Working(SystemKind.Helm) || !float.IsFinite(throttle) || !float.IsFinite(stick.LengthSquared()))
        {
            return;
        }
        Voyage.Throttle = Math.Clamp(throttle, -0.4f, 1f);
        Voyage.Stick = Vector3.Clamp(stick, -Vector3.One, Vector3.One);
    }

    public void Teleport(float along) => Voyage.PlaceAt(along);

    public bool Depart()
    {
        if (!CanDepart)
        {
            return false;
        }
        Voyage.Release();
        Doors[ShipLayout.DockDoor].Open = false;
        AbandonCreatures();
        Room(RoomId.Dock).GravityMode = GravityMode.Down;
        _events.Add(new Departed());
        return true;
    }

    public bool Dock()
    {
        if (!Voyage.CanDock || !Working(SystemKind.Helm))
        {
            return false;
        }
        Voyage.Stage = Stage.Unloading;
        Voyage.Arrive();
        _meteors.Clear();
        _events.Add(new Docked());
        return true;
    }

    public bool Finish(int delivered)
    {
        if (Voyage.Stage != Stage.Unloading || Sandbox)
        {
            return false;
        }
        Voyage.Stage = Stage.Delivered;
        Voyage.Delivered = delivered;
        _events.Add(new CargoDelivered(delivered));
        return true;
    }

    internal void ReplaceMeteors(IEnumerable<Meteor> meteors)
    {
        _meteors.Clear();
        _meteors.AddRange(meteors);
    }

    private void StepVoyage(float delta)
    {
        if (Voyage.Docked)
        {
            Room(RoomId.Dock).Refill();
            return;
        }
        Doors[ShipLayout.DockDoor].Open = false;
        var guidance = Voyage.Guidance;
        Voyage.Step(delta, Working(SystemKind.Engine), Working(SystemKind.Helm), Working(SystemKind.Sensors));
        if (guidance != Voyage.Guidance)
        {
            _events.Add(new HelmPassed(Voyage.Guidance));
        }
        if (Voyage.Guidance == Guidance.Automatic && Voyage.CanDock && Dock())
        {
            return;
        }
        var ahead = Voyage.Guidance != Guidance.Automatic && Working(SystemKind.Sensors) && Voyage.RockAhead(6f);
        if (ahead && !Voyage.Warned)
        {
            _events.Add(new RockAhead());
        }
        Voyage.Warned = ahead;
        var shaken = Voyage.Turbulence > 0.05f;
        if (shaken && !Voyage.Shaken)
        {
            _events.Add(new TurbulenceMet());
        }
        Voyage.Shaken = shaken;
        if (Voyage.Collide() is { } contact)
        {
            Crash(contact + Layout.Pivot);
        }
    }

    private void Crash(Vector3 contact)
    {
        var (room, face) = Layout.Rooms.Take(Layout.ShipRoomCount)
            .SelectMany(room => room.ExteriorFaces.Select(face => (room, face)))
            .MinBy(pair => Vector3.DistanceSquared(ShipLayout.PointOnFace(pair.room, pair.face, 0.5f, 0.5f), contact));
        var point = Layout.AwayFromGlass(room, face, ShipLayout.PointOnFace(room, face, Between(0.15f, 0.85f), Between(0.2f, 0.7f)));
        Strike(new Meteor(room.Id, face, point, 9f, 4000f + Voyage.Speed * 20f));
    }

    private static Vector3 Limit(Vector3 value, float maximum)
    {
        var length = value.Length();
        return length > maximum ? value * (maximum / length) : value;
    }
}
