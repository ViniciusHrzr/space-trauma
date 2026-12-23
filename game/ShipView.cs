using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class ShipView : Node3D
{
    private readonly record struct Opening(Vector3 Center, Vector3 Size, bool Glass);

    private readonly Dictionary<RoomId, Lamp[]> _lamps = [];
    private readonly Dictionary<RoomId, Beacon> _beacons = [];
    private readonly Dictionary<StaticBody3D, uint> _dockBodies = [];
    private readonly Dictionary<RoomId, Label3D> _labels = [];
    private readonly Dictionary<int, BreachNode> _breaches = [];
    private readonly Dictionary<int, FireNode> _fires = [];
    private readonly List<BreachNode> _scars = [];
    private readonly List<MachineNode> _machines = [];
    private readonly List<DoorNode> _doors = [];
    private readonly Node3D _dock = new();
    private bool _dockShown = true;
    private readonly Node3D[] _decks = [new(), new()];
    private readonly Node3D[] _ceilings = [new(), new()];
    private readonly Material _rib = Shapes.Steel("4a5458", 0.35f, 5f, 5f, rivets: false);
    private readonly StandardMaterial3D _glass = new()
    {
        AlbedoColor = new Color(0.55f, 0.75f, 0.8f, 0.03f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 0.05f,
        MetallicSpecular = 0.15f
    };
    private readonly Node3D _dockCeiling = new();
    private Ship _ship = null!;
    private double _time;

    public IReadOnlyDictionary<int, BreachNode> Breaches => _breaches;
    public IReadOnlyDictionary<int, FireNode> Fires => _fires;
    public IReadOnlyList<MachineNode> Machines => _machines;
    public IReadOnlyList<DoorNode> Doors => _doors;

    public void Build(Ship ship)
    {
        _ship = ship;
        for (var deck = 0; deck < 2; deck++)
        {
            AddChild(_decks[deck]);
            _decks[deck].AddChild(_ceilings[deck]);
        }
        AddChild(_dock);
        _dock.AddChild(_dockCeiling);
        var console = new ConsoleNode();
        console.Build(ship.Layout.Console.ToGodot());
        _dock.AddChild(console);
        var station = new GunStation();
        station.Build(ship.Layout);
        _decks[ship.Layout.Decks - 1].AddChild(station);
        foreach (var room in ship.Rooms)
        {
            BuildRoom(room.Def);
        }
        foreach (var door in ship.Doors)
        {
            var node = new DoorNode();
            node.Build(door);
            _decks[_ship.Layout.Room(door.Def.A).Deck].AddChild(node);
            _doors.Add(node);
            if (door.Def.IsHatch)
            {
                BuildLadder(door.Def);
            }
        }
        foreach (var system in ship.Systems)
        {
            var node = new MachineNode();
            node.Build(ship, system, _machines.Count);
            _decks[_ship.Layout.Room(system.Def.Room).Deck].AddChild(node);
            _machines.Add(node);
        }
    }

    public event Action<BreachNode>? Torn;
    public Func<RoomId, float>? Dimmer { get; set; }

    public void Kick(RoomId room, Vector3 change)
    {
        foreach (var (id, lamps) in _lamps)
        {
            foreach (var lamp in lamps)
            {
                lamp.Kick(change * (id == room ? 1.4f : 0.7f));
            }
        }
        foreach (var other in _ship.Layout.Rooms.Where(other => other.Id != RoomId.Dock || _ship.Voyage.Docked))
        {
            Drizzle(other, other.Id == room ? 90 : 36);
        }
    }

    private void Drizzle(RoomDef room, int amount)
    {
        var dust = Shapes.Burst(amount, 2.4f, 0.5f, 0.02f, Shapes.Paint("6a5c48", 0f, 1f), _ship.GravityIn(room.Id).ToGodot() * 0.35f);
        dust.EmissionShape = CpuParticles3D.EmissionShapeEnum.Box;
        dust.EmissionBoxExtents = new Vector3(room.Size.X * 0.45f, 0.1f, room.Size.Z * 0.45f);
        dust.Position = new Vector3(room.Center.X, room.Max.Y - 0.25f, room.Center.Z);
        dust.Explosiveness = 0.6f;
        AddChild(dust);
        dust.Finished += dust.QueueFree;
        dust.Emitting = true;
    }

    public void SyncBreaches()
    {
        foreach (var breach in _ship.Breaches)
        {
            if (_breaches.ContainsKey(breach.Id))
            {
                continue;
            }
            var node = new BreachNode();
            node.Build(breach);
            AddChild(node);
            _breaches[breach.Id] = node;
            Torn?.Invoke(node);
        }
        foreach (var (id, node) in _breaches.Where(pair => !_ship.Breaches.Contains(pair.Value.Breach)).ToArray())
        {
            _breaches.Remove(id);
            node.Seal();
            _scars.Add(node);
        }
    }

    public void SyncFires()
    {
        foreach (var fire in _ship.Fires)
        {
            if (_fires.ContainsKey(fire.Id))
            {
                continue;
            }
            var node = new FireNode();
            node.Build(fire);
            AddChild(node);
            _fires[fire.Id] = node;
        }
        foreach (var (id, node) in _fires.Where(pair => !_ship.Fires.Contains(pair.Value.Fire)).ToArray())
        {
            _fires.Remove(id);
            node.QueueFree();
        }
    }

    public void Clean()
    {
        SyncFires();
        SyncBreaches();
        foreach (var scar in _scars)
        {
            scar.QueueFree();
        }
        _scars.Clear();
    }

    public void ShowSchematic(bool schematic, int deck)
    {
        _decks[1].Visible = !schematic || deck == 1;
        _dockCeiling.Visible = !schematic;
        ShowDock(_ship.Voyage.Docked);
        for (var i = 0; i < 2; i++)
        {
            _ceilings[i].Visible = !schematic;
        }
        foreach (var (room, label) in _labels)
        {
            label.Visible = schematic && _ship.Layout.Room(room).Deck == deck;
        }
        foreach (var node in _breaches.Values)
        {
            node.Visible = !schematic || _ship.Layout.Room(node.Breach.Room).Deck <= deck;
        }
        foreach (var node in _fires.Values)
        {
            node.Visible = !schematic || _ship.Layout.Room(node.Fire.Room).Deck <= deck;
        }
    }

    private void ShowDock(bool shown)
    {
        if (_dockShown == shown)
        {
            return;
        }
        _dockShown = shown;
        _dock.Visible = shown;
        if (_dockBodies.Count == 0)
        {
            foreach (var body in _dock.FindChildren("*", "StaticBody3D", true, false).Cast<StaticBody3D>())
            {
                _dockBodies[body] = body.CollisionLayer;
            }
        }
        foreach (var (body, layer) in _dockBodies)
        {
            body.CollisionLayer = shown ? layer : 0;
        }
        _labels[RoomId.Dock].Text = "";
    }

    private Node3D FloorOf(RoomDef room) => room.Id == RoomId.Dock ? _dock : _decks[room.Deck];

    private Node3D CeilingOf(RoomDef room) => room.Id == RoomId.Dock ? _dockCeiling : _ceilings[room.Deck];

    public override void _Process(double delta)
    {
        _time += delta;
        var sensors = _ship.Working(SystemKind.Sensors);
        var reactor = _ship.Find(SystemKind.Reactor).Integrity;
        foreach (var room in _ship.Rooms)
        {
            var id = room.Def.Id;
            if (id == RoomId.Dock)
            {
                Shine(id, new Color(0.62f, 0.85f, 1f), 1.7f);
                _labels[id].Text = _ship.Voyage.Docked ? "Doca" : "";
                continue;
            }
            var leaking = _ship.Breaches.Any(breach => breach.Room == id);
            var burning = _ship.Fires.Any(fire => fire.Room == id);
            var hot = id == RoomId.Reactor && _ship.ReactorHeat > 0.35f;
            var alarm = !_ship.Powered || leaking || burning || hot || room.Pressure < Tuning.StandardPressure * 0.6f;
            var pulse = 0.55f + 0.45f * Mathf.Sin((float)_time * 3.2f);
            var flicker = reactor < 0.7f && GD.Randf() > reactor + 0.25f ? 0.25f : 1f;
            var color = alarm ? new Color(1f, 0.13f, 0.06f) : Tint(id);
            var energy = alarm ? 0.35f + 0.8f * pulse : 1.8f * flicker;
            Shine(id, color, energy);
            _beacons[id].Active = alarm;
            _labels[id].Text = sensors
                ? $"{room.Def.Name}\n{room.Pressure / 1000f:0} kPa  {room.Temperature - 273.15f:0} °C{(leaking ? "\nROMBO" : "")}{(burning ? "\nFOGO" : "")}{(hot ? "\nSUPERAQUECENDO" : "")}"
                : $"{room.Def.Name}\nsem sinal";
            _labels[id].Modulate = sensors && alarm ? new Color(1f, 0.35f, 0.25f) : new Color(0.75f, 0.9f, 0.85f);
        }
    }

    private void Shine(RoomId id, Color color, float energy)
    {
        foreach (var lamp in _lamps[id])
        {
            lamp.Shine(color, energy * (Dimmer?.Invoke(id) ?? 1f));
        }
    }

    private static Color Tint(RoomId id) => id switch
    {
        RoomId.Bridge => new Color("c4e2ec"),
        RoomId.Quarters => new Color("ffd2a0"),
        RoomId.Cargo => new Color("e6dcc0"),
        RoomId.LifeSupport => new Color("c0ecd8"),
        RoomId.Reactor => new Color("ffbe90"),
        RoomId.MedBay => new Color("dcf0f4"),
        RoomId.Corridor => new Color("d8e2e4"),
        _ => new Color("ffc490")
    };

    private void BuildRoom(RoomDef room)
    {
        foreach (var face in Enum.GetValues<Face>())
        {
            BuildFace(room, face);
        }
        var middle = Vector3.Right * room.Center.X;
        var floor = new Node3D { Position = middle };
        var ceiling = new Node3D { Position = middle };
        FloorOf(room).AddChild(floor);
        CeilingOf(room).AddChild(ceiling);
        new Dressing(_ship, room, floor, ceiling).Build();
        var center = room.Center.ToGodot();
        var top = room.Max.Y;
        var spread = room.Size.Z * 0.25f;
        _lamps[room.Id] = new[] { -spread, spread }.Select(offset =>
        {
            var lamp = new Lamp();
            lamp.Build(_ship, room.Id, middle + new Vector3(offset > 0f ? 0.35f : -0.35f, top - 0.04f, center.Z + (room.Id == RoomId.Bridge && offset < 0f ? -0.9f : offset)));
            FloorOf(room).AddChild(lamp);
            return lamp;
        }).ToArray();
        var beacon = new Beacon { Position = middle + new Vector3(-1.4f, top - 0.32f, room.Max.Z - 0.4f) };
        _beacons[room.Id] = beacon;
        FloorOf(room).AddChild(beacon);
        var label = new Label3D
        {
            Position = new Vector3(center.X, room.Min.Y + 2.2f, center.Z),
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
            FixedSize = false,
            PixelSize = 0.012f,
            FontSize = 48,
            OutlineSize = 12,
            Visible = false
        };
        _labels[room.Id] = label;
        AddChild(label);
    }

    private void BuildFace(RoomDef room, Face face)
    {
        var exterior = room.ExteriorFaces.Contains(face);
        var thickness = exterior ? ShipLayout.WallThickness : ShipLayout.WallThickness * 0.5f;
        var normal = ShipLayout.InwardNormal(face).ToGodot();
        var size = room.Size.ToGodot() + Vector3.One * ShipLayout.WallThickness;
        var center = room.Center.ToGodot() - normal * (Along(room.Size.ToGodot(), normal) * 0.5f + thickness * 0.5f);
        size = Replace(size, normal, thickness);
        var parent = face == Face.Up ? CeilingOf(room) : FloorOf(room);
        var material = face == Face.Down ? Dressing.Floor(room.Id) : face == Face.Up ? Dressing.Ceiling(room.Id) : Dressing.Wall(room.Id);
        var body = new StaticBody3D { CollisionLayer = Shapes.WorldLayer, CollisionMask = 0 };
        parent.AddChild(body);
        if (FindOpening(room, face) is not { } opening)
        {
            AddSlab(body, size, center, material);
            return;
        }
        var (u, v) = Axes(normal);
        var low = center - size * 0.5f;
        var high = center + size * 0.5f;
        var holeLow = opening.Center - opening.Size * 0.5f;
        var holeHigh = opening.Center + opening.Size * 0.5f;
        AddSpan(body, center, size, u, low, holeLow, material);
        AddSpan(body, center, size, u, holeHigh, high, material);
        var middle = Replace(center, u, Along(opening.Center, u));
        var narrow = Replace(size, u, Along(opening.Size, u));
        AddSpan(body, middle, narrow, v, low, holeLow, material);
        AddSpan(body, middle, narrow, v, holeHigh, high, material);
        if (opening.Glass)
        {
            AddSlab(body, Replace(opening.Size, normal, 0.08f), Replace(opening.Center, normal, Along(center, normal)), _glass);
        }
    }

    private Opening? FindOpening(RoomDef room, Face face)
    {
        if (_ship.Layout.Windows.FirstOrDefault(window => window.Room == room.Id && window.Face == face) is { } glass)
        {
            var span = face switch
            {
                Face.Left or Face.Right => new Vector3(1f, glass.Size.Y, glass.Size.X),
                Face.Up or Face.Down => new Vector3(glass.Size.X, 1f, glass.Size.Y),
                _ => new Vector3(glass.Size.X, glass.Size.Y, 1f)
            };
            return new Opening(glass.Center.ToGodot(), span, true);
        }
        foreach (var door in _ship.Layout.Doors)
        {
            if (door.A != room.Id && door.B != room.Id)
            {
                continue;
            }
            var center = door.Center.ToGodot();
            var toward = center - room.Center.ToGodot();
            var sideways = door.Axis == System.Numerics.Vector3.UnitX;
            var side = door.IsHatch ? toward.Y < 0f ? Face.Down : Face.Up
                : sideways ? toward.X < 0f ? Face.Left : Face.Right
                : toward.Z < 0f ? Face.Front : Face.Back;
            if (side == face)
            {
                return new Opening(center, door.IsHatch
                    ? new Vector3(door.Size.X, 1f, door.Size.Y)
                    : sideways ? new Vector3(1f, door.Size.Y, door.Size.X)
                    : new Vector3(door.Size.X, door.Size.Y, 1f), false);
            }
        }
        return null;
    }

    private static void AddSpan(StaticBody3D body, Vector3 center, Vector3 size, Vector3 axis, Vector3 from, Vector3 to, Material material)
    {
        var start = Along(from, axis);
        var length = Along(to, axis) - start;
        if (length > 0.01f)
        {
            AddSlab(body, Replace(size, axis, length), Replace(center, axis, start + length * 0.5f), material);
        }
    }

    private static void AddSlab(StaticBody3D body, Vector3 size, Vector3 center, Material material)
    {
        body.AddChild(Shapes.Box(size, center, material));
        body.AddChild(Shapes.BoxCollider(size, center));
    }

    private void BuildLadder(DoorDef door)
    {
        var center = door.Center.ToGodot();
        var side = Mathf.Sign(center.X);
        var x = center.X + side * 0.62f;
        var ladder = new Node3D();
        _decks[0].AddChild(ladder);
        foreach (var offset in new[] { -0.3f, 0.3f })
        {
            ladder.AddChild(Shapes.Box(new Vector3(0.06f, 3.3f, 0.06f), new Vector3(x, 1.65f, center.Z + offset), _rib));
        }
        for (var y = 0.3f; y < 3.3f; y += 0.35f)
        {
            ladder.AddChild(Shapes.Box(new Vector3(0.05f, 0.05f, 0.6f), new Vector3(x, y, center.Z), _rib));
        }
    }

    private static (Vector3 U, Vector3 V) Axes(Vector3 normal) =>
        Mathf.Abs(normal.X) > 0.5f ? (Vector3.Back, Vector3.Up)
        : Mathf.Abs(normal.Y) > 0.5f ? (Vector3.Right, Vector3.Back)
        : (Vector3.Right, Vector3.Up);

    private static float Along(Vector3 value, Vector3 axis) => value.Dot(axis.Abs());

    private static Vector3 Replace(Vector3 value, Vector3 axis, float amount) =>
        value * (Vector3.One - axis.Abs()) + axis.Abs() * amount;
}
