using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe
{
    private async Task VerifyCombat()
    {
        var ship = _main.Ship;
        var player = _main.Player;
        await Ticks(30);
        _main.Link.Request(RequestKind.Hostile, 0);
        Check("inimiga não vem na doca", ship.Hostiles.Count == 0);
        ship.Depart();
        ship.Teleport(3000f);
        _main.Link.Request(RequestKind.Hostile, 0);
        var hostile = ship.Hostiles.Single();
        await Until("inimiga alcança a nave", () => System.Numerics.Vector3.Distance(hostile.Position, ship.Voyage.Position) < 120f, 25f);
        Check("inimiga aparece no espaço", _main.Combat.Raiders == 1);
        await Until("tiro da inimiga aparece", () => _main.Combat.Bolts > 0, 10f);
        await Until("tiro da inimiga balança a nave", () => _main.Shakes > 0, 40f);
        await TakeCannon();
        Check("jogador assume o canhão", player.Gunning && ship.Turret.Gunner == 1);
        Check("câmera vai para a torre", GetViewport().GetCamera3D().GlobalPosition.Y > 8f);
        Check("inimiga é marcada na mira", _main.HostilesMarked == 1);
        var before = player.GlobalPosition;
        await Hold(Controls.Forward, 20);
        Check("artilheiro não anda", player.GlobalPosition.DistanceTo(before) < 0.1f);
        await DestroyHostile(45f);
        Check("canhão destrói a inimiga", !hostile.Alive);
        await Until("destroços somem", () => _main.Combat.Raiders == 0, 5f);
        ship.TripPower();
        var fired = ship.Turret.Fired;
        await Hold(Controls.Weld, 40);
        Check("canhão para sem energia", ship.Turret.Fired == fired);
        ship.ResetPower();
        player.Interact();
        await Ticks(3);
        Check("jogador sai do canhão", !player.Gunning && ship.Turret.Gunner == 0);

        ship.MendEverything();
        ship.SetDoor(4, true);
        await Press(Controls.Weapon);
        await Ticks(10);
        Check("jogador saca a arma", player.Armed);
        player.LookAlong(Vector3.Forward);
        var shown = _main.Range.Shown;
        await Hold(Controls.Weld, 60);
        Check("arma atira na cadência certa", _main.Range.Shown - shown is 3 or 4);
        await Ticks(5);
        for (var i = 0; i < 60 * 4 && player.Rivets > 0; i++)
        {
            Input.ActionPress(Controls.Weld);
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
        Check("rebites acabam", player.Rivets == 0);
        await Until("arma recarrega sozinha", () => player.Rivets == Tuning.RivetClip, 3f);

        var crate = _main.Crates[0];
        ship.RecoverCargo(crate.Id);
        player.GlobalPosition = new Vector3(1.6f, ShipLayout.UpperFloor + 0.95f, -5.5f);
        player.Velocity = Vector3.Zero;
        crate.GlobalPosition = new Vector3(1.6f, ShipLayout.UpperFloor + 0.35f, -8f);
        await Ticks(60);
        player.LookAlong(crate.GlobalPosition - Eyes());
        var rest = crate.GlobalPosition;
        await Hold(Controls.Weld, 3);
        await Ticks(20);
        Check("rebite empurra o volume", crate.GlobalPosition.DistanceTo(rest) > 0.03f);

        ship.TurnAllGravity(GravityMode.Zero);
        await Ticks(30);
        player.Velocity = Vector3.Zero;
        player.LookAlong(Vector3.Forward);
        await Hold(Controls.Weld, 3);
        Check("coice empurra quem flutua", player.Velocity.Z > 0.2f);
        ship.TurnAllGravity(GravityMode.Down);

        var creature = ship.SummonCreature(RoomId.Bridge)!;
        await Until("criatura entra", () => creature.Inside, 15f);
        for (var i = 0; i < 60 * 30 && creature.Alive; i++)
        {
            Heal();
            player.LookAlong(_main.Nest.Nodes[creature.Id].GlobalPosition - Eyes());
            Input.ActionPress(Controls.Weld);
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
        Check("arma mata a criatura", !creature.Alive);
        await Press(Controls.Weapon);
        await Ticks(2);
        Check("jogador guarda a arma", !player.Armed);
    }

    private async Task PhotographCombat()
    {
        var ship = _main.Ship;
        var player = _main.Player;
        RenderingServer.RenderLoopEnabled = false;
        ship.Depart();
        ship.Teleport(2310f);
        player.GlobalPosition = new Vector3(0.9f, ShipLayout.UpperFloor + 0.95f, 2.1f);
        await Ticks(30);
        var part = OS.GetEnvironment("COMBAT_PART");
        if (part == "arma")
        {
            player.LookAlong(_main.Ship.Layout.GunSeat.ToGodot() + Vector3.Up * 1.3f - Eyes());
            await Ticks(20);
            await Snap("posto");
            await Press(Controls.Weapon);
            player.LookAlong(new Vector3(-0.4f, 0f, -1f));
            await Ticks(40);
            await Snap("arma");
            Input.ActionPress(Controls.Weld);
            await Ticks(2);
            Input.ActionRelease(Controls.Weld);
            await Snap("arma-tiro");
            player.SetThirdPerson(true);
            await Ticks(40);
            await Snap("arma-fora");
            return;
        }
        var hostile = Lure(80f);
        await TakeCannon();
        AimAhead(hostile);
        await Ticks(2);
        await Snap("canhao-mira");
        Input.ActionPress(Controls.Weld);
        for (var i = 0; i < 24; i++)
        {
            AimAhead(hostile);
            await Ticks(1);
        }
        await Snap("canhao-tiro");
        Input.ActionRelease(Controls.Weld);
        ship.DestroyHostiles();
        await Ticks(12);
        await Snap("canhao-explosao");
        player.Interact();
        hostile = Lure(60f);
        await Ticks(4);
        var camera = new Camera3D { Fov = 60f, Far = 40000f };
        _main.AddChild(camera);
        camera.MakeCurrent();
        var place = ship.Voyage.Local(hostile.Position).ToGodot() + _main.Ship.Layout.Pivot.ToGodot();
        camera.GlobalPosition = place + (_main.Ship.Layout.Turret.ToGodot() - place).Normalized() * 11f + Vector3.Up * 2f + Vector3.Right * 5f;
        camera.LookAt(place);
        await Snap("inimiga");
        camera.GlobalPosition = new Vector3(14f, 14f, -12f);
        camera.LookAt(_main.Ship.Layout.Turret.ToGodot());
        await Ticks(1);
        await Snap("torre");
    }

    private Hostile Lure(float distance)
    {
        var ship = _main.Ship;
        var hostile = ship.LaunchHostile()!;
        for (var i = 0; i < 1500 && System.Numerics.Vector3.Distance(hostile.Position, ship.Voyage.Position) > distance; i++)
        {
            ship.Step(1f / 60f);
        }
        return hostile;
    }

    private async Task TakeCannon()
    {
        var player = _main.Player;
        player.GlobalPosition = _main.Ship.Layout.GunSeat.ToGodot() + new Vector3(0f, 0.95f, -1.5f);
        player.Velocity = Vector3.Zero;
        await Ticks(20);
        for (var i = 0; i < 20; i++)
        {
            player.LookAlong(_main.Ship.Layout.GunSeat.ToGodot() + Vector3.Up * 1.4f - Eyes());
            await Ticks(1);
        }
        player.Interact();
        await Ticks(5);
    }

    private void AimAhead(Hostile hostile)
    {
        var voyage = _main.Ship.Voyage;
        var muzzle = _main.Ship.Layout.Turret - _main.Ship.Layout.Pivot;
        var offset = voyage.Local(hostile.Position) - muzzle;
        var drift = System.Numerics.Vector3.Transform(hostile.Velocity - voyage.Velocity, System.Numerics.Quaternion.Conjugate(voyage.Attitude));
        _main.Player.AimAt((offset + drift * Ship.Intercept(offset, drift, Tuning.CannonShotSpeed)).ToGodot());
    }

    private async Task DestroyHostile(float seconds)
    {
        Input.ActionPress(Controls.Weld);
        for (var i = 0; i < 60 * seconds && _main.Ship.Hostiles.FirstOrDefault(hostile => hostile.Alive) is { } target; i++)
        {
            AimAhead(target);
            Heal();
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
    }
}
