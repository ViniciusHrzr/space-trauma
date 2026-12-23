using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class ShipView : Node3D
{
    private readonly record struct Opening(Vector3 Center, Vector3 Size, bool Glass);

    private readonly Dictionary<RoomId, OmniLight3D> _lamps = [];
    private readonly Dictionary<RoomId, StandardMaterial3D> _tubes = [];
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
    private readonly StandardMaterial3D _wall = Shapes.Paint("3b4146");
    private readonly StandardMaterial3D _floor = Shapes.Paint("2a2d30", 0.6f, 0.6f);
    private readonly StandardMaterial3D _rib = Shapes.Paint("5b4a38", 0.7f, 0.55f);
    private readonly StandardMaterial3D _pipe = Shapes.Paint("6b3a24", 0.6f, 0.5f);
    private readonly StandardMaterial3D _glass = new()
    {
        AlbedoColor = new Color(0.35f, 0.5f, 0.55f, 0.18f),
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 0.1f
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
        console.Build(new Vector3(0f, 0f, -26.4f));
        _dock.AddChild(console);
        foreach (var room in ship.Rooms)
        {
            BuildRoom(room.Def);
        }
        foreach (var door in ship.Doors)
        {
            var node = new DoorNode();
            node.Build(door);
            _decks[ShipLayout.Room(door.Def.A).Deck].AddChild(node);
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
            _decks[ShipLayout.Room(system.Def.Room).Deck].AddChild(node);
            _machines.Add(node);
        }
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
            label.Visible = schematic && ShipLayout.Room(room).Deck == deck;
        }
        foreach (var node in _breaches.Values)
        {
            node.Visible = !schematic || ShipLayout.Room(node.Breach.Room).Deck <= deck;
        }
        foreach (var node in _fires.Values)
        {
            node.Visible = !schematic || ShipLayout.Room(node.Fire.Room).Deck <= deck;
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
        foreach (var body in _dock.GetChildren().OfType<StaticBody3D>().Concat(_dockCeiling.GetChildren().OfType<StaticBody3D>()))
        {
            body.CollisionLayer = !shown ? 0 : body is ConsoleNode ? Shapes.WorldLayer | Shapes.TargetLayer : Shapes.WorldLayer;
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
                _lamps[id].LightColor = new Color(0.7f, 0.85f, 1f);
                _lamps[id].LightEnergy = 1.8f;
                _labels[id].Text = _ship.Voyage.Docked ? "Doca" : "";
                continue;
            }
            var leaking = _ship.Breaches.Any(breach => breach.Room == id);
            var burning = _ship.Fires.Any(fire => fire.Room == id);
            var hot = id == RoomId.Reactor && _ship.ReactorHeat > 0.35f;
            var alarm = !_ship.Powered || leaking || burning || hot || room.Pressure < Tuning.StandardPressure * 0.6f;
            var pulse = 0.55f + 0.45f * Mathf.Sin((float)_time * 3.2f);
            var flicker = reactor < 0.7f && GD.Randf() > reactor + 0.25f ? 0.25f : 1f;
            var color = alarm ? new Color(1f, 0.12f, 0.06f) : new Color(1f, 0.82f, 0.58f);
            var energy = alarm ? 0.5f + 1.4f * pulse : 1.5f * flicker;
            _lamps[id].LightColor = color;
            _lamps[id].LightEnergy = energy;
            _tubes[id].Emission = color;
            _tubes[id].EmissionEnergyMultiplier = energy * 1.6f;
            _labels[id].Text = sensors
                ? $"{room.Def.Name}\n{room.Pressure / 1000f:0} kPa  {room.Temperature - 273.15f:0} °C{(leaking ? "\nROMBO" : "")}{(burning ? "\nFOGO" : "")}{(hot ? "\nSUPERAQUECENDO" : "")}"
                : $"{room.Def.Name}\nsem sinal";
            _labels[id].Modulate = sensors && alarm ? new Color(1f, 0.35f, 0.25f) : new Color(0.75f, 0.9f, 0.85f);
        }
    }

    private void BuildRoom(RoomDef room)
    {
        foreach (var face in Enum.GetValues<Face>())
        {
            BuildFace(room, face);
        }
        BuildDressing(room);
        var center = room.Center.ToGodot();
        var top = room.Max.Y;
        var tube = Shapes.Glow("ffd6a0", 2f);
        _tubes[room.Id] = tube;
        CeilingOf(room).AddChild(Shapes.Box(new Vector3(0.18f, 0.08f, 1.6f), new Vector3(0f, top - 0.06f, center.Z), tube));
        var lamp = new OmniLight3D
        {
            Position = new Vector3(0f, top - 0.45f, center.Z),
            OmniRange = 9f,
            OmniAttenuation = 1.3f,
            ShadowEnabled = true,
            LightVolumetricFogEnergy = 1.5f
        };
        _lamps[room.Id] = lamp;
        FloorOf(room).AddChild(lamp);
        var label = new Label3D
        {
            Position = new Vector3(0f, room.Min.Y + 2.2f, center.Z),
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
        var material = face == Face.Down ? _floor : _wall;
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

    private static Opening? FindOpening(RoomDef room, Face face)
    {
        if (room.Id == RoomId.Bridge && face == Face.Front)
        {
            return new Opening(new Vector3(0f, room.Min.Y + 1.7f, room.Min.Z), new Vector3(5.6f, 1.5f, 1f), true);
        }
        foreach (var door in ShipLayout.Doors)
        {
            if (door.A != room.Id && door.B != room.Id)
            {
                continue;
            }
            var center = door.Center.ToGodot();
            var toward = center - room.Center.ToGodot();
            var side = door.IsHatch
                ? toward.Y < 0f ? Face.Down : Face.Up
                : toward.Z < 0f ? Face.Front : Face.Back;
            if (side == face)
            {
                return new Opening(center, door.IsHatch
                    ? new Vector3(door.Size.X, 1f, door.Size.Y)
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

    private void BuildDressing(RoomDef room)
    {
        var deck = FloorOf(room);
        var height = room.Size.Y;
        var middle = room.Center.Y;
        for (var z = room.Min.Z + 0.8f; z < room.Max.Z - 0.4f; z += 2.1f)
        {
            deck.AddChild(Shapes.Box(new Vector3(0.14f, height, 0.22f), new Vector3(room.Min.X + 0.07f, middle, z), _rib));
            deck.AddChild(Shapes.Box(new Vector3(0.14f, height, 0.22f), new Vector3(room.Max.X - 0.07f, middle, z), _rib));
            CeilingOf(room).AddChild(Shapes.Box(new Vector3(room.Size.X, 0.14f, 0.22f), new Vector3(0f, room.Max.Y - 0.07f, z), _rib));
        }
        foreach (var x in new[] { room.Min.X + 0.35f, room.Max.X - 0.35f })
        {
            var pipe = Shapes.Cylinder(0.1f, room.Size.Z, new Vector3(x, room.Max.Y - 0.4f, room.Center.Z), _pipe, 6);
            pipe.RotationDegrees = new Vector3(90f, 0f, 0f);
            CeilingOf(room).AddChild(pipe);
        }
        if (room.Id == RoomId.Quarters)
        {
            foreach (var z in new[] { 1f, 3.4f })
            {
                AddFurniture(deck, new Vector3(1f, 0.4f, 2f), new Vector3(3.3f, room.Min.Y + 0.4f, z), Shapes.Paint("4d5340", 0f, 0.95f));
                AddFurniture(deck, new Vector3(1f, 0.15f, 2f), new Vector3(3.3f, room.Min.Y + 1.6f, z), Shapes.Paint("4d5340", 0f, 0.95f));
            }
        }
    }

    private static void AddFurniture(Node3D parent, Vector3 size, Vector3 position, Material material)
    {
        var body = new StaticBody3D { CollisionLayer = Shapes.WorldLayer, CollisionMask = 0 };
        parent.AddChild(body);
        AddSlab(body, size, position, material);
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
