using Godot;

namespace SpaceTrauma.Game;

public static class Overlay
{
    public static Vector2 Heading(Vector3 local)
    {
        var direction = new Vector2(local.X, -local.Y);
        return direction.LengthSquared() < 0.0001f ? Vector2.Down : direction.Normalized();
    }

    public static Vector2 Rim(Rect2 area, Vector2 heading) => area.GetCenter() + heading * Mathf.Min(
        area.Size.X * 0.5f / Mathf.Max(0.001f, Mathf.Abs(heading.X)),
        area.Size.Y * 0.5f / Mathf.Max(0.001f, Mathf.Abs(heading.Y)));

    public static void Arrow(this CanvasItem canvas, Vector2 point, Vector2 heading, float tip, float root, float half, Color color) =>
        canvas.DrawColoredPolygon([point + heading * tip, point + heading * root + heading.Orthogonal() * half, point + heading * root - heading.Orthogonal() * half], color);

    public static Vector2[] Diamond(Vector2 point, float size) =>
        [point + Vector2.Up * size, point + Vector2.Right * size, point + Vector2.Down * size, point + Vector2.Left * size, point + Vector2.Up * size];

    public static void Write(this CanvasItem canvas, Vector2 place, string text, int size, Color color)
    {
        canvas.DrawStringOutline(ThemeDB.FallbackFont, place, text, HorizontalAlignment.Left, -1f, size, 5, Colors.Black);
        canvas.DrawString(ThemeDB.FallbackFont, place, text, HorizontalAlignment.Left, -1f, size, color);
    }

    public static void Plate(this CanvasItem canvas, Rect2 area, Color back, Color edge)
    {
        canvas.DrawRect(area, back);
        canvas.DrawRect(area, edge, false, 3f);
        canvas.DrawRect(area.Grow(-5f), new Color("22302a"), false, 1f);
        foreach (var corner in new[] { new Vector2(9f, 9f), new Vector2(area.Size.X - 9f, 9f), new Vector2(9f, area.Size.Y - 9f), area.Size - Vector2.One * 9f })
        {
            canvas.DrawCircle(area.Position + corner, 2.6f, new Color("7d95a3"));
        }
    }
}
