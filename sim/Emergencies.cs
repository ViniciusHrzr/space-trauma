namespace SpaceTrauma.Sim;

public sealed record EmergencyKind(string Name, float Weight, Action Trigger);

public sealed class EmergencyDirector(Random random, float minimumInterval, float maximumInterval, float chainChance)
{
    private readonly List<EmergencyKind> _kinds = [];

    public float Countdown { get; private set; } = Between(random, minimumInterval, maximumInterval);
    public bool Enabled { get; set; } = true;

    public void Register(EmergencyKind kind) => _kinds.Add(kind);

    public void Restart() => Countdown = Between(random, minimumInterval, maximumInterval);

    public void Step(float delta)
    {
        if (!Enabled || _kinds.Count == 0)
        {
            return;
        }
        Countdown -= delta;
        if (Countdown > 0f)
        {
            return;
        }
        Draw().Trigger();
        Countdown = random.NextSingle() < chainChance
            ? Between(random, 4f, 10f)
            : Between(random, minimumInterval, maximumInterval);
    }

    private EmergencyKind Draw()
    {
        var pick = random.NextSingle() * _kinds.Sum(kind => kind.Weight);
        foreach (var kind in _kinds)
        {
            pick -= kind.Weight;
            if (pick <= 0f)
            {
                return kind;
            }
        }
        return _kinds[^1];
    }

    private static float Between(Random random, float minimum, float maximum) =>
        float.Lerp(minimum, maximum, random.NextSingle());
}
