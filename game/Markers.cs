using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Markers : Control
{
    private static readonly Color Pending = new("ffb030");
    private static readonly Color Settled = new("4fd694");
    private static readonly Color Threat = new("ff5a3c");
    private static readonly Color Goal = new("8fd0ff");

    private Ship _ship = null!;
    private Player _player = null!;
    private IReadOnlyList<Crate> _crates = [];

    public int Shown { get; private set; }

    public void Build(Ship ship, Player player, IReadOnlyList<Crate> crates)
    {
        _ship = ship;
        _player = player;
        _crates = crates;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public override void _Process(double delta)
    {
        foreach (var crate in _crates)
        {
            crate.Paint(InPlace(crate) ? Settled : Pending);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        Shown = 0;
        if (_player.Seated || _player.Crew.Down || GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var stage = _ship.Voyage.Stage;
        if (_ship.Hunted && _ship.Turret.Gunner == 0)
        {
            Mark(camera, _ship.Layout.GunSeat.ToGodot() + Vector3.Up * 1.6f, "INIMIGO: ASSUMA O CANHÃO", Threat, 10f, true);
        }
        var waiting = _crates.Where(crate => !crate.Lost && !InPlace(crate) && crate.Id != _player.CarriedCrate).ToArray();
        var carrying = _player.CarriedCrate >= 0;
        var nearest = waiting.MinBy(crate => crate.GlobalPosition.DistanceSquaredTo(_player.GlobalPosition));
        foreach (var crate in waiting)
        {
            var main = crate == nearest && !carrying;
            Mark(camera, crate.GlobalPosition + Vector3.Up * 0.5f, main ? $"VOLUME  {Distance(crate.GlobalPosition):0} m" : "", Pending, main ? 9f : 5f, main);
        }
        foreach (var crate in _crates.Where(crate => !crate.Lost && InPlace(crate) && Distance(crate.GlobalPosition) < 6f && crate.Id != _player.CarriedCrate))
        {
            Mark(camera, crate.GlobalPosition + Vector3.Up * 0.45f, "", Settled, 4f, false);
        }
        if (stage == Stage.Delivered)
        {
            return;
        }
        var unloading = stage == Stage.Unloading;
        if (carrying)
        {
            var room = _ship.Layout.Room(unloading ? RoomId.Dock : RoomId.Cargo);
            if (_player.Room != room.Id)
            {
                Mark(camera, room.Center.ToGodot(), $"LEVE PARA: {room.Name.ToUpperInvariant()}  {Distance(room.Center.ToGodot()):0} m", Goal, 10f, true);
            }
        }
        else if (waiting.Length == 0 && unloading)
        {
            Mark(camera, _ship.Layout.Console.ToGodot() + Vector3.Up * 1.8f, "ENCERRE A ENTREGA AQUI", Goal, 10f, true);
        }
        else if (waiting.Length == 0 && stage == Stage.Loading)
        {
            Mark(camera, _ship.Find(SystemKind.Helm).Def.Position.ToGodot() + Vector3.Up * 1.6f, "SOLTE A NAVE NO LEME", Goal, 10f, true);
        }
    }

    private bool InPlace(Crate crate) =>
        _ship.Layout.Room(_ship.Voyage.Stage is Stage.Unloading or Stage.Delivered ? RoomId.Dock : RoomId.Cargo)
            .Contains(crate.GlobalPosition.ToSim(), 0.1f);

    private float Distance(Vector3 place) => _player.GlobalPosition.DistanceTo(place);

    private void Mark(Camera3D camera, Vector3 place, string text, Color color, float size, bool edge)
    {
        var area = new Rect2(46f, 100f, Size.X - 92f, Size.Y - 146f);
        var center = area.GetCenter();
        var local = camera.GlobalTransform.AffineInverse() * place;
        var behind = camera.IsPositionBehind(place);
        var point = behind ? center : camera.UnprojectPosition(place);
        var outside = behind || !area.HasPoint(point);
        if (outside)
        {
            if (!edge)
            {
                return;
            }
            var direction = new Vector2(local.X, -local.Y);
            direction = direction.LengthSquared() < 0.0001f ? Vector2.Down : direction.Normalized();
            var reach = Mathf.Min(area.Size.X * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.X)), area.Size.Y * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.Y)));
            point = center + direction * reach;
            DrawColoredPolygon([point + direction * 20f, point + direction * 11f + direction.Orthogonal() * 8f, point + direction * 11f - direction.Orthogonal() * 8f], color);
        }
        Shown++;
        Vector2[] diamond = [point + Vector2.Up * size, point + Vector2.Right * size, point + Vector2.Down * size, point + Vector2.Left * size];
        DrawColoredPolygon(diamond, color with { A = 0.55f });
        DrawPolyline([.. diamond, diamond[0]], color, 1.5f, true);
        if (text.Length == 0)
        {
            return;
        }
        var font = ThemeDB.FallbackFont;
        var width = font.GetStringSize(text, HorizontalAlignment.Left, -1f, 14).X;
        var start = new Vector2(Mathf.Clamp(point.X - width * 0.5f, 12f, Size.X - width - 12f), point.Y - size - 8f);
        DrawStringOutline(font, start, text, HorizontalAlignment.Left, -1f, 14, 5, Colors.Black);
        DrawString(font, start, text, HorizontalAlignment.Left, -1f, 14, color);
    }
}
