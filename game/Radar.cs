using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Radar : Control
{
    private const float Range = 4000f;
    private const float Radius = 200f;

    private readonly Label _text = new();
    private Ship _ship = null!;

    public void Build(Ship ship)
    {
        _ship = ship;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.Center);
        Position = new Vector2(-190f, -5f);
        _text.Position = new Vector2(Radius + 24f, -Radius);
        _text.AddThemeFontSizeOverride("font_size", 18);
        _text.AddThemeColorOverride("font_color", new Color("9fe8c4"));
        _text.AddThemeColorOverride("font_outline_color", Colors.Black);
        _text.AddThemeConstantOverride("outline_size", 6);
        AddChild(_text);
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }
        var voyage = _ship.Voyage;
        var engine = _ship.Working(SystemKind.Engine) ? "" : "  MOTOR PARADO";
        var helm = _ship.Working(SystemKind.Helm) ? "" : "\nLEME NÃO RESPONDE";
        var distance = _ship.Working(SystemKind.Sensors) ? $"{voyage.Remaining / 1000f:0.0} km" : "sem sinal";
        var action = voyage.Stage switch
        {
            Stage.Loading when _ship.CanDepart => "Espaço soltar a nave",
            Stage.Loading => "Há gente na doca",
            Stage.Travel when voyage.CanDock => "Espaço atracar",
            Stage.Travel => $"Para atracar: menos de {Tuning.DockDistance:0} m e {Tuning.DockSpeed:0} m/s",
            _ => "Atracada"
        };
        _text.Text = $"Potência {voyage.Throttle * 100f:0}%{engine}\nVelocidade {voyage.Speed:0} m/s\n" +
                     $"Rumo {Mathf.RadToDeg(voyage.Course):0}°\nDestino {distance}\nTempo {(int)voyage.Elapsed / 60}:{(int)voyage.Elapsed % 60:00}{helm}\n\n" +
                     $"{action}\n\nW/S potência\nA/D rumo\nQ zerar potência\nE sair do leme";
        QueueRedraw();
    }

    public override void _Draw()
    {
        var green = new Color("4fd694");
        DrawCircle(Vector2.Zero, Radius, new Color(0.01f, 0.05f, 0.04f, 0.88f));
        for (var ring = 1; ring <= 4; ring++)
        {
            DrawArc(Vector2.Zero, Radius * ring / 4f, 0f, Mathf.Tau, 64, green with { A = 0.25f }, 1f);
        }
        DrawColoredPolygon([new Vector2(0f, -10f), new Vector2(6f, 8f), new Vector2(-6f, 8f)], green);
        if (!_ship.Working(SystemKind.Sensors))
        {
            DrawString(ThemeDB.FallbackFont, new Vector2(-48f, 50f), "SEM SINAL", HorizontalAlignment.Left, -1f, 20, new Color("ff5a3c"));
            return;
        }
        var voyage = _ship.Voyage;
        foreach (var rock in voyage.Rocks)
        {
            var place = OnScreen(voyage.Relative(rock.Position));
            if (place.Length() < Radius)
            {
                DrawCircle(place, Mathf.Max(3f, (rock.Radius + Tuning.ShipRadius) / Range * Radius), new Color("e0793a"));
            }
        }
        var goal = OnScreen(voyage.Relative(Voyage.Destination)).LimitLength(Radius - 6f);
        DrawRect(new Rect2(goal - Vector2.One * 6f, Vector2.One * 12f), new Color("8fd0ff"), false, 2f);
        var drift = voyage.Relative(voyage.Position + voyage.Velocity * 30f);
        DrawLine(Vector2.Zero, OnScreen(drift).LimitLength(Radius), new Color("f5e08a"), 2f);
        var turn = voyage.Course - voyage.Heading;
        DrawLine(Vector2.Zero, new Vector2(Mathf.Sin(turn), -Mathf.Cos(turn)) * 40f, green, 2f);
    }

    private static Vector2 OnScreen(System.Numerics.Vector2 relative) =>
        new Vector2(relative.X, -relative.Y) / Range * Radius;
}
