using SpaceTrauma.Sim;
using Xunit;

namespace SpaceTrauma.Tests;

public class ReleaseTests
{
    [Theory]
    [InlineData("v0.2.1", "0.2.0", true)]
    [InlineData("v0.10.0", "0.9.3", true)]
    [InlineData("v0.2.0", "0.2.0", false)]
    [InlineData("v0.2", "0.2.0", false)]
    [InlineData("v0.1.1", "0.2.0", false)]
    [InlineData("rascunho", "0.2.0", false)]
    [InlineData(null, "0.2.0", false)]
    public void OnlyNewerReleasesAreAnnounced(string? tag, string current, bool expected) =>
        Assert.Equal(expected, Release.IsNewer(tag, current));
}
