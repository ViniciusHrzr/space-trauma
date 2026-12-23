using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class SandboxPanel : CanvasLayer
{
    private const float Width = 372f;
    private const float LabelWidth = 84f;

    private static readonly (GravityMode Mode, string Title)[] Directions =
    [
        (GravityMode.Zero, "Zero"), (GravityMode.Down, "Chão"), (GravityMode.Up, "Teto"), (GravityMode.Left, "Esq."),
        (GravityMode.Right, "Dir."), (GravityMode.Front, "Proa"), (GravityMode.Back, "Popa")
    ];

    private static readonly (DreadKind Kind, string Title)[] Scares =
    [
        (DreadKind.Whisper, "Sussurro"), (DreadKind.Footsteps, "Passos"), (DreadKind.Knock, "Batida"), (DreadKind.Scrape, "Arrasto"),
        (DreadKind.Groan, "Gemido"), (DreadKind.Silence, "Silêncio"), (DreadKind.Flicker, "Lâmpada"), (DreadKind.Blackout, "Apagão")
    ];

    private static readonly (SystemKind Kind, string Title)[] Machines =
    [
        (SystemKind.Reactor, "Reator"), (SystemKind.Engine, "Motor"), (SystemKind.LifeSupport, "Oxigênio"),
        (SystemKind.Sensors, "Sensores"), (SystemKind.Helm, "Leme"), (SystemKind.Gravity, "Gerador")
    ];

    private readonly PanelContainer _plate = new() { MouseFilter = Control.MouseFilterEnum.Stop };
    private readonly VBoxContainer _rows = new();
    private readonly Label _target = new();
    private readonly Label _notice = new();
    private readonly List<Action> _refresh = [];
    private Main _main = null!;
    private RoomId? _chosen;
    private bool _wholeShip;
    private int _guests;
    private double _noticeTime;

    public bool Opened => _plate.Visible;
    public RoomId Target => _chosen ?? (_main.Player.Room is { } here && here != RoomId.Dock ? here : RoomId.Cargo);
    private Ship Ship => _main.Ship;

    public void Build(Main main) => _main = main;

    public override void _Ready()
    {
        Layer = 5;
        var style = new StyleBoxFlat { BgColor = new Color(0.03f, 0.04f, 0.035f, 0.97f), BorderColor = new Color("5a4a2c") };
        style.SetBorderWidthAll(3);
        style.SetContentMarginAll(10f);
        _plate.AddThemeStyleboxOverride("panel", style);
        _plate.SetAnchorsPreset(Control.LayoutPreset.RightWide);
        _plate.OffsetLeft = -Width - 12f;
        _plate.OffsetRight = -12f;
        _plate.OffsetTop = 10f;
        _plate.OffsetBottom = -10f;
        AddChild(_plate);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _plate.AddChild(scroll);
        _rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _rows.AddThemeConstantOverride("separation", 1);
        scroll.AddChild(_rows);
        Write(_target, 15, "9fe8c4");
        _rows.AddChild(_target);
        Write(_notice, 11, "93a09c");
        _rows.AddChild(_notice);
        BuildTarget();
        BuildHazards();
        BuildMachines();
        BuildCrew();
        BuildShip();
        SetOpened(true);
    }

    public override void _Process(double delta)
    {
        var mouse = Input.MouseMode == Input.MouseModeEnum.Visible;
        _main.Player.Distracted = Opened && mouse && _plate.GetGlobalRect().HasPoint(_plate.GetGlobalMousePosition());
        Greet();
        if (!Opened)
        {
            return;
        }
        _target.Text = $"MODO DE TESTES   Sala: {ShipLayout.Room(Target).Name}";
        _noticeTime -= delta;
        if (_noticeTime <= 0d)
        {
            _notice.Text = mouse ? "F1 fecha. Clique fora do painel para olhar em volta." : "Esc solta o mouse para usar o painel. F1 fecha.";
        }
        foreach (var refresh in _refresh)
        {
            refresh();
        }
    }

    public void Toggle() => SetOpened(!Opened);

    private void SetOpened(bool opened)
    {
        _plate.Visible = opened;
        Input.MouseMode = opened || _main.Plan ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
    }

    private void Greet()
    {
        var guests = _main.Link.Avatars.Count;
        if (guests > _guests)
        {
            _main.Link.Announce("Isto é um teste. Quem me hospeda decide o que dói.");
        }
        _guests = guests;
    }

    private void BuildTarget()
    {
        var group = new ButtonGroup();
        var here = Pick("Sala", "Onde estou", group, () => _chosen = null);
        here.ButtonPressed = true;
        Row("Sala", here, Pick("Sala", "Ponte", group, () => _chosen = RoomId.Bridge),
            Pick("Sala", "Alojam.", group, () => _chosen = RoomId.Quarters));
        Row("", Pick("Sala", "Carga", group, () => _chosen = RoomId.Cargo), Pick("Sala", "Suporte", group, () => _chosen = RoomId.LifeSupport),
            Pick("Sala", "Reator", group, () => _chosen = RoomId.Reactor), Pick("Sala", "Motor", group, () => _chosen = RoomId.Engine));
    }

    private void BuildHazards()
    {
        Row("Casco", Press("Casco", "Meteorito", () => Ship.LaunchMeteor(Target)),
            Press("Casco", "Abrir rombo", () => Ship.TearHull(Target), () => Ship.Breaches.Count < 40),
            Press("Casco", "Fechar", () => Ship.SealHull(Target), () => Ship.Breaches.Any(breach => breach.Room == Target) || Ship.Room(Target).HullIntegrity < 1f));
        Row("Fogo", Press("Fogo", "Acender", () => Ship.IgniteIn(Target), () => Ship.Fires.Count < 40),
            Press("Fogo", "Apagar", () => Ship.Smother(Target), () => Ship.Fires.Any(fire => fire.Room == Target)));
        Row("Gravidade", Directions.Select(item => (Control)Press("Gravidade", item.Title, () => Turn(item.Mode))).ToArray());
        Row("", Switch("Gravidade", "Mudar na nave inteira", on => _wholeShip = on, () => _wholeShip));
        Row("Ar", Press("Ar", "Vácuo", () => Ship.SetAir(Target, 0.001f)),
            Press("Ar", "Rarefeito", () => Ship.SetAir(Target, 0.4f)),
            Press("Ar", "Normal", () => Ship.SetAir(Target, 1f)));
        Row("Reserva de ar", Press("Reserva", "Esvaziar", () => Ship.SetAirReserve(0f), () => Ship.AirReserve > 0f),
            Press("Reserva", "Encher", () => Ship.SetAirReserve(1f), () => Ship.AirReserve < Tuning.LifeSupportReserve));
        Row("Temperatura", Press("Temperatura", "Gelar", () => Ship.SetTemperature(Target, Tuning.ColdFault)),
            Press("Temperatura", "Normal", () => Ship.SetTemperature(Target, Tuning.StandardTemperature)),
            Press("Temperatura", "Ferver", () => Ship.SetTemperature(Target, Tuning.HotFault)));
        Row("Portas", Press("Portas", "Abrir", () => Ship.SetDoors(Target, true)),
            Press("Portas", "Fechar", () => Ship.SetDoors(Target, false)),
            Press("Portas", "Emperrar", () => Ship.JamDoors(Target)));
    }

    private void BuildMachines()
    {
        foreach (var (kind, title) in Machines)
        {
            ShipSystem Machine() => kind == SystemKind.Gravity ? Ship.GravityGenerator(Target) : Ship.Find(kind);
            var buttons = new List<Control> { Press(title, "Quebrar", () => Ship.Break(Machine()), () => Machine().Integrity > 0f) };
            if (kind is SystemKind.Reactor or SystemKind.Gravity)
            {
                buttons.Add(Press(title, kind == SystemKind.Reactor ? "Superaquecer" : "Dar pane", () => Ship.Destabilize(Machine())));
            }
            else if (kind == SystemKind.LifeSupport)
            {
                buttons.Add(Press(title, "Frio", () => Ship.FailClimate(true)));
                buttons.Add(Press(title, "Febre", () => Ship.FailClimate(false)));
            }
            buttons.Add(Press(title, "Consertar", () => Ship.Mend(Machine()), () => Machine().Integrity < 1f));
            var label = Row(title, [.. buttons]);
            _refresh.Add(() =>
            {
                label.Text = $"{title} {Machine().Integrity * 100f:0}%";
                label.Modulate = Machine().Intact ? Colors.White : new Color("ff8a6b");
            });
        }
        Row("Energia", Press("Energia", "Derrubar", () => Ship.TripPower(), () => Ship.Powered),
            Press("Energia", "Religar", () => Ship.ResetPower(), () => Ship.Tripped && Ship.Find(SystemKind.Reactor).Intact));
    }

    private void BuildCrew()
    {
        bool Hunted() => Ship.Creatures.Any(creature => creature.Alive);
        Row("Criatura", Press("Criatura", "Chamar", () => Ship.SummonCreature(Target), () => !Hunted()),
            Press("Criatura", "Matar", Ship.KillCreatures, Hunted),
            Press("Criatura", "Sumir", Ship.BanishCreatures, () => Ship.Creatures.Count > 0));
        Row("Inimiga", Press("Inimiga", "Chamar", () => Ship.LaunchHostile(), () => Ship.Voyage.Stage == Stage.Travel && Ship.Hostiles.Count < Tuning.HostileLimit),
            Press("Inimiga", "Destruir", Ship.DestroyHostiles, () => Ship.Hunted));
        Row("Sustos", Scares.Take(4).Select(Scare).ToArray());
        Row("", Scares.Skip(4).Select(Scare).ToArray());
        Row("Tripulação", Switch("Tripulação", "Imortal", on => Ship.Immortal = on, () => Ship.Immortal),
            Press("Tripulação", "Curar", Ship.HealCrew),
            Press("Tripulação", "Me apagar", () => Ship.Harm(_main.Player.Crew, 1f), () => !Ship.Immortal && !_main.Player.Crew.Down));
        Row("Volumes", Press("Volumes", "Na doca", () => MoveCrates(crate => crate.ReturnHome()), () => Ship.Voyage.Docked),
            Press("Volumes", "Na carga", () => MoveCrates(Stow)),
            Press("Volumes", "Trazer um", Bring, () => Nearest() is not null));
    }

    private void BuildShip()
    {
        Row("Viagem", Press("Viagem", "Soltar da doca", Depart, () => Ship.Voyage.Stage == Stage.Loading),
            Press("Viagem", "Voltar à doca", Ship.ReturnToDock, () => Ship.Voyage.Stage != Stage.Loading));
        Row("Sorteio", Switch("Sorteio", "Emergências", on => Ship.Emergencies.Enabled = on, () => Ship.Emergencies.Enabled),
            Switch("Sorteio", "Sustos", on => Ship.Dread.Enabled = on, () => Ship.Dread.Enabled));
        Row("Tudo", Press("Tudo", "Consertar tudo", MendEverything), Press("Tudo", "Recomeçar", () => _main.Restart(true)));
    }

    private Control Scare((DreadKind Kind, string Title) item) => Press("Sustos", item.Title, () =>
    {
        if (!Ship.Scare(item.Kind, Target, _main.Player.Peer))
        {
            Notify("Com rombo ou fogo, os sustos não tocam.");
        }
    });

    private void Turn(GravityMode mode)
    {
        if (_wholeShip)
        {
            Ship.TurnAllGravity(mode);
        }
        else
        {
            Ship.Room(Target).GravityMode = mode;
        }
        var stuck = _wholeShip ? !Ship.Powered : !Ship.Working(Ship.GravityGenerator(Target));
        if (stuck && mode != GravityMode.Zero)
        {
            Notify("Sem gerador ou sem energia, a gravidade fica em zero.");
        }
    }

    private void Depart()
    {
        if (!Ship.Depart())
        {
            Notify("Tem gente na doca. Entrem na nave para soltar.");
        }
    }

    private void MendEverything()
    {
        Ship.MendEverything();
        _main.View.Clean();
        _main.Dread.Clear();
    }

    private void MoveCrates(Action<Crate> move)
    {
        foreach (var crate in _main.Crates.Where(crate => crate.Holder == 0))
        {
            move(crate);
        }
    }

    private static void Stow(Crate crate)
    {
        crate.ReturnHome();
        crate.GlobalPosition = new Vector3(2.2f - crate.Id / 5 * 0.8f, 0.31f, -14.8f + crate.Id % 5 * 0.85f);
    }

    private Crate? Nearest() => _main.Crates.Where(crate => crate.Holder == 0)
        .OrderByDescending(crate => crate.Lost)
        .ThenByDescending(crate => crate.GlobalPosition.DistanceTo(_main.Player.GlobalPosition))
        .FirstOrDefault();

    private void Bring()
    {
        if (Nearest() is not { } crate)
        {
            return;
        }
        var player = _main.Player;
        var place = player.GlobalPosition - player.GlobalBasis.Z * 1.2f + player.GlobalBasis.Y * 0.3f;
        if (ShipLayout.RoomAt(player.GlobalPosition.ToSim()) is { } room)
        {
            var margin = Vector3.One * 0.4f;
            place = place.Clamp(room.Min.ToGodot() + margin, room.Max.ToGodot() - margin);
        }
        crate.ReturnHome();
        crate.GlobalPosition = place;
    }

    private void Notify(string text)
    {
        _notice.Text = text;
        _noticeTime = 4d;
    }

    private Label Row(string title, params Control[] controls)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 3);
        var label = new Label { Text = title, CustomMinimumSize = new Vector2(LabelWidth, 0f) };
        Write(label, 12, "d8cfbc");
        row.AddChild(label);
        foreach (var control in controls)
        {
            row.AddChild(control);
        }
        _rows.AddChild(row);
        return label;
    }

    private Button Press(string section, string title, Action pressed, Func<bool>? allowed = null)
    {
        var button = Dress(new Button(), section, title);
        button.Pressed += pressed;
        if (allowed is not null)
        {
            _refresh.Add(() => button.Disabled = !allowed());
        }
        return button;
    }

    private static Button Pick(string section, string title, ButtonGroup group, Action pressed)
    {
        var button = Dress(new Button { ToggleMode = true, ButtonGroup = group }, section, title);
        button.Pressed += pressed;
        return button;
    }

    private CheckBox Switch(string section, string title, Action<bool> changed, Func<bool> current)
    {
        var box = Dress(new CheckBox(), section, title);
        box.Toggled += on => changed(on);
        _refresh.Add(() => box.SetPressedNoSignal(current()));
        return box;
    }

    private static T Dress<T>(T button, string section, string title) where T : Button
    {
        button.Name = $"{section} {title}".Replace(".", "");
        button.Text = title;
        button.FocusMode = Control.FocusModeEnum.None;
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        button.AddThemeFontSizeOverride("font_size", 11);
        foreach (var (state, color) in new[] { ("normal", "22302a"), ("hover", "35493f"), ("pressed", "7a5a20"), ("hover_pressed", "8a6828"), ("disabled", "141a17") })
        {
            var style = new StyleBoxFlat { BgColor = new Color(color) };
            style.SetContentMarginAll(3f);
            button.AddThemeStyleboxOverride(state, style);
        }
        return button;
    }

    private static void Write(Label label, int size, string color)
    {
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
    }
}
