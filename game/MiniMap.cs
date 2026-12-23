using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class MiniMap : Control
{
    private static readonly Vector2 Frame = new(330f, 236f);
    private const float DeckGap = 2.6f;

    private Ship _ship = null!;
    private Player _player = null!;
    private Link _link = null!;
    private Func<IEnumerable<Vector3>> _crates = () => [];
    private double _time;
    private ShipLayout? _layout;
    private Vector2 _center;
    private float _scale;

    public void Build(Ship ship, Player player, Link link, Func<IEnumerable<Vector3>> crates)
    {
        _ship = ship;
        _player = player;
        _link = link;
        _crates = crates;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.TopRight);
        Position = new Vector2(-Frame.X - 18f, 18f);
        Size = Frame;
    }

    public override void _Process(double delta)
    {
        _time += delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_layout != _ship.Layout)
        {
            Fit();
        }
        var font = ThemeDB.FallbackFont;
        var sensors = _ship.Working(SystemKind.Sensors);
        DrawRect(new Rect2(Vector2.Zero, Frame), new Color(0.02f, 0.035f, 0.03f, 0.82f));
        DrawRect(new Rect2(Vector2.Zero, Frame), new Color("3f525e"), false, 3f);
        DrawRect(new Rect2(Vector2.One * 5f, Frame - Vector2.One * 10f), new Color("22302a"), false, 1f);
        foreach (var corner in new[] { new Vector2(9f, 9f), new Vector2(Frame.X - 9f, 9f), new Vector2(9f, Frame.Y - 9f), Frame - Vector2.One * 9f })
        {
            DrawCircle(corner, 2.6f, new Color("7d95a3"));
        }
        for (var y = 8f; y < Frame.Y - 6f; y += 4f)
        {
            DrawLine(new Vector2(7f, y), new Vector2(Frame.X - 7f, y), new Color(0.3f, 0.8f, 0.6f, 0.025f), 1f);
        }
        foreach (var room in _ship.Rooms.Where(room => room.Def.Id != RoomId.Dock || _ship.Voyage.Docked).OrderBy(room => room.Def.Deck).ThenBy(room => room.Def.Min.Z))
        {
            DrawRoom(room, sensors);
        }
        foreach (var door in _ship.Doors.Where(door => door.Def.Id != ShipLayout.DockDoor || _ship.Voyage.Docked))
        {
            var deck = _ship.Layout.Room(door.Def.A).Deck;
            var color = door.Open ? new Color("4fd694") : new Color("d0952c");
            DrawCircle(Flat(door.Def.Center.ToGodot() with { Y = _ship.Layout.Room(door.Def.A).Min.Y }, deck), 2.2f, sensors ? color : new Color("46504a"));
        }
        foreach (var crate in _crates())
        {
            DrawRect(new Rect2(Flat(crate) - Vector2.One * 1.6f, Vector2.One * 3.2f), new Color("c89a4a"));
        }
        if (sensors)
        {
            var blink = Mathf.Sin((float)_time * 9f) > 0f;
            foreach (var breach in _ship.Breaches)
            {
                Mark(Flat(breach.Position.ToGodot()), blink ? new Color("ff4a2a") : new Color("7a1a10"), "!");
            }
            foreach (var fire in _ship.Fires)
            {
                Mark(Flat(fire.Position.ToGodot()), blink ? new Color("ffb030") : new Color("a0480c"), "^");
            }
        }
        foreach (var creature in _ship.Creatures.Where(creature => sensors && creature.Inside && creature.Alive))
        {
            var spot = Flat(creature.Position.ToGodot());
            DrawCircle(spot, 7f + 2f * Mathf.Sin((float)_time * 8f), new Color(1f, 0.2f, 0.1f, 0.3f));
            DrawCircle(spot, 4f, new Color("ff3a20"));
        }
        foreach (var avatar in _link.Avatars.Values)
        {
            var down = _ship.FindCrew(avatar.Peer) is { Down: true };
            DrawCircle(Flat(avatar.GlobalPosition), 4f, down ? new Color("8a1a10") : new Color("6ab8ff"));
        }
        var place = Flat(_player.GlobalPosition);
        var forward = (Flat(_player.GlobalPosition - _player.GlobalBasis.Z) - place).Normalized();
        DrawCircle(place, 6.5f, new Color(1f, 1f, 1f, 0.18f + 0.12f * Mathf.Sin((float)_time * 4f)));
        DrawColoredPolygon([place + forward * 8f, place + forward.Orthogonal() * 4f - forward * 4f, place - forward.Orthogonal() * 4f - forward * 4f], Colors.White);
        DrawString(font, new Vector2(16f, 24f), sensors ? "NAVE" : "NAVE  SEM SINAL", HorizontalAlignment.Left, -1f, 13, sensors ? new Color("9fc8b0") : new Color("ff5a3c"));
    }

    private void DrawRoom(Room room, bool sensors)
    {
        var def = room.Def;
        var color = Shade(room, sensors);
        var low = def.Min.ToGodot();
        var high = def.Max.ToGodot();
        var top = 0.9f;
        Vector2[] ground = [Flat(low, def.Deck), Flat(new Vector3(high.X, low.Y, low.Z), def.Deck), Flat(new Vector3(high.X, low.Y, high.Z), def.Deck), Flat(new Vector3(low.X, low.Y, high.Z), def.Deck)];
        var rise = Vector2.Up * top * 7f;
        DrawColoredPolygon(ground, color with { A = 0.3f });
        DrawColoredPolygon([ground[0], ground[3], ground[3] + rise, ground[0] + rise], color with { A = 0.22f });
        DrawColoredPolygon([ground[0], ground[1], ground[1] + rise, ground[0] + rise], color with { A = 0.14f });
        var line = color.Lightened(0.25f) with { A = 0.85f };
        for (var i = 0; i < 4; i++)
        {
            DrawLine(ground[i], ground[(i + 1) % 4], line, 1.2f, true);
        }
        DrawLine(ground[0] + rise, ground[3] + rise, line with { A = 0.5f }, 1f, true);
        DrawLine(ground[0] + rise, ground[1] + rise, line with { A = 0.5f }, 1f, true);
        foreach (var corner in new[] { 0, 1, 3 })
        {
            DrawLine(ground[corner], ground[corner] + rise, line with { A = 0.5f }, 1f, true);
        }
    }

    private Color Shade(Room room, bool sensors)
    {
        if (!sensors)
        {
            return new Color("3a443e");
        }
        var alarm = _ship.Breaches.Any(breach => breach.Room == room.Def.Id) || _ship.Fires.Any(fire => fire.Room == room.Def.Id) ||
                    (room.Def.Id == RoomId.Reactor && _ship.ReactorHeat > 0.35f);
        if (alarm)
        {
            return new Color("e03a20").Lerp(new Color("5a140c"), 0.5f + 0.5f * Mathf.Sin((float)_time * 7f));
        }
        var health = Mathf.Clamp((room.Pressure / Tuning.StandardPressure - 0.3f) / 0.65f, 0f, 1f);
        return new Color("c8501e").Lerp(new Color("2f9a72"), health);
    }

    private void Mark(Vector2 place, Color color, string text)
    {
        DrawCircle(place, 6f, color);
        DrawString(ThemeDB.FallbackFont, place + new Vector2(-2.5f, 4.5f), text, HorizontalAlignment.Left, -1f, 12, Colors.Black);
    }

    private void Fit()
    {
        _layout = _ship.Layout;
        (_scale, _center) = (1f, Vector2.Zero);
        var corners = _layout.Rooms.SelectMany(room => new[] { room.Min, room.Max, room.Min with { X = room.Max.X }, room.Max with { X = room.Min.X } }
            .Select(corner => Flat(corner.ToGodot() with { Y = room.Min.Y }, 0))).ToArray();
        var low = corners.Aggregate((a, b) => a.Min(b));
        var high = corners.Aggregate((a, b) => a.Max(b));
        var rise = (_layout.Decks - 1) * DeckGap * 24f;
        _scale = Mathf.Min(5.1f, Mathf.Min((Frame.X - 36f) / (high.X - low.X), (Frame.Y - 60f - rise) / (high.Y - low.Y)));
        _center = new Vector2(Frame.X * 0.5f, (Frame.Y + rise) * 0.5f + 12f) - (low + high) * 0.5f * _scale;
    }

    private Vector2 Flat(Vector3 place) => Flat(place, place.Y > ShipLayout.UpperFloor - 0.2f ? _layout!.Decks - 1 : 0);

    private Vector2 Flat(Vector3 place, int deck)
    {
        var side = (place.X - place.Z * 0.92f) * 0.866f;
        var depth = (place.X * 0.9f + place.Z * 0.92f) * 0.5f;
        return _center + new Vector2(side, depth) * _scale + Vector2.Up * (deck * DeckGap * 24f);
    }
}
