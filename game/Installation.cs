using System.Security.Cryptography;

namespace SpaceTrauma.Game;

public static class Installation
{
    public static bool Matches(string file, string? digest)
    {
        const string prefix = "sha256:";
        if (digest is null || !digest.StartsWith(prefix) || !File.Exists(file))
        {
            return false;
        }
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream)).Equals(digest[prefix.Length..], StringComparison.OrdinalIgnoreCase);
    }

    public static bool Writable(string folder)
    {
        try
        {
            var probe = Path.Combine(folder, $".teste-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void Replace(string source, string target, string backup)
    {
        Remove(backup);
        var files = Directory.GetFiles(source, "*", SearchOption.AllDirectories).Select(file => Path.GetRelativePath(source, file)).ToArray();
        var kept = new List<string>();
        var placed = new List<string>();
        try
        {
            foreach (var file in files)
            {
                var place = Path.Combine(target, file);
                if (File.Exists(place))
                {
                    Copy(place, Path.Combine(backup, file));
                    kept.Add(file);
                }
            }
            foreach (var file in files)
            {
                placed.Add(file);
                Copy(Path.Combine(source, file), Path.Combine(target, file));
            }
        }
        catch
        {
            foreach (var file in placed)
            {
                if (kept.Contains(file))
                {
                    Copy(Path.Combine(backup, file), Path.Combine(target, file));
                }
                else
                {
                    File.Delete(Path.Combine(target, file));
                }
            }
            throw;
        }
        Remove(backup);
    }

    public static void Remove(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.Copy(from, to, true);
                return;
            }
            catch (Exception problem) when (attempt < 10 && (problem is IOException or UnauthorizedAccessException))
            {
                Thread.Sleep(200);
            }
        }
    }
}
