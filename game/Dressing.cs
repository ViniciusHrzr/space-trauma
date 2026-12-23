using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public sealed class Dressing(Ship ship, RoomDef room, Node3D floor, Node3D ceiling)
{
    private static readonly Dictionary<RoomId, (string Wall, string Trim, string Pipe)> Palette = new()
    {
        [RoomId.Bridge] = ("33433f", "5a4a2c", "2f5550"),
        [RoomId.Quarters] = ("4a4636", "5a3b26", "4e4a3a"),
        [RoomId.Cargo] = ("3a4038", "6a4a1c", "6a3420"),
        [RoomId.LifeSupport] = ("2f4a40", "4a5530", "2c6552"),
        [RoomId.Reactor] = ("3f3d38", "6b3518", "7a3a1c"),
        [RoomId.Engine] = ("40382f", "6b3a1c", "7a4420"),
        [RoomId.Dock] = ("3c444a", "6a5a1c", "46525a")
    };

    private readonly Random _random = new((int)room.Id * 31 + 7);

    public static ShaderMaterial Wall(RoomId id) => Shapes.Steel(Palette[id].Wall, 0.5f);

    public static ShaderMaterial Floor(RoomId id) => Shapes.Steel(id == RoomId.Quarters ? "39352c" : "2a2e2d", 0.42f, 2f, 1.4f, tread: true);

    public static ShaderMaterial Ceiling(RoomId id) => Shapes.Steel(Palette[id].Wall, 0.62f, 2.4f, 1.2f);

    private ShaderMaterial Trim => Shapes.Steel(Palette[room.Id].Trim, 0.72f, 6f, 6f, rivets: false);

    private ShaderMaterial Pipe => Shapes.Steel(Palette[room.Id].Pipe, 0.6f, 9f, 9f, rivets: false);

    private float Low => room.Min.Y;

    private float High => room.Max.Y;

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

    private void Frames()
    {
        for (var z = room.Min.Z + 0.5f; z < room.Max.Z - 0.2f; z += 2.05f)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * room.Max.X;
                floor.AddChild(Shapes.Box(new Vector3(0.2f, High - Low, 0.07f), new Vector3(x - side * 0.1f, room.Center.Y, z), Trim));
                floor.AddChild(Shapes.Box(new Vector3(0.05f, High - Low, 0.24f), new Vector3(x - side * 0.2f, room.Center.Y, z), Trim));
                floor.AddChild(Shapes.Box(new Vector3(0.3f, 0.16f, 0.34f), new Vector3(x - side * 0.15f, Low + 0.08f, z), Trim));
                var brace = Shapes.Box(new Vector3(0.07f, 0.95f, 0.18f), new Vector3(x - side * 0.42f, High - 0.38f, z), Trim);
                brace.RotationDegrees = new Vector3(0f, 0f, side * -48f);
                ceiling.AddChild(brace);
            }
            ceiling.AddChild(Shapes.Box(new Vector3(room.Size.X, 0.16f, 0.07f), new Vector3(0f, High - 0.08f, z), Trim));
            ceiling.AddChild(Shapes.Box(new Vector3(room.Size.X, 0.05f, 0.24f), new Vector3(0f, High - 0.17f, z), Trim));
        }
        foreach (var side in new[] { -1f, 1f })
        {
            floor.AddChild(Shapes.Box(new Vector3(0.1f, 0.22f, room.Size.Z), new Vector3(side * (room.Max.X - 0.05f), Low + 0.11f, room.Center.Z), Trim));
        }
    }

    private void Pipes()
    {
        var colors = new[] { Pipe, Shapes.Steel("5b5f58", 0.55f, 9f, 9f, rivets: false), Shapes.Steel("6d2417", 0.6f, 9f, 9f, rivets: false) };
        foreach (var side in new[] { -1f, 1f })
        {
            for (var i = 0; i < 3; i++)
            {
                var radius = 0.045f + 0.03f * _random.NextSingle() + (i == 0 ? 0.05f : 0f);
                var x = side * (room.Max.X - 0.34f - i * 0.2f);
                var y = High - 0.34f + i * 0.05f;
                Run(new Vector3(x, y, room.Min.Z), new Vector3(x, y, room.Max.Z), radius, colors[i], ceiling);
            }
            var drops = 1 + _random.Next(2);
            for (var i = 0; i < drops; i++)
            {
                var z = float.Lerp(room.Min.Z + 1.4f, room.Max.Z - 1.4f, (_random.NextSingle() + i) / drops);
                if (Blocked(side, z, 0.5f))
                {
                    continue;
                }
                var x = side * (room.Max.X - 0.2f);
                Run(new Vector3(x, Low, z), new Vector3(x, High - 0.3f, z), 0.06f, colors[_random.Next(3)], floor);
                Valve(new Vector3(x - side * 0.13f, Low + 1.15f, z), side);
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

    private void Valve(Vector3 position, float side)
    {
        var red = Shapes.Steel("7d1d12", 0.45f, 9f, 9f, rivets: false);
        var wheel = Shapes.Ring(0.09f, 0.12f, position, red);
        wheel.RotationDegrees = new Vector3(0f, 0f, 90f);
        floor.AddChild(wheel);
        floor.AddChild(Shapes.Box(new Vector3(0.02f, 0.2f, 0.025f), position, red));
        floor.AddChild(Shapes.Box(new Vector3(0.02f, 0.025f, 0.2f), position, red));
        floor.AddChild(Shapes.Rod(position, position + new Vector3(side * 0.12f, 0f, 0f), 0.02f, red));
    }

    private void Cables()
    {
        var black = Shapes.Paint("0d0d0c", 0.05f, 0.6f);
        for (var i = 0; i < 5; i++)
        {
            var x = float.Lerp(-2.4f, 2.4f, _random.NextSingle());
            var start = new Vector3(x, High - 0.16f, float.Lerp(room.Min.Z + 0.4f, room.Max.Z - 2.6f, _random.NextSingle()));
            var end = start + new Vector3(_random.NextSingle() * 1.6f - 0.8f, 0f, 1.8f + _random.NextSingle());
            end.Z = Mathf.Min(end.Z, room.Max.Z - 0.1f);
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
        if (room.Id == RoomId.Quarters)
        {
            return;
        }
        var hazard = Shapes.Steel("ffffff", 0.5f, 9f, 9f, stripes: true, rivets: false, metal: 0.1f);
        foreach (var side in new[] { -0.95f, 0.95f })
        {
            floor.AddChild(Shapes.Box(new Vector3(0.07f, 0.012f, room.Size.Z - 0.1f), new Vector3(side, Low + 0.006f, room.Center.Z), hazard));
        }
    }

    private void Ends()
    {
        var hazard = Shapes.Steel("ffffff", 0.5f, 9f, 9f, stripes: true, rivets: false, metal: 0.1f);
        foreach (var door in ShipLayout.Doors.Where(door => door.A == room.Id || door.B == room.Id))
        {
            var center = door.Center.ToGodot();
            if (door.IsHatch)
            {
                if (center.Y > room.Center.Y)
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
            var inward = Mathf.Sign(room.Center.Z - center.Z);
            var z = (inward > 0 ? room.Min.Z : room.Max.Z) + inward * 0.08f;
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (door.Size.X * 0.5f + 0.12f);
                floor.AddChild(Shapes.Box(new Vector3(0.24f, door.Size.Y + 0.24f, 0.16f), new Vector3(x, Low + door.Size.Y * 0.5f + 0.12f, z), Trim));
                floor.AddChild(Shapes.Box(new Vector3(0.09f, door.Size.Y, 0.18f), new Vector3(x - side * 0.06f, Low + door.Size.Y * 0.5f, z), hazard));
            }
            floor.AddChild(Shapes.Box(new Vector3(door.Size.X + 0.48f, 0.28f, 0.2f), new Vector3(0f, Low + door.Size.Y + 0.14f, z), Trim));
            floor.AddChild(Shapes.Box(new Vector3(0.5f, 0.09f, 0.04f), new Vector3(0f, Low + door.Size.Y + 0.14f, z + inward * 0.11f), Shapes.Glow("d08a2a", 1.3f)));
        }
        foreach (var inward in new[] { -1f, 1f })
        {
            if (room.Id == RoomId.Bridge && inward > 0f)
            {
                continue;
            }
            var z = (inward > 0f ? room.Min.Z : room.Max.Z) + inward * 0.12f;
            foreach (var side in new[] { -1f, 1f })
            {
                for (var i = 0; i < 3; i++)
                {
                    var x = side * (1.75f + i * 0.24f + _random.NextSingle() * 0.08f);
                    Run(new Vector3(x, Low, z), new Vector3(x, High, z), 0.04f + _random.NextSingle() * 0.05f, i == 1 ? Pipe : Shapes.Steel("5b5f58", 0.55f, 9f, 9f, rivets: false), floor);
                }
                var plate = new Vector3(side * 3.05f, Low + 1.5f, z);
                floor.AddChild(Shapes.Box(new Vector3(0.9f, 1.3f, 0.12f), plate, Shapes.Steel(Palette[room.Id].Wall, 0.7f, 3f, 3f)));
                floor.AddChild(Shapes.Box(new Vector3(0.7f, 0.35f, 0.02f), plate + new Vector3(0f, 0.35f, inward * 0.065f), Shapes.Paint("0a0b0a", 0.2f, 0.4f)));
                for (var i = 0; i < 3; i++)
                {
                    var at = plate + new Vector3(-0.22f + i * 0.22f, 0.35f, inward * 0.08f);
                    floor.AddChild(Shapes.Box(new Vector3(0.14f, 0.14f, 0.01f), at, Shapes.Paint("b8ad8a", 0f, 0.8f)));
                    var needle = Shapes.Box(new Vector3(0.01f, 0.08f, 0.012f), at, Shapes.Paint("7d1d12", 0f, 0.8f));
                    needle.RotationDegrees = new Vector3(0f, 0f, _random.NextSingle() * 140f - 70f);
                    floor.AddChild(needle);
                }
            }
        }
    }

    private void WallLights()
    {
        var warm = room.Id is RoomId.Bridge or RoomId.LifeSupport or RoomId.Dock ? "a8e0d0" : "ffb765";
        foreach (var (side, share) in new[] { (-1f, 0.24f), (1f, 0.76f) })
        {
            var z = float.Lerp(room.Min.Z, room.Max.Z, share);
            var at = new Vector3(side * (room.Max.X - 0.1f), Low + 2.05f, z);
            floor.AddChild(new WallLight(ship, room.Id, at, side, warm));
        }
    }

    private void Vents()
    {
        var dark = Shapes.Paint("080908", 0.4f, 0.9f);
        foreach (var side in new[] { -1f, 1f })
        {
            var z = float.Lerp(room.Min.Z + 1f, room.Max.Z - 1f, side < 0f ? 0.62f : 0.36f);
            if (Blocked(side, z, 0.7f))
            {
                continue;
            }
            var x = side * (room.Max.X - 0.03f);
            floor.AddChild(Shapes.Box(new Vector3(0.06f, 0.5f, 0.8f), new Vector3(x, Low + 0.62f, z), dark));
            for (var i = 0; i < 6; i++)
            {
                var slat = Shapes.Box(new Vector3(0.09f, 0.015f, 0.8f), new Vector3(x - side * 0.03f, Low + 0.42f + i * 0.08f, z), Trim);
                slat.RotationDegrees = new Vector3(0f, 0f, side * 28f);
                floor.AddChild(slat);
            }
        }
        if (room.Id is RoomId.Engine or RoomId.Reactor or RoomId.LifeSupport or RoomId.Cargo)
        {
            floor.AddChild(new SteamJet(new Vector3(-room.Max.X + 0.35f, High - 0.5f, room.Min.Z + room.Size.Z * 0.45f)));
        }
        floor.AddChild(new JunctionBox(ship, new Vector3(room.Max.X - 0.1f, Low + 1.5f, room.Max.Z - 0.75f)));
    }

    private void Furnish()
    {
        var number = (int)room.Id + 1;
        floor.AddChild(Shapes.Stencil($"{room.Name.ToUpperInvariant()}  0{number}", new Vector3(-room.Max.X + 0.012f, Low + 1.75f, room.Center.Z + 0.7f), new Vector3(0f, 90f, 0f), 72, "b8a878"));
        floor.AddChild(Shapes.Stencil($"SETOR {number}", new Vector3(room.Max.X - 0.012f, Low + 1.75f, room.Center.Z - 1f), new Vector3(0f, -90f, 0f), 60, "8d8468"));
        switch (room.Id)
        {
            case RoomId.Bridge:
                Bank(new Vector3(-3.62f, Low, -12f), 90f, 2.6f, "4fe0b0");
                Bank(new Vector3(3.62f, Low, -10.4f), -90f, 1.6f, "e0a24f");
                Seat(new Vector3(1.5f, Low, -10.7f));
                Locker(new Vector3(-3.74f, Low, -5.2f), 90f);
                break;
            case RoomId.Quarters:
                Bunks();
                Table(new Vector3(-2.5f, Low, 3.1f));
                Locker(new Vector3(-3.74f, Low, -2.9f), 90f);
                Locker(new Vector3(-3.74f, Low, -2.2f), 90f);
                Locker(new Vector3(-3.74f, Low, -1.5f), 90f);
                floor.AddChild(Shapes.Stencil("ELA OUVE", new Vector3(-0.012f + room.Max.X, Low + 1.05f, 5.1f), new Vector3(0f, -90f, 7f), 54, "6b1510"));
                break;
            case RoomId.Cargo:
                Shelf(new Vector3(-3.65f, Low, -12.6f), 90f);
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
                Container(new Vector3(2.9f, Low, -20.2f), "6b3a1c");
                Container(new Vector3(2.9f, Low, -23.6f), "2f4a50");
                Barrels(new Vector3(-3.4f, Low, -25.6f));
                break;
        }
    }

    private static bool Near(float a, float b, float distance) => Mathf.Abs(a - b) < distance;

    private bool Blocked(float side, float z, float distance) =>
        ShipLayout.Systems.Any(system => system.Room == room.Id && Mathf.Sign(system.Position.X) == Mathf.Sign(side) &&
                                         Mathf.Abs(system.Position.X) > 1.5f && Near(system.Position.Z, z, distance + 1.1f)) ||
        ShipLayout.Doors.Any(door => door.IsHatch && (door.A == room.Id || door.B == room.Id) &&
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
        var leather = Shapes.Paint("2d1a12", 0f, 0.65f);
        body.AddChild(Shapes.Cylinder(0.08f, 0.45f, new Vector3(0f, 0.22f, 0f), Shapes.Paint("3a3d3c", 0.8f, 0.4f)));
        body.AddChild(Shapes.Box(new Vector3(0.58f, 0.12f, 0.55f), new Vector3(0f, 0.5f, 0f), leather));
        var back = Shapes.Box(new Vector3(0.56f, 0.8f, 0.12f), new Vector3(0f, 0.95f, 0.28f), leather);
        back.RotationDegrees = new Vector3(10f, 0f, 0f);
        body.AddChild(back);
    }

    private void Locker(Vector3 position, float turn)
    {
        var body = Block(position, turn, new Vector3(0.64f, 1.95f, 0.46f), new Vector3(0f, 0.97f, 0f));
        body.AddChild(Shapes.Box(new Vector3(0.64f, 1.95f, 0.46f), new Vector3(0f, 0.97f, 0f), Shapes.Steel("44503f", 0.55f, 3f, 3f, rivets: false)));
        body.AddChild(Shapes.Box(new Vector3(0.54f, 1.8f, 0.03f), new Vector3(0f, 0.97f, 0.235f), Shapes.Steel("56624c", 0.6f, 4f, 4f, rivets: false)));
        for (var i = 0; i < 4; i++)
        {
            body.AddChild(Shapes.Box(new Vector3(0.3f, 0.015f, 0.02f), new Vector3(0f, 1.6f + i * 0.05f, 0.255f), Shapes.Paint("0a0a0a")));
        }
        body.AddChild(Shapes.Box(new Vector3(0.03f, 0.16f, 0.04f), new Vector3(0.2f, 1f, 0.26f), Shapes.Paint("8b8f88", 0.9f, 0.3f)));
    }

    private void Bunks()
    {
        var cloth = Shapes.Paint("3f3c2c", 0f, 1f);
        var pillow = Shapes.Paint("8b8570", 0f, 1f);
        foreach (var z in new[] { 1f, 3.4f })
        {
            foreach (var height in new[] { 0.4f, 1.6f })
            {
                var body = Block(new Vector3(3.35f, Low + height, z), 0f, new Vector3(1f, 0.22f, 2f), Vector3.Zero);
                body.AddChild(Shapes.Box(new Vector3(1f, 0.08f, 2f), new Vector3(0f, -0.07f, 0f), Trim));
                body.AddChild(Shapes.Box(new Vector3(0.9f, 0.16f, 1.9f), new Vector3(0f, 0.05f, 0f), cloth));
                body.AddChild(Shapes.Box(new Vector3(0.6f, 0.12f, 0.35f), new Vector3(0f, 0.18f, -0.72f), pillow));
                var blanket = Shapes.Box(new Vector3(0.95f, 0.05f, 0.9f), new Vector3(-0.02f, 0.15f, 0.4f), Shapes.Paint("4a2018", 0f, 1f));
                blanket.RotationDegrees = new Vector3(0f, _random.NextSingle() * 10f - 5f, 2f);
                body.AddChild(blanket);
            }
            foreach (var end in new[] { -0.98f, 0.98f })
            {
                floor.AddChild(Shapes.Box(new Vector3(0.06f, 2f, 0.06f), new Vector3(2.87f, Low + 1f, z + end), Trim));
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
        foreach (var (x, z, color) in new[] { (0f, 0f, "6d2417"), (-0.05f, 0.7f, "3d4c34"), (-0.62f * Mathf.Sign(position.X), 0.3f, "6a5a1c") })
        {
            var place = position + new Vector3(x, 0f, z);
            var body = Block(place, 0f, new Vector3(0.56f, 0.9f, 0.56f), new Vector3(0f, 0.45f, 0f));
            var coat = Shapes.Steel(color, 0.62f, 4f, 4f, rivets: false);
            body.AddChild(Shapes.Cylinder(0.28f, 0.88f, new Vector3(0f, 0.44f, 0f), coat, 14));
            foreach (var height in new[] { 0.04f, 0.3f, 0.6f, 0.86f })
            {
                body.AddChild(Shapes.Cylinder(0.297f, 0.035f, new Vector3(0f, height, 0f), coat, 14));
            }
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
        AddChild(Shapes.Box(new Vector3(0.08f, 0.34f, 0.2f), Vector3.Zero, Shapes.Paint("191b19", 0.6f, 0.6f)));
        AddChild(Shapes.Pill(0.055f, 0.26f, new Vector3(-side * 0.08f, 0f, 0f), _bulb));
        for (var i = -1; i <= 1; i++)
        {
            AddChild(Shapes.Box(new Vector3(0.15f, 0.012f, 0.16f), new Vector3(-side * 0.08f, i * 0.09f, 0f), Shapes.Paint("191b19", 0.6f, 0.6f)));
        }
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
        _bulb.EmissionEnergyMultiplier = energy * 3.4f;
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
        AddChild(Shapes.Box(new Vector3(0.16f, 0.6f, 0.44f), Vector3.Zero, Shapes.Steel("6a5a1c", 0.55f, 3f, 3f, rivets: false)));
        AddChild(Shapes.Box(new Vector3(0.02f, 0.5f, 0.36f), new Vector3(-0.09f, 0f, 0f), Shapes.Steel("7b6a24", 0.6f, 4f, 4f, rivets: false)));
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
