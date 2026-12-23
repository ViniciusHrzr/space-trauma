using Godot;

namespace SpaceTrauma.Game;

public sealed class Feeler : IDisposable
{
    private readonly PhysicsRayQueryParameters3D _query = new() { CollisionMask = Shapes.Hard };

    public (Vector3 Point, Vector3 Normal)? Touch(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to)
    {
        _query.From = from;
        _query.To = to;
        using var hit = space.IntersectRay(_query);
        return hit.Count > 0 ? (hit["position"].AsVector3(), hit["normal"].AsVector3()) : null;
    }

    public void Dispose() => _query.Dispose();
}
