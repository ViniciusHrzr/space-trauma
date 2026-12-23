using System.Text.Json;
using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Updates : VBoxContainer
{
    private readonly HttpRequest _request = new() { Timeout = 8.0, BodySizeLimit = 1 << 20 };
    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private string _link = "";

    public static string Current => ProjectSettings.GetSetting("application/config/version").AsString();

    private static string Page => ProjectSettings.GetSetting("updates/page").AsString();

    public override void _Ready()
    {
        Visible = false;
        _label.AddThemeColorOverride("font_color", new Color("ffc070"));
        AddChild(_label);
        var button = new Button { Text = "Baixar a versão nova", CustomMinimumSize = new Vector2(0f, 42f) };
        button.Pressed += () => OS.ShellOpen(_link);
        AddChild(button);
        AddChild(new HSeparator());
        AddChild(_request);
        _request.RequestCompleted += Read;
        _request.Request(ProjectSettings.GetSetting("updates/latest").AsString(), ["Accept: application/vnd.github+json"]);
    }

    private void Read(long result, long code, string[] headers, byte[] body)
    {
        if (result != (long)HttpRequest.Result.Success || code != 200)
        {
            return;
        }
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var tag = root.GetProperty("tag_name").GetString();
            if (!Release.IsNewer(tag, Current))
            {
                return;
            }
            _link = root.GetProperty("assets").EnumerateArray()
                .Select(asset => asset.GetProperty("browser_download_url").GetString() ?? "")
                .FirstOrDefault(link => link.StartsWith($"{Page}/download/") && link.EndsWith("-windows.zip")) ?? Page;
            _label.Text = $"Saiu a versão {tag!.TrimStart('v', 'V')}. Você está na {Current}.";
            Visible = true;
        }
        catch (Exception problem) when (problem is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.Print($"Resposta de versão ilegível: {problem.Message}");
        }
    }
}
