using System.Security.Cryptography;
using SpaceTrauma.Game;
using Xunit;

namespace SpaceTrauma.Tests;

public sealed class InstallationTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("installation").FullName;

    private string At(params string[] parts) => Path.Combine([_root, .. parts]);

    private void Write(string text, params string[] parts)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(At(parts))!);
        File.WriteAllText(At(parts), text);
    }

    [Fact]
    public void ReplaceSwapsFilesAndKeepsTheRest()
    {
        Write("novo", "source", "jogo.exe");
        Write("nova", "source", "data", "jogo.dll");
        Write("velho", "target", "jogo.exe");
        Write("meu", "target", "anotacoes.txt");
        Installation.Replace(At("source"), At("target"), At("backup"));
        Assert.Equal("novo", File.ReadAllText(At("target", "jogo.exe")));
        Assert.Equal("nova", File.ReadAllText(At("target", "data", "jogo.dll")));
        Assert.Equal("meu", File.ReadAllText(At("target", "anotacoes.txt")));
        Assert.False(Directory.Exists(At("backup")));
    }

    [Fact]
    public void FailureRestoresTheOldVersion()
    {
        Write("novo", "source", "a.exe");
        Write("novo", "source", "b.pck");
        Write("novo", "source", "c.dll");
        Write("velho", "target", "a.exe");
        Directory.CreateDirectory(At("target", "b.pck"));
        Write("velho", "target", "c.dll");
        Assert.ThrowsAny<Exception>(() => Installation.Replace(At("source"), At("target"), At("backup")));
        Assert.Equal("velho", File.ReadAllText(At("target", "a.exe")));
        Assert.Equal("velho", File.ReadAllText(At("target", "c.dll")));
    }

    [Fact]
    public void OnlyTheExactFileMatchesItsDigest()
    {
        Write("pacote", "jogo.zip");
        var digest = $"sha256:{Convert.ToHexString(SHA256.HashData("pacote"u8)).ToLowerInvariant()}";
        Assert.True(Installation.Matches(At("jogo.zip"), digest));
        Write("pacote trocado", "jogo.zip");
        Assert.False(Installation.Matches(At("jogo.zip"), digest));
        Assert.False(Installation.Matches(At("jogo.zip"), null));
        Assert.False(Installation.Matches(At("falta.zip"), digest));
    }

    public void Dispose() => Directory.Delete(_root, true);
}
