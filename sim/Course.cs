using System.Numerics;

namespace SpaceTrauma.Sim;

public readonly record struct Rock(Vector3 Position, float Radius);

public readonly record struct Gate(Vector3 Position, Vector3 Direction);

public sealed class Course
{
    private readonly float[] _phases;
    private readonly float[] _after;
    private readonly Rock[] _rocks;

    public Course(int seed)
    {
        Seed = seed;
        var random = new Random(seed);
        _phases = Enumerable.Range(0, 4).Select(_ => random.NextSingle() * MathF.Tau).ToArray();
        Gates = Enumerable.Range(1, (int)(Tuning.RouteLength / Tuning.GateSpacing) - 1).Select(index =>
        {
            var along = index * Tuning.GateSpacing;
            return new Gate(PointAt(along), Vector3.Normalize(PointAt(along + 5f) - PointAt(along - 5f)));
        }).ToArray();
        _after = new float[Gates.Count + 1];
        var next = Destination;
        for (var i = Gates.Count - 1; i >= 0; i--)
        {
            _after[i] = _after[i + 1] + Vector3.Distance(Gates[i].Position, next);
            next = Gates[i].Position;
        }
        _rocks = Scatter(random).OrderByDescending(rock => rock.Position.Z).ToArray();
        var side = random.Next(2) == 0 ? -1f : 1f;
        Planet = new Rock(new Vector3(side * 4200f, -1300f, -Tuning.RouteLength * 0.55f), 2400f);
        Clouds = Enumerable.Range(0, Tuning.CloudCount).Select(index =>
        {
            var along = float.Lerp(1800f, Tuning.RouteLength - 1500f, (index + random.NextSingle() * 0.8f) / Tuning.CloudCount);
            return new Rock(PointAt(along) + Direction(random) * 60f, Tuning.CloudRadius * (0.8f + 0.5f * random.NextSingle()));
        }).ToArray();
    }

    public static Vector3 Destination => new(0f, 0f, -Tuning.RouteLength);

    public int Seed { get; }
    public IReadOnlyList<Gate> Gates { get; }
    public IReadOnlyList<Rock> Rocks => _rocks;
    public IReadOnlyList<Rock> Clouds { get; }
    public Rock Planet { get; }

    internal ReadOnlySpan<Rock> Near(Vector3 place, float range)
    {
        var reach = range + Tuning.LargestRock;
        var first = Rank(place.Z + reach);
        return _rocks.AsSpan(first, Rank(place.Z - reach) - first);
    }

    private int Rank(float z)
    {
        var low = 0;
        var high = _rocks.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_rocks[middle].Position.Z > z)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }
        return low;
    }

    public float After(int gate) => _after[Math.Clamp(gate, 0, Gates.Count)];

    public int GateAfter(float along) => Math.Clamp((int)(along / Tuning.GateSpacing), 0, Gates.Count);

    public Vector3 PointAt(float along)
    {
        var ease = Math.Clamp(MathF.Min(along, Tuning.RouteLength - along) / 900f, 0f, 1f);
        ease = ease * ease * (3f - 2f * ease);
        var x = MathF.Sin(along * 0.0042f + _phases[0]) + 0.6f * MathF.Sin(along * 0.0027f + _phases[1]);
        var y = MathF.Sin(along * 0.0037f + _phases[2]) + 0.6f * MathF.Sin(along * 0.0023f + _phases[3]);
        return new Vector3(x * ease * Tuning.RouteSwing, y * ease * Tuning.RouteSwing * 0.8f + 30f * (1f - ease), -along);
    }

    public float TurbulenceAt(Vector3 place)
    {
        var strongest = 0f;
        foreach (var cloud in Clouds)
        {
            var depth = Math.Clamp((cloud.Radius - Vector3.Distance(place, cloud.Position)) / (cloud.Radius * 0.5f), 0f, 1f);
            strongest = MathF.Max(strongest, depth * depth * (3f - 2f * depth));
        }
        return strongest;
    }

    public static Quaternion Facing(Vector3 direction)
    {
        var forward = Vector3.Normalize(direction);
        var yaw = MathF.Atan2(-forward.X, -forward.Z);
        return Quaternion.CreateFromYawPitchRoll(yaw, MathF.Asin(Math.Clamp(forward.Y, -1f, 1f)), 0f);
    }

    private Rock[] Scatter(Random random)
    {
        var path = Enumerable.Range(0, (int)(Tuning.RouteLength / 20f) + 1).Select(index => PointAt(index * 20f)).ToArray();
        var rocks = new List<Rock>();
        for (var i = 0; i < Tuning.NearRocks + Tuning.FarRocks; i++)
        {
            var near = i < Tuning.NearRocks;
            var share = random.NextSingle();
            var radius = near ? 1.5f + 11f * share * share * share : 18f + (Tuning.LargestRock - 18f) * share * share;
            var angle = random.NextSingle() * MathF.Tau;
            var spread = random.NextSingle();
            var gap = near ? 16f + 260f * spread * spread : 200f + 900f * spread;
            var along = 260f + random.NextSingle() * (Tuning.RouteLength - 520f);
            var place = PointAt(along) + new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0f) * (gap + radius);
            if (Clearance(path, place) > radius + 15f)
            {
                rocks.Add(new Rock(place, radius));
            }
        }
        return [.. rocks];
    }

    private static float Clearance(Vector3[] path, Vector3 place)
    {
        var center = (int)(-place.Z / 20f);
        var least = float.MaxValue;
        for (var i = Math.Max(0, center - 12); i <= Math.Min(path.Length - 1, center + 12); i++)
        {
            least = MathF.Min(least, Vector3.DistanceSquared(path[i], place));
        }
        return MathF.Sqrt(least);
    }

    private static Vector3 Direction(Random random)
    {
        var value = new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f);
        return value.LengthSquared() > 0.0001f ? Vector3.Normalize(value) : Vector3.UnitY;
    }
}
