using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Range : Node3D
{
    private const float TraceSeconds = 0.09f;

    private readonly StandardMaterial3D _trail = Shapes.Glow("ffd890", 6f);
    private readonly List<(MeshInstance3D Line, float Left)> _traces = [];
    private readonly List<(CpuParticles3D Sparks, float Left)> _sparks = [];
    private Main _main = null!;

    public int Shown { get; private set; }
    public event Action<Vector3>? Fired;

    public void Build(Main main) => _main = main;

    public (Vector3 Point, bool Struck) Resolve(Vector3 from, Vector3 direction, CollisionObject3D shooter)
    {
        var far = from + direction * Tuning.RivetRange;
        var query = PhysicsRayQueryParameters3D.Create(from, far, Shapes.Hard | Shapes.LooseLayer | Shapes.DebrisLayer);
        query.Exclude = [shooter.GetRid()];
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count == 0)
        {
            return (far, false);
        }
        var point = hit["position"].AsVector3();
        switch (hit["collider"].AsGodotObject())
        {
            case CreatureNode node:
                _main.Ship.Shoot(node.Creature);
                node.Jolt(-direction * 1.6f);
                break;
            case RigidBody3D { Freeze: false } body:
                body.ApplyImpulse(direction * Mathf.Min(24f, body.Mass * 1.6f), point - body.GlobalPosition);
                break;
        }
        return (point, true);
    }

    public void Show(int peer, Vector3 to, bool struck)
    {
        Shown++;
        Vector3 from;
        if (peer == _main.Player.Peer)
        {
            _main.Player.Kick();
            from = _main.Player.Muzzle;
        }
        else if (_main.Link.Avatars.TryGetValue(peer, out var avatar))
        {
            avatar.Figure.Kick();
            from = avatar.Figure.Muzzle;
        }
        else
        {
            return;
        }
        Fired?.Invoke(from);
        var path = to - from;
        if (path.Length() > 0.3f)
        {
            var line = Shapes.Box(new Vector3(0.012f, path.Length(), 0.012f), from + path * 0.5f, _trail);
            line.Basis = Shapes.Facing(path.Normalized());
            line.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            AddChild(line);
            _traces.Add((line, TraceSeconds));
        }
        if (struck)
        {
            var sparks = Shapes.Burst(12, 0.35f, 4f, 0.018f, _trail, Vector3.Zero);
            sparks.Position = to - path.Normalized() * 0.03f;
            sparks.Direction = -path.Normalized();
            AddChild(sparks);
            sparks.Emitting = true;
            _sparks.Add((sparks, 0.6f));
        }
    }

    public override void _Process(double delta)
    {
        Fade(_traces, (float)delta);
        Fade(_sparks, (float)delta);
    }

    private static void Fade<T>(List<(T Node, float Left)> list, float delta) where T : Node
    {
        for (var i = list.Count - 1; i >= 0; i--)
        {
            var (node, left) = list[i];
            if (left <= delta)
            {
                node.QueueFree();
                list.RemoveAt(i);
                continue;
            }
            list[i] = (node, left - delta);
        }
    }
}
