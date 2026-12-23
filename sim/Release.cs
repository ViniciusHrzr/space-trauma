namespace SpaceTrauma.Sim;

public static class Release
{
    public static bool IsNewer(string? candidate, string? current) =>
        Parse(candidate) is { } other && Parse(current) is { } mine && other > mine;

    private static Version? Parse(string? text) =>
        Version.TryParse(text?.Trim().TrimStart('v', 'V'), out var version)
            ? new Version(version.Major, version.Minor, Math.Max(version.Build, 0))
            : null;
}
