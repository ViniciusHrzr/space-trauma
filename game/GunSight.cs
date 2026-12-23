using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class GunSight : Control
{
    private const float ArrowRadius = 118f;
    private static readonly Color Teal = new("5fd8e8");
    private static readonly Color Red = new("ff5548");
    private static readonly Color Amber = new("ffb52e");

    private Ship _ship = null!;
    private Player _player = null!;
    private SpaceView _space = null!;

    public int Marked { get; private set; }

    public void Build(Ship ship, Player player, SpaceView space)
    {
        _ship = ship;
        _player = player;
        _space = space;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready() => SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

    public override void _Process(double delta)
    {
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        Marked = 0;
        var center = Size * 0.5f;
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        if (_ship.Working(SystemKind.Sensors) && _ship.Voyage.Stage == Stage.Travel)
        {
            foreach (var hostile in _ship.Hostiles.Where(hostile => hostile.Alive))
            {
                Mark(camera, center, hostile);
            }
        }
        if (!_player.Gunning)
        {
            return;
        }
        var ready = _ship.Powered;
        DrawArc(center, 10f, 0f, Mathf.Tau, 28, ready ? Teal : Red, 1.8f, true);
        DrawCircle(center, 1.8f, ready ? Teal : Red);
        var at = new Vector2(34f, Size.Y - 222f);
        this.Write(at, $"INIMIGOS {(_ship.Working(SystemKind.Sensors) ? _ship.Hostiles.Count(hostile => hostile.Alive) : "sem sinal")}", 15, Teal);
        this.Write(at + new Vector2(0f, 20f), ready ? "CANHÃO PRONTO" : "SEM ENERGIA", 15, ready ? Teal : Red);
        this.Write(at + new Vector2(0f, 42f), "E: sair do canhão", 15, Amber);
    }

    private void Mark(Camera3D camera, Vector2 center, Hostile hostile)
    {
        Marked++;
        var place = _space.Combat.Place(hostile.Id) ?? hostile.Position.ToGodot();
        var seen = _space.Locate(place);
        var local = camera.GlobalTransform.AffineInverse() * seen;
        if (local.Z > -0.1f || !new Rect2(Vector2.Zero, Size).Grow(-20f).HasPoint(camera.UnprojectPosition(seen)))
        {
            var heading = Overlay.Heading(local);
            this.Arrow(center + heading * ArrowRadius, heading, 9f, 0f, 6f, Red);
            return;
        }
        var point = camera.UnprojectPosition(seen);
        DrawPolyline(Overlay.Diamond(point, 8f), Red, 1.6f, true);
        this.Write(point + new Vector2(13f, 5f), $"{System.Numerics.Vector3.Distance(hostile.Position, _ship.Voyage.Position):0} m", 13, Red);
        DrawRect(new Rect2(point + new Vector2(-14f, 13f), new Vector2(28f * hostile.Health, 3f)), Red);
        if (!_player.Gunning)
        {
            return;
        }
        var drift = (hostile.Velocity - _ship.Voyage.Velocity).ToGodot();
        var muzzle = _space.Locate(_ship.Voyage.Position.ToGodot()) + (_ship.Layout.Turret - _ship.Layout.Pivot).ToGodot();
        var time = Ship.Intercept((seen - muzzle).ToSim(), (_space.Attitude.Inverse() * drift).ToSim(), Tuning.CannonShotSpeed);
        var ahead = seen + _space.Attitude.Inverse() * drift * time;
        if (!camera.IsPositionBehind(ahead))
        {
            DrawArc(camera.UnprojectPosition(ahead), 7f, 0f, Mathf.Tau, 22, Red, 1.8f, true);
        }
    }
}
