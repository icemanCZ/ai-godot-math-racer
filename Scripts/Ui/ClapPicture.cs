using System;
using Godot;

namespace MathRacer.Ui;

/// <summary>
/// The answer of a word to clap, drawn so that a child who does not read knows it: its number and below it as many
/// pairs of clapping hands.
/// </summary>
public partial class ClapPicture : Control
{
    private static readonly Color Ink = new("3c5960");
    private static readonly Color Skin = new("f6cfa6");

    /// <summary>How many claps are drawn.</summary>
    public int Count { get; init; }

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        var size = new Vector2(150, 130);
        float scale = Math.Min(Size.X / size.X, Size.Y / size.Y);
        DrawSetTransform((Size - size * scale) / 2, 0, Vector2.One * scale);
        DrawString(ThemeDB.FallbackFont, new(0, 52), Count.ToString(), HorizontalAlignment.Center, size.X, 46, Ink);
        // Four claps fit in a row only when they are smaller.
        float clap = Count > 3 ? 34 : 46;
        float left = (size.X - clap * Count) / 2 + clap / 2;
        for (int i = 0; i < Count; i++)
            DrawClap(this, new(left + i * clap, 96), clap, Ink);
    }

    /// <summary>
    /// A pair of hands meeting in a clap, with three short strokes of its sound above them, about
    /// <paramref name="size"/> tall, centred on <paramref name="centre"/>; the strokes have the colour
    /// <paramref name="sound"/>.
    /// </summary>
    internal static void DrawClap(CanvasItem canvas, Vector2 centre, float size, Color sound)
    {
        float outline = Math.Max(1.5f, size * .04f);
        foreach (float side in new[] { -1f, 1f })
        {
            // A palm leans towards the other, so the tips of the fingers meet above the wrists, which stay apart.
            var middle = centre + new Vector2(side * size * .13f, size * .12f);
            float lean = -side * .3f;
            Vector2 At(float x, float y) => middle + new Vector2(x * size, y * size).Rotated(lean);
            // The thumb sticks out of the outer side of the palm, below the fingers.
            var thumb = Oval(At(side * .13f, .06f), size * .05f, size * .12f, lean - side * .7f);
            canvas.DrawColoredPolygon(thumb, Skin);
            canvas.DrawPolyline([.. thumb, thumb[0]], Ink, outline, true);
            var palm = Oval(middle, size * .12f, size * .33f, lean);
            canvas.DrawColoredPolygon(palm, Skin);
            canvas.DrawPolyline([.. palm, palm[0]], Ink, outline, true);
            // Three lines part the fingers.
            foreach (float x in new[] { -.04f, 0f, .04f })
                canvas.DrawLine(At(x, -.3f + Math.Abs(x)), At(x, -.13f), Ink, outline * .8f, true);
        }
        foreach (float angle in new[] { -.8f, 0f, .8f })
        {
            var direction = Vector2.Up.Rotated(angle);
            var start = centre + new Vector2(0, -size * .27f) + direction * size * .17f;
            canvas.DrawLine(start, start + direction * size * .14f, sound, Math.Max(2, size * .06f), true);
        }
    }

    private static Vector2[] Oval(Vector2 middle, float rx, float ry, float lean)
    {
        var points = new Vector2[24];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = i * Mathf.Tau / points.Length;
            points[i] = middle + new Vector2(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry).Rotated(lean);
        }
        return points;
    }
}
