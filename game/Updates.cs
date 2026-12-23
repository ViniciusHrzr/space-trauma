using System.IO.Compression;
using System.Text.Json;
using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Updates : VBoxContainer
{
    private static bool _refused;

    private readonly HttpRequest _request = new() { Timeout = 15.0, BodySizeLimit = 1 << 20, UseThreads = true };
    private readonly HttpRequest _download = new() { Timeout = 0.0, UseThreads = true };
    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly ProgressBar _bar = new() { Visible = false, CustomMinimumSize = new Vector2(0f, 24f) };
    private readonly Button _button = new() { Text = "Baixar a versão nova", CustomMinimumSize = new Vector2(0f, 42f) };
    private FileStream? _turn;
    private string _link = "";
    private string _version = "";
    private string? _digest;

    public Func<bool> Idle { get; set; } = () => true;

    public static string Current => ProjectSettings.GetSetting("application/config/version").AsString();

    private static string Page => ProjectSettings.GetSetting("updates/page").AsString();
    private static string Suffix => OS.HasFeature("windows") ? "-windows.zip" : "-linux.zip";
    private static string Package => Path.Combine(Installer.Folder, "pacote.zip");
    private static string Attempt => Path.Combine(Installer.Folder, "tentativa");
    private static string Stage => Path.Combine(Installer.Folder, "nova");
    private static string Home => Path.GetDirectoryName(OS.GetExecutablePath())!;

    public override void _Ready()
    {
        Visible = false;
        _refused |= OS.GetCmdlineUserArgs().Contains(Installer.Failed);
        _label.AddThemeColorOverride("font_color", new Color("ffc070"));
        AddChild(_label);
        AddChild(_bar);
        _button.Pressed += () => OS.ShellOpen(_link);
        AddChild(_button);
        AddChild(new HSeparator());
        AddChild(_request);
        AddChild(_download);
        _request.RequestCompleted += Read;
        _download.RequestCompleted += (result, code, _, _) => Unpack(result == (long)HttpRequest.Result.Success && code == 200);
        _request.Request(ProjectSettings.GetSetting("updates/latest").AsString(), ["Accept: application/vnd.github+json"]);
    }

    public override void _ExitTree()
    {
        _download.CancelRequest();
        _turn?.Dispose();
        _turn = null;
    }

    public override void _Process(double delta)
    {
        if (_bar.Visible && _download.GetBodySize() > 0)
        {
            _bar.Value = 100.0 * _download.GetDownloadedBytes() / _download.GetBodySize();
        }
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
                Clean();
                return;
            }
            _version = tag!.TrimStart('v', 'V');
            _link = Page;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var link = asset.GetProperty("browser_download_url").GetString() ?? "";
                if (link.StartsWith($"{Page}/download/") && link.EndsWith(Suffix))
                {
                    _link = link;
                    _digest = asset.TryGetProperty("digest", out var digest) ? digest.GetString() : null;
                    break;
                }
            }
        }
        catch (Exception problem) when (problem is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.Print($"Resposta de versão ilegível: {problem.Message}");
            return;
        }
        Visible = true;
        Fetch();
    }

    private void Fetch()
    {
        if (_refused || Tried() || _digest is null || !OS.HasFeature("template") || !Installation.Writable(Home) || !Reserve())
        {
            Offer();
            return;
        }
        _button.Visible = false;
        _label.Text = $"Baixando a versão {_version}. O jogo abre de novo sozinho.";
        if (Installation.Matches(Package, _digest))
        {
            Unpack(true);
            return;
        }
        _bar.Visible = true;
        _download.DownloadFile = Package;
        if (_download.Request(_link) != Error.Ok)
        {
            Offer();
        }
    }

    private bool Tried()
    {
        try
        {
            return File.Exists(Attempt) && File.ReadAllText(Attempt) == _version;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private bool Mark()
    {
        try
        {
            File.WriteAllText(Attempt, _version);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static void Clean()
    {
        try
        {
            Installation.Remove(Installer.Folder);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.Print($"Sobras da atualização ficaram para depois: {problem.Message}");
        }
    }

    private bool Reserve()
    {
        try
        {
            Directory.CreateDirectory(Installer.Folder);
            _turn = new FileStream(Path.Combine(Installer.Folder, "vez"), FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private async void Unpack(bool arrived)
    {
        _bar.Visible = false;
        _label.Text = $"Conferindo a versão {_version}...";
        var digest = _digest;
        var name = Path.GetFileName(OS.GetExecutablePath());
        var fresh = arrived ? await Task.Run(() => Extract(digest, name)) : null;
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }
        if (fresh is null)
        {
            Offer();
            return;
        }
        while (!Idle())
        {
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree())
            {
                return;
            }
        }
        if (!Mark() || !Installer.Start(fresh, OS.GetExecutablePath(), Current))
        {
            Offer();
            return;
        }
        GetTree().Quit();
    }

    private static string? Extract(string? digest, string name)
    {
        try
        {
            if (!Installation.Matches(Package, digest))
            {
                File.Delete(Package);
                return null;
            }
            Installation.Remove(Stage);
            ZipFile.ExtractToDirectory(Package, Stage);
            return Directory.GetFiles(Stage, name, SearchOption.AllDirectories).FirstOrDefault();
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            GD.Print($"Não consegui abrir a atualização: {problem.Message}");
            return null;
        }
    }

    private void Offer()
    {
        _turn?.Dispose();
        _turn = null;
        _bar.Visible = false;
        _button.Visible = true;
        _label.Text = $"Saiu a versão {_version}. Você está na {Current}.";
    }
}
