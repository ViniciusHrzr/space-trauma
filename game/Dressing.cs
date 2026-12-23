using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public sealed partial class Dressing(Ship ship, RoomDef def, Node3D floor, Node3D ceiling)
{
    private static readonly Dictionary<RoomId, (string Wall, string Trim, string Pipe)> Palette = new()
    {
        [RoomId.Bridge] = ("6a7678", "2b3336", "38474b"),
        [RoomId.Quarters] = ("7d776a", "3a3632", "4a463e"),
        [RoomId.Cargo] = ("646a64", "2f3432", "7a4a22"),
        [RoomId.LifeSupport] = ("687a72", "2a3632", "2f5a4c"),
        [RoomId.Reactor] = ("6c6a66", "34312f", "7a3f1e"),
        [RoomId.Engine] = ("625e5a", "322f2d", "6a4326"),
        [RoomId.MedBay] = ("8a9494", "36403f", "3d6468"),
        [RoomId.Corridor] = ("70797c", "2c3336", "44525a"),
        [RoomId.Dock] = ("666e74", "2c3136", "6a5a24")
    };

    private readonly Random _random = new((int)def.Id * 31 + 7);
    private readonly RoomDef _room = def with { Min = Shift(def, def.Min), Max = Shift(def, def.Max) };
    private readonly WindowDef[] _windows = ship.Layout.Windows.Where(window => window.Room == def.Id)
        .Select(window => window with { Center = Shift(def, window.Center) }).ToArray();
    private readonly DoorDef[] _doors = ship.Layout.Doors.Where(door => door.A == def.Id || door.B == def.Id)
        .Select(door => door with { Center = Shift(def, door.Center) }).ToArray();
    private readonly SystemDef[] _systems = ship.Layout.Systems.Where(system => system.Room == def.Id)
        .Select(system => system with { Position = Shift(def, system.Position) }).ToArray();

    public static ShaderMaterial Wall(RoomId id) => Shapes.Steel(Palette[id].Wall, 0.3f, 1.4f, 1.05f, metal: 0.25f);

    public static ShaderMaterial Floor(RoomId id) => Shapes.Steel(id == RoomId.Quarters ? "3a3834" : "2c3134", 0.3f, 1f, 1f, tread: id != RoomId.Quarters);

    public static ShaderMaterial Ceiling(RoomId id) => Shapes.Steel(Palette[id].Trim, 0.35f, 1.2f, 1.2f);

    private ShaderMaterial Trim => Shapes.Steel(Palette[_room.Id].Trim, 0.35f, 6f, 6f, rivets: false);

    private ShaderMaterial Pipe => Shapes.Steel(Palette[_room.Id].Pipe, 0.35f, 9f, 9f, rivets: false);

    private float Low => _room.Min.Y;

    private float High => _room.Max.Y;

    public void Build()
    {
        Frames();
        Pipes();
        Cables();
        Walkway();
        WallLights();
        Vents();
        Ends();
        Furnish();
        Shapes.Merge(floor);
        Shapes.Merge(ceiling);
    }

    private static System.Numerics.Vector3 Shift(RoomDef def, System.Numerics.Vector3 point) => point with { X = point.X - def.Center.X };

    private IEnumerable<DoorDef> SideDoors(float side) =>
        _doors.Where(door => door.Axis == System.Numerics.Vector3.UnitX && Mathf.Sign(door.Center.X) == Mathf.Sign(side));

    private bool Open(float side, float z, float pad) =>
        _windows.Any(window => window.Face == (side < 0f ? Face.Left : Face.Right) && Near(window.Center.Z, z, window.Size.X * 0.5f + pad)) ||
        SideDoors(side).Any(door => Near(door.Center.Z, z, door.Size.X * 0.5f + pad + 0.2f));

    private IEnumerable<(float Middle, float Length)> Stretches(float side)
    {
        var from = _room.Min.Z;
        foreach (var door in SideDoors(side).OrderBy(door => door.Center.Z))
        {
            var to = door.Center.Z - door.Size.X * 0.5f - 0.3f;
            yield return ((from + to) * 0.5f, to - from);
            from = to + door.Size.X + 0.6f;
        }
        yield return ((from + _room.Max.Z) * 0.5f, _room.Max.Z - from);
    }

    private bool Skylight(float z, float pad) => _windows.Any(window =>
        window.Face == Face.Up && Mathf.Abs(window.Center.Z - z) < window.Size.Y * 0.5f + pad);

    private void Frames()
    {
        var shell = Shapes.Steel(Palette[_room.Id].Wall, 0.28f, 1.4f, 1.4f, metal: 0.25f, rivets: false);
        foreach (var side in new[] { -1f, 1f })
        {
            var x = side * _room.Max.X;
            var brow = Shapes.Box(new Vector3(0.72f, 0.06f, _room.Size.Z), new Vector3(x - side * 0.24f, High - 0.24f, _room.Center.Z), shell);
            brow.RotationDegrees = new Vector3(0f, 0f, side * -45f);
            ceiling.AddChild(brow);
            foreach (var (middle, length) in Stretches(side))
            {
                var kick = Shapes.Box(new Vector3(0.3f, 0.05f, length), new Vector3(x - side * 0.1f, Low + 0.1f, middle), Trim);
                kick.RotationDegrees = new Vector3(0f, 0f, side * 45f);
                floor.AddChild(kick);
                floor.AddChild(Shapes.Box(new Vector3(0.05f, 0.09f, length), new Vector3(x - side * 0.03f, Low + 0.78f, middle), Trim));
            }
            floor.AddChild(Shapes.Box(new Vector3(0.05f, 0.05f, _room.Size.Z), new Vector3(x - side * 0.03f, High - 0.56f, _room.Center.Z), Trim));
        }
        for (var z = _room.Min.Z + 0.5f; z < _room.Max.Z - 0.2f; z += 2.05f)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * _room.Max.X;
                var brace = Shapes.Box(new Vector3(0.86f, 0.12f, 0.36f), new Vector3(x - side * 0.27f, High - 0.27f, z), Trim);
                brace.RotationDegrees = new Vector3(0f, 0f, side * -45f);
                ceiling.AddChild(brace);
                if (Open(side, z, 0.24f))
                {
                    continue;
                }
                floor.AddChild(Shapes.Box(new Vector3(0.14f, High - Low - 0.4f, 0.36f), new Vector3(x - side * 0.07f, Low + (High - Low - 0.4f) * 0.5f, z), Trim));
                floor.AddChild(Shapes.Box(new Vector3(0.18f, 1.2f, 0.2f), new Vector3(x - side * 0.09f, Low + 1.5f, z), shell));
                floor.AddChild(Shapes.Box(new Vector3(0.02f, 0.34f, 0.03f), new Vector3(x - side * 0.185f, Low + 1.5f, z), Shapes.Glow(Accent, 1.1f)));
            }
            if (!Skylight(z, 0.24f))
            {
                ceiling.AddChild(Shapes.Box(new Vector3(_room.Size.X - 1f, 0.12f, 0.36f), new Vector3(0f, High - 0.06f, z), Trim));
            }
        }
        Panes(shell);
    }

    private string Accent => _room.Id switch
    {
        RoomId.Bridge or RoomId.Dock or RoomId.MedBay or RoomId.Corridor => "58c8d8",
        RoomId.LifeSupport => "62d8a0",
        RoomId.Reactor or RoomId.Engine => "ff7a30",
        _ => "ffb060"
    };

    private void Panes(Material shell)
    {
        foreach (var window in _windows)
        {
            var normal = ShipLayout.InwardNormal(window.Face).ToGodot();
            var center = window.Center.ToGodot() + normal * 0.05f;
            var (along, across) = window.Face switch
            {
                Face.Left or Face.Right => (Vector3.Back, Vector3.Up),
                Face.Up or Face.Down => (Vector3.Right, Vector3.Back),
                _ => (Vector3.Right, Vector3.Up)
            };
            var parent = window.Face == Face.Up ? ceiling : floor;
            var (width, height) = (window.Size.X, window.Size.Y);
            var depth = normal.Abs() * 0.2f;
            foreach (var side in new[] { -1f, 1f })
            {
                parent.AddChild(Shapes.Box(along * (width + 0.3f) + across * 0.15f + depth, center + across * (side * (height * 0.5f + 0.03f)), Trim));
                parent.AddChild(Shapes.Box(across * (height + 0.3f) + along * 0.15f + depth, center + along * (side * (width * 0.5f + 0.03f)), Trim));
                foreach (var end in new[] { -1f, 1f })
                {
                    var corner = Shapes.Box(new Vector3(0.42f, 0.16f, 0.17f), center + along * (side * (width * 0.5f - 0.07f)) + across * (end * (height * 0.5f - 0.07f)), shell);
                    corner.Basis = new Basis(along, across, along.Cross(across)) * new Basis(Vector3.Back, side * end * -Mathf.Pi * 0.25f);
                    parent.AddChild(corner);
                }
            }
            var bars = Mathf.RoundToInt(width / 2.1f);
            for (var i = 1; i < bars; i++)
            {
                parent.AddChild(Shapes.Box(along * 0.06f + across * height + normal.Abs() * 0.12f, center - normal * 0.12f + along * (width * (i / (float)bars - 0.5f)), Trim));
            }
        }
    }

    private void Pipes()
    {
        var gray = Shapes.Steel("4c5458", 0.3f, 9f, 9f, rivets: false);
        foreach (var side in new[] { -1f, 1f })
        {
            var x = side * (_room.Max.X - 0.78f);
            if (!_windows.Any(window => window.Face == Face.Up))
            {
                ceiling.AddChild(Shapes.Box(new Vector3(0.3f, 0.14f, _room.Size.Z), new Vector3(x, High - 0.07f, _room.Center.Z), gray));
                Run(new Vector3(x - side * 0.26f, High - 0.07f, _room.Min.Z), new Vector3(x - side * 0.26f, High - 0.07f, _room.Max.Z), 0.045f, Pipe, ceiling);
            }
            var at = float.Lerp(_room.Min.Z + 1.2f, _room.Max.Z - 1.2f, _random.NextSingle());
            if (Blocked(side, at, 0.5f) || Open(side, at, 0.4f))
            {
                continue;
            }
            var wall = side * (_room.Max.X - 0.08f);
            for (var i = 0; i < 3; i++)
            {
                Run(new Vector3(wall, Low, at + i * 0.12f), new Vector3(wall, High - 0.45f, at + i * 0.12f), 0.035f, i == 1 ? Pipe : gray, floor);
            }
        }
    }

    private static void Run(Vector3 from, Vector3 to, float radius, Material material, Node3D parent)
    {
        parent.AddChild(Shapes.Rod(from, to, radius, material));
        var length = from.DistanceTo(to);
        for (var at = 0.4f; at < length; at += 1.45f)
        {
            var place = from.Lerp(to, at / length);
            var direction = (to - from).Normalized() * 0.035f;
            parent.AddChild(Shapes.Rod(place - direction, place + direction, radius * 1.45f, material));
        }
    }

    private void Cables()
    {
        var black = Shapes.Paint("0d0d0c", 0.05f, 0.6f);
        for (var i = 0; i < 3; i++)
        {
            var x = float.Lerp(-2.4f, 2.4f, _random.NextSingle());
            var start = new Vector3(x, High - 0.16f, float.Lerp(_room.Min.Z + 0.4f, _room.Max.Z - 2.6f, _random.NextSingle()));
            var end = start + new Vector3(_random.NextSingle() * 1.6f - 0.8f, 0f, 1.8f + _random.NextSingle());
            end.Z = Mathf.Min(end.Z, _room.Max.Z - 0.1f);
            var sag = 0.16f + _random.NextSingle() * 0.34f;
            var before = start;
            for (var part = 1; part <= 8; part++)
            {
                var t = part / 8f;
                var point = start.Lerp(end, t) + Vector3.Down * (sag * 4f * t * (1f - t));
                ceiling.AddChild(Shapes.Rod(before, point, 0.014f, black, 5));
                before = point;
            }
        }
    }

    private void Walkway()
    {
        var sides = _doors.Where(door => door.Axis == System.Numerics.Vector3.UnitX).ToArray();
        if (sides.Length < _doors.Length)
        {
            Path(new Vector3(0f, Low, _room.Center.Z), 0f, _room.Size.Z);
        }
        foreach (var door in sides)
        {
            var length = _room.Size.X * 0.5f - 1.1f;
            Path(new Vector3(Mathf.Sign(door.Center.X) * (_room.Max.X - length * 0.5f), Low, door.Center.Z), 90f, length);
        }
    }

    private void Path(Vector3 middle, float turn, float length)
    {
        var marker = Shapes.Glow(Accent, 0.9f);
        var rail = Shapes.Steel("454d50", 0.3f, 9f, 9f, rivets: false);
        var path = new Node3D { Position = middle, RotationDegrees = new Vector3(0f, turn, 0f) };
        floor.AddChild(path);
        foreach (var side in new[] { -0.95f, 0.95f })
        {
            path.AddChild(Shapes.Box(new Vector3(0.1f, 0.014f, length - 0.1f), new Vector3(side, 0.007f, 0f), rail));
            for (var z = length * -0.5f + 0.6f; z < length * 0.5f - 0.3f; z += 1.1f)
            {
                path.AddChild(Shapes.Box(new Vector3(0.035f, 0.012f, 0.26f), new Vector3(side, 0.012f, z), marker));
            }
        }
    }

    private void Ends()
    {
        var hazard = Shapes.Steel("ffffff", 0.5f, 9f, 9f, stripes: true, rivets: false, metal: 0.1f);
        foreach (var door in _doors)
        {
            var center = door.Center.ToGodot();
            if (door.IsHatch)
            {
                if (center.Y > _room.Center.Y)
                {
                    continue;
                }
                foreach (var side in new[] { -1f, 1f })
                {
                    floor.AddChild(Shapes.Box(new Vector3(1.64f, 0.02f, 0.12f), new Vector3(center.X, Low + 0.01f, center.Z + side * 0.76f), hazard));
                    floor.AddChild(Shapes.Box(new Vector3(0.12f, 0.02f, 1.4f), new Vector3(center.X + side * 0.76f, Low + 0.01f, center.Z), hazard));
                }
                continue;
            }
            var sideways = door.Axis == System.Numerics.Vector3.UnitX;
            var inward = sideways ? new Vector3(-Mathf.Sign(center.X), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(_room.Center.Z - center.Z));
            var frame = new Node3D
            {
                Position = (sideways ? new Vector3(-inward.X * _room.Max.X, Low, center.Z) : new Vector3(0f, Low, inward.Z > 0f ? _room.Min.Z : _room.Max.Z)) + inward * 0.08f,
                Rotation = new Vector3(0f, Mathf.Atan2(inward.X, inward.Z), 0f)
            };
            floor.AddChild(frame);
            var pale = Shapes.Steel("868c88", 0.3f, 2f, 2f, rivets: false, metal: 0.25f);
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (door.Size.X * 0.5f + 0.16f);
                frame.AddChild(Shapes.Box(new Vector3(0.32f, door.Size.Y + 0.3f, 0.2f), new Vector3(x, door.Size.Y * 0.5f + 0.15f, 0f), pale));
                frame.AddChild(Shapes.Box(new Vector3(0.05f, door.Size.Y * 0.5f, 0.21f), new Vector3(x + side * 0.02f, 1.2f, 0f), Trim));
                frame.AddChild(Shapes.Box(new Vector3(0.09f, 0.4f, 0.215f), new Vector3(x - side * 0.1f, 0.22f, 0f), hazard));
                var haunch = Shapes.Box(new Vector3(0.62f, 0.2f, 0.2f), new Vector3(side * (door.Size.X * 0.5f - 0.02f), door.Size.Y + 0.03f, 0f), pale);
                haunch.RotationDegrees = new Vector3(0f, 0f, side * -45f);
                frame.AddChild(haunch);
            }
            frame.AddChild(Shapes.Box(new Vector3(door.Size.X + 0.2f, 0.34f, 0.24f), new Vector3(0f, door.Size.Y + 0.2f, 0f), pale));
            frame.AddChild(Shapes.Box(new Vector3(0.7f, 0.05f, 0.04f), new Vector3(0f, door.Size.Y + 0.2f, 0.13f), Shapes.Glow(Accent, 1.4f)));
        }
        var reach = Mathf.Min(2.75f, _room.Max.X - 0.75f);
        foreach (var inward in new[] { -1f, 1f })
        {
            if (_windows.Any(window => window.Face == (inward > 0f ? Face.Front : Face.Back)))
            {
                continue;
            }
            var z = (inward > 0f ? _room.Min.Z : _room.Max.Z) + inward * 0.12f;
            foreach (var side in new[] { -1f, 1f })
            {
                Run(new Vector3(side * (reach - 0.9f), Low, z), new Vector3(side * (reach - 0.9f), High - 0.3f, z), 0.06f, Pipe, floor);
                var plate = new Vector3(side * reach, Low + 1.5f, z);
                floor.AddChild(Shapes.Box(new Vector3(1.2f, 1.2f, 0.12f), plate, Shapes.Steel("3a4245", 0.3f, 3f, 3f, rivets: false)));
                floor.AddChild(Shapes.Box(new Vector3(1f, 0.52f, 0.02f), plate + new Vector3(0f, 0.25f, inward * 0.065f), Shapes.Paint("0a0c0d", 0.2f, 0.3f)));
                var screen = Shapes.Screen(new Vector2(0.92f, 0.44f), plate + new Vector3(0f, 0.25f, inward * 0.08f), Accent, _random.Next(2), _random.NextSingle() * 9f, 0.8f);
                screen.RotationDegrees = new Vector3(0f, inward > 0f ? 0f : 180f, 0f);
                floor.AddChild(screen);
                for (var i = 0; i < 6; i++)
                {
                    floor.AddChild(Shapes.Box(new Vector3(0.1f, 0.06f, 0.03f), plate + new Vector3(-0.42f + i * 0.165f, -0.2f, inward * 0.07f), _random.Next(3) == 0 ? Shapes.Glow(Accent, 1.2f) : Trim));
                }
                for (var i = 0; i < 4; i++)
                {
                    floor.AddChild(Shapes.Box(new Vector3(0.95f, 0.02f, 0.03f), plate + new Vector3(0f, -0.34f - i * 0.055f, inward * 0.065f), Trim));
                }
            }
        }
    }

    private void WallLights()
    {
        var warm = _room.Id is RoomId.Bridge or RoomId.LifeSupport or RoomId.Dock or RoomId.MedBay or RoomId.Corridor ? "b4e4ee" : "ffd0a0";
        foreach (var (side, share) in new[] { (-1f, 0.24f), (1f, 0.76f) })
        {
            var z = float.Lerp(_room.Min.Z, _room.Max.Z, share);
            for (var tries = 0; tries < 8 && Open(side, z, 0.35f); tries++)
            {
                z = float.Lerp(_room.Min.Z + 0.4f, _room.Max.Z - 0.4f, (share + (tries + 1) * 0.13f) % 1f);
            }
            var at = new Vector3(side * (_room.Max.X - 0.04f), Low + 1.75f, z);
            floor.AddChild(new WallLight(ship, _room.Id, at, side, warm));
        }
    }

    private void Vents()
    {
        var dark = Shapes.Paint("080908", 0.4f, 0.9f);
        foreach (var side in new[] { -1f, 1f })
        {
            var z = float.Lerp(_room.Min.Z + 1f, _room.Max.Z - 1f, side < 0f ? 0.5f : 0.4f);
            if (Blocked(side, z, 0.7f) || Open(side, z, 0.6f))
            {
                continue;
            }
            var x = side * (_room.Max.X - 0.03f);
            floor.AddChild(Shapes.Box(new Vector3(0.06f, 0.5f, 0.8f), new Vector3(x, Low + 0.62f, z), dark));
            for (var i = 0; i < 6; i++)
            {
                var slat = Shapes.Box(new Vector3(0.09f, 0.015f, 0.8f), new Vector3(x - side * 0.03f, Low + 0.42f + i * 0.08f, z), Trim);
                slat.RotationDegrees = new Vector3(0f, 0f, side * 28f);
                floor.AddChild(slat);
            }
        }
        if (_room.Id is RoomId.Engine or RoomId.Reactor or RoomId.LifeSupport or RoomId.Cargo)
        {
            floor.AddChild(new SteamJet(new Vector3(-_room.Max.X + 0.35f, High - 0.5f, _room.Min.Z + _room.Size.Z * 0.45f)));
        }
        floor.AddChild(new JunctionBox(ship, new Vector3(_room.Max.X - 0.1f, Low + 1.5f, _room.Max.Z - 0.75f)));
    }

    private void Furnish()
    {
        var number = (int)_room.Id + 1;
        foreach (var side in new[] { -1f, 1f })
        {
            var z = Enumerable.Range(1, 9).Select(step => float.Lerp(_room.Min.Z, _room.Max.Z, step * 0.1f)).Where(z => !Open(side, z, 1.1f) && !Blocked(side, z, 0.4f)).DefaultIfEmpty(_room.Center.Z).MinBy(z => Mathf.Abs(z - _room.Center.Z));
            var text = side < 0f ? _room.Name.ToUpperInvariant() : $"SETOR 0{number}";
            floor.AddChild(Shapes.Stencil(text, new Vector3(side * (_room.Max.X - 0.012f), Low + 2.15f, z), new Vector3(0f, side * -90f, 0f), 58, "20272a"));
        }
        if (ship.Layout == ShipLayout.Manta)
        {
            FurnishManta();
            return;
        }
        switch (_room.Id)
        {
            case RoomId.Bridge:
                Bank(new Vector3(-3.62f, Low, -8.9f + 1.6f), 90f, 1.6f, "58c8d8");
                Bank(new Vector3(3.62f, Low, -8.9f), -90f, 1.8f, "e0a24f");
                Seat(new Vector3(1.7f, Low, -10.9f));
                Seat(new Vector3(-1.7f, Low, -10.9f));
                Locker(new Vector3(-3.74f, Low, -5.2f), 90f);
                break;
            case RoomId.Quarters:
                Bunks();
                Table(new Vector3(-2.7f, Low, 3.2f));
                Locker(new Vector3(-3.74f, Low, -2.9f), 90f);
                Locker(new Vector3(-3.74f, Low, -2.2f), 90f);
                Locker(new Vector3(-3.74f, Low, -1.5f), 90f);
                floor.AddChild(Shapes.Stencil("ELA OUVE", new Vector3(-0.012f + _room.Max.X, Low + 1.05f, 5.1f), new Vector3(0f, -90f, 7f), 54, "6b1510"));
                break;
            case RoomId.Cargo:
                Shelf(new Vector3(-3.65f, Low, -12.9f), 90f);
                Barrels(new Vector3(3.4f, Low, -9.2f));
                break;
            case RoomId.LifeSupport:
                Tanks(new Vector3(-3.45f, Low, -5.1f));
                Bank(new Vector3(-3.7f, Low, -0.95f), 90f, 1f, "7fe07a");
                break;
            case RoomId.Reactor:
                Bank(new Vector3(3.62f, Low, 5.2f), -90f, 2.2f, "ff8a3c");
                Locker(new Vector3(-3.74f, Low, 1.1f), 90f);
                break;
            case RoomId.Engine:
                Barrels(new Vector3(-3.4f, Low, 9.2f));
                Shelf(new Vector3(3.65f, Low, 11f), -90f);
                break;
            default:
                Container(new Vector3(2.9f, Low, -20.2f), "8a5428");
                Container(new Vector3(2.9f, Low, -23.6f), "4a6a74");
                Barrels(new Vector3(-3.4f, Low, -25.6f));
                break;
        }
    }

    private static bool Near(float a, float b, float distance) => Mathf.Abs(a - b) < distance;

    private bool Blocked(float side, float z, float distance) =>
        _systems.Any(system => Mathf.Sign(system.Position.X) == Mathf.Sign(side) &&
                                         Mathf.Abs(system.Position.X) > 1.5f && Near(system.Position.Z, z, distance + 1.1f)) ||
        _doors.Any(door => door.IsHatch &&
                                     Mathf.Sign(door.Center.X) == Mathf.Sign(side) && Near(door.Center.Z, z, distance + 0.6f));

    private StaticBody3D Block(Vector3 position, float turn, Vector3 size, Vector3 center)
    {
        var body = new StaticBody3D { CollisionLayer = Shapes.FurnitureLayer, CollisionMask = 0, Position = position, RotationDegrees = new Vector3(0f, turn, 0f) };
        body.AddChild(Shapes.BoxCollider(size, center));
        floor.AddChild(body);
        return body;
    }

    private void Bank(Vector3 position, float turn, float width, string tint)
    {
        var body = Block(position, turn, new Vector3(width, 1.15f, 0.6f), new Vector3(0f, 0.57f, 0f));
        var steel = Shapes.Steel("2b3230", 0.45f, 3f, 3f, rivets: false);
        body.AddChild(Shapes.Box(new Vector3(width, 0.85f, 0.6f), new Vector3(0f, 0.42f, 0f), steel));
        var desk = Shapes.Box(new Vector3(width, 0.06f, 0.5f), new Vector3(0f, 0.93f, 0.08f), steel);
        desk.RotationDegrees = new Vector3(22f, 0f, 0f);
        body.AddChild(desk);
        body.AddChild(Shapes.Box(new Vector3(width, 0.95f, 0.16f), new Vector3(0f, 1.42f, -0.2f), steel));
        var count = Mathf.Max(1, Mathf.RoundToInt(width / 0.75f));
        for (var i = 0; i < count; i++)
        {
            var x = (i + 0.5f) / count * width - width * 0.5f;
            body.AddChild(Shapes.Screen(new Vector2(width / count * 0.8f, 0.5f), new Vector3(x, 1.5f, -0.115f), tint, _random.Next(2), _random.NextSingle() * 9f));
            body.AddChild(Shapes.Box(new Vector3(width / count * 0.88f, 0.57f, 0.02f), new Vector3(x, 1.5f, -0.13f), Shapes.Paint("0a0b0a", 0.2f, 0.4f)));
        }
        for (var i = 0; i < width * 9f; i++)
        {
            var glow = _random.Next(4) switch { 0 => "ff4a24", 1 => "ffb030", 2 => tint, _ => "20241f" };
            body.AddChild(Shapes.Box(Vector3.One * 0.035f, new Vector3((_random.NextSingle() - 0.5f) * width * 0.9f, 0.98f - _random.Next(3) * 0.03f, 0.02f + _random.Next(3) * 0.08f), Shapes.Glow(glow, glow == "20241f" ? 0f : 1.6f)));
        }
        body.AddChild(new OmniLight3D { Position = new Vector3(0f, 1.5f, 0.6f), OmniRange = 2.6f, LightEnergy = 0.55f, LightColor = new Color(tint) });
    }

    private void Seat(Vector3 position)
    {
        var body = Block(position, 0f, new Vector3(0.6f, 0.55f, 0.55f), new Vector3(0f, 0.28f, 0f));
        var leather = Shapes.Paint("23282b", 0f, 0.7f);
        body.AddChild(Shapes.Cylinder(0.08f, 0.45f, new Vector3(0f, 0.22f, 0f), Shapes.Paint("3a3d3c", 0.8f, 0.4f)));
        body.AddChild(Shapes.Box(new Vector3(0.58f, 0.12f, 0.55f), new Vector3(0f, 0.5f, 0f), leather));
        var back = Shapes.Box(new Vector3(0.56f, 0.8f, 0.12f), new Vector3(0f, 0.95f, 0.28f), leather);
        back.RotationDegrees = new Vector3(10f, 0f, 0f);
        body.AddChild(back);
    }

    private void Locker(Vector3 position, float turn)
    {
        var body = Block(position, turn, new Vector3(0.64f, 1.95f, 0.46f), new Vector3(0f, 0.97f, 0f));
        body.AddChild(Shapes.Box(new Vector3(0.64f, 1.95f, 0.46f), new Vector3(0f, 0.97f, 0f), Shapes.Steel("6c7472", 0.3f, 3f, 3f, rivets: false, metal: 0.25f)));
        body.AddChild(Shapes.Box(new Vector3(0.54f, 1.8f, 0.03f), new Vector3(0f, 0.97f, 0.235f), Shapes.Steel("858c88", 0.3f, 4f, 4f, rivets: false, metal: 0.25f)));
        for (var i = 0; i < 4; i++)
        {
            body.AddChild(Shapes.Box(new Vector3(0.3f, 0.015f, 0.02f), new Vector3(0f, 1.6f + i * 0.05f, 0.255f), Shapes.Paint("0a0a0a")));
        }
        body.AddChild(Shapes.Box(new Vector3(0.03f, 0.16f, 0.04f), new Vector3(0.2f, 1f, 0.26f), Shapes.Paint("8b8f88", 0.9f, 0.3f)));
    }

    private void Bunks()
    {
        var cloth = Shapes.Paint("4c5558", 0f, 1f);
        var pillow = Shapes.Paint("b4b3a8", 0f, 1f);
        var pale = Shapes.Steel("949890", 0.28f, 2f, 2f, rivets: false, metal: 0.2f);
        foreach (var z in new[] { 1f, 3.4f })
        {
            foreach (var height in new[] { 0.4f, 1.6f })
            {
                var body = Block(new Vector3(3.35f, Low + height, z), 0f, new Vector3(1f, 0.22f, 2f), Vector3.Zero);
                body.AddChild(Shapes.Box(new Vector3(1.1f, 0.12f, 2.1f), new Vector3(0f, -0.07f, 0f), pale));
                body.AddChild(Shapes.Box(new Vector3(0.9f, 0.14f, 1.86f), new Vector3(0f, 0.05f, 0f), cloth));
                body.AddChild(Shapes.Box(new Vector3(0.6f, 0.11f, 0.35f), new Vector3(0f, 0.16f, -0.72f), pillow));
                body.AddChild(Shapes.Box(new Vector3(0.93f, 0.05f, 0.9f), new Vector3(-0.02f, 0.13f, 0.4f), Shapes.Paint("8a4a22", 0f, 1f)));
                body.AddChild(Shapes.Box(new Vector3(0.03f, 0.03f, 1.7f), new Vector3(-0.55f, -0.02f, 0f), Shapes.Glow(Accent, 0.8f)));
                foreach (var end in new[] { -1f, 1f })
                {
                    body.AddChild(Shapes.Box(new Vector3(1.05f, 1.02f, 0.09f), new Vector3(0.02f, 0.45f, end * 1.04f), pale));
                    var fin = Shapes.Box(new Vector3(0.09f, 0.42f, 0.1f), new Vector3(-0.42f, 0.88f, end * 0.94f), pale);
                    fin.RotationDegrees = new Vector3(end * -45f, 0f, 0f);
                    body.AddChild(fin);
                }
            }
        }
    }

    private void Table(Vector3 position)
    {
        var body = Block(position, 0f, new Vector3(1.3f, 0.78f, 0.8f), new Vector3(0f, 0.39f, 0f));
        body.AddChild(Shapes.Box(new Vector3(1.3f, 0.06f, 0.8f), new Vector3(0f, 0.75f, 0f), Shapes.Steel("5a5548", 0.5f, 3f, 3f, rivets: false)));
        body.AddChild(Shapes.Cylinder(0.08f, 0.72f, new Vector3(0f, 0.36f, 0f), Trim));
        foreach (var x in new[] { -0.95f, 0.95f })
        {
            floor.AddChild(Shapes.Cylinder(0.18f, 0.06f, position + new Vector3(x, 0.46f, 0.1f), Trim));
            floor.AddChild(Shapes.Cylinder(0.04f, 0.44f, position + new Vector3(x, 0.22f, 0.1f), Trim));
        }
        body.AddChild(Shapes.Box(new Vector3(0.3f, 0.01f, 0.22f), new Vector3(0.2f, 0.79f, 0.1f), Shapes.Paint("a89f80", 0f, 1f)));
    }

    private void Shelf(Vector3 position, float turn)
    {
        var body = Block(position, turn, new Vector3(1.8f, 1.9f, 0.6f), new Vector3(0f, 0.95f, 0f));
        foreach (var height in new[] { 0.1f, 0.75f, 1.4f })
        {
            body.AddChild(Shapes.Box(new Vector3(1.8f, 0.05f, 0.6f), new Vector3(0f, height, 0f), Trim));
            for (var x = -0.65f; x < 0.8f; x += 0.42f)
            {
                var size = new Vector3(0.26f + _random.NextSingle() * 0.12f, 0.2f + _random.NextSingle() * 0.28f, 0.4f);
                var color = _random.Next(4) switch { 0 => "5a3a20", 1 => "3a4a40", 2 => "6a5a2a", _ => "54301f" };
                var box = Shapes.Box(size, new Vector3(x, height + 0.03f + size.Y * 0.5f, 0f), Shapes.Steel(color, 0.5f, 4f, 4f, rivets: false, metal: 0.1f));
                box.RotationDegrees = new Vector3(0f, _random.NextSingle() * 24f - 12f, 0f);
                body.AddChild(box);
            }
        }
        foreach (var x in new[] { -0.88f, 0.88f })
        {
            body.AddChild(Shapes.Box(new Vector3(0.05f, 1.9f, 0.6f), new Vector3(x, 0.95f, 0f), Trim));
        }
    }

    private void Barrels(Vector3 position)
    {
        foreach (var (x, z, color) in new[] { (0f, 0f, "8a5428"), (-0.05f, 0.7f, "7c8480"), (-0.62f * Mathf.Sign(position.X), 0.3f, "4a6a74") })
        {
            var place = position + new Vector3(x, 0f, z);
            var body = Block(place, 0f, new Vector3(0.56f, 0.9f, 0.56f), new Vector3(0f, 0.45f, 0f));
            var coat = Shapes.Steel(color, 0.3f, 4f, 4f, rivets: false, metal: 0.25f);
            body.AddChild(Shapes.Cylinder(0.25f, 0.7f, new Vector3(0f, 0.44f, 0f), coat, 8));
            body.AddChild(Shapes.Cone(0.16f, 0.27f, 0.1f, new Vector3(0f, 0.85f, 0f), Trim, 8));
            body.AddChild(Shapes.Cylinder(0.28f, 0.1f, new Vector3(0f, 0.05f, 0f), Trim, 8));
            body.AddChild(Shapes.Cylinder(0.275f, 0.07f, new Vector3(0f, 0.6f, 0f), Trim, 8));
            body.AddChild(Shapes.Cylinder(0.253f, 0.035f, new Vector3(0f, 0.5f, 0f), Shapes.Glow(Accent, 0.7f), 8));
        }
    }

    private void Tanks(Vector3 position)
    {
        for (var i = 0; i < 3; i++)
        {
            var place = position + new Vector3(i * 0.62f, 0f, -0.35f);
            var body = Block(place, 0f, new Vector3(0.5f, 2.1f, 0.5f), new Vector3(0f, 1.05f, 0f));
            var coat = Shapes.Steel(i == 1 ? "2c6552" : "7a7d70", 0.45f, 4f, 4f, rivets: false);
            body.AddChild(Shapes.Pill(0.25f, 2.05f, new Vector3(0f, 1.05f, 0f), coat));
            body.AddChild(Shapes.Cylinder(0.265f, 0.08f, new Vector3(0f, 0.6f, 0f), Trim, 12));
            body.AddChild(Shapes.Cylinder(0.265f, 0.08f, new Vector3(0f, 1.5f, 0f), Trim, 12));
            body.AddChild(Shapes.Rod(new Vector3(0f, 2f, 0f), new Vector3(0f, High - Low, 0f), 0.04f, Pipe));
        }
    }

    private void Container(Vector3 position, string color)
    {
        var body = Block(position, 0f, new Vector3(1.9f, 2.1f, 2.6f), new Vector3(0f, 1.05f, 0f));
        body.AddChild(Shapes.Box(new Vector3(1.9f, 2.1f, 2.6f), new Vector3(0f, 1.05f, 0f), Shapes.Steel(color, 0.55f, 0.9f, 2f)));
        for (var z = -1.2f; z <= 1.21f; z += 0.3f)
        {
            body.AddChild(Shapes.Box(new Vector3(0.05f, 1.9f, 0.1f), new Vector3(-0.96f, 1.05f, z), Shapes.Steel(color, 0.6f, 3f, 3f, rivets: false)));
        }
    }
}

public partial class WallLight : Node3D
{
    private readonly OmniLight3D _light = new();
    private readonly StandardMaterial3D _bulb;
    private readonly Ship _ship;
    private readonly RoomId _room;
    private readonly Color _color;
    private readonly float _seed = GD.Randf() * 20f;
    private double _time;
    private ShipView? _view;

    public WallLight(Ship ship, RoomId room, Vector3 position, float side, string color)
    {
        _ship = ship;
        _room = room;
        _color = new Color(color);
        _bulb = Shapes.Glow(color, 2f);
        Position = position;
        AddChild(Shapes.Box(new Vector3(0.08f, 0.95f, 0.22f), Vector3.Zero, Shapes.Steel("3a4245", 0.3f, 3f, 3f, rivets: false)));
        AddChild(Shapes.Box(new Vector3(0.03f, 0.78f, 0.07f), new Vector3(-side * 0.04f, 0f, 0f), _bulb));
        _light.Position = new Vector3(-side * 0.3f, 0f, 0f);
        _light.OmniRange = 3.6f;
        _light.OmniAttenuation = 1.4f;
        _light.LightVolumetricFogEnergy = 1.6f;
        AddChild(_light);
    }

    public override void _Ready()
    {
        var node = GetParent();
        while (node is not null and not ShipView)
        {
            node = node.GetParent();
        }
        _view = node as ShipView;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        var beat = Mathf.Sin((float)_time * 0.7f + _seed) + Mathf.Sin((float)_time * 1.9f + _seed * 2f);
        var stutter = beat > 1.75f && GD.Randf() > 0.4f ? 0.1f : 1f;
        var alive = _room == RoomId.Dock || _ship.Powered;
        var color = alive ? _color : new Color(1f, 0.1f, 0.05f);
        var energy = (alive ? 0.8f : 0.35f) * stutter * (_view?.Dimmer?.Invoke(_room) ?? 1f);
        _light.LightColor = color;
        _light.LightEnergy = energy;
        _bulb.Emission = color;
        _bulb.EmissionEnergyMultiplier = energy * 2.2f;
    }
}

public partial class SteamJet : Node3D
{
    private readonly CpuParticles3D _steam = new();
    private double _wait = 2d + GD.Randf() * 6d;

    public SteamJet(Vector3 position)
    {
        Position = position;
        _steam.Amount = 26;
        _steam.Lifetime = 1.5;
        _steam.Emitting = false;
        _steam.Direction = new Vector3(0.6f, -1f, 0f);
        _steam.Spread = 14f;
        _steam.InitialVelocityMin = 1.4f;
        _steam.InitialVelocityMax = 2.6f;
        _steam.DampingMin = 1f;
        _steam.DampingMax = 2f;
        _steam.Gravity = Vector3.Up * 0.5f;
        _steam.ScaleAmountMin = 0.5f;
        _steam.ScaleAmountMax = 1.6f;
        var ramp = new Gradient();
        ramp.SetColor(0, new Color(0.8f, 0.85f, 0.85f, 0.32f));
        ramp.SetColor(1, new Color(0.7f, 0.75f, 0.75f, 0f));
        _steam.ColorRamp = ramp;
        _steam.Mesh = new QuadMesh { Size = Vector2.One * 0.45f, Material = Shapes.Mist(Colors.White) };
        AddChild(_steam);
    }

    public override void _Process(double delta)
    {
        _wait -= delta;
        if (_wait > 0d)
        {
            return;
        }
        _steam.Emitting = !_steam.Emitting;
        _wait = _steam.Emitting ? 0.8d + GD.Randf() * 1.6d : 4d + GD.Randf() * 9d;
    }
}

public partial class JunctionBox : Node3D
{
    private readonly CpuParticles3D _sparks;
    private readonly OmniLight3D _flash = new();
    private readonly StandardMaterial3D _light = Shapes.Glow("49e08a", 1.5f);
    private readonly Ship _ship;
    private double _wait = 5d + GD.Randf() * 15d;
    private float _heat;

    public JunctionBox(Ship ship, Vector3 position)
    {
        _ship = ship;
        Position = position;
        AddChild(Shapes.Box(new Vector3(0.16f, 0.6f, 0.44f), Vector3.Zero, Shapes.Steel("555e62", 0.3f, 3f, 3f, rivets: false)));
        AddChild(Shapes.Box(new Vector3(0.02f, 0.5f, 0.36f), new Vector3(-0.09f, 0f, 0f), Shapes.Steel("a8602a", 0.35f, 4f, 4f, rivets: false, metal: 0.2f)));
        AddChild(Shapes.Box(new Vector3(0.03f, 0.03f, 0.03f), new Vector3(-0.1f, 0.18f, 0.1f), _light));
        AddChild(Shapes.Stencil("ALTA TENSÃO", new Vector3(-0.102f, -0.05f, 0f), new Vector3(0f, -90f, 0f), 18, "160d04"));
        foreach (var z in new[] { -0.12f, 0f, 0.12f })
        {
            AddChild(Shapes.Rod(new Vector3(0f, 0.3f, z), new Vector3(0f, 1.3f, z), 0.018f, Shapes.Paint("0d0d0c", 0f, 0.6f), 5));
        }
        _sparks = Shapes.Burst(22, 0.7f, 3.2f, 0.018f, Shapes.Glow("ffd27a", 8f), Vector3.Down * 9f);
        _sparks.Position = new Vector3(-0.12f, -0.1f, 0f);
        _sparks.Direction = Vector3.Left;
        AddChild(_sparks);
        _flash.Position = new Vector3(-0.35f, 0f, 0f);
        _flash.OmniRange = 3.5f;
        _flash.LightColor = new Color("a8d4ff");
        AddChild(_flash);
    }

    public override void _Process(double delta)
    {
        _heat = Mathf.Max(0f, _heat - (float)delta * 5f);
        _flash.LightEnergy = _heat * (0.5f + GD.Randf()) * 3f;
        _light.Emission = _ship.Powered ? new Color("49e08a") : new Color("ff2a1a");
        _wait -= delta;
        if (_wait > 0d)
        {
            return;
        }
        _sparks.Restart();
        _heat = 1f;
        var stress = _ship.Breaches.Count + _ship.Fires.Count + (_ship.Powered ? 0 : 1);
        _wait = (5d + GD.Randf() * 16d) / (1 + stress);
    }
}
