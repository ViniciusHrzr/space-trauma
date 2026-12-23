using Godot;

namespace SpaceTrauma.Game;

public partial class Menu : CanvasLayer
{
    private readonly LineEdit _name = new() { PlaceholderText = "Seu nome", MaxLength = 20 };
    private readonly LineEdit _address = new() { PlaceholderText = "Endereço do anfitrião", Text = "127.0.0.1" };
    private readonly Label _message = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly CheckButton _sandbox = new() { Text = "Modo de testes (sandbox)", Alignment = HorizontalAlignment.Center };
    private readonly List<Button> _buttons = [];
    private bool _waiting;

    public bool Sandbox => _sandbox.ButtonPressed;

    public event Action? Alone;
    public event Action<string>? Hosted;
    public event Action<string, string>? Joined;

    public override void _Ready()
    {
        Layer = 10;
        var veil = new ColorRect { Color = new Color(0f, 0f, 0f, 0.72f) };
        veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(veil);
        var center = new CenterContainer();
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(center);
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(380f, 0f) };
        column.AddThemeConstantOverride("separation", 12);
        center.AddChild(column);
        var title = new Label { Text = "SPACE TRAUMA", HorizontalAlignment = HorizontalAlignment.Center };
        title.AddThemeFontSizeOverride("font_size", 44);
        title.AddThemeColorOverride("font_color", new Color("ff8a6b"));
        column.AddChild(title);
        column.AddChild(new Updates { Idle = () => Visible && !_waiting });
        column.AddChild(_name);
        column.AddChild(_sandbox);
        column.AddChild(Action("Jogar sem companhia", () => Alone?.Invoke()));
        column.AddChild(Action("Hospedar", () => Hosted?.Invoke(_name.Text)));
        column.AddChild(new HSeparator());
        column.AddChild(_address);
        column.AddChild(Action("Entrar", () => Joined?.Invoke(_name.Text, _address.Text.Trim())));
        column.AddChild(_message);
        var addresses = Addresses();
        column.AddChild(new Label
        {
            Text = addresses.Length == 0 ? "Nenhuma rede encontrada" : $"Seu IP, para quem for entrar:\n{string.Join("\n", addresses)}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = new Color("9fc8b0")
        });
        column.AddChild(new Label
        {
            Text = $"Versão {Updates.Current}",
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = new Color(1f, 1f, 1f, 0.5f)
        });
    }

    private static string[] Addresses() => IP.GetLocalAddresses()
        .Where(address => address.Contains('.') && !address.StartsWith("127.") && !address.StartsWith("169.254."))
        .Select(address => address.StartsWith("26.") ? $"{address}  (Radmin)" : address)
        .OrderByDescending(address => address.EndsWith(')'))
        .ToArray();

    public void Show(string message, bool waiting = false)
    {
        Visible = true;
        _waiting = waiting;
        _message.Text = message;
        foreach (var button in _buttons)
        {
            button.Disabled = waiting;
        }
    }

    private Button Action(string text, Action pressed)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(0f, 42f) };
        button.Pressed += pressed;
        _buttons.Add(button);
        return button;
    }
}
