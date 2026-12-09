using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>The gate that waits in a garden, as the panel at the top draws it: whose path it closes and its number.</summary>
internal sealed record MazeSketch(bool First, int Target);

/// <summary>
/// The pictures of the garden maze for two (<c>docs/MAZE_PLAN.md</c>), for children who do not read: a picture for each
/// garden on the card (the same number twice, a sum, a sum and a difference, the free garden) with its stamp, the goat
/// gardener's head for the card, and the gate that waits: a gate of slats in the colour of its path with the number
/// and its dots over it, and a car of the other colour looking for the plate.
/// </summary>
public partial class MazePicture : Control
{
    private static readonly Color Ink = new("3c2a1e");
    private static readonly Color First = new(MazePlans.FirstColor);
    private static readonly Color Second = new(MazePlans.SecondColor);
    private static readonly Color Red = new(MazePlans.Red);
    private static readonly Color Hedge = new("3f8f3a");
    private static readonly Color Slat = new("f4efe2");

    /// <summary>The garden whose picture this is (<see cref="MazePlans.Gardens"/> is the free garden), or -1 for the card.</summary>
    internal int Garden { get; init; } = -1;

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    private MazeSketch? sketch;

    /// <summary>A gate to draw instead of a garden's picture.</summary>
    internal MazeSketch? Sketch
    {
        get => sketch;
        set
        {
            sketch = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    public override void _Draw()
    {
        if (sketch is { } gate)
        {
            DrawWaiting(gate);
            return;
        }
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        DrawCircle(c, s * .48f, new Color("fbf6ea"));
        switch (Garden)
        {
            case (int)MazeGardenKind.Same:
                DrawGate(c + new Vector2(0, s * .12f), s * .5f, First);
                Write(c + new Vector2(0, -s * .22f), "3 = 3", s * .2f, Ink);
                break;
            case (int)MazeGardenKind.Plus:
                DrawGate(c + new Vector2(0, s * .12f), s * .5f, Second);
                Write(c + new Vector2(0, -s * .22f), "1 + 2", s * .2f, Ink);
                break;
            case (int)MazeGardenKind.PlusMinus:
                DrawGate(c + new Vector2(0, s * .12f), s * .5f, First);
                Write(c + new Vector2(0, -s * .22f), "4 − 1", s * .2f, Ink);
                break;
            case (int)MazeGardenKind.Free:
                DrawGate(c + new Vector2(-s * .17f, s * .1f), s * .32f, First);
                DrawGate(c + new Vector2(s * .17f, s * .1f), s * .32f, Second);
                Write(c + new Vector2(0, -s * .22f), "?", s * .28f, Ink);
                break;
            default:
                // The card: the goat gardener's head with his horns and his long ears.
                var head = c + new Vector2(0, s * .05f);
                DrawLine(
                    head + new Vector2(-s * .1f, -s * .14f),
                    head + new Vector2(-s * .2f, -s * .34f),
                    Ink,
                    s * .05f
                );
                DrawLine(head + new Vector2(s * .1f, -s * .14f), head + new Vector2(s * .2f, -s * .34f), Ink, s * .05f);
                DrawCircle(head + new Vector2(-s * .26f, -s * .02f), s * .09f, new Color("ebe5d8"));
                DrawCircle(head + new Vector2(s * .26f, -s * .02f), s * .09f, new Color("ebe5d8"));
                DrawCircle(head, s * .2f, new Color("ebe5d8"));
                DrawCircle(head + new Vector2(-s * .07f, -s * .04f), s * .03f, Ink);
                DrawCircle(head + new Vector2(s * .07f, -s * .04f), s * .03f, Ink);
                DrawCircle(head + new Vector2(0, s * .1f), s * .08f, new Color("f2d6d0"));
                DrawCircle(head + new Vector2(0, s * .24f), s * .05f, new Color("d6cfbf"));
                break;
        }
        if (Stamped)
        {
            var at = c + new Vector2(s * .3f, s * .3f);
            DrawCircle(at, s * .17f, Red with { A = .85f });
            DrawArc(at, s * .17f, 0, Mathf.Tau, 24, Colors.White, 3, true);
            DrawPolyline(
                new[]
                {
                    at + new Vector2(-s * .08f, 0),
                    at + new Vector2(-s * .02f, s * .06f),
                    at + new Vector2(s * .09f, -s * .07f),
                },
                Colors.White,
                5,
                true
            );
        }
    }

    /// <summary>The gate that waits: the gate of its path with the number and dots, and the other car's colour.</summary>
    private void DrawWaiting(MazeSketch gate)
    {
        float h = Size.Y,
            w = Size.X;
        var owner = gate.First ? First : Second;
        var other = gate.First ? Second : First;
        DrawGate(new Vector2(w * .22f, h * .62f), h * .7f, owner);
        Write(new Vector2(w * .22f, h * .2f), gate.Target.ToString(), h * .32f, owner.Darkened(.2f));
        DrawDots(new Vector2(w * .62f, h * .3f), gate.Target, h * .055f, owner);
        // The other car looks for the plate: a car of its colour and a question mark on a plate.
        DrawRect(new Rect2(w * .5f, h * .68f, h * .5f, h * .14f), new Color("e8dcc0"));
        DrawArc(new Vector2(w * .5f + h * .25f, h * .75f), h * .2f, 0, Mathf.Tau, 24, other, 3, true);
        Write(new Vector2(w * .86f, h * .72f), "?", h * .35f, other);
    }

    /// <summary>A gate of slats between two bits of hedge, its middle at <paramref name="at"/>, <paramref name="w"/> wide.</summary>
    private void DrawGate(Vector2 at, float w, Color paint)
    {
        float h = w * .55f;
        DrawRect(new Rect2(at + new Vector2(-w * .5f, -h * .5f), new Vector2(w * .18f, h)), Hedge);
        DrawRect(new Rect2(at + new Vector2(w * .32f, -h * .5f), new Vector2(w * .18f, h)), Hedge);
        foreach (float y in new[] { -.3f, 0, .3f })
            DrawRect(
                new Rect2(at + new Vector2(-w * .32f, h * y - h * .07f), new Vector2(w * .64f, h * .14f)),
                y == 0 ? paint : Slat
            );
        foreach (float x in new[] { -.15f, .05f, .2f })
            DrawRect(new Rect2(at + new Vector2(w * x, -h * .4f), new Vector2(w * .05f, h * .8f)), Slat);
    }

    /// <summary>A number's dots as a child counts them: up to five in a row, then a second row under it.</summary>
    private void DrawDots(Vector2 at, int number, float r, Color color)
    {
        for (int i = 0; i < number; i++)
        {
            int row = i / 5,
                column = i % 5;
            int inRow = Mathf.Min(5, number - row * 5);
            var p = at + new Vector2((column - (inRow - 1) / 2f) * r * 2.4f, row * r * 2.4f);
            DrawCircle(p, r, color);
        }
    }

    private void Write(Vector2 middle, string text, float size, Color color)
    {
        if (text == "")
            return;
        var font = ThemeDB.FallbackFont;
        int fontSize = Mathf.Max(8, (int)size);
        var extent = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        var at = middle + new Vector2(-extent.X / 2, fontSize * .35f);
        DrawString(font, at, text, HorizontalAlignment.Left, -1, fontSize, color);
    }
}
