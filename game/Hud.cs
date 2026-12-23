using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Hud : CanvasLayer
{
    private const string Help =
        "WASD mover  Espaço pular/subir  C descer  Shift correr  E usar  Clique esq. soldar/consertar/apagar  Clique dir. agarrar\n" +
        "B botas  V câmera  Tab planta da nave  F lanterna  Z/X girar  F9 chamar meteorito  Esc soltar mouse";

    private readonly Label _room = new();
    private readonly Label _body = new();
    private readonly Label _voice = new();
    private readonly Label _prompt = new();
    private readonly Label _help = new();
    private readonly Label _reticle = new();
    private readonly Label _goal = new();
    private readonly Label _result = new();
    private readonly Radar _radar = new();
    private readonly ColorRect _veil = new();
    private readonly Queue<string> _lines = [];
    private double _voiceTime;

    public void Build(Ship ship) => _radar.Build(ship);

    public override void _Ready()
    {
        _veil.Color = new Color(0f, 0f, 0f, 0f);
        _veil.MouseFilter = Control.MouseFilterEnum.Ignore;
        _veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_veil);
        Place(_room, Control.LayoutPreset.TopLeft, new Vector2(24f, 20f), 18, "bcd8cf");
        Place(_body, Control.LayoutPreset.TopRight, new Vector2(-300f, 20f), 18, "d8cfbc");
        Place(_voice, Control.LayoutPreset.CenterBottom, new Vector2(-400f, -190f), 26, "ff8a6b");
        Place(_prompt, Control.LayoutPreset.Center, new Vector2(-400f, 40f), 18, "ffffff");
        Place(_help, Control.LayoutPreset.BottomLeft, new Vector2(24f, -64f), 14, "7d8a88");
        Place(_reticle, Control.LayoutPreset.Center, new Vector2(-400f, -14f), 20, "ffffff");
        Place(_goal, Control.LayoutPreset.CenterTop, new Vector2(-400f, 20f), 18, "9fe8c4");
        Place(_result, Control.LayoutPreset.Center, new Vector2(-400f, -190f), 34, "ffd2a0");
        _radar.Visible = false;
        AddChild(_radar);
        foreach (var label in new[] { _voice, _prompt, _reticle, _goal, _result })
        {
            label.CustomMinimumSize = new Vector2(800f, 0f);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        _help.Text = Help;
        _reticle.Text = "·";
    }

    public void Say(string line) => _lines.Enqueue(line);

    public void Refresh(Ship ship, Player player, bool schematic, int aboard, int lost, int total, bool hosting)
    {
        var room = player.Room is { } id ? ship.Room(id) : null;
        _room.Text = room is null
            ? ""
            : $"{room.Def.Name}\nPressão {room.Pressure / 1000f:0.0} kPa\nOxigênio {room.OxygenPressure / 1000f:0.0} kPa\n" +
              $"Temperatura {room.Temperature - 273.15f:0} °C\nCasco {room.HullIntegrity * 100f:0}%\nReserva de ar {ship.AirReserve / Tuning.LifeSupportReserve * 100f:0}%" +
              (ship.Working(SystemKind.Sensors) ? $"\nCalor do reator {ship.ReactorHeat * 100f:0}%" : "");
        var stance = player.Grabbing ? "Agarrado" : player.Climbing ? "Na escada" : player.Floating ? "Flutuando" : "De pé";
        _body.Text = $"Saúde {player.Crew.Health * 100f:0}%\nFôlego {player.Crew.Oxygenation * 100f:0}%\n{stance}\n" +
                     $"Botas {(player.MagneticBoots ? "ligadas" : "desligadas")}\nVolumes a bordo {aboard}\nVolumes perdidos {lost}";
        _prompt.Text = player.Crew.Down ? Fallen(ship, hosting) : schematic || player.Piloting ? "" : Prompt(ship, player);
        _radar.Visible = player.Piloting && !schematic;
        _goal.Text = Goal(ship);
        _result.Text = ship.Voyage.Stage == Stage.Delivered
            ? $"Entrega encerrada\n{ship.Voyage.Delivered} de {total} volumes\n{(hosting ? "R para uma nova entrega" : "O anfitrião pode começar outra")}"
            : "";
        _reticle.Visible = !schematic && !player.Piloting;
        _help.Text = schematic
            ? "WASD mover  Roda do mouse aproximar  Z/X girar  Espaço trocar de andar  Tab voltar"
            : Help;
        _veil.Color = new Color(0f, 0f, 0f, player.Crew.Down ? 0.85f : (1f - player.Crew.Oxygenation) * 0.75f);
    }

    public override void _Process(double delta)
    {
        _voiceTime -= delta;
        if (_voiceTime <= 0d && _lines.Count > 0)
        {
            _voice.Text = _lines.Dequeue();
            _voiceTime = 3.5d;
        }
        var fade = _voiceTime > 0d ? 1f : Mathf.Max(0f, 1f + (float)_voiceTime);
        _voice.Modulate = new Color(1f, 1f, 1f, fade);
    }

    private static string Goal(Ship ship) => ship.Voyage.Stage switch
    {
        Stage.Loading => "Leve os volumes da doca para a carga. Depois, solte a nave no leme.",
        Stage.Travel when ship.Working(SystemKind.Sensors) => $"Destino a {ship.Voyage.Remaining / 1000f:0.0} km",
        Stage.Travel => "Destino sem sinal",
        Stage.Unloading => "Leve os volumes para a doca e encerre no terminal azul.",
        _ => ""
    };

    private static string Fallen(Ship ship, bool hosting)
    {
        if (ship.Crew.Any(member => !member.Down))
        {
            return "Você apagou. Espere alguém reanimar você.";
        }
        return hosting ? "Ninguém ficou de pé. R para recomeçar." : "Ninguém ficou de pé. O anfitrião pode recomeçar.";
    }

    private static string Prompt(Ship ship, Player player) => player.Target switch
    {
        BreachNode breach => $"Segure o clique esquerdo para soldar  {breach.Breach.WeldProgress * 100f:0}%",
        DoorNode { Door.Def.Id: ShipLayout.DockDoor } when !ship.Voyage.Docked => "Travada durante a viagem",
        DoorNode door => door.Door.Open ? "E fechar" : "E abrir",
        FireNode fire => $"Segure o clique esquerdo para apagar  {fire.Fire.Intensity * 100f:0}%",
        MachineNode { System.Def.Kind: SystemKind.Reactor } when ship.Tripped => "E religar a energia",
        Avatar avatar when ship.FindCrew(avatar.Peer) is { Down: true } member =>
            $"{avatar.Title}: segure o clique esquerdo para reanimar  {member.ReviveProgress * 100f:0}%",
        Crate { Holder: 0 } => "E pegar volume",
        MachineNode machine when machine.System.Integrity < 0.95f =>
            $"{machine.Title}: segure o clique esquerdo para consertar  {machine.System.Integrity * 100f:0}%",
        MachineNode { System.Def.Kind: SystemKind.Gravity } => "E mudar a direção da gravidade",
        MachineNode { System.Def.Kind: SystemKind.Helm } => "E assumir o leme",
        ConsoleNode => ship.Voyage.Stage == Stage.Unloading ? "E encerrar a entrega" : "Terminal da doca",
        MachineNode machine => machine.Title,
        _ => ""
    };

    private void Place(Label label, Control.LayoutPreset preset, Vector2 offset, int size, string color)
    {
        label.SetAnchorsPreset(preset);
        label.Position += offset;
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        AddChild(label);
    }
}
