using Godot;

namespace SpaceTrauma.Game;

public partial class Menu : CanvasLayer
{
    private readonly LineEdit _name = new() { PlaceholderText = "Seu nome", MaxLength = 20 };
    private readonly LineEdit _address = new() { PlaceholderText = "Endereço do anfitrião", Text = "127.0.0.1" };
    private readonly Label _message = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly List<Button> _buttons = [];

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
        column.AddChild(_name);
        column.AddChild(Action("Jogar sem companhia", () => Alone?.Invoke()));
        column.AddChild(Action("Hospedar", () => Hosted?.Invoke(_name.Text)));
        column.AddChild(new HSeparator());
        column.AddChild(_address);
        column.AddChild(Action("Entrar", () => Joined?.Invoke(_name.Text, _address.Text.Trim())));
        column.AddChild(_message);
    }

    public void Show(string message, bool waiting = false)
    {
        Visible = true;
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
