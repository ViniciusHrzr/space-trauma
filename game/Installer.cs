using System.Diagnostics;
using Godot;
using SpaceTrauma.Sim;

namespace SpaceTrauma.Game;

public partial class Installer : CanvasLayer
{
    public const string Command = "--install";
    public const string Failed = "--update-failed";

    private string[] _arguments = [];

    public static string Folder => Path.Combine(OS.GetUserDataDir(), "atualizacao");

    public static bool Start(string executable, string target, string version) =>
        OS.CreateProcess(executable, ["--", Command, target, System.Environment.ProcessId.ToString(), version]) > 0;

    public void Build(string[] arguments) => _arguments = arguments;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var veil = new ColorRect { Color = Colors.Black };
        veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(veil);
        var label = new Label
        {
            Text = $"Instalando a versão {Updates.Current}...",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(label);
        if (_arguments.Length < 4 || !int.TryParse(_arguments[2], out var waiting))
        {
            GetTree().Quit(1);
            return;
        }
        var target = _arguments[1];
        var source = Path.GetDirectoryName(OS.GetExecutablePath())!;
        var backup = Path.Combine(Folder, "anterior");
        var previous = _arguments[3];
        var installed = Release.IsNewer(Updates.Current, previous) && await Task.Run(() => Install(waiting, source, target, backup));
        OS.CreateProcess(target, installed ? [] : ["--", Failed]);
        GetTree().Quit(installed ? 0 : 1);
    }

    private static bool Install(int waiting, string source, string target, string backup)
    {
        try
        {
            using var game = Process.GetProcessById(waiting);
            if (!game.WaitForExit(30000))
            {
                return false;
            }
        }
        catch (ArgumentException)
        {
        }
        try
        {
            Installation.Replace(source, Path.GetDirectoryName(target)!, backup);
            return true;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"A atualização falhou: {problem.Message}");
            return false;
        }
    }
}
