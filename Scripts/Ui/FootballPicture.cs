using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>
/// The pictures of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>), for children who do not read: a ball for
/// the referee's panel and the chick's goal, and the score of the panel at the top, the first car's goals in blue and
/// the second's in orange, each with a ring for each of the five it needs.
/// </summary>
public partial class FootballPicture : Control
{
    private static readonly Color Ink = new("23252a");
    private static readonly Color First = new(FootballPlans.FirstColor);
    private static readonly Color Second = new(FootballPlans.SecondColor);

    private (int First, int Second)? score;

    /// <summary>A score to draw instead of the ball.</summary>
    internal (int First, int Second)? Score
    {
        get => score;
        set
        {
            score = value;
            QueueRedraw();
        }
    }

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        if (score is { } goals)
        {
            DrawScore(goals.First, goals.Second);
            return;
        }
        float r = Mathf.Min(Size.X, Size.Y) * .42f;
        DrawBall(Size / 2, r);
    }

    private void DrawBall(Vector2 centre, float r)
    {
        DrawCircle(centre, r, Colors.White);
        var patch = new Vector2[5];
        for (int i = 0; i < 5; i++)
        {
            float angle = -Mathf.Pi / 2 + i * Mathf.Tau / 5;
            patch[i] = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r * .34f;
            DrawLine(
                patch[i],
                centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r,
                Ink,
                Mathf.Max(2, r * .06f)
            );
        }
        DrawColoredPolygon(patch, Ink);
        DrawArc(centre, r, 0, Mathf.Tau, 48, Ink, Mathf.Max(2, r * .08f), true);
    }

    /// <summary>The two numbers in the cars' colours either side of the ball, and their rings under them.</summary>
    private void DrawScore(int first, int second)
    {
        var font = ThemeDB.FallbackFont;
        float h = Size.Y;
        int size = (int)(h * .62f);
        float middle = Size.X / 2;
        DrawBall(new Vector2(middle, h * .38f), h * .26f);
        void Side(int goals, Color color, float x)
        {
            string text = goals.ToString();
            var extent = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
            var at = new Vector2(x - extent.X / 2, h * .62f);
            DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 8, Ink);
            DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
            for (int i = 0; i < FootballPlans.WinGoals; i++)
            {
                var ring = new Vector2(x + (i - 2) * h * .17f, h * .86f);
                if (i < goals)
                    DrawCircle(ring, h * .065f, color);
                DrawArc(ring, h * .065f, 0, Mathf.Tau, 20, Ink, 2, true);
            }
        }
        // The first car's goals on the left, as the first car's half of the screen is.
        Side(first, First, Size.X * .2f);
        Side(second, Second, Size.X * .8f);
    }
}
