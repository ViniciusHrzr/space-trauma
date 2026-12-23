using System.Numerics;

namespace SpaceTrauma.Sim;

public enum Stage { Loading, Travel, Unloading, Delivered }

public readonly record struct Rock(Vector2 Position, float Radius);

public sealed class Voyage
{
    private int _seed;
    private Rock[] _rocks = [];

    public Voyage(int seed) => Seed = seed;

    public int Seed
    {
        get => _seed;
        internal set
        {
            if (_seed == value && _rocks.Length > 0)
            {
                return;
            }
            _seed = value;
            _rocks = Scatter(value);
        }
    }

    public IReadOnlyList<Rock> Rocks => _rocks;
    public Stage Stage { get; internal set; }
    public Vector2 Position { get; internal set; }
    public Vector2 Velocity { get; internal set; }
    public float Heading { get; internal set; }
    public float Throttle { get; internal set; }
    public float Course { get; internal set; }
    public float Thrust { get; internal set; }
    public float Elapsed { get; internal set; }
    public int Delivered { get; internal set; }
    internal int LastRock { get; set; } = -1;
    internal bool Warned { get; set; }

    public static Vector2 Destination => new(Tuning.RouteLength, 0f);
    public float Speed => Velocity.Length();
    public float Remaining => Vector2.Distance(Position, Destination);
    public bool Docked => Stage != Stage.Travel;
    public bool CanDock => Stage == Stage.Travel && Remaining < Tuning.DockDistance && Speed < Tuning.DockSpeed;

    public Vector2 Relative(Vector2 point)
    {
        var offset = point - Position;
        var (sine, cosine) = MathF.SinCos(Heading);
        return new Vector2(offset.Y * cosine - offset.X * sine, offset.X * cosine + offset.Y * sine);
    }

    internal void Step(float delta, bool engine)
    {
        Elapsed += delta;
        var turn = Math.Clamp(Course - Heading, -Tuning.TurnRate * delta, Tuning.TurnRate * delta);
        Heading += turn;
        Thrust = engine ? Throttle * Tuning.EngineAcceleration : 0f;
        var (sine, cosine) = MathF.SinCos(Heading);
        Velocity += new Vector2(cosine, sine) * Thrust * delta;
        Position += Velocity * delta;
    }

    internal int Collision()
    {
        for (var i = 0; i < _rocks.Length; i++)
        {
            if (i != LastRock && Vector2.Distance(_rocks[i].Position, Position) < _rocks[i].Radius + Tuning.ShipRadius)
            {
                return i;
            }
        }
        return -1;
    }

    internal bool RockAhead(float seconds)
    {
        if (Speed < 5f)
        {
            return false;
        }
        var direction = Velocity / Speed;
        return _rocks.Where((_, index) => index != LastRock).Any(rock =>
        {
            var offset = rock.Position - Position;
            var along = Vector2.Dot(offset, direction);
            var across = (offset - direction * along).Length();
            return along > 0f && along < Speed * seconds && across < rock.Radius + Tuning.ShipRadius;
        });
    }

    private static Rock[] Scatter(int seed)
    {
        var random = new Random(seed);
        return Enumerable.Range(0, Tuning.RockCount).Select(index =>
        {
            var along = 1500f + (Tuning.RouteLength - 3000f) * (index + random.NextSingle()) / Tuning.RockCount;
            var across = (random.NextSingle() - 0.5f) * 1800f;
            return new Rock(new Vector2(along, across), 40f + random.NextSingle() * 90f);
        }).ToArray();
    }
}

public sealed partial class Ship
{
    public Voyage Voyage { get; }

    public Vector3 Drift => Voyage.Stage == Stage.Travel ? new Vector3(0f, 0f, Voyage.Thrust) : Vector3.Zero;

    public bool CanDepart => Voyage.Stage == Stage.Loading &&
                             _crew.All(member => member.Down || member.Room != RoomId.Dock);

    public void Steer(float throttle, float course)
    {
        if (!Working(SystemKind.Helm) || !float.IsFinite(throttle) || !float.IsFinite(course))
        {
            return;
        }
        Voyage.Throttle = Math.Clamp(throttle, -0.5f, 1f);
        Voyage.Course = Math.Clamp(course, -MathF.PI, MathF.PI);
    }

    public void Teleport(float along) => Voyage.Position = new Vector2(along, 0f);

    public bool Depart()
    {
        if (!CanDepart)
        {
            return false;
        }
        Voyage.Stage = Stage.Travel;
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
        Voyage.Velocity = Vector2.Zero;
        Voyage.Throttle = 0f;
        Voyage.Thrust = 0f;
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

    private void StepVoyage(float delta)
    {
        if (Voyage.Docked)
        {
            Room(RoomId.Dock).Refill();
            return;
        }
        Doors[ShipLayout.DockDoor].Open = false;
        Voyage.Step(delta, Working(SystemKind.Engine));
        var ahead = Working(SystemKind.Sensors) && Voyage.RockAhead(25f);
        if (ahead && !Voyage.Warned)
        {
            _events.Add(new RockAhead());
        }
        Voyage.Warned = ahead;
        var hit = Voyage.Collision();
        if (hit < 0)
        {
            return;
        }
        Voyage.LastRock = hit;
        var room = ShipLayout.Room((RoomId)_random.Next(ShipLayout.ShipRoomCount));
        var face = room.ExteriorFaces[_random.Next(room.ExteriorFaces.Length)];
        var point = ShipLayout.AwayFromGlass(room, face, ShipLayout.PointOnFace(room, face, Between(0.15f, 0.85f), Between(0.2f, 0.7f)));
        Voyage.Velocity *= 0.75f;
        Strike(new Meteor(room.Id, face, point, 9f, 4000f + Voyage.Speed * 20f));
    }
}
