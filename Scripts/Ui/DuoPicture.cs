using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>
/// A round of a lesson for two as the corner panel draws it: the lesson, its target and the numbers Tik and Tak stand on
/// now (-1 for none).
/// </summary>
internal sealed record DuoSketch(DuoLessonKind Kind, int Target, int Tik, int Tak);

/// <summary>
/// The pictures of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>), for children who do not read: a picture for each
/// lesson on the card (two cars on red leaves, the same number twice, a sum of five and of ten, more and less, the log on
/// two cars, the free play) with its stamp, and the round of the corner panel: Tik's number in blue and Tak's in orange,
/// each with its dots, and what they make.
/// </summary>
public partial class DuoPicture : Control
{
    private static readonly Color Ink = new("3c2a1e");
    private static readonly Color Tik = new(DuoPlans.TikColor);
    private static readonly Color Tak = new(DuoPlans.TakColor);
    private static readonly Color Red = new(DuoPlans.Red);
    private static readonly Color Leaf = new("6fb84f");
    private static readonly Color Wood = new("8a5a32");

    /// <summary>The lesson whose picture this is (<see cref="DuoPlans.Lessons"/> is the free play), or -1 for the card.</summary>
    internal int Lesson { get; init; } = -1;

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    private DuoSketch? sketch;

    /// <summary>A round to draw instead of a lesson's picture.</summary>
    internal DuoSketch? Sketch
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
        if (sketch is { } round)
        {
            DrawRound(round);
            return;
        }
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        DrawCircle(c, s * .48f, new Color("fbf6ea"));
        switch (Lesson)
        {
            case (int)DuoLessonKind.Together:
                DrawCircle(c + new Vector2(-s * .2f, s * .12f), s * .17f, Red);
                DrawCircle(c + new Vector2(s * .2f, s * .12f), s * .17f, Red);
                DrawCar(c + new Vector2(-s * .2f, s * .02f), s * .26f, Tik);
                DrawCar(c + new Vector2(s * .2f, s * .02f), s * .26f, Tak);
                break;
            case (int)DuoLessonKind.Same:
                Write(c, "3 = 3", s * .3f, Ink);
                break;
            case (int)DuoLessonKind.Five:
                Write(c, "? + ? = 5", s * .2f, Ink);
                break;
            case (int)DuoLessonKind.Ten:
                Write(c, "? + ? = 10", s * .18f, Ink);
                break;
            case (int)DuoLessonKind.More:
                DrawDots(c + new Vector2(-s * .2f, 0), 2, s * .07f, Tik);
                Write(c, "<", s * .3f, Ink);
                DrawDots(c + new Vector2(s * .22f, 0), 4, s * .07f, Tak);
                break;
            case (int)DuoLessonKind.Log:
                DrawCar(c + new Vector2(-s * .22f, s * .12f), s * .26f, Tik);
                DrawCar(c + new Vector2(s * .22f, s * .12f), s * .26f, Tak);
                DrawRect(new Rect2(c + new Vector2(-s * .38f, -s * .07f), new Vector2(s * .76f, s * .09f)), Wood);
                break;
            case (int)DuoLessonKind.Free:
                Write(c, "? + ?", s * .28f, Ink);
                break;
            default:
                // The card: the two ant carriers' heads with their red caps.
                foreach (var (x, scarf) in new[] { (-.16f, Tik), (.16f, Tak) })
                {
                    var head = c + new Vector2(s * x, s * .04f);
                    DrawCircle(head + new Vector2(0, s * .2f), s * .1f, scarf);
                    DrawCircle(head, s * .13f, new Color("3a2a22"));
                    DrawCircle(head + new Vector2(0, -s * .1f), s * .1f, Red);
                    DrawCircle(head + new Vector2(-s * .045f, s * .01f), s * .03f, Colors.White);
                    DrawCircle(head + new Vector2(s * .045f, s * .01f), s * .03f, Colors.White);
                }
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

    /// <summary>The round: Tik's number and dots, the sign, Tak's number and dots, and what they make.</summary>
    private void DrawRound(DuoSketch round)
    {
        float h = Size.Y,
            w = Size.X;
        if (round.Kind == DuoLessonKind.Log)
        {
            var left = new Vector2(w * .3f, h * .6f);
            var right = new Vector2(w * .7f, h * .6f);
            DrawCar(left, h * .55f, Tik);
            DrawCar(right, h * .55f, Tak);
            DrawRect(new Rect2(left.X - h * .3f, h * .32f, right.X - left.X + h * .6f, h * .12f), Wood);
            return;
        }
        var tik = new Vector2(w * .17f, h * .42f);
        var tak = new Vector2(w * .55f, h * .42f);
        var result = new Vector2(w * .87f, h * .42f);
        DrawNumber(tik, round.Tik, Tik, h);
        DrawNumber(tak, round.Tak, Tak, h);
        string sign = round.Kind switch
        {
            DuoLessonKind.More when round.Target > 0 => "<",
            DuoLessonKind.More when round.Target < 0 => ">",
            DuoLessonKind.Together or DuoLessonKind.Same or DuoLessonKind.More => "=",
            DuoLessonKind.Log => "",
            _ => "+",
        };
        Write(new Vector2(w * .36f, h * .42f), sign, h * .4f, Ink);
        string target = round.Kind switch
        {
            DuoLessonKind.Five or DuoLessonKind.Ten => $"= {round.Target}",
            DuoLessonKind.Together or DuoLessonKind.Same => $"= {round.Target}",
            DuoLessonKind.More when round.Target != 0 => $"o {Mathf.Abs(round.Target)}",
            DuoLessonKind.Free when round.Tik >= 0 && round.Tak >= 0 => $"= {round.Tik + round.Tak}",
            _ => "",
        };
        if (round.Kind == DuoLessonKind.Log)
        {
            // The two cars with the log across their roofs, no numbers.
            return;
        }
        Write(result, target, h * .32f, Red.Darkened(.2f));
    }

    /// <summary>A number in a rounded leaf of its car's colour with its dots under it; "?" while the car stands on none.</summary>
    private void DrawNumber(Vector2 at, int number, Color color, float h)
    {
        DrawCircle(at, h * .3f, Leaf);
        DrawArc(at, h * .3f, 0, Mathf.Tau, 32, color, h * .06f, true);
        Write(at + new Vector2(0, -h * .03f), number < 0 ? "?" : number.ToString(), h * .32f, Colors.White);
        if (number > 0)
            DrawDots(at + new Vector2(0, h * .43f), number, h * .045f, color);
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

    /// <summary>A small car seen from the side, its middle at <paramref name="at"/>, <paramref name="w"/> wide.</summary>
    private void DrawCar(Vector2 at, float w, Color paint)
    {
        DrawRect(new Rect2(at + new Vector2(-w / 2, -w * .12f), new Vector2(w, w * .3f)), paint);
        DrawRect(new Rect2(at + new Vector2(-w * .25f, -w * .32f), new Vector2(w * .5f, w * .22f)), paint);
        DrawCircle(at + new Vector2(-w * .3f, w * .2f), w * .12f, Ink);
        DrawCircle(at + new Vector2(w * .3f, w * .2f), w * .12f, Ink);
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
