using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class DreadProbe : Node
{
    private Main _main = null!;
    private int _failures;

    public void Build(Main main) => _main = main;

    public override async void _Ready()
    {
        try
        {
            await DreadSounds.Prepare();
            await Ambience.Prepare();
            _main.Begin();
            if (OS.GetCmdlineUserArgs().Contains("--dread-demo"))
            {
                await Show();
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
        var dread = _main.Dread;
        await Seconds(1f);
        player.LookAlong(Vector3.Forward);
        Check("som ambiente toca sem parar", _main.Ambience.Loops == 9 && AudioSpace.ShipVolume > -3f);
        GD.Print($"falhas de áudio contínuo: {_main.SoundSkips}");

        Stir(DreadKind.Footsteps);
        await Seconds(1.6f);
        Check("passos seguem o jogador", dread.Stalking && dread.StepsPlayed >= 2);
        player.LookAlong(Vector3.Back);
        await Seconds(0.3f);
        Check("passos param quando o jogador olha", !dread.Stalking);
        player.LookAlong(Vector3.Forward);

        Stir(DreadKind.Whisper);
        await Seconds(0.2f);
        Check("sussurro toca no canal do corpo", Voices().Any(voice => voice.Bus == AudioSpace.BodyBus));

        Stir(DreadKind.Silence);
        await Seconds(1f);
        Check("silêncio cala a nave", AudioSpace.ShipVolume < -50f);
        Stir(DreadKind.Knock);
        await Seconds(0.2f);
        Check("batida quebra o silêncio", AudioSpace.ShipVolume > -5f && Voices().Any(voice => voice.Bus == AudioSpace.ShipBus));

        Stir(DreadKind.Blackout);
        await Seconds(3f);
        Check("apagão escurece todas as salas", _main.Ship.Rooms.Where(room => room.Def.Id != RoomId.Dock).All(room => dread.LightFactor(room.Def.Id) < 0.1f));
        await Seconds(8f);
        Check("luz volta sozinha", _main.Ship.Rooms.Where(room => room.Def.Id != RoomId.Dock).All(room => dread.LightFactor(room.Def.Id) > 0.9f));

        Stir(DreadKind.Blackout);
        await Seconds(3f);
        var quarters = _main.Ship.Layout.Room(RoomId.Quarters);
        foreach (var door in _main.Ship.Doors)
        {
            _main.Ship.SetDoor(door.Def.Id, false);
        }
        for (var i = 0; i < 4; i++)
        {
            _main.Ship.OpenBreach(RoomId.Quarters, Face.Left, ShipLayout.PointOnFace(quarters, Face.Left, 0.2f + i * 0.2f, 0.4f), 0.6f);
        }
        await Seconds(0.3f);
        Check("emergência cancela o apagão", dread.LightFactor(RoomId.Engine) > 0.9f);
        var open = AudioSpace.Cutoff;
        for (var i = 0; i < 60 && _main.Ship.Room(RoomId.Quarters).Pressure > 8_000f; i++)
        {
            await Seconds(1f);
        }
        await Seconds(2f);
        Check("vácuo abafa o som", AudioSpace.Cutoff < 1500f && AudioSpace.Cutoff < open * 0.2f);
    }

    private async Task Show()
    {
        var player = _main.Player;
        player.GlobalPosition = new Vector3(0f, ShipLayout.UpperFloor + 0.95f, 0.5f);
        player.LookAlong(Vector3.Forward);
        if (OS.GetCmdlineUserArgs().Contains("--ambience"))
        {
            await Tour();
            return;
        }
        await Seconds(2.5f);
        Stir(DreadKind.Flicker);
        await Seconds(4f);
        Stir(DreadKind.Knock);
        await Seconds(4.5f);
        Stir(DreadKind.Footsteps);
        await Seconds(6.5f);
        await Turn(Mathf.Pi, 0.7f);
        await Seconds(1f);
        Stir(DreadKind.Whisper);
        await Seconds(4f);
        Stir(DreadKind.Scrape);
        await Seconds(4f);
        Stir(DreadKind.Blackout);
        await Seconds(3.2f);
        Stir(DreadKind.Silence);
        await Seconds(3.5f);
        Stir(DreadKind.Knock);
        await Seconds(5f);
    }

    private async Task Tour()
    {
        foreach (var id in Enum.GetValues<RoomId>())
        {
            var def = _main.Ship.Layout.Room(id);
            _main.Player.GlobalPosition = def.Center.ToGodot() with { Y = def.Min.Y + 0.95f };
            await Seconds(5f);
        }
    }

    private async Task Turn(float angle, float seconds)
    {
        var steps = (int)(seconds * 60f);
        for (var i = 0; i < steps; i++)
        {
            _main.Player.RotateObjectLocal(Vector3.Up, angle / steps);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Stir(DreadKind kind) =>
        _main.Link.Stir(_main.Ship.Dread.Make(_main.Ship, kind,
            kind is DreadKind.Whisper or DreadKind.Footsteps ? _main.Player.Peer : DreadCue.Everyone, _main.Player.Room));

    private IEnumerable<AudioStreamPlayer3D> Voices() => _main.Dread.GetChildren().OfType<AudioStreamPlayer3D>().Where(voice => voice.Playing);

    private async Task Seconds(float seconds)
    {
        for (var i = 0; i < seconds * 60f; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Check(string name, bool passed)
    {
        GD.Print($"{(passed ? "OK  " : "FALHA")} {name}");
        if (!passed)
        {
            _failures++;
        }
    }
}
