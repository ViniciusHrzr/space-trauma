using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe
{
    private static readonly int[] FlightFrames = [0, 60, 120, 180, 213, 225, 240, 255, 270, 285, 300, 315, 330, 360, 420, 465];

    private async Task PhotographFlight()
    {
        var player = _main.Player;
        var ship = _main.Ship;
        var voyage = ship.Voyage;
        RenderingServer.RenderLoopEnabled = false;
        ship.Depart();
        ship.Teleport(2310f);
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -10.6f);
        await Ticks(20);
        for (var i = 0; i < 20; i++)
        {
            player.LookAlong(new Vector3(0f, ShipLayout.UpperFloor + 0.5f, -12.4f) - Eyes());
            await Ticks(1);
        }
        player.Interact();
        await Ticks(5);
        player.SetPhysicsProcess(false);
        ship.Steer(1, 0.2f, System.Numerics.Vector3.Zero);
        ship.Teleport(2310f);
        await Ticks(1);
        while (voyage.Gate < voyage.Course.Gates.Count && System.Numerics.Vector3.Distance(voyage.Position, voyage.Goal) > 90f)
        {
            Fly(voyage, 0.2f, 0f);
            await Ticks(1);
        }
        var scenes = OS.GetEnvironment("FLIGHT_PART") == "cenas";
        for (var tick = 0; !scenes && tick <= FlightFrames[^1]; tick++)
        {
            Fly(voyage, 1f, tick is >= 209 and < 304 ? 1f : 0f);
            if (tick % 6 == 0)
            {
                var spin = voyage.Spin * (180f / Mathf.Pi);
                GD.Print($"FLIGHT {tick / 60f:0.00} v={voyage.Speed:0.0} pitch={spin.X:0.0} yaw={spin.Y:0.0} roll={spin.Z:0.0}");
            }
            if (FlightFrames.Contains(tick))
            {
                await Snap($"voo-{tick / 60f:0.00}");
            }
            await Ticks(1);
        }
        if (!scenes)
        {
            return;
        }
        await Press(Controls.View);
        for (var i = 0; i < 240; i++)
        {
            Fly(voyage, 1f, 0f);
            await Ticks(1);
        }
        await Snap("fora-reto");
        for (var i = 0; i < 24; i++)
        {
            Fly(voyage, 1f, -0.8f);
            await Ticks(1);
        }
        await Snap("fora-curva");
        player.SetPhysicsProcess(true);
        player.Interact();
        foreach (var (name, place, look) in new[]
                 {
                     ("dentro-ponte", new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -5.5f), new Vector3(0f, 0.05f, -1f)),
                     ("dentro-ponte-lado", new Vector3(1.6f, ShipLayout.UpperFloor + 0.95f, -9.6f), new Vector3(-1f, 0f, -0.45f)),
                     ("dentro-alojamento", new Vector3(1.5f, ShipLayout.UpperFloor + 0.95f, 2f), new Vector3(-1f, 0.05f, 0.25f)),
                     ("dentro-carga", new Vector3(-1f, 0.95f, -12f), new Vector3(1f, 0.05f, -0.4f))
                 })
        {
            player.SetThirdPerson(false);
            player.GlobalPosition = place;
            player.Velocity = Vector3.Zero;
            player.LookAlong(look);
            await Ticks(40);
            await Snap(name);
        }
        ship.Teleport(-voyage.Course.Clouds[0].Position.Z);
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, -9.5f);
        player.LookAlong(new Vector3(0f, 0.05f, -1f));
        await Ticks(30);
        await Snap("turbulencia");
        ship.Teleport(Tuning.RouteLength - 180f);
        await Ticks(120);
        await Snap("chegada");
    }

    private async Task Snap(string name)
    {
        RenderingServer.RenderLoopEnabled = true;
        await Save(name);
        RenderingServer.RenderLoopEnabled = false;
    }

    private void Fly(Voyage voyage, float throttle, float roll)
    {
        var local = System.Numerics.Vector3.Normalize(voyage.Local(voyage.Goal));
        var stick = new System.Numerics.Vector3(Mathf.Atan2(local.Y, -local.Z), Mathf.Atan2(-local.X, -local.Z), 0f) * 2.2f / Tuning.TurnRate;
        _main.Ship.Steer(1, throttle, stick with { Z = roll });
    }
}
