using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace SpaceTrauma.Tests;

public class RepositoryTests
{
    private static readonly string[] Folders = ["sim", "game", "tests", "shaders"];

    [Fact]
    public void CodeHasNoComments()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
        var separator = Path.DirectorySeparatorChar;
        var offenders = Folders
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
            .Where(file => Path.GetExtension(file) is ".cs" or ".gdshader")
            .Where(file => !file.Contains($"{separator}obj{separator}") && !file.Contains($"{separator}bin{separator}"))
            .Where(file => HasComment(File.ReadAllText(file)))
            .ToArray();
        Assert.Empty(offenders);
    }

    [Theory]
    [InlineData("var a = 1; \u002F/ nota", true)]
    [InlineData("\u002F* nota *\u002F", true)]
    [InlineData("var a = \"res:\u002F/scenes\";", false)]
    public void DetectorSeparatesCommentsFromText(string code, bool expected) =>
        Assert.Equal(expected, HasComment(code));

    private static bool HasComment(string code)
    {
        var withoutText = Regex.Replace(code, "\"(?:\\\\.|[^\"\\\\\\n])*\"|'(?:\\\\.|[^'\\\\\\n])+'", "\"\"");
        return Regex.IsMatch(withoutText, "/[/*]");
    }

    private static string Here([CallerFilePath] string path = "") => path;
}
