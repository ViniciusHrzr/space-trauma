using SpaceTrauma.Game;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Tests;

public class DreadTests
{
    private const float Delta = 1f / 20f;

    private static Ship Quiet(int seed = 5, int crew = 1)
    {
        var ship = new Ship(seed);
        ship.Emergencies.Enabled = false;
        for (var id = 1; id <= crew; id++)
        {
            ship.AddCrew(id).Room = RoomId.Quarters;
        }
        return ship;
    }

    private static List<(float At, DreadCue Cue)> Listen(Ship ship, float seconds)
    {
        var cues = new List<(float, DreadCue)>();
        for (var time = 0f; time < seconds; time += Delta)
        {
            cues.AddRange(ship.Step(Delta).OfType<DreadStirred>().Select(stirred => (time, stirred.Cue)));
        }
        return cues;
    }

    [Fact]
    public void EveryKindHappensAcrossGames()
    {
        var kinds = Enumerable.Range(1, 6).SelectMany(seed => Listen(Quiet(seed), 600f)).Select(heard => heard.Cue.Kind).ToHashSet();
        Assert.Equal(Enum.GetValues<DreadKind>().ToHashSet(), kinds);
    }

    [Fact]
    public void ShipStartsQuietAndNeverSpams()
    {
        var cues = Listen(Quiet(), 600f);
        Assert.True(cues[0].At > 20f);
        Assert.InRange(cues.Count, 10, 40);
    }

    [Fact]
    public void SameSeedGivesSameCues() =>
        Assert.Equal(Listen(Quiet(9), 400f), Listen(Quiet(9), 400f));

    [Fact]
    public void DreadWaitsWhileTheShipIsHurt()
    {
        var ship = Quiet();
        var room = ShipLayout.Freighter.Room(RoomId.Cargo);
        ship.Doors.ToList().ForEach(door => door.Open = false);
        ship.OpenBreach(RoomId.Cargo, Face.Right, ShipLayout.PointOnFace(room, Face.Right, 0.5f, 0.5f), 0.3f);
        Assert.Empty(Listen(ship, 200f));
    }

    [Fact]
    public void PersonalCuesReachEachCrewMemberAlone()
    {
        var personal = Listen(Quiet(crew: 4), 600f).Where(heard => heard.Cue.Personal).ToArray();
        Assert.Equal([1, 2, 3, 4], personal.Select(heard => heard.Cue.CrewId).Distinct().Order());
        Assert.All(personal, heard => Assert.True(heard.Cue.Kind is DreadKind.Whisper or DreadKind.Footsteps));
    }

    [Fact]
    public void NobodyWalksWithoutGravity()
    {
        var ship = Quiet();
        ship.TripPower();
        Assert.DoesNotContain(Listen(ship, 900f), heard => heard.Cue.Kind == DreadKind.Footsteps);
    }

    [Fact]
    public void SilenceIsRare()
    {
        var times = Listen(Quiet(3), 1800f).Where(heard => heard.Cue.Kind == DreadKind.Silence).Select(heard => heard.At).ToArray();
        Assert.All(times, time => Assert.True(time > 230f));
        Assert.All(times.Zip(times.Skip(1)), pair => Assert.True(pair.Second - pair.First > 230f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void AmbientLoopsAreSmoothAndHeardOnSmallSpeakers(int index)
    {
        var loop = AmbientSynth.Loop((AmbientLoop)index);
        if (Environment.GetEnvironmentVariable("SOUNDS_DIR") is { Length: > 0 } folder)
        {
            File.WriteAllBytes(Path.Combine(folder, $"ambiente-{(AmbientLoop)index}.raw"), Synth.Encode(loop));
        }
        var largest = loop.Zip(loop.Skip(1)).Max(pair => MathF.Abs(pair.First - pair.Second));
        Assert.True(MathF.Abs(loop[0] - loop[^1]) <= largest * 1.5f);
        var filtered = 0f;
        var low = 0f;
        var heard = 0d;
        foreach (var sample in loop)
        {
            filtered += (sample - filtered) * 0.02f;
            low = sample - filtered;
            heard += low * low;
        }
        Assert.True(Math.Sqrt(heard / loop.Length) > 0.02d);
    }

    [Fact]
    public void TheDockIsSafe()
    {
        var ship = Quiet();
        ship.Crew[0].Room = RoomId.Dock;
        Assert.Empty(Listen(ship, 300f));
        Assert.All(Enum.GetValues<DreadKind>(), kind => Assert.NotEqual(RoomId.Dock, ship.Dread.Make(ship, kind, 1).Room));
    }

    [Fact]
    public void BeingAloneIsWorse()
    {
        var ship = Quiet(crew: 2);
        var together = DreadDirector.Tension(ship, ship.Crew[0]);
        ship.Crew[1].Room = RoomId.Engine;
        Assert.True(DreadDirector.Tension(ship, ship.Crew[0]) > together);
    }

    public static TheoryData<string, float[]> Sounds()
    {
        var data = new TheoryData<string, float[]>
        {
            { "passo", Synth.Step(37) },
            { "batida", Synth.Knock(37) },
            { "rele", Synth.Relay(37) },
            { "arrasto", Synth.Scrape(37) },
            { "gemido", Synth.Groan(37) },
            { "respiro", Synth.Breath(37) },
            { "coracao", Synth.Heart() }
        };
        for (var i = 0; i < Synth.Phrases.Length; i++)
        {
            data.Add($"sussurro-{i}", Synth.Whisper(Synth.Phrases[i], 100 + i));
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Sounds))]
    public void SoundsAreCleanAndAudible(string name, float[] samples)
    {
        if (Environment.GetEnvironmentVariable("SOUNDS_DIR") is { Length: > 0 } folder)
        {
            File.WriteAllBytes(Path.Combine(folder, $"{name}.raw"), Synth.Encode(samples));
        }
        Assert.All(samples, sample => Assert.True(float.IsFinite(sample) && MathF.Abs(sample) <= 1f));
        Assert.True(samples.Max(MathF.Abs) > 0.4f);
        Assert.True(MathF.Abs(samples[^1]) < 0.01f);
    }
}
