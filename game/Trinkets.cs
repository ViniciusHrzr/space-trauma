using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Trinkets : Node3D
{
    private sealed record Piece(RigidBody3D Body, Transform3D Home, float Area, double Expires);

    private readonly List<Piece> _pieces = [];
    private Ship _ship = null!;
    private double _time;

    public IEnumerable<RigidBody3D> Bodies => _pieces.Where(piece => !piece.Body.Freeze).Select(piece => piece.Body);
    public int Count => _pieces.Count;
    public float Restlessness { get; private set; }

    public void Build(Ship ship)
    {
        _ship = ship;
        var random = new Random(11);
        foreach (var (room, x, z) in Spots())
        {
            var floor = ShipLayout.Room(room).Min.Y;
            Add(random.Next(6), new Vector3(x, floor + 0.25f, z), random.NextSingle() * Mathf.Tau, double.MaxValue);
        }
    }

    public void Scatter(Vector3 position, Vector3 normal, Vector3 speed)
    {
        for (var i = 0; i < 12; i++)
        {
            var aside = new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f);
            var body = Add(6, position + normal * 0.45f + aside * 0.5f, GD.Randf() * Mathf.Tau, _time + 25d + GD.Randf() * 10d);
            body.LinearVelocity = normal * (3f + GD.Randf() * 5f) + aside * 5f + speed;
            body.AngularVelocity = aside * 20f;
        }
    }

    public void Kick(Vector3 change)
    {
        foreach (var piece in _pieces)
        {
            piece.Body.LinearVelocity += -change * (1f + GD.Randf()) + Vector3.Up * (0.8f + GD.Randf() * 1.4f);
            piece.Body.AngularVelocity += new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f) * 8f;
        }
    }

    public void ReturnHome()
    {
        foreach (var piece in _pieces.ToArray())
        {
            if (piece.Expires < double.MaxValue)
            {
                Remove(piece);
                continue;
            }
            piece.Body.Visible = true;
            piece.Body.Freeze = false;
            piece.Body.CollisionLayer = Shapes.DebrisLayer;
            piece.Body.GlobalTransform = piece.Home;
            piece.Body.LinearVelocity = Vector3.Zero;
            piece.Body.AngularVelocity = Vector3.Zero;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        _time += delta;
        var motion = 0f;
        foreach (var piece in _pieces.ToArray())
        {
            if (piece.Expires < _time)
            {
                Remove(piece);
                continue;
            }
            var body = piece.Body;
            if (body.Freeze)
            {
                continue;
            }
            var place = body.GlobalPosition.ToSim();
            if (ShipLayout.RoomAt(place) is not { } def || (def.Id == RoomId.Dock && !_ship.Voyage.Docked) ||
                _ship.Breaches.Any(breach => breach.Room == def.Id && breach.WeldProgress < 0.6f &&
                    System.Numerics.Vector3.Distance(breach.Position, place) < breach.Radius + 0.12f))
            {
                body.Freeze = true;
                body.Visible = false;
                body.CollisionLayer = 0;
                continue;
            }
            var wind = _ship.WindAt(def.Id, place).ToGodot();
            var relative = wind - body.LinearVelocity;
            var drag = wind.Length() < 0.4f ? Vector3.Zero : relative * (relative.Length() * 0.5f * _ship.Room(def.Id).Density * piece.Area);
            var drift = def.Id == RoomId.Dock ? Vector3.Zero : _ship.Drift.ToGodot();
            body.ApplyCentralForce((_ship.GravityIn(def.Id).ToGodot() + drift) * body.Mass + drag.LimitLength(60f * body.Mass));
            motion += body.LinearVelocity.Length();
        }
        Restlessness = _pieces.Count == 0 ? 0f : motion / _pieces.Count;
    }

    private static IEnumerable<(RoomId, float, float)> Spots() =>
    [
        (RoomId.Bridge, -1.6f, -11.6f), (RoomId.Bridge, 1.4f, -8.2f), (RoomId.Bridge, -0.6f, -5.4f), (RoomId.Bridge, 3.1f, -9.8f),
        (RoomId.Quarters, -2.2f, 1.9f), (RoomId.Quarters, -1.7f, 3.9f), (RoomId.Quarters, 1.8f, 0.8f), (RoomId.Quarters, 1.7f, 2.9f),
        (RoomId.Quarters, -3.1f, 1.6f), (RoomId.Quarters, 0.9f, 5.2f), (RoomId.Quarters, 1.5f, -3f),
        (RoomId.Cargo, -1.5f, -12.6f), (RoomId.Cargo, -2.2f, -14.9f), (RoomId.Cargo, 1.7f, -8.4f), (RoomId.Cargo, 2.6f, -9.9f), (RoomId.Cargo, -1.3f, -7.1f),
        (RoomId.LifeSupport, 1.4f, -4.6f), (RoomId.LifeSupport, -1.2f, -1.2f), (RoomId.LifeSupport, 1.9f, -0.9f),
        (RoomId.Reactor, 1.6f, 2.2f), (RoomId.Reactor, 2.5f, 5.9f), (RoomId.Reactor, -0.4f, 6.8f), (RoomId.Reactor, 0.9f, 1f),
        (RoomId.Engine, 2.6f, 11.2f), (RoomId.Engine, -2.5f, 11.6f), (RoomId.Engine, 1.2f, 9.6f), (RoomId.Engine, -1.1f, 9.1f), (RoomId.Engine, 2.9f, 15.2f)
    ];

    private RigidBody3D Add(int kind, Vector3 position, float turn, double expires)
    {
        var (size, mass, mesh) = Shape(kind);
        var body = new RigidBody3D
        {
            Transform = new Transform3D(new Basis(Vector3.Up, turn), position),
            Mass = mass,
            GravityScale = 0f,
            CanSleep = false,
            LinearDamp = 0.05f,
            AngularDamp = 0.3f,
            CollisionLayer = Shapes.DebrisLayer,
            CollisionMask = Shapes.Hard | Shapes.LooseLayer | Shapes.PlayerLayer | Shapes.DebrisLayer,
            PhysicsMaterialOverride = new PhysicsMaterial { Friction = 0.5f, Bounce = 0.35f }
        };
        body.AddChild(mesh);
        body.AddChild(Shapes.BoxCollider(size, Vector3.Zero));
        AddChild(body);
        _pieces.Add(new Piece(body, body.GlobalTransform, Mathf.Max(size.X, size.Z) * Mathf.Max(size.Y, 0.08f) * 1.4f, expires));
        return body;
    }

    private static (Vector3, float, Node3D) Shape(int kind)
    {
        var group = new Node3D();
        switch (kind)
        {
            case 0:
                group.AddChild(Shapes.Cylinder(0.05f, 0.11f, Vector3.Zero, Shapes.Paint("8c8f86", 0.2f, 0.5f)));
                group.AddChild(Shapes.Ring(0.025f, 0.037f, new Vector3(0.055f, 0f, 0f), Shapes.Paint("8c8f86", 0.2f, 0.5f)));
                return (new Vector3(0.1f, 0.11f, 0.1f), 0.3f, group);
            case 1:
                group.AddChild(Shapes.Box(new Vector3(0.04f, 0.03f, 0.3f), Vector3.Zero, Shapes.Paint("6d7276", 0.8f, 0.4f)));
                group.AddChild(Shapes.Box(new Vector3(0.1f, 0.035f, 0.06f), new Vector3(0f, 0f, -0.15f), Shapes.Paint("6d7276", 0.8f, 0.4f)));
                return (new Vector3(0.1f, 0.04f, 0.34f), 0.8f, group);
            case 2:
                group.AddChild(Shapes.Cylinder(0.045f, 0.14f, Vector3.Zero, Shapes.Steel("7a2f1d", 0.6f, 3f, 3f, anchored: false, rivets: false)));
                return (new Vector3(0.09f, 0.14f, 0.09f), 0.35f, group);
            case 3:
                group.AddChild(Shapes.Box(new Vector3(0.36f, 0.2f, 0.2f), Vector3.Zero, Shapes.Steel("7b2216", 0.55f, 3f, 3f, anchored: false, rivets: false)));
                group.AddChild(Shapes.Box(new Vector3(0.2f, 0.03f, 0.03f), new Vector3(0f, 0.13f, 0f), Shapes.Paint("202020")));
                return (new Vector3(0.36f, 0.22f, 0.2f), 2.5f, group);
            case 4:
                group.AddChild(Shapes.Box(new Vector3(0.21f, 0.012f, 0.29f), Vector3.Zero, Shapes.Paint("b9b195", 0f, 1f)));
                return (new Vector3(0.21f, 0.03f, 0.29f), 0.12f, group);
            case 5:
                group.AddChild(Shapes.Cylinder(0.09f, 0.42f, Vector3.Zero, Shapes.Steel("4d5a3a", 0.5f, 3f, 3f, anchored: false, rivets: false)));
                group.AddChild(Shapes.Cylinder(0.03f, 0.08f, new Vector3(0f, 0.25f, 0f), Shapes.Paint("8a6a2a", 0.8f, 0.4f)));
                return (new Vector3(0.17f, 0.46f, 0.17f), 3f, group);
            default:
                var size = new Vector3(0.08f + GD.Randf() * 0.2f, 0.02f, 0.06f + GD.Randf() * 0.16f);
                group.AddChild(Shapes.Box(size, Vector3.Zero, Shapes.Steel("4a504c", 0.8f, 3f, 3f, anchored: false, rivets: false)));
                return (size + Vector3.Up * 0.02f, 0.6f, group);
        }
    }

    private void Remove(Piece piece)
    {
        _pieces.Remove(piece);
        piece.Body.QueueFree();
    }
}
