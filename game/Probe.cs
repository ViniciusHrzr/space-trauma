using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe : Node
{
    private Main _main = null!;
    private bool _shots;
    private int _failures;

    public void Build(Main main, bool shots)
    {
        _main = main;
        _shots = shots;
    }

    public override async void _Ready()
    {
        try
        {
            if (_shots)
            {
                await Photograph();
            }
            else
            {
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

        var hatch = _main.View.Doors.First(door => door.Door.Def.Id == 4);
        hatch.Toggle();
        player.GlobalPosition = new Vector3(-2.9f, 0.95f, -9f);
        player.LookAlong(Vector3.Right);
        await Hold(Controls.Forward, 110);
        await Ticks(20);
        Check("escada leva ao andar de cima", player.Room == RoomId.Bridge && player.GlobalPosition.Y > ShipLayout.UpperFloor + 0.8f);
        player.GlobalPosition = new Vector3(-2.9f, ShipLayout.UpperFloor + 0.95f, -9f);
        player.LookAlong(new Vector3(0.3f, -1f, 0f));
        await Hold(Controls.Forward, 110);
        Check("escada leva ao andar de baixo", player.Room == RoomId.Cargo && player.GlobalPosition.Y < 1.2f);
        hatch.Toggle();

        var door = _main.View.Doors.First(node => node.Door.Def.Id == 1);
        door.Toggle();
        player.GlobalPosition = new Vector3(0f, 0.95f, -7.2f);
        player.Velocity = Vector3.Zero;
        player.LookAlong(Vector3.Back);
        await Hold(Controls.Forward, 60);
        Check("porta fechada barra o jogador", player.Room == RoomId.Cargo);
        Check("mira encontra a porta", player.Target is DoorNode);
        player.Interact();
        await Hold(Controls.Forward, 60);
        Check("porta aberta deixa passar", player.Room == RoomId.LifeSupport);
        door.Toggle();

        await Ticks(5);
        var room = ShipLayout.Room(RoomId.Cargo);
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

        ship.LaunchMeteor(RoomId.Engine);
        await Ticks(600);
        Check("meteorito abre rombo", ship.Breaches.Any(open => open.Room == RoomId.Engine));

        ship.Damage(ship.Find(SystemKind.Reactor), 1f);
        await Ticks(5);
        Check("sem reator não há gravidade", player.Floating || player.MagneticBoots);
        _main.SetSchematic(true);
        await Ticks(5);
        Check("planta da nave assume a câmera", GetViewport().GetCamera3D() is SchematicCamera);
    }

    private async Task Photograph()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -6f);
        player.LookAlong(new Vector3(0f, -0.1f, -1f));
        await Ticks(40);
        await Save("1-ponte");
        player.GlobalPosition = new Vector3(1.5f, 0.95f, 1f);
        player.LookAlong(new Vector3(-0.9f, -0.05f, 0.8f));
        await Ticks(20);
        await Save("2-reator");
        player.GlobalPosition = new Vector3(-1.5f, 0.95f, -8f);
        player.LookAlong(new Vector3(0.8f, -0.05f, -0.8f));
        var room = ShipLayout.Room(RoomId.Cargo);
        ship.OpenBreach(RoomId.Cargo, Face.Right, ShipLayout.PointOnFace(room, Face.Right, 0.45f, 0.5f), 0.5f);
        await Ticks(50);
        await Save("3-rombo");
        player.SetThirdPerson(false);
        player.LookAlong(new Vector3(1f, -0.05f, -0.6f));
        await Ticks(20);
        await Save("4-primeira-pessoa");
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
