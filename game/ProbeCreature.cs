using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Probe
{
    private async Task VerifyCreature()
    {
        var ship = _main.Ship;
        var player = _main.Player;
        await Ticks(30);
        ship.Doors[4].Open = true;
        _main.Link.Request(RequestKind.Creature, 0);
        Check("tecla de teste chama a criatura", ship.Creatures.Count == 1);
        ship.Restart(7);
        ship.Doors[4].Open = true;
        await Ticks(2);

        var creature = ship.SummonCreature(RoomId.Engine)!;
        await Ticks(30);
        var node = _main.Nest.Nodes[creature.Id];
        Check("criatura fica escondida do lado de fora", !node.Visible);
        await Until("criatura entra pelo casco", () => creature.Inside && node.Visible && creature.Room == RoomId.Engine, 15f);
        await Until("criatura pisa no chão", () => node.IsOnFloor(), 3f);
        await Until("criatura cruza a nave e sobe a escada", () => creature.Room == RoomId.Bridge, 30f);
        await Until("criatura chega ao jogador", () => creature.Room == RoomId.Quarters, 15f);
        await Until("criatura salta e morde", () => creature.Bites > 0 && player.Crew.Health < 0.9f, 15f);
        Check("mordida empurra o jogador", player.Velocity.Length() > 1.5f);

        Input.ActionPress(Controls.Weld);
        for (var i = 0; i < 60 * 40 && creature.Health > 0.38f; i++)
        {
            Heal();
            player.LookAlong(node.GlobalPosition - Eyes());
            await Ticks(1);
        }
        Input.ActionRelease(Controls.Weld);
        Check("maçarico fere a criatura e ela foge", creature.Mood == CreatureMood.Fleeing);

        ship.Room(RoomId.Quarters).GravityMode = GravityMode.Down;
        await Until("criatura volta a caçar", () => creature.Mood == CreatureMood.Stalking, 15f);

        await Restage(RoomId.Reactor, new Vector3(0f, 0.95f, -3f), RoomId.LifeSupport);
        creature = ship.Creatures[0];
        node = _main.Nest.Nodes[creature.Id];
        ship.Doors[2].Open = false;
        ship.Doors[3].Open = false;
        await Until("porta fechada segura a criatura, que bate nela", () => creature.Mood == CreatureMood.Pounding, 15f);
        await Until("criatura ataca as máquinas da sala", () => creature.Mood == CreatureMood.Gnawing, 15f);
        await Until("máquina perde integridade", () => ship.Systems.Any(system => system.Def.Room == RoomId.Reactor && system.Integrity < 0.95f), 10f);
        Check("criatura continua presa no reator", creature.Room == RoomId.Reactor && creature.Bites == 0);

        await Restage(RoomId.Cargo, new Vector3(0f, 0.95f, -10f), RoomId.Cargo);
        creature = ship.Creatures[0];
        node = _main.Nest.Nodes[creature.Id];
        await Until("criatura entra na carga", () => creature.Inside, 15f);
        foreach (var breach in ship.Breaches.ToArray())
        {
            ship.Weld(breach, 60f);
        }
        await Until("criatura se afasta do rombo", () => Mathf.Abs(node.GlobalPosition.X) < 2.6f, 5f);
        var crate = _main.Crates[0];
        crate.GlobalPosition = node.GlobalPosition + new Vector3(0.95f, 0.1f, 0f) * Mathf.Sign(-node.GlobalPosition.X);
        crate.LinearVelocity = (node.GlobalPosition - crate.GlobalPosition).Normalized() * 8f;
        await Ticks(3);
        Check("volume arremessado atordoa a criatura", creature.Mood == CreatureMood.Stunned && creature.Health < 1f);

        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Zero;
        await Ticks(100);
        var crawled = 0;
        for (var i = 0; i < 300; i++)
        {
            Heal();
            crawled += creature.Grounded ? 1 : 0;
            await Ticks(1);
        }
        Check("garras prendem a criatura sem gravidade", crawled > 60);
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Left;
        var bites = creature.Bites;
        for (var i = 0; i < 60 * 12 && creature.Bites == bites; i++)
        {
            Heal();
            await Ticks(1);
        }
        Check("criatura caça com a gravidade virada", creature.Bites > bites);
        ship.Room(RoomId.Cargo).GravityMode = GravityMode.Down;
        await Ticks(90);
        ship.Burn(creature, 10f);
        await Ticks(60);
        Check("criatura morta fica caída", creature.Mood == CreatureMood.Dead && node.Visible && node.GlobalPosition.Y < 0.7f);

        await Restage(RoomId.Cargo, new Vector3(0f, 0.95f, -10f), RoomId.Cargo);
        creature = ship.Creatures[0];
        await Until("outra criatura entra na carga", () => creature.Inside, 15f);
        ship.Batter(creature, 5f);
        await Until("criatura atordoada perto do rombo é sugada", () => ship.Creatures.Count == 0 && _main.Nest.Nodes.Count == 0, 5f);
    }

    private async Task VerifyEntries(ShipLayout layout)
    {
        var ship = _main.Ship;
        if (layout == ShipLayout.Manta)
        {
            _main.OpenSandbox();
        }
        for (var seed = 0; seed < 4; seed++)
        {
            for (var i = 0; i < ship.Layout.ShipRoomCount; i++)
            {
                var entry = layout.Rooms[i].Id;
                ship.Restart(100 + seed * 10 + i);
                foreach (var door in ship.Doors)
                {
                    door.Open = door.Def.Id != ShipLayout.DockDoor;
                }
                var away = layout == ShipLayout.Manta
                    ? seed % 2 == 0 ? new Vector3(-6f, 0.95f, 1f) : new Vector3(6f, 0.95f, 5f)
                    : seed % 2 == 0 ? new Vector3(1.5f, ShipLayout.UpperFloor + 0.95f, 3f) : new Vector3(-1.5f, 0.95f, 10f);
                _main.Player.Respawn(away);
                await Ticks(3);
                var creature = ship.SummonCreature(entry)!;
                await Until($"entrada {seed} por {layout.Room(entry).Name} chega ao jogador", () =>
                {
                    Heal();
                    return creature.Bites > 0;
                }, 45f);
                if (creature.Bites == 0)
                {
                    GD.Print($"      criatura em {creature.Position}, {creature.Room}, {creature.Mood}, objetivo {creature.Goal}");
                }
            }
        }
    }

    private async Task Restage(RoomId entry, Vector3 place, RoomId room)
    {
        var ship = _main.Ship;
        ship.Restart(9);
        foreach (var door in ship.Doors)
        {
            door.Open = !door.Def.IsHatch;
        }
        _main.Player.Respawn(place);
        await Ticks(5);
        Check($"palco pronto em {_main.Ship.Layout.Room(room).Name}", _main.Player.Room == room && _main.Nest.Nodes.Count == 0);
        ship.SummonCreature(entry);
        await Ticks(2);
    }

    private void Heal()
    {
        var member = _main.Player.Crew;
        if (member.Down)
        {
            _main.Ship.Revive(member, 60f);
        }
    }

    private async Task PhotographCreature()
    {
        GetViewport().Disable3D = true;
        var ship = _main.Ship;
        var player = _main.Player;
        player.SetThirdPerson(false);
        player.Respawn(new Vector3(0.6f, 0.95f, -11f));
        ship.OpenBreach(RoomId.Cargo, Face.Left, new System.Numerics.Vector3(-4f, 0.9f, -13f), 0.4f);
        var creature = ship.SummonCreature(RoomId.Cargo)!;
        await Ticks(2);
        var node = _main.Nest.Nodes[creature.Id];
        foreach (var (name, ready, wait) in new (string, Func<bool>, int)[]
        {
            ("criatura-1-entrando", () => creature.Mood == CreatureMood.Emerging && creature.Timer < 0.5f, 0),
            ("criatura-2-andando", () => creature.Mood == CreatureMood.Stalking, 12),
            ("criatura-3-bote", () => creature.Mood == CreatureMood.Crouching, 24),
            ("criatura-4-salto", () => creature.Mood == CreatureMood.Leaping, 7)
        })
        {
            for (var i = 0; i < 1500 && !ready(); i++)
            {
                Heal();
                player.LookAlong(node.GlobalPosition - Eyes());
                await Ticks(1);
            }
            for (var i = 0; i < wait; i++)
            {
                player.LookAlong(node.GlobalPosition - Eyes());
                await Ticks(1);
            }
            player.LookAlong(node.GlobalPosition - Eyes());
            await Expose(name);
        }
        for (var i = 0; i < 400 && creature.Mood != CreatureMood.Stalking; i++)
        {
            await Ticks(1);
        }
        var lens = new Camera3D { Fov = 50f };
        _main.AddChild(lens);
        lens.MakeCurrent();
        var lamp = new OmniLight3D { OmniRange = 7f, LightEnergy = 1.5f, LightColor = new Color("cfe0ff") };
        _main.AddChild(lamp);
        player.Respawn(new Vector3(0f, 0.95f, -7f));
        for (var i = 0; i < 3; i++)
        {
            await Ticks(9);
            var side = node.GlobalBasis * new[] { new Vector3(2f, 0.5f, -0.4f), new Vector3(1.2f, 0.7f, -1.7f), new Vector3(-0.9f, 1.4f, 1.8f) }[i];
            lens.GlobalPosition = node.GlobalPosition + side;
            lamp.GlobalPosition = lens.GlobalPosition + Vector3.Up * 0.5f;
            lens.LookAt(node.GlobalPosition);
            await Expose($"criatura-{5 + i}-perto");
        }
        ship.Burn(creature, 10f);
        await Ticks(110);
        lens.GlobalPosition = node.GlobalPosition + new Vector3(1.4f, 1.3f, 1.4f);
        lamp.GlobalPosition = lens.GlobalPosition;
        lens.LookAt(node.GlobalPosition);
        await Expose("criatura-8-morta");
    }

    private async Task Expose(string name)
    {
        GetViewport().Disable3D = false;
        await Ticks(2);
        await Save(name);
        GetViewport().Disable3D = true;
    }
}
