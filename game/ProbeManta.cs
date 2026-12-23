using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe
{
    private async Task PhotographManta()
    {
        RenderingServer.RenderLoopEnabled = false;
        _main.Begin();
        _main.OpenSandbox();
        _main.Sandbox!.Toggle();
        var ship = _main.Ship;
        foreach (var door in ship.Doors)
        {
            door.Open = true;
        }
        var lens = new Camera3D { Fov = 78f };
        _main.AddChild(lens);
        _main.Player.Respawn(new Vector3(17.8f, 0.95f, -5f));
        await Ticks(30);
        var layers = _main.GetChildren().OfType<CanvasLayer>().Where(layer => layer.Visible).ToArray();
        foreach (var layer in layers)
        {
            layer.Visible = false;
        }
        lens.MakeCurrent();
        foreach (var (name, place, target) in new[]
                 {
                     ("cockpit", new Vector3(0f, 1.8f, -4.5f), new Vector3(0f, 1.3f, -11f)),
                     ("corredor", new Vector3(0f, 1.9f, 3.4f), new Vector3(0f, 1.3f, -3f)),
                     ("med-bay", new Vector3(-4.3f, 2.1f, 2.6f), new Vector3(-9f, 0.8f, -1.6f)),
                     ("med-bay-fundo", new Vector3(-5f, 2f, -2f), new Vector3(-8.6f, 0.9f, 3f)),
                     ("estoque", new Vector3(4.4f, 2.1f, 1.6f), new Vector3(9.6f, 0.8f, -2.2f)),
                     ("escotilha", new Vector3(5f, 1.9f, -1.2f), new Vector3(11f, 1f, 0.6f)),
                     ("o2", new Vector3(-4.3f, 2.1f, 8.8f), new Vector3(-8.4f, 0.9f, 6.2f)),
                     ("motores", new Vector3(0f, 1.9f, 4.3f), new Vector3(0f, 1.1f, 11f)),
                     ("reator", new Vector3(4.5f, 2f, 9.4f), new Vector3(8f, 1.2f, 6.4f)),
                     ("doca", new Vector3(18.2f, 2.3f, -2.4f), new Vector3(12f, 0.9f, -1f)),
                     ("fora-atracada", new Vector3(-16f, 22f, -34f), new Vector3(6f, 1f, 0f))
                 })
        {
            lens.Position = place;
            lens.LookAt(target);
            await Ticks(4);
            await Snap($"arraia-{name}");
        }
        _main.Player.Respawn(new Vector3(0f, 0.95f, 1.2f));
        await Ticks(5);
        ship.Depart();
        ship.Teleport(2400f);
        lens.Fov = 50f;
        foreach (var (name, place, target) in new[]
                 {
                     ("fora-frente", new Vector3(17f, 13f, -30f), new Vector3(1f, 1f, 0f)),
                     ("fora-lado", new Vector3(34f, 7f, -6f), new Vector3(4f, 1.5f, 2f)),
                     ("fora-tras", new Vector3(-20f, 14f, 36f), new Vector3(0f, 1.5f, 3f)),
                     ("fora-cima", new Vector3(0f, 46f, 0.5f), new Vector3(0f, 0f, 0f))
                 })
        {
            lens.Position = place;
            lens.LookAt(target, name == "fora-cima" ? Vector3.Forward : Vector3.Up);
            await Ticks(20);
            await Snap($"arraia-{name}");
        }
        foreach (var layer in layers)
        {
            layer.Visible = true;
        }
        lens.QueueFree();
        var player = _main.Player;
        player.MakeCurrent();
        player.SetThirdPerson(false);
        player.Respawn(new Vector3(0f, 0.95f, -9.5f));
        player.LookAlong(new Vector3(0f, -0.35f, -1f));
        await Ticks(30);
        player.Interact();
        player.LookAlong(new Vector3(0f, 0f, -1f));
        await Ticks(30);
        await Snap("arraia-leme");
        await Press(Controls.View);
        await Ticks(40);
        await Snap("arraia-leme-fora");
        player.Interact();
        _main.SetSchematic(true);
        await Ticks(20);
        await Snap("arraia-planta");
    }
}
