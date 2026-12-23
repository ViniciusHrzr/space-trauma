using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Hud : CanvasLayer
{
    private const string Help =
        "WASD mover  Espaço pular/subir  C descer  Shift correr  E usar  Clique esq. soldar/consertar/apagar  Clique dir. pegar/agarrar\n" +
        "B botas  V câmera  Tab planta da nave  F lanterna  1 arma  Z/X girar  H esconder ajuda  Esc soltar mouse\n" +
        "Testes: G gravidade da sala  T gravidade da nave  F8 chamar inimigo  F9 chamar meteorito  F10 chamar criatura";

    private readonly Label _room = new();
    private readonly Label _body = new();
    private readonly Label _voice = new();
    private readonly Label _prompt = new();
    private readonly Label _help = new();
    private readonly Label _reticle = new();
    private readonly Label _goal = new();
    private readonly Label _result = new();
    private readonly Radar _radar = new();
    private readonly GunSight _sight = new();
    private readonly Gauges _gauges = new();
    private readonly ColorRect _veil = new();
    private readonly Queue<string> _lines = [];
    private double _voiceTime;
    private double _helpTime = 25d;

    public bool GateMarked => _radar.Visible && _radar.GateMarked;

    public int HostilesMarked => _sight.Visible ? _sight.Marked : 0;

    public void Build(Ship ship, Player player, SpaceView space)
    {
        _radar.Build(ship, player, space);
        _sight.Build(ship, player, space);
    }

    public override void _Ready()
    {
        _veil.Color = new Color(0f, 0f, 0f, 0f);
        _veil.MouseFilter = Control.MouseFilterEnum.Ignore;
        _veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_veil);
        AddChild(_gauges);
        Place(_room, Control.LayoutPreset.TopLeft, new Vector2(34f, 28f), 16, "bcd8cf");
        Place(_body, Control.LayoutPreset.BottomLeft, new Vector2(34f, -76f), 15, "c4d2da");
        Place(_voice, Control.LayoutPreset.CenterBottom, new Vector2(-400f, -170f), 25, "ff8a6b");
        Place(_prompt, Control.LayoutPreset.Center, new Vector2(-400f, 40f), 18, "ffffff");
        Place(_help, Control.LayoutPreset.CenterBottom, new Vector2(-310f, -74f), 13, "93a09c");
        Place(_reticle, Control.LayoutPreset.Center, new Vector2(-400f, -14f), 20, "ffffff");
        Place(_goal, Control.LayoutPreset.CenterTop, new Vector2(-330f, 24f), 18, "9fe8c4");
        Place(_result, Control.LayoutPreset.Center, new Vector2(-400f, -190f), 34, "ffd2a0");
        _radar.Visible = false;
        AddChild(_radar);
        _sight.Visible = false;
        AddChild(_sight);
        foreach (var label in new[] { _voice, _prompt, _reticle, _goal, _result, _help })
        {
            label.CustomMinimumSize = new Vector2(800f, 0f);
            label.HorizontalAlignment = HorizontalAlignment.Center;
        }
        _goal.CustomMinimumSize = new Vector2(560f, 0f);
        _goal.AutowrapMode = TextServer.AutowrapMode.WordSmart;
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
              $"Temperatura {room.Temperature - 273.15f:0} °C\nCasco {room.HullIntegrity * 100f:0}%\nGravidade {Direction(ship, room)}\nReserva de ar {ship.AirReserve / Tuning.LifeSupportReserve * 100f:0}%" +
              (ship.Working(SystemKind.Sensors) ? $"\nCalor do reator {ship.ReactorHeat * 100f:0}%" : "");
        var stance = player.Grabbing ? "Agarrado" : player.Climbing ? "Na escada" : player.Floating ? "Flutuando" : "De pé";
        _body.Text = $"{stance}   Botas {(player.MagneticBoots ? "ligadas" : "desligadas")}\n{(player.Armed ? player.Rivets > 0 ? $"Rebites {player.Rivets} de {Tuning.RivetClip}" : "Recarregando rebites" : $"Volumes a bordo {aboard}   perdidos {lost}")}";
        _room.Visible = !player.Seated || schematic;
        _gauges.Compact = !_room.Visible;
        _gauges.Health = player.Crew.Health;
        _gauges.Breath = player.Crew.Oxygenation;
        _prompt.Text = player.Crew.Down ? Fallen(ship, hosting) : schematic || player.Seated ? "" : Prompt(ship, player);
        _radar.Visible = player.Piloting && !schematic;
        _sight.Visible = player.Seated && !schematic;
        _goal.Text = Goal(ship, aboard, total - lost - aboard, total - lost);
        _result.Text = ship.Voyage.Stage == Stage.Delivered
            ? $"Entrega encerrada\n{ship.Voyage.Delivered} de {total} volumes\n{(hosting ? "R para uma nova entrega" : "O anfitrião pode começar outra")}"
            : "";
        _reticle.Visible = !schematic && !player.Seated;
        _reticle.Text = player.Armed ? "+" : "·";
        _help.Text = player.Piloting && !schematic
            ? "Mouse aponta a nave  W/S potência  A/D rolar  Q parar e centrar  Clique dir. olhar em volta\nV ver a nave de fora  E sair"
            : player.Gunning && !schematic
            ? "Mouse mira  Clique esq. atirar  Clique dir. aproximar  Atire no círculo vermelho, à frente do inimigo\nE sair"
            : schematic
            ? "WASD mover  Roda do mouse aproximar  Z/X girar  Espaço trocar de andar  Tab voltar"
            : _helpTime > 0d ? Help : "H ajuda";
        _veil.Color = new Color(0f, 0f, 0f, player.Crew.Down ? 0.85f : (1f - player.Crew.Oxygenation) * 0.75f);
    }

    public override void _Process(double delta)
    {
        _voiceTime -= delta;
        _helpTime -= Visible ? delta : 0d;
        if (Visible && Input.IsActionJustPressed(Controls.Help))
        {
            _helpTime = _helpTime > 0d ? 0d : double.MaxValue;
        }
        if (_voiceTime <= 0d && _lines.Count > 0)
        {
            _voice.Text = _lines.Dequeue();
            _voiceTime = 3.5d;
        }
        var fade = _voiceTime > 0d ? 1f : Mathf.Max(0f, 1f + (float)_voiceTime);
        _voice.Modulate = new Color(1f, 1f, 1f, fade);
    }

    private static string Direction(Ship ship, Room room) =>
        ship.GravityIn(room.Def.Id) == System.Numerics.Vector3.Zero && room.GravityMode != GravityMode.Zero
            ? "sem gerador"
            : room.GravityMode switch
            {
                GravityMode.Left => "esquerda",
                GravityMode.Right => "direita",
                GravityMode.Down => "chão",
                GravityMode.Up => "teto",
                GravityMode.Front => "proa",
                GravityMode.Back => "popa",
                _ => "zero"
            };

    private static string Goal(Ship ship, int aboard, int landed, int left) => ship.Voyage.Stage switch
    {
        _ when ship.Sandbox => "Modo de testes. F1 abre e fecha o painel.",
        Stage.Loading => aboard < left
            ? $"Leve os volumes da doca para a carga: {aboard} de {left}"
            : "Tudo a bordo. Solte a nave no leme.",
        Stage.Travel when ship.Working(SystemKind.Sensors) => $"Destino a {ship.Voyage.Remaining / 1000f:0.0} km{(ship.Voyage.Guidance == Guidance.Automatic ? "  ·  a nave se guia sozinha" : "")}",
        Stage.Travel => "Destino sem sinal",
        Stage.Unloading => landed < left
            ? $"Leve os volumes para a doca: {landed} de {left}"
            : "Tudo na doca. Encerre no terminal azul.",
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

    private static string Prompt(Ship ship, Player player) => player.CarriedCrate >= 0 ? "E soltar volume" : player.Holding ? "" : player.Target switch
    {
        BreachNode or FireNode or MachineNode { System.Integrity: < 0.95f } when player.Armed => "1 guardar a arma para trabalhar",
        BreachNode breach => $"Segure o clique esquerdo para soldar  {breach.Breach.WeldProgress * 100f:0}%",
        DoorNode { Door.Def.Id: ShipLayout.DockDoor } when !ship.Voyage.Docked => "Travada durante a viagem",
        DoorNode door => door.Door.Open ? "E fechar" : "E abrir",
        CreatureNode { Creature.Alive: true } when player.Armed => "Clique esquerdo para atirar",
        CreatureNode { Creature.Alive: true } => "Segure o clique esquerdo para queimar",
        FireNode fire => $"Segure o clique esquerdo para apagar  {fire.Fire.Intensity * 100f:0}%",
        MachineNode { System.Def.Kind: SystemKind.Reactor } when ship.Tripped => "E religar a energia",
        Avatar avatar when ship.FindCrew(avatar.Peer) is { Down: true } member =>
            $"{avatar.Title}: segure o clique esquerdo para reanimar  {member.ReviveProgress * 100f:0}%",
        Crate { Holder: 0 } => "E ou clique direito: pegar volume",
        RigidBody3D and not Crate => "Segure o clique direito para pegar",
        MachineNode machine when machine.System.Integrity < 0.95f =>
            $"{machine.Title}: segure o clique esquerdo para consertar  {machine.System.Integrity * 100f:0}%",
        MachineNode { System.Def.Kind: SystemKind.Gravity } => "E mudar a direção da gravidade",
        MachineNode { System.Def.Kind: SystemKind.Helm } when ship.Voyage.Pilot != 0 && ship.Voyage.Pilot != player.Peer => "Leme ocupado",
        MachineNode { System.Def.Kind: SystemKind.Helm } => "E assumir o leme",
        GunStation when ship.Turret.Gunner != 0 && ship.Turret.Gunner != player.Peer => "Canhão ocupado",
        GunStation => "E assumir o canhão",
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

public partial class Gauges : Control
{
    private static readonly Color Edge = new("3f525e");

    public bool Compact { get; set; }
    public float Health { get; set; } = 1f;
    public float Breath { get; set; } = 1f;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (!Compact)
        {
            Plate(new Rect2(16f, 16f, 226f, 222f));
        }
        var low = Size.Y - 16f;
        Plate(new Rect2(16f, low - 126f, 312f, 126f));
        Bar(new Vector2(34f, low - 112f), "SAÚDE", Health, new Color("b83a24"));
        Bar(new Vector2(34f, low - 88f), "FÔLEGO", Breath, new Color("4a9ab0"));
    }

    private void Plate(Rect2 area)
    {
        DrawRect(area, new Color(0.03f, 0.04f, 0.035f, 0.78f));
        DrawRect(area, Edge, false, 3f);
        DrawRect(area.Grow(-5f), new Color("22302a"), false, 1f);
        foreach (var corner in new[] { new Vector2(9f, 9f), new Vector2(area.Size.X - 9f, 9f), new Vector2(9f, area.Size.Y - 9f), area.Size - Vector2.One * 9f })
        {
            DrawCircle(area.Position + corner, 2.6f, new Color("7d95a3"));
        }
    }

    private void Bar(Vector2 place, string title, float amount, Color color)
    {
        DrawString(ThemeDB.FallbackFont, place + new Vector2(0f, 13f), title, HorizontalAlignment.Left, -1f, 13, new Color("c4d2da"));
        var frame = new Rect2(place + new Vector2(66f, 0f), new Vector2(208f, 16f));
        DrawRect(frame, new Color("0a0c0b"));
        const int cells = 20;
        for (var i = 0; i < cells; i++)
        {
            if (i < Mathf.CeilToInt(Mathf.Clamp(amount, 0f, 1f) * cells))
            {
                DrawRect(new Rect2(frame.Position + new Vector2(3f + i * 10.15f, 3f), new Vector2(8f, 10f)), color);
            }
        }
        DrawRect(frame, Edge, false, 1.5f);
    }
}
