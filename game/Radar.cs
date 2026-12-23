using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Radar : Control
{
    private const float Range = 260f;
    private const float Radius = 92f;
    private const float StickRadius = 84f;

    private static readonly Color Amber = new("ffb52e");
    private static readonly Color Green = new("4fd694");
    private static readonly Color Text = new("9fe8c4");
    private static readonly Color Alarm = new("ff5a3c");

    private Ship _ship = null!;
    private Player _player = null!;
    private SpaceView _space = null!;

    public bool GateMarked { get; private set; }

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
        GateMarked = false;
        DrawAim();
        var sensors = _ship.Working(SystemKind.Sensors);
        if (sensors && _ship.Voyage.Stage == Stage.Travel)
        {
            DrawGate();
        }
        DrawDisc(new Vector2(Size.X - Radius - 28f, Size.Y - Radius - 28f), sensors);
        DrawPanel(sensors);
    }

    private void DrawAim()
    {
        var center = Size * 0.5f;
        var aim = center + _player.Cursor * StickRadius;
        DrawArc(center, StickRadius, 0f, Mathf.Tau, 64, Text with { A = 0.16f }, 1.2f, true);
        DrawArc(center, 6f, 0f, Mathf.Tau, 20, Text with { A = 0.5f }, 1.2f, true);
        if (_player.Cursor.Length() > Player.DeadZone)
        {
            DrawLine(center, aim, Text with { A = 0.35f }, 1.2f, true);
        }
        DrawCircle(aim, 3.5f, Text);
        var roll = _ship.Voyage.Attitude;
        var up = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitY, System.Numerics.Quaternion.Conjugate(roll));
        var level = new Vector2(up.Y, up.X);
        if (level.LengthSquared() > 0.02f)
        {
            level = level.Normalized();
            foreach (var side in new[] { -1f, 1f })
            {
                DrawLine(center + level * (side * (StickRadius + 8f)), center + level * (side * (StickRadius + 26f)), Text with { A = 0.45f }, 2f, true);
            }
        }
    }

    private void DrawGate()
    {
        if (GetViewport().GetCamera3D() is not { } camera)
        {
            return;
        }
        var voyage = _ship.Voyage;
        var place = _space.Locate(voyage.Goal.ToGodot());
        var area = new Rect2(Vector2.Zero, Size).Grow(-60f);
        var center = Size * 0.5f;
        var local = camera.GlobalTransform.AffineInverse() * place;
        var behind = local.Z > -0.1f;
        var point = behind ? center : camera.UnprojectPosition(place);
        var distance = System.Numerics.Vector3.Distance(voyage.Position, voyage.Goal);
        var title = voyage.Gate < voyage.Course.Gates.Count ? "anel" : "estação";
        if (behind || !area.HasPoint(point))
        {
            var direction = new Vector2(local.X, -local.Y);
            direction = direction.LengthSquared() < 0.0001f ? Vector2.Down : direction.Normalized();
            var reach = Mathf.Min(area.Size.X * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.X)), area.Size.Y * 0.5f / Mathf.Max(0.001f, Mathf.Abs(direction.Y)));
            point = center + direction * reach;
            DrawColoredPolygon([point + direction * 20f, point + direction * 9f + direction.Orthogonal() * 8f, point + direction * 9f - direction.Orthogonal() * 8f], Amber);
        }
        DrawPolyline([point + Vector2.Up * 6f, point + Vector2.Right * 6f, point + Vector2.Down * 6f, point + Vector2.Left * 6f, point + Vector2.Up * 6f], Amber, 1.6f, true);
        Write(point + new Vector2(12f, 5f), $"{title} {distance:0} m", 13, Amber);
        GateMarked = true;
    }

    private void DrawDisc(Vector2 center, bool sensors)
    {
        DrawCircle(center, Radius, new Color(0.01f, 0.05f, 0.04f, 0.6f));
        for (var ring = 1; ring <= 3; ring++)
        {
            DrawArc(center, Radius * ring / 3f, 0f, Mathf.Tau, 48, Green with { A = 0.25f }, 1f, true);
        }
        DrawColoredPolygon([center + new Vector2(0f, -7f), center + new Vector2(4f, 5f), center + new Vector2(-4f, 5f)], Green);
        if (!sensors)
        {
            Write(center + new Vector2(-42f, 34f), "SEM SINAL", 16, Alarm);
            return;
        }
        var voyage = _ship.Voyage;
        foreach (var rock in voyage.Course.Rocks)
        {
            if (System.Numerics.Vector3.DistanceSquared(rock.Position, voyage.Position) > Range * Range)
            {
                continue;
            }
            var local = voyage.Local(rock.Position);
            var near = 1f - Mathf.Clamp(Mathf.Abs(local.Y) / Range * 2.2f, 0f, 0.85f);
            DrawCircle(center + OnDisc(local), Mathf.Max(1.4f, rock.Radius / Range * Radius), new Color("e0793a") with { A = near });
        }
        foreach (var hostile in _ship.Hostiles.Where(hostile => hostile.Alive))
        {
            DrawCircle(center + OnDisc(voyage.Local(hostile.Position)).LimitLength(Radius - 4f), 4f, Alarm);
        }
        var goal = OnDisc(voyage.Local(voyage.Goal)).LimitLength(Radius - 5f);
        DrawArc(center + goal, 5f, 0f, Mathf.Tau, 16, Amber, 2f, true);
        DrawLine(center, center + OnDisc(voyage.Local(voyage.Position + voyage.Velocity * 4f)).LimitLength(Radius), new Color("f5e08a"), 1.5f, true);
    }

    private void DrawPanel(bool sensors)
    {
        var voyage = _ship.Voyage;
        var at = new Vector2(34f, Size.Y - 262f);
        var bar = new Rect2(at + new Vector2(0f, -8f), new Vector2(170f, 9f));
        Write(at + new Vector2(0f, -16f), $"POTÊNCIA {voyage.Throttle * 100f:0}%   {voyage.Speed:0} m/s", 15, Text);
        DrawRect(bar, new Color(0f, 0f, 0f, 0.6f));
        DrawRect(new Rect2(bar.Position, new Vector2(bar.Size.X * Mathf.Clamp(Mathf.Abs(voyage.Throttle), 0f, 1f), bar.Size.Y)), voyage.Throttle < 0f ? Alarm : Green);
        Write(at + new Vector2(0f, 20f), sensors ? $"DESTINO {voyage.Remaining / 1000f:0.0} km" : "DESTINO sem sinal", 15, Text);
        Write(at + new Vector2(0f, 40f), $"TEMPO {(int)voyage.Elapsed / 60}:{(int)voyage.Elapsed % 60:00}", 15, Text);
        var trouble = !_ship.Working(SystemKind.Helm) ? "LEME NÃO RESPONDE" : !_ship.Working(SystemKind.Engine) ? "MOTOR PARADO" : voyage.Turbulence > 0.05f ? "TURBULÊNCIA" : "";
        Write(at + new Vector2(0f, 60f), trouble, 15, Alarm);
        var action = voyage.Stage switch
        {
            Stage.Loading when _ship.CanDepart => "Espaço: soltar a nave",
            Stage.Loading => "Há gente na doca",
            Stage.Travel when voyage.CanDock => "Espaço: atracar",
            Stage.Travel => "E: devolver à nave",
            _ => "Atracada"
        };
        Write(at + new Vector2(0f, 82f), action, 15, Amber);
    }

    private void Write(Vector2 place, string text, int size, Color color)
    {
        if (text.Length == 0)
        {
            return;
        }
        DrawStringOutline(ThemeDB.FallbackFont, place, text, HorizontalAlignment.Left, -1f, size, 5, Colors.Black);
        DrawString(ThemeDB.FallbackFont, place, text, HorizontalAlignment.Left, -1f, size, color);
    }

    private static Vector2 OnDisc(System.Numerics.Vector3 local) => new Vector2(local.X, local.Z) / Range * Radius;
}
