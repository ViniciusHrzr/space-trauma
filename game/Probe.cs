using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe : Node
{
    private const int TestPort = 24599;
    private static int Crowd => int.TryParse(OS.GetEnvironment("COOP_SIZE"), out var size) ? size : Link.MaximumPlayers;
    private static string TestHost => OS.GetEnvironment("COOP_HOST") is { Length: > 0 } host ? host : "127.0.0.1";

    private Main _main = null!;
    private string[] _arguments = [];
    private static bool _answered;
    private static int _failures;

    public void Build(Main main, string[] arguments)
    {
        _main = main;
        _arguments = arguments;
    }

    public override async void _Ready()
    {
        try
        {
            if (_arguments.Contains("--shots"))
            {
                _main.Begin();
                await Photograph();
            }
            else if (_arguments.Contains("--check-flight-shots"))
            {
                _main.Begin();
                await PhotographFlight();
            }
            else if (_arguments.Contains("--check-combat"))
            {
                _main.Begin();
                await VerifyCombat();
            }
            else if (_arguments.Contains("--check-combat-shots"))
            {
                _main.Begin();
                await PhotographCombat();
            }
            else if (_arguments.Contains("--check-creature"))
            {
                _main.Begin();
                await VerifyCreature();
            }
            else if (_arguments.Contains("--check-creature-entries"))
            {
                _main.Begin();
                await VerifyEntries(ShipLayout.Freighter);
            }
            else if (_arguments.Contains("--check-manta-entries"))
            {
                _main.Begin();
                await VerifyEntries(ShipLayout.Manta);
            }
            else if (_arguments.Contains("--check-manta-shots"))
            {
                await PhotographManta();
            }
            else if (_arguments.Contains("--check-creature-shots"))
            {
                _main.Begin();
                await PhotographCreature();
            }
            else if (_arguments.Contains("--check-sandbox"))
            {
                await VerifySandbox();
            }
            else if (_arguments.Contains("--check-sandbox-host"))
            {
                await VerifySandboxHost();
            }
            else if (_arguments.Contains("--check-sandbox-guest"))
            {
                await VerifySandboxGuest();
            }
            else if (_arguments.Contains("--check-sandbox-shots"))
            {
                await PhotographSandbox();
            }
            else if (_arguments.Contains("--check-host"))
            {
                await VerifyHost();
            }
            else if (_arguments.Contains("--check-full"))
            {
                await VerifyFull();
            }
            else if (_arguments.Contains("--check-guest"))
            {
                await VerifyGuest(_arguments.Contains("--lead"));
            }
            else
            {
                _main.Begin();
                await Verify();
            }
        }
        catch (Exception error)
        {
            GD.PrintErr(error);
            _failures++;
        }
        GD.Print($"PROBE failures={_failures}");
        GetTree().Quit(_failures == 0 ? 0 : 1);
    }

    private async Task Verify()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        await Ticks(60);
        Check("jogador fica de pé no alojamento", player.IsOnFloor() && player.Room == RoomId.Quarters);
        Check("volumes começam na doca", _main.CratesOnDock == 10);
        ship.Doors[ShipLayout.DockDoor].Open = false;
        Stow();
        await Ticks(60);
        Check("volumes ficam na carga", _main.Crates.Count == 10 && _main.Crates.All(crate => crate.LinearVelocity.Length() < 0.2f));

        var before = player.GlobalPosition;
        await Hold(Controls.Forward, 40);
        Check("jogador anda", player.GlobalPosition.DistanceTo(before) > 1.2f);

        player.GlobalPosition = new Vector3(0f, 0.95f, -10f);
        player.Velocity = Vector3.Zero;
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Left;
        await Ticks(150);
        Check("gravidade lateral vira o chão", player.IsOnFloor() && player.GlobalBasis.Y.X > 0.95f && player.GlobalPosition.X < -2.8f);
        Check("volumes caem para o lado", _main.Crates.All(crate => crate.GlobalPosition.X < 1.5f));

        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Zero;
        await Ticks(5);
        Check("gravidade zero faz flutuar", player.Floating);
        player.ToggleBoots();
        await Ticks(30);
        Check("botas prendem sem gravidade", !player.Floating);
        player.ToggleBoots();
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Down;
        await Ticks(150);
        Check("gravidade normal devolve o chão", player.IsOnFloor() && player.GlobalBasis.Y.Y > 0.95f);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.G, Pressed = true });
        await Ticks(5);
        Check("tecla G vira só a sala do jogador", ship.Room(RoomId.Cargo).GravityMode == GravityMode.Up && ship.Room(RoomId.Bridge).GravityMode == GravityMode.Down);
        await Ticks(150);
        Check("jogador anda no teto", player.IsOnFloor() && player.GlobalBasis.Y.Y < -0.95f);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.G, Pressed = false });
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.T, Pressed = true });
        await Ticks(5);
        Check("tecla T vira a nave inteira", ship.Rooms.All(room => room.GravityMode == GravityMode.Front));
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.T, Pressed = false });
        ship.TurnAllGravity(GravityMode.Down);
        Stow();
        player.Respawn(new Vector3(0f, 0.95f, -10f));
        await Ticks(60);

        await VerifyGrip();

        _main.Link.Request(RequestKind.Door, 4);
        await Ticks(2);
        player.GlobalPosition = new Vector3(-2.9f, 0.95f, -9f);
        player.LookAlong(Vector3.Right);
        await Hold(Controls.Forward, 110);
        await Ticks(20);
        Check("escada leva ao andar de cima", player.Room == RoomId.Bridge && player.GlobalPosition.Y > ShipLayout.UpperFloor + 0.8f);
        player.GlobalPosition = new Vector3(-2.9f, ShipLayout.UpperFloor + 0.95f, -9f);
        player.LookAlong(new Vector3(0.3f, -1f, 0f));
        await Hold(Controls.Forward, 110);
        Check("escada leva ao andar de baixo", player.Room == RoomId.Cargo && player.GlobalPosition.Y < 1.2f);
        _main.Link.Request(RequestKind.Door, 4);
        await Ticks(2);

        _main.Link.Request(RequestKind.Door, 1);
        await Ticks(2);
        player.GlobalPosition = new Vector3(0f, 0.95f, -7.2f);
        player.Velocity = Vector3.Zero;
        player.LookAlong(Vector3.Back);
        await Hold(Controls.Forward, 60);
        Check("porta fechada barra o jogador", player.Room == RoomId.Cargo);
        Check("mira encontra a porta", player.Target is DoorNode);
        player.Interact();
        await Hold(Controls.Forward, 60);
        Check("porta aberta deixa passar", player.Room == RoomId.LifeSupport);
        _main.Link.Request(RequestKind.Door, 1);
        await Ticks(2);

        await Ticks(5);
        var room = _main.Ship.Layout.Room(RoomId.Cargo);
        ship.OpenBreach(RoomId.Cargo, Face.Right, ShipLayout.PointOnFace(room, Face.Right, 0.25f, 0.25f), 0.5f);
        await Ticks(1);
        var breach = ship.Breaches.Single();
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Zero;
        await Ticks(240);
        Check("rombo aparece na nave", _main.View.Breaches.Count == 1);
        Check("rombo suga volumes soltos", _main.LostCrates > 0);
        Check("ar da carga cai", ship.Room(RoomId.Cargo).Pressure < 90_000f);
        Check("sala isolada mantém o ar", ship.Room(RoomId.LifeSupport).Pressure > 95_000f);

        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Down;
        player.GlobalPosition = breach.Position.ToGodot() + new Vector3(-1.5f, 0.2f, 0f);
        player.Velocity = Vector3.Zero;
        player.ToggleBoots();
        Input.ActionPress(Controls.Weld);
        for (var i = 0; i < 700 && ship.Breaches.Count > 0; i++)
        {
            player.LookAlong(breach.Position.ToGodot() - (player.GlobalPosition + player.GlobalBasis.Y * 0.65f));
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
        await Ticks(2);
        Check("solda fecha o rombo", ship.Breaches.Count == 0 && _main.View.Breaches.Count == 0);
        Check("jogador sobrevive ao reparo", !player.Crew.Down);

        player.ToggleBoots();
        var crate = _main.Crates[0];
        Stow();
        await Carry(crate);
        Check("jogador carrega um volume", crate.Holder == 1 && crate.GlobalPosition.DistanceTo(player.HoldPoint) < 0.5f);
        player.Interact();
        await Ticks(5);
        Check("jogador solta o volume", crate.Holder == 0);

        ship.LaunchMeteor(RoomId.Engine);
        await Ticks(600);
        Check("meteorito abre rombo", ship.Breaches.Any(open => open.Room == RoomId.Engine));

        player.GlobalPosition = new Vector3(0f, 0.95f, -4f);
        player.Velocity = Vector3.Zero;
        var fire = ship.Ignite(RoomId.LifeSupport, new System.Numerics.Vector3(0f, 0f, -2f));
        await Ticks(30);
        Check("fogo aparece", _main.View.Fires.Count == 1);
        await WorkOn(() => fire.Position.ToGodot() + Vector3.Up * 0.6f, () => ship.Fires.Count == 0, 12f);
        await Ticks(2);
        Check("jogador apaga o fogo", ship.Fires.Count == 0 && _main.View.Fires.Count == 0);

        ship.TripPower();
        player.GlobalPosition = new Vector3(0f, 0.95f, 4f);
        player.Velocity = Vector3.Zero;
        await Ticks(5);
        Check("queda de energia tira a gravidade", player.Floating);
        for (var i = 0; i < 20; i++)
        {
            player.LookAlong(new Vector3(-2.2f, 1.2f, 4f) - Eyes());
            await Ticks(1);
        }
        player.Interact();
        await Ticks(2);
        Check("jogador religa a energia", ship.Powered);

        ship.Damage(ship.Find(SystemKind.Reactor), 1f);
        await Ticks(5);
        Check("sem reator não há gravidade", player.Floating || player.MagneticBoots);
        await VerifyVoyage();
        _main.SetSchematic(true);
        await Ticks(5);
        Check("planta da nave assume a câmera", GetViewport().GetCamera3D() is SchematicCamera);
    }

    private void Stow()
    {
        for (var i = 0; i < _main.Crates.Count; i++)
        {
            var crate = _main.Crates[i];
            crate.ReturnHome();
            crate.GlobalPosition = _main.Ship.Layout.CargoSpots[i].ToGodot();
        }
    }

    private async Task VerifyVoyage()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        ship.Restart(3);
        _main.Respawn();
        Stow();
        _main.Crates[9].ReturnHome();
        await Ticks(5);
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -10.6f);
        await Ticks(20);
        for (var i = 0; i < 20; i++)
        {
            player.LookAlong(new Vector3(0f, ShipLayout.UpperFloor + 0.5f, -12.4f) - Eyes());
            await Ticks(1);
        }
        player.Interact();
        await Ticks(2);
        Check("jogador assume o leme", player.Piloting);
        await Hold(Controls.Rise, 3);
        await Ticks(5);
        Check("nave solta", ship.Voyage.Stage == Stage.Travel);
        Check("volume esquecido na doca fica para trás", _main.LostCrates == 1);
        await Ticks(330);
        await Hold(Controls.Forward, 90);
        Check("anel seguinte aparece marcado", _main.GateMarked);
        Check("leme começa em primeira pessoa", !player.Outside && GetViewport().GetCamera3D().GlobalPosition.Z < -12f);
        await Press(Controls.View);
        Check("câmera mostra a nave de fora", player.Outside && GetViewport().GetCamera3D().GlobalPosition.Z > 30f);
        await Press(Controls.View);
        Input.ActionPress(Controls.Right);
        await Ticks(30);
        Check("nave acelera e vira", ship.Voyage.Speed > 0.3f && ship.Voyage.Spin.Length() > 0.05f);
        Input.ActionRelease(Controls.Right);
        Check("jogador no leme não anda", player.GlobalPosition.DistanceTo(new Vector3(0f, player.GlobalPosition.Y, -10.6f)) < 0.4f);
        Input.ActionPress(Controls.Right);
        _main.SetSchematic(true);
        await Ticks(90);
        Check("abrir a planta endireita o leme", player.Piloting && ship.Voyage.Spin.Length() < 0.02f);
        _main.SetSchematic(false);
        Input.ActionRelease(Controls.Right);
        await Hold(Controls.Halt, 3);
        await Ticks(10);
        Check("potência zera e a nave segue", ship.Voyage.Throttle == 0f && ship.Voyage.Speed > 0.3f);
        player.Interact();
        Check("jogador larga o leme", !player.Piloting);
        ship.Teleport(5000f);
        await Ticks(240);
        Check("nave se guia sozinha", ship.Voyage.Guidance == Guidance.Automatic && ship.Voyage.Speed > 20f);
        Check("casco fica parado enquanto o espaço anda", _main.View.GlobalTransform.IsEqualApprox(Transform3D.Identity) && player.GlobalPosition.DistanceTo(new Vector3(0f, player.GlobalPosition.Y, -10.6f)) < 0.4f);
        ship.Teleport(Tuning.RouteLength - 120f);
        await Until("nave atraca sozinha", () => ship.Voyage.Stage == Stage.Unloading, 40f);
        ship.Doors[ShipLayout.DockDoor].Open = true;
        for (var i = 0; i < 4; i++)
        {
            _main.Crates[i].GlobalPosition = new Vector3(-2f + i, 0.4f, -21f);
        }
        player.GlobalPosition = new Vector3(0f, 0.95f, -25f);
        player.Velocity = Vector3.Zero;
        await Ticks(20);
        for (var i = 0; i < 20; i++)
        {
            player.LookAlong(new Vector3(0f, 0.9f, -26.4f) - Eyes());
            await Ticks(1);
        }
        player.Interact();
        await Ticks(3);
        Check("entrega conta os volumes", ship.Voyage.Stage == Stage.Delivered && ship.Voyage.Delivered == 4);
        _main.Restart();
        await Ticks(5);
        Check("nova entrega começa na doca", ship.Voyage.Stage == Stage.Loading && _main.CratesOnDock == 10);
    }

    private async Task VerifyHost()
    {
        var ship = _main.Ship;
        var player = _main.Player;
        player.SetThirdPerson(false);
        Check("anfitrião abre a partida", _main.Link.Host("Anfitrião", TestPort) == Error.Ok);
        _main.Begin();
        GD.Print("HOST pronto");
        await Until("todos os convidados entram", () => _main.Link.Avatars.Count == Crowd - 1, 30f);
        Check("tripulação está completa", ship.Crew.Count == Crowd);
        _main.Dread.Announce(ship.Dread.Make(ship, DreadKind.Knock));
        _main.Dread.Announce(ship.Dread.Make(ship, DreadKind.Whisper, _main.Link.Avatars.Keys.Min()));
        Check("sussurro de outro tripulante não toca no anfitrião", _main.Dread.Heard == 1);
        await Until("convidado abre a escotilha", () => ship.Doors[4].Open, 15f);
        await Until("convidado muda a gravidade", () => ship.Room(RoomId.Quarters).GravityMode != GravityMode.Down, 15f);
        ship.Room(RoomId.Quarters).GravityMode = GravityMode.Down;
        await Until("convidado carrega um volume", () => _main.Crates.Any(crate => crate.Holder > 1 && crate.GlobalPosition.Y > 0.7f), 20f);
        await Until("convidado solta o volume", () => _main.Crates.All(crate => crate.Holder == 0), 15f);
        ship.OpenBreach(RoomId.Quarters, Face.Left,
            ShipLayout.PointOnFace(_main.Ship.Layout.Room(RoomId.Quarters), Face.Left, 0.5f, 0.35f), 0.4f);
        await Until("convidado solda o rombo", () => ship.Breaches.Count == 0, 30f);
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, 2f);
        ship.Harm(ship.AddCrew(1), 1f);
        await Until("anfitrião apaga", () => player.Crew.Down, 5f);
        await Until("convidado reanima o anfitrião", () => !player.Crew.Down, 30f);
        ship.LaunchMeteor(RoomId.Engine);
        await Until("meteorito atinge a nave", () => ship.Breaches.Count == 1, 15f);
        await Ticks(60);
        var creature = ship.SummonCreature(RoomId.Engine)!;
        await Until("convidado queima a criatura", () => creature.Health < 0.97f, 45f);
        await Until("criatura morde alguém", () => creature.Bites > 0, 20f);
        await Ticks(30);
        foreach (var member in ship.Crew)
        {
            ship.Harm(member, 1f);
        }
        await Ticks(30);
        _main.Restart();
        await Ticks(10);
        Check("reinício conserta a nave", ship.Breaches.Count == 0 && ship.Crew.Count == Crowd && ship.Crew.All(member => !member.Down));
        Check("nave parte com a tripulação", ship.Depart());
        ship.Teleport(3000f);
        await Until("convidado pilota a nave", () => ship.Voyage.Pilot > 1 && ship.Voyage.Guidance == Guidance.Manual && ship.Voyage.Speed > 8f && ship.Voyage.Spin.Length() > 0.3f, 25f);
        await Until("nave volta a se guiar", () => ship.Voyage.Guidance == Guidance.Automatic && ship.Voyage.Speed > 15f, 20f);
        var hostile = ship.LaunchHostile()!;
        await Until("convidado atira com o canhão", () => ship.Turret.Gunner > 1 && ship.Turret.Fired > 0, 25f);
        await Until("convidado destrói a nave inimiga", () => !hostile.Alive, 60f);
        var shown = _main.Range.Shown;
        await Until("tiro de mão do convidado chega", () => _main.Range.Shown > shown, 25f);
        await Until("convidado que sai some da nave", () => _main.Link.Avatars.Count == Crowd - 2 && ship.Crew.Count == Crowd - 1, 20f);
        await Until("todos se despedem", () => _main.Link.Avatars.Count == 0, 20f);
    }

    private async Task VerifyFull()
    {
        if (_answered)
        {
            return;
        }
        _main.Link.Closed += reason =>
        {
            _answered = true;
            Check($"nave cheia recusa mais um: {reason}", reason.Contains("cheia"));
        };
        Check("excedente procura o anfitrião", _main.Link.Join("Excedente", TestHost, TestPort) == Error.Ok);
        await Until("excedente recebe resposta", () => false, 20f);
    }

    private async Task VerifyGuest(bool lead)
    {
        var ship = _main.Ship;
        var player = _main.Player;
        player.SetThirdPerson(false);
        Check("convidado procura o anfitrião", _main.Link.Join(lead ? "Líder" : "Convidado", TestHost, TestPort) == Error.Ok);
        await Until("convidado entra", () => _main.Running, 10f);
        await Until("convidado vê todos os outros", () => _main.Link.Avatars.Count == Crowd - 1 && ship.Crew.Count == Crowd, 30f);
        Check("nomes chegam", _main.Link.Avatars[1].Title == "Anfitrião");
        await Ticks(30);
        if (lead)
        {
            _main.Link.Request(RequestKind.Door, 4);
            _main.Link.Request(RequestKind.Gravity, (int)RoomId.Quarters);
        }
        await Until("batida no casco chega ao convidado", () => _main.Dread.Heard > 0, 15f);
        var alone = _main.Link.Avatars.Keys.Where(peer => peer != 1).All(peer => peer > player.Peer);
        Check("sussurro chega só ao alvo", _main.Dread.Heard == (alone ? 2 : 1));
        await Until("escotilha aberta aparece para todos", () => ship.Doors[4].Open, 15f);
        if (lead)
        {
            await Ticks(90);
            await Carry(_main.Crates[7]);
            Check("anfitrião confirma o volume", _main.Crates[7].Holder == player.Peer);
            await Ticks(60);
            player.Interact();
            player.GlobalPosition = _main.SpawnPoint;
        }
        await Until("rombo aparece para todos", () => _main.View.Breaches.Count == 1, 40f);
        if (lead)
        {
            var breach = ship.Breaches[0];
            player.GlobalPosition = breach.Position.ToGodot() + new Vector3(1.5f, 0.1f, 0f);
            player.ToggleBoots();
            await WorkOn(() => breach.Position.ToGodot(), () => ship.Breaches.Count == 0, 20f);
            player.ToggleBoots();
        }
        await Until("rombo fechado some para todos", () => _main.View.Breaches.Count == 0, 30f);
        await Until("anfitrião apagado aparece para todos", () => ship.FindCrew(1) is { Down: true }, 15f);
        if (lead)
        {
            await Ticks(30);
            var host = _main.Link.Avatars[1];
            player.GlobalPosition = host.GlobalPosition + new Vector3(1.3f, 0f, 0f);
            await WorkOn(() => host.GlobalPosition, () => ship.FindCrew(1) is { Down: false }, 20f);
        }
        await Until("reanimação aparece para todos", () => ship.FindCrew(1) is { Down: false }, 30f);
        await Until("tranco do meteorito chega", () => _main.Shakes > 0, 20f);
        await Until("novo rombo aparece", () => ship.Breaches.Count == 1, 10f);
        await Until("criatura aparece para todos", () => _main.Nest.Nodes.Values.Any(node => node.Visible), 20f);
        var hunter = _main.Nest.Nodes.Values.First();
        if (lead)
        {
            await WorkOn(() => hunter.GlobalPosition, () => hunter.Creature.Health < 0.97f, 45f);
        }
        await Until("mordida aparece para todos", () => hunter.Creature.Bites > 0, 60f);
        Check("criatura está no mesmo lugar para todos", hunter.GlobalPosition.DistanceTo(hunter.Creature.Position.ToGodot()) < 1.2f);
        await Until("todos apagam", () => ship.Crew.All(member => member.Down), 10f);
        await Until("reinício chega", () => ship.Breaches.Count == 0 && !player.Crew.Down, 10f);
        await Until("partida chega", () => ship.Voyage.Stage == Stage.Travel, 10f);
        if (lead)
        {
            await Ticks(20);
            player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -10.6f);
            await Ticks(20);
            for (var i = 0; i < 20; i++)
            {
                player.LookAlong(new Vector3(0f, ShipLayout.UpperFloor + 0.5f, -12.4f) - Eyes());
                await Ticks(1);
            }
            player.Interact();
            Input.ActionPress(Controls.Forward);
            Input.ActionPress(Controls.Right);
            await Until("anfitrião aceita o piloto", () => player.Piloting && ship.Voyage.Pilot == player.Peer && ship.Voyage.Speed > 10f, 10f);
            await Ticks(60);
            Input.ActionRelease(Controls.Forward);
            Input.ActionRelease(Controls.Right);
            player.Interact();
        }
        await Until("piloto aparece para todos", () => lead || ship.Voyage.Pilot > 1, 20f);
        await Until("piloto automático aparece para todos", () => ship.Voyage.Guidance == Guidance.Automatic && ship.Voyage.Pilot == 0 && ship.Voyage.Speed > 15f, 20f);
        Check("espaço está no mesmo lugar para todos", _main.SpaceError < 6f);
        await Until("inimiga aparece para todos", () => _main.Combat.Raiders == 1, 20f);
        if (lead)
        {
            await TakeCannon();
            await DestroyHostile(60f);
            Input.ActionRelease(Controls.Weld);
            player.Interact();
            await Press(Controls.Weapon);
            await Ticks(30);
            await Hold(Controls.Weld, 60);
        }
        else
        {
            await Until("tiros do canhão aparecem para todos", () => ship.Turret.Gunner > 1 && _main.Combat.Bolts > 0, 40f);
            await Until("explosão aparece para todos", () => ship.Hostiles.All(hostile => !hostile.Alive), 60f);
        }
        await Until("tiro de mão aparece para todos", () => _main.Range.Shown > 0, 25f);
        if (lead)
        {
            await Ticks(120);
            return;
        }
        await Until("saída do líder aparece", () => _main.Link.Avatars.Count == Crowd - 2, 20f);
        await Ticks(120);
    }

    private async Task VerifyGrip()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        var crate = _main.Crates[2];
        player.GlobalPosition = new Vector3(0.2f, 0.95f, crate.GlobalPosition.Z);
        player.LookAlong(new Vector3(1f, -0.55f, 0f));
        await Ticks(20);
        Check("mira em terceira pessoa encontra volume", player.Target is Crate);
        Input.ActionPress(Controls.Grab);
        await Ticks(3);
        var held = player.CarriedCrate;
        Check("clique direito pega volume", held >= 0);
        player.LookAlong(Vector3.Back);
        var start = player.GlobalPosition;
        await Hold(Controls.Forward, 70);
        Check("anda carregando", player.GlobalPosition.DistanceTo(start) > 2f && player.CarriedCrate == held);
        Check("volume acompanha", held >= 0 && _main.Crates[held].GlobalPosition.DistanceTo(player.HoldPoint) < 0.8f);
        Input.ActionRelease(Controls.Grab);
        await Ticks(5);
        Check("soltar o clique larga o volume", player.CarriedCrate < 0);
        ship.TurnAllGravity(GravityMode.Zero);
        player.GlobalPosition = new Vector3(-3.4f, 1.4f, -8f);
        player.Velocity = Vector3.Zero;
        player.LookAlong(Vector3.Forward);
        await Ticks(10);
        start = player.GlobalPosition;
        Input.ActionPress(Controls.Grab);
        await Hold(Controls.Forward, 60);
        Check("anda agarrado na parede", player.Grabbing && player.GlobalPosition.DistanceTo(start) is > 0.8f and < 2.5f);
        await Ticks(20);
        Check("agarrado fica parado", player.Velocity.Length() < 0.1f);
        Input.ActionRelease(Controls.Grab);
        ship.TurnAllGravity(GravityMode.Down);
        player.Respawn(new Vector3(0f, ShipLayout.UpperFloor + 0.95f, 2f));
        await Ticks(60);
        var toy = _main.Trinkets.Bodies.MinBy(body => body.GlobalPosition.DistanceTo(player.GlobalPosition))!;
        player.GlobalPosition = new Vector3(toy.GlobalPosition.X, ShipLayout.UpperFloor + 0.95f, toy.GlobalPosition.Z + 1f);
        player.LookAlong(toy.GlobalPosition - Eyes());
        await Ticks(10);
        Input.ActionPress(Controls.Grab);
        await Ticks(50);
        Check("clique direito pega objeto solto", player.Holding && toy.GlobalPosition.DistanceTo(player.HoldPoint) < 0.6f);
        Input.ActionRelease(Controls.Grab);
        await Ticks(5);
        Check("objeto solto cai ao largar", !player.Holding);
        Stow();
        player.Respawn(new Vector3(0f, 0.95f, -10f));
        await Ticks(60);
        player.SetThirdPerson(false);
    }

    private async Task Carry(Crate crate)
    {
        var player = _main.Player;
        var side = crate.GlobalPosition.X < 0f ? 1f : -1f;
        player.GlobalPosition = crate.GlobalPosition + new Vector3(1.2f * side, 0.7f, 0f);
        player.Velocity = Vector3.Zero;
        await Ticks(20);
        for (var i = 0; i < 60 && player.Target != crate; i++)
        {
            player.LookAlong(crate.GlobalPosition - Eyes());
            await Ticks(1);
        }
        player.Interact();
        player.LookAlong(new Vector3(-side, 0.25f, 0f));
        await Ticks(50);
    }

    private async Task WorkOn(Func<Vector3> place, Func<bool> done, float seconds)
    {
        Input.ActionPress(Controls.Weld);
        for (var i = 0; i < seconds * 60f && !done(); i++)
        {
            _main.Player.LookAlong(place() - Eyes());
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
    }

    private Vector3 Eyes() => _main.Player.GlobalPosition + _main.Player.GlobalBasis.Y * 0.65f;

    private async Task Until(string name, Func<bool> condition, float seconds)
    {
        for (var i = 0; i < seconds * 60f && !condition(); i++)
        {
            await Ticks(1);
        }
        Check(name, condition());
    }

    private async Task Portrait()
    {
        var player = _main.Player;
        var camera = new Camera3D { Fov = 55f };
        _main.AddChild(camera);
        var floor = ShipLayout.UpperFloor;
        player.GlobalPosition = new Vector3(0.6f, floor + 0.95f, 4.6f);
        player.LookAlong(Vector3.Forward);
        await Ticks(20);
        camera.Position = new Vector3(-1.5f, floor + 1.5f, 0.2f);
        camera.LookAt(new Vector3(0.6f, floor + 0.9f, 2.9f));
        camera.MakeCurrent();
        await Hold(Controls.Forward, 28);
        await Save("8-andando");
        player.GlobalPosition = new Vector3(0.6f, floor + 0.95f, 5.4f);
        Input.ActionPress(Controls.Sprint);
        await Hold(Controls.Forward, 28);
        await Save("9-correndo");
        Input.ActionRelease(Controls.Sprint);
        _main.Ship.Room(RoomId.Quarters).GravityMode = GravityMode.Zero;
        _main.Feel(RoomId.Quarters, new Vector3(1.2f, 0f, 0.6f));
        await Ticks(50);
        await Save("10-sem-gravidade");
        _main.Ship.Room(RoomId.Quarters).GravityMode = GravityMode.Down;
        player.Velocity = Vector3.Zero;
        camera.QueueFree();
        player.MakeCurrent();
    }

    private async Task Photograph()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -6f);
        player.LookAlong(new Vector3(0f, -0.1f, -1f));
        await Ticks(40);
        await Save("1-ponte");
        await Ticks(2);
        Stow();
        ship.Doors[ShipLayout.DockDoor].Open = false;
        await Ticks(20);
        await Portrait();
        player.GlobalPosition = new Vector3(-0.6f, 0.95f, -9.6f);
        player.Velocity = Vector3.Zero;
        player.LookAlong(new Vector3(0.45f, -0.2f, -1f));
        ship.Doors[ShipLayout.DockDoor].Open = true;
        _main.Crates[0].GlobalPosition = new Vector3(-1f, 0.31f, -20f);
        _main.Crates[1].GlobalPosition = new Vector3(0.6f, 0.31f, -22f);
        await Ticks(30);
        await Save("11-volumes");
        player.GlobalPosition = new Vector3(0.2f, 0.95f, -13f);
        player.LookAlong(new Vector3(1f, -0.5f, 0f));
        await Ticks(20);
        Input.ActionPress(Controls.Grab);
        await Ticks(30);
        await Save("12-carregando");
        Input.ActionRelease(Controls.Grab);
        Stow();
        ship.Doors[ShipLayout.DockDoor].Open = false;
        await Ticks(20);
        ship.Depart();
        ship.Teleport(2400f);
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -10.6f);
        player.SetThirdPerson(false);
        player.LookAlong(new Vector3(0f, -0.45f, -1f));
        await Ticks(30);
        player.Interact();
        player.LookAlong(new Vector3(0f, 0.05f, -1f));
        await Ticks(20);
        await Save("7-leme");
        player.Interact();
        player.SetThirdPerson(true);
        player.GlobalPosition = new Vector3(1.5f, 0.95f, 1f);
        player.LookAlong(new Vector3(-0.9f, -0.05f, 0.8f));
        await Ticks(20);
        await Save("2-reator");
        player.GlobalPosition = new Vector3(-1.5f, 0.95f, -8f);
        player.LookAlong(new Vector3(0.8f, -0.05f, -0.8f));
        var room = _main.Ship.Layout.Room(RoomId.Cargo);
        ship.OpenBreach(RoomId.Cargo, Face.Right, ShipLayout.PointOnFace(room, Face.Right, 0.45f, 0.5f), 0.5f);
        await Ticks(50);
        await Save("3-rombo");
        player.SetThirdPerson(false);
        player.LookAlong(new Vector3(1f, -0.05f, -0.6f));
        await Ticks(20);
        await Save("4-primeira-pessoa");
        ship.Room(RoomId.LifeSupport).GravityMode = GravityMode.Down;
        player.GlobalPosition = new Vector3(1.5f, 0.95f, -0.8f);
        player.LookAlong(new Vector3(-0.5f, -0.15f, -1f));
        ship.Ignite(RoomId.LifeSupport, new System.Numerics.Vector3(0f, 0f, -4f));
        ship.Ignite(RoomId.LifeSupport, new System.Numerics.Vector3(-1.2f, 0f, -4.6f));
        await Ticks(60);
        await Save("6-fogo");
        _main.SetSchematic(true);
        await Ticks(20);
        await Save("5-planta");
    }

    private async Task Save(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var folder = OS.GetEnvironment("SHOTS_DIR");
        GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        GD.Print($"SHOT {name}");
    }

    private async Task Press(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        await Ticks(2);
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
        await Ticks(2);
    }

    private async Task Hold(string action, int ticks)
    {
        Input.ActionPress(action);
        await Ticks(ticks);
        Input.ActionRelease(action);
    }

    private async Task Ticks(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Check(string name, bool passed)
    {
        GD.Print($"{(passed ? "OK   " : "FALHA")} {name}");
        if (!passed)
        {
            _failures++;
            var player = _main.Player;
            GD.Print($"      pos={player.GlobalPosition} up={player.GlobalBasis.Y} room={player.Room} floor={player.IsOnFloor()} target={player.Target}");
        }
    }
}
