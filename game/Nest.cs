using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public static class Turns
{
    public static Quaternion ToGodot(this System.Numerics.Quaternion value) => new Quaternion(value.X, value.Y, value.Z, value.W).Normalized();

    public static System.Numerics.Quaternion ToSim(this Quaternion value) => new(value.X, value.Y, value.Z, value.W);
}

public partial class Nest : Node3D
{
    private readonly Dictionary<int, CreatureNode> _nodes = [];
    private readonly ColorRect _wound = new();
    private Main _main = null!;
    private float _pain;

    public IReadOnlyDictionary<int, CreatureNode> Nodes => _nodes;

    public void Build(Main main)
    {
        _main = main;
        var layer = new CanvasLayer { Layer = 0 };
        AddChild(layer);
        _wound.Color = new Color(0.5f, 0f, 0f, 0f);
        _wound.MouseFilter = Control.MouseFilterEnum.Ignore;
        _wound.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_wound);
    }

    public void React(SimEvent happened)
    {
        if (happened is MeteorImpact impact)
        {
            foreach (var node in _nodes.Values)
            {
                node.Jolt(impact.Jolt.ToGodot());
                if (node.Creature.Room == impact.Room)
                {
                    _main.Ship.Stun(node.Creature, 1f);
                }
            }
        }
        else if (happened is CreatureBit bite)
        {
            _main.Link.Strike(bite.CrewId, bite.Push.ToGodot());
        }
    }

    public void Flash() => _pain = 1f;

    public override void _Process(double delta)
    {
        _pain = Mathf.Max(0f, _pain - (float)delta * 1.8f);
        _wound.Color = new Color(0.5f, 0f, 0f, _pain * 0.45f);
        var plan = GetViewport().GetCamera3D() as SchematicCamera;
        foreach (var node in _nodes.Values)
        {
            node.Veiled = plan is not null && _main.Ship.Layout.Room(node.Creature.Room).Deck > plan.Deck;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_main.Running)
        {
            return;
        }
        Sync();
        foreach (var node in _nodes.Values)
        {
            if (_main.Link.Hosting)
            {
                node.Drive((float)delta, _main.Crates);
            }
            else
            {
                node.Mirror((float)delta);
            }
        }
    }

    public void Sync()
    {
        var creatures = _main.Ship.Creatures;
        foreach (var creature in creatures)
        {
            if (_nodes.ContainsKey(creature.Id))
            {
                continue;
            }
            var node = new CreatureNode();
            node.Build(_main.Ship, creature, _main.View);
            AddChild(node);
            _nodes[creature.Id] = node;
        }
        foreach (var (id, node) in _nodes.Where(pair => !creatures.Contains(pair.Value.Creature)).ToArray())
        {
            _nodes.Remove(id);
            node.QueueFree();
        }
    }
}
