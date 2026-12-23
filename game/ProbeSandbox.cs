using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe
{
    private async Task VerifySandbox()
    {
        var ship = _main.Ship;
        var player = _main.Player;
        var menu = _main.GetChildren().OfType<Menu>().Single();
        menu.FindChildren("*", nameof(CheckButton), true, false).Cast<CheckButton>().Single().ButtonPressed = true;
        menu.FindChildren("*", nameof(Button), true, false).Cast<Button>().Single(button => button.Text == "Jogar sem companhia").EmitSignal(BaseButton.SignalName.Pressed);
        await Ticks(30);
        var panel = _main.Sandbox!;
        Check("menu abre o painel", ship.Sandbox && panel is { Opened: true } && _main.Running);
        Check("teste começa na Arraia", ship.Layout == ShipLayout.Manta && player.IsOnFloor() && _main.Ship.CargoOnDock == 10);
        Check("onde estou é a sala do jogador", panel.Target == RoomId.Corridor);
        Tap(panel, "Sala Motores");
        Check("painel troca a sala alvo", panel.Target == RoomId.Engine);
        Tap(panel, "Casco Abrir rombo");
        await Ticks(5);
        Check("rombo abre na sala escolhida", _main.View.Breaches.Count == 1 && ship.Breaches[0].Room == RoomId.Engine);
        Tap(panel, "Casco Fechar");
        await Ticks(5);
        Check("rombo fecha", _main.View.Breaches.Count == 0);
        Tap(panel, "Fogo Acender");
        await Ticks(5);
        Check("fogo acende", _main.View.Fires.Count == 1);
        Tap(panel, "Fogo Apagar");
        await Ticks(5);
        Check("fogo apaga", _main.View.Fires.Count == 0);
        var heard = _main.Dread.Heard;
        foreach (var title in new[] { "Sussurro", "Passos", "Batida", "Arrasto", "Gemido", "Silêncio", "Lâmpada", "Apagão" })
        {
            Tap(panel, $"Sustos {title}");
            await Ticks(3);
        }
        Check("os oito sustos tocam", _main.Dread.Heard == heard + 8);
        Tap(panel, "Sala Onde estou");
        Tap(panel, "Gravidade Zero");
        await Ticks(10);
        Check("gravidade da sala some", player.Floating && ship.Room(RoomId.Bridge).GravityMode == GravityMode.Down);
        Tap(panel, "Gravidade Mudar na nave inteira", true);
        Tap(panel, "Gravidade Teto");
        await Ticks(150);
        Check("gravidade da nave inteira vira", player.IsOnFloor() && player.GlobalBasis.Y.Y < -0.95f && ship.Room(RoomId.Engine).GravityMode == GravityMode.Up);
        Tap(panel, "Gravidade Chão");
        await Ticks(150);
        Tap(panel, "Tripulação Imortal", true);
        Tap(panel, "Ar Vácuo");
        await Ticks(1);
        Check("ar some da sala", ship.Room(RoomId.Corridor).Pressure < Tuning.StandardPressure * 0.5f);
        Tap(panel, "Temperatura Gelar");
        Tap(panel, "Reator Quebrar");
        await Ticks(60);
        Check("reator quebrado derruba a energia", !ship.Powered && player.Floating);
        Tap(panel, "Criatura Chamar");
        Tap(panel, "Casco Meteorito");
        await Ticks(700);
        Check("criatura e meteorito chegam", _main.Nest.Nodes.Count == 1 && ship.Breaches.Count > 0 && _main.Shakes > 0);
        Tap(panel, "Tudo Consertar tudo");
        await Ticks(120);
        Check("consertar tudo limpa a nave", ship.Powered && !ship.Troubled && ship.Creatures.Count == 0 && _main.Nest.Nodes.Count == 0 && player.IsOnFloor());
        Tap(panel, "Volumes Na carga");
        await Ticks(60);
        Check("volumes vão para a carga", _main.Ship.CargoOnDock == 0 && _main.Ship.CargoLost == 0);
        Tap(panel, "Volumes Trazer um");
        await Ticks(30);
        Check("volume chega perto do jogador", _main.Crates.Count(crate => crate.GlobalPosition.DistanceTo(player.GlobalPosition) < 2.5f) == 1);
        Tap(panel, "Viagem Soltar da doca");
        await Ticks(5);
        Check("nave solta", ship.Voyage.Stage == Stage.Travel);
        Tap(panel, "Viagem Voltar à doca");
        await Ticks(5);
        Check("nave volta à doca", ship.Voyage.Stage == Stage.Loading);
        Tap(panel, "Tripulação Imortal", false);
        await Ticks(5);
        Tap(panel, "Tripulação Me apagar");
        await Ticks(5);
        Check("jogador apaga", player.Crew.Down);
        Tap(panel, "Tripulação Curar");
        await Ticks(5);
        Check("jogador levanta", !player.Crew.Down);
        Tap(panel, "Tudo Recomeçar");
        await Ticks(5);
        Check("recomeçar mantém o modo de testes", ship.Sandbox && _main.Ship.CargoOnDock == 10 && !ship.Emergencies.Enabled);
        await VerifyWalk(player);
        player.Respawn(_main.SpawnPoint);
        await Ticks(5);
        ship.Depart();
        ship.Teleport(3000f);
        var hostile = Lure(80f);
        await TakeCannon();
        Check("canhão da Arraia tem artilheiro", player.Gunning && GetViewport().GetCamera3D().GlobalPosition.Y > 7f);
        await DestroyHostile(45f);
        Check("canhão da Arraia destrói a inimiga", !hostile.Alive);
        Tap(panel, "Nave Cargueiro");
        await Ticks(40);
        panel = _main.Sandbox!;
        Check("painel troca para o cargueiro", ship.Layout == ShipLayout.Freighter && ship.Sandbox && player.Room == RoomId.Quarters && player.IsOnFloor() && _main.Ship.CargoOnDock == 10);
        Tap(panel, "Sala Alojamento");
        Tap(panel, "Casco Abrir rombo");
        await Ticks(5);
        Tap(panel, "Nave Arraia");
        await Ticks(40);
        panel = _main.Sandbox!;
        Check("painel volta para a Arraia sem restos", ship.Layout == ShipLayout.Manta && _main.View.Breaches.Count == 0 && player.Room == RoomId.Corridor && player.IsOnFloor() && _main.Ship.CargoOnDock == 10);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.F1, Pressed = true });
        await Ticks(5);
        Check("F1 fecha o painel", !panel.Opened);
    }

    private async Task VerifyWalk(Player player)
    {
        foreach (var door in _main.Ship.Doors)
        {
            _main.Ship.SetDoor(door.Def.Id, true);
        }
        var hub = new Vector3(0f, 0.95f, 0f);
        var stern = new Vector3(0f, 0.95f, 7.2f);
        foreach (var (room, from, way) in new[]
                 {
                     (RoomId.MedBay, hub, Vector3.Left), (RoomId.Cargo, hub, Vector3.Right), (RoomId.Bridge, hub, Vector3.Forward),
                     (RoomId.Engine, hub, Vector3.Back), (RoomId.LifeSupport, stern, Vector3.Left), (RoomId.Reactor, stern, Vector3.Right)
                 })
        {
            player.Respawn(from);
            player.LookAlong(way);
            await Ticks(10);
            await Hold(Controls.Forward, 110);
            Check($"passa a pé para {_main.Ship.Layout.Room(room).Name}", player.Room == room);
        }
        player.Respawn(new Vector3(8f, 0.95f, 0f));
        player.LookAlong(Vector3.Right);
        await Ticks(10);
        await Hold(Controls.Forward, 110);
        Check("passa a pé pela escotilha", player.Room == RoomId.Dock);
    }

    private async Task VerifySandboxHost()
    {
        var ship = _main.Ship;
        Check("anfitrião abre o teste", _main.Link.Host("Anfitrião", TestPort) == Error.Ok);
        _main.Begin();
        _main.OpenSandbox();
        var panel = _main.Sandbox!;
        await Until("convidado entra no teste", () => _main.Link.Avatars.Count == 1, 40f);
        await Ticks(120);
        Tap(panel, "Sala Motores");
        Tap(panel, "Casco Abrir rombo");
        Tap(panel, "Gravidade Teto");
        await Ticks(180);
        Tap(panel, "Tudo Consertar tudo");
        await Ticks(120);
        Tap(panel, "Sustos Batida");
        Tap(panel, "Volumes Na carga");
        await Until("convidado muda a gravidade no teste", () => ship.Room(RoomId.Bridge).GravityMode != GravityMode.Down, 20f);
        await Until("convidado sai do teste", () => _main.Link.Avatars.Count == 0, 20f);
    }

    private async Task VerifySandboxGuest()
    {
        var ship = _main.Ship;
        Check("convidado procura o teste", _main.Link.Join("Convidado", TestHost, TestPort) == Error.Ok);
        await Until("convidado entra", () => _main.Running, 10f);
        Check("convidado não recebe o painel", _main.Sandbox is null);
        await Until("convidado é avisado do teste", () => _main.LastLine.Contains("teste"), 5f);
        await Until("convidado recebe a Arraia", () => ship.Layout == ShipLayout.Manta && _main.Player.Room == RoomId.Corridor, 5f);
        await Until("rombo do painel chega", () => _main.View.Breaches.Count == 1 && ship.Breaches[0].Room == RoomId.Engine, 15f);
        await Until("gravidade do painel chega", () => ship.Room(RoomId.Engine).GravityMode == GravityMode.Up, 5f);
        await Until("conserto geral chega", () => _main.View.Breaches.Count == 0 && ship.Room(RoomId.Engine).GravityMode == GravityMode.Down, 15f);
        await Until("susto do painel chega", () => _main.Dread.Heard == 1, 15f);
        await Until("volumes do painel chegam", () => _main.Ship.CargoOnDock == 0, 5f);
        _main.Link.Request(RequestKind.Gravity, (int)RoomId.Bridge);
        await Ticks(90);
    }

    private async Task PhotographSandbox()
    {
        await Ticks(20);
        await Save("sandbox-menu");
        _main.Begin();
        _main.OpenSandbox();
        _main.Player.LookAlong(new Vector3(0.6f, -0.1f, 1f));
        await Ticks(40);
        await Save("sandbox-painel");
        Tap(_main.Sandbox!, "Fogo Acender");
        Tap(_main.Sandbox!, "Gravidade Zero");
        Tap(_main.Sandbox!, "Motor Quebrar");
        Tap(_main.Sandbox!, "Casco Abrir rombo");
        await Ticks(50);
        await Save("sandbox-crise");
    }

    private void Tap(SandboxPanel panel, string name, bool? pressed = null)
    {
        if (panel.FindChild(name, true, false) is not BaseButton button || button.Disabled)
        {
            Check($"botão {name} responde", false);
            return;
        }
        if (pressed is { } on)
        {
            button.ButtonPressed = on;
            return;
        }
        if (button.ToggleMode)
        {
            button.ButtonPressed = true;
        }
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }
}
