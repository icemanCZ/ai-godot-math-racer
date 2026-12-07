using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="TrafficPicture"/> shows.</summary>
internal enum TrafficPictureKind
{
    /// <summary>The traffic light, green lit.</summary>
    Light,

    /// <summary>IP 6, the blue square of the zebra crossing.</summary>
    Crossing,

    /// <summary>Two arrows, to the right and to the left.</summary>
    Turns,

    /// <summary>P 6, the red octagon of STOP.</summary>
    Stop,

    /// <summary>A 12b, the red-rimmed triangle of the children.</summary>
    Children,

    /// <summary>The driving licence: a card with a car and a star.</summary>
    Licence,

    /// <summary>A hand with an arrow to the right (the hand given to greet).</summary>
    HandRight,

    /// <summary>A hand on the heart with an arrow to the left.</summary>
    HandLeft,

    /// <summary>An arrow straight ahead.</summary>
    Straight,
}

/// <summary>
/// The pictures of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>), drawn for a child who cannot read: the signs of
/// the lessons, the licence and the hands that tell right from left. A picture may be faded (a lesson not open yet) and
/// may carry the round green stamp of a lesson done.
/// </summary>
public partial class TrafficPicture : Control
{
    internal TrafficPictureKind Kind { get; set; }

    /// <summary>Drawn pale: a lesson that is not open yet.</summary>
    internal bool Faded { get; init; }

    /// <summary>The round stamp of a lesson done lies over the picture.</summary>
    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="TrafficRule"/>.</summary>
    internal static TrafficPictureKind OfLesson(int lesson) =>
        lesson switch
        {
            0 => TrafficPictureKind.Light,
            1 => TrafficPictureKind.Crossing,
            2 => TrafficPictureKind.Turns,
            3 => TrafficPictureKind.Stop,
            4 => TrafficPictureKind.Children,
            _ => TrafficPictureKind.Licence,
        };

    /// <summary>The hand of a way to turn.</summary>
    internal static TrafficPictureKind OfMove(TrafficMove move) =>
        move switch
        {
            TrafficMove.Right => TrafficPictureKind.HandRight,
            TrafficMove.Left => TrafficPictureKind.HandLeft,
            _ => TrafficPictureKind.Straight,
        };

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        switch (Kind)
        {
            case TrafficPictureKind.Light:
                DrawLight(c, s);
                break;
            case TrafficPictureKind.Crossing:
                DrawCrossing(c, s);
                break;
            case TrafficPictureKind.Turns:
                DrawArrow(c + new Vector2(0, -s * .2f), s * .38f, 0, "f2c23a");
                DrawArrow(c + new Vector2(0, s * .2f), s * .38f, Mathf.Pi, "4a86d4");
                break;
            case TrafficPictureKind.Stop:
                DrawStop(c, s);
                break;
            case TrafficPictureKind.Children:
                DrawChildren(c, s);
                break;
            case TrafficPictureKind.Licence:
                DrawLicence(c, s);
                break;
            case TrafficPictureKind.HandRight:
                DrawHand(c + new Vector2(-s * .2f, 0), s * .5f);
                DrawArrow(c + new Vector2(s * .2f, 0), s * .4f, 0, "f2c23a");
                break;
            case TrafficPictureKind.HandLeft:
                DrawHeart(c + new Vector2(s * .22f, 0), s * .34f);
                DrawArrow(c + new Vector2(-s * .2f, 0), s * .4f, Mathf.Pi, "f2c23a");
                break;
            case TrafficPictureKind.Straight:
                DrawArrow(c, s * .7f, -Mathf.Pi / 2, "f2c23a");
                break;
        }
        if (Stamped)
            DrawStamp(c + new Vector2(s * .26f, s * .26f), s * .2f);
    }

    /// <summary>A regular polygon of <paramref name="corners"/> corners, the first at angle <paramref name="spin"/>.</summary>
    private static Vector2[] Polygon(Vector2 center, float radius, int corners, float spin)
    {
        var points = new Vector2[corners];
        for (int i = 0; i < corners; i++)
        {
            float a = spin + i * Mathf.Tau / corners;
            points[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        return points;
    }

    private void DrawLight(Vector2 c, float s)
    {
        var box = new Rect2(c.X - s * .17f, c.Y - s * .44f, s * .34f, s * .88f);
        DrawRect(box.Grow(s * .03f), new Color("f2f0ea"));
        DrawRect(box, new Color("2b2f33"));
        string[] on = { "4a1f1d", "4a3a1a", "33d16a" };
        for (int i = 0; i < 3; i++)
            DrawCircle(c + new Vector2(0, (i - 1) * s * .28f), s * .11f, new Color(on[i]));
    }

    /// <summary>IP 6: the blue square with a white line round it, a white triangle and a man striding over a zebra.</summary>
    private void DrawCrossing(Vector2 c, float s)
    {
        var blue = new Color("2f6fc4");
        var white = new Color("f6f4ee");
        var black = new Color("26282c");
        DrawRect(new Rect2(c - Vector2.One * s * .46f, Vector2.One * s * .92f), blue);
        DrawRect(new Rect2(c - Vector2.One * s * .41f, Vector2.One * s * .82f), white, false, Mathf.Max(1, s * .02f));
        DrawColoredPolygon(Polygon(c + new Vector2(0, s * .07f), s * .42f, 3, -Mathf.Pi / 2), white);
        for (int i = 0; i < 5; i++)
            DrawRect(new Rect2(c.X - s * .21f + i * s * .09f, c.Y + s * .19f, s * .045f, s * .07f), black);
        // The walker in his hat, going to the right.
        DrawRect(new Rect2(c.X - s * .045f, c.Y - s * .225f, s * .09f, s * .015f), black);
        DrawRect(new Rect2(c.X - s * .025f, c.Y - s * .26f, s * .05f, s * .04f), black);
        DrawCircle(c + new Vector2(0, -s * .18f), s * .038f, black);
        DrawLine(c + new Vector2(0, -s * .14f), c + new Vector2(-s * .01f, s * .02f), black, s * .06f);
        DrawLine(c + new Vector2(0, -s * .11f), c + new Vector2(-s * .07f, -s * .01f), black, s * .03f);
        DrawLine(c + new Vector2(0, -s * .11f), c + new Vector2(s * .07f, -s * .02f), black, s * .03f);
        DrawLine(c + new Vector2(-s * .01f, s * .01f), c + new Vector2(-s * .08f, s * .15f), black, s * .04f);
        DrawLine(c + new Vector2(-s * .01f, s * .01f), c + new Vector2(s * .07f, s * .15f), black, s * .04f);
    }

    private void DrawStop(Vector2 c, float s)
    {
        DrawColoredPolygon(Polygon(c, s * .47f, 8, Mathf.Pi / 8), new Color("f6f4ee"));
        DrawColoredPolygon(Polygon(c, s * .42f, 8, Mathf.Pi / 8), new Color("d3352c"));
        var font = ThemeDB.FallbackFont;
        int size = Mathf.Max(8, (int)(s * .27f));
        DrawString(
            font,
            new Vector2(c.X - s * .42f, c.Y + size * .36f),
            "STOP",
            HorizontalAlignment.Center,
            s * .84f,
            size,
            new Color("f6f4ee")
        );
    }

    /// <summary>A 12b: the red triangle with a white rim and two children going to the left, the girl in front.</summary>
    private void DrawChildren(Vector2 c, float s)
    {
        var centre = c + new Vector2(0, s * .08f);
        var black = new Color("26282c");
        DrawColoredPolygon(Polygon(centre, s * .54f, 3, -Mathf.Pi / 2), new Color("f6f4ee"));
        DrawColoredPolygon(Polygon(centre, s * .5f, 3, -Mathf.Pi / 2), new Color("d3352c"));
        DrawColoredPolygon(Polygon(centre, s * .34f, 3, -Mathf.Pi / 2), new Color("f6f4ee"));
        foreach (var (x, size, girl) in new[] { (-.08f, .8f, true), (.07f, 1f, false) })
        {
            var foot = centre + new Vector2(x * s, s * .14f);
            float k = s * size;
            DrawCircle(foot + new Vector2(0, -k * .27f), k * .04f, black);
            if (girl)
                DrawColoredPolygon(
                    new[]
                    {
                        foot + new Vector2(0, -k * .23f),
                        foot + new Vector2(k * .06f, -k * .07f),
                        foot + new Vector2(-k * .06f, -k * .07f),
                    },
                    black
                );
            else
                DrawLine(foot + new Vector2(0, -k * .23f), foot + new Vector2(0, -k * .08f), black, k * .06f);
            DrawLine(foot + new Vector2(0, -k * .09f), foot + new Vector2(-k * .04f, 0), black, k * .03f);
            DrawLine(foot + new Vector2(0, -k * .09f), foot + new Vector2(k * .04f, 0), black, k * .03f);
        }
        // The boy's satchel and his hand in hers.
        DrawRect(new Rect2(centre.X + s * .1f, centre.Y - s * .05f, s * .035f, s * .055f), black);
        DrawLine(
            centre + new Vector2(-s * .06f, -s * .02f),
            centre + new Vector2(s * .06f, -s * .07f),
            black,
            Mathf.Max(1, s * .02f)
        );
    }

    private void DrawLicence(Vector2 c, float s)
    {
        var card = new Rect2(c.X - s * .46f, c.Y - s * .3f, s * .92f, s * .6f);
        DrawRect(card, new Color("f3d9e6"));
        DrawRect(card, new Color("b04a7a"), false, s * .03f);
        // The photo: a car.
        var photo = new Rect2(card.Position + new Vector2(s * .06f, s * .08f), new Vector2(s * .34f, s * .32f));
        DrawRect(photo, new Color("ffffff"));
        DrawRect(
            new Rect2(photo.Position + new Vector2(s * .03f, s * .12f), new Vector2(s * .28f, s * .1f)),
            new Color("e2533f")
        );
        DrawCircle(photo.Position + new Vector2(s * .09f, s * .24f), s * .04f, new Color("26282c"));
        DrawCircle(photo.Position + new Vector2(s * .25f, s * .24f), s * .04f, new Color("26282c"));
        // Lines of writing and a golden star.
        for (int i = 0; i < 3; i++)
            DrawRect(
                new Rect2(c.X + s * .02f, c.Y - s * .16f + i * s * .1f, s * .3f, s * .03f),
                new Color("b04a7a", .6f)
            );
        DrawStar(c + new Vector2(s * .3f, s * .18f), s * .09f);
    }

    private void DrawStar(Vector2 c, float r)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * .45f);
        }
        DrawColoredPolygon(points, new Color("f2c23a"));
    }

    /// <summary>An arrow of length <paramref name="length"/> through <paramref name="c"/>, pointing at angle <paramref name="angle"/>.</summary>
    private void DrawArrow(Vector2 c, float length, float angle, string color)
    {
        var d = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var n = new Vector2(-d.Y, d.X);
        var tail = c - d * length / 2;
        var tip = c + d * length / 2;
        var neck = tip - d * length * .4f;
        float w = length * .14f,
            head = length * .3f;
        var outline = new[]
        {
            tail + n * w,
            neck + n * w,
            neck + n * head,
            tip,
            neck - n * head,
            neck - n * w,
            tail - n * w,
        };
        var rim = new Vector2[outline.Length + 1];
        outline.CopyTo(rim, 0);
        rim[^1] = outline[0];
        DrawColoredPolygon(outline, new Color(color));
        DrawPolyline(rim, new Color("5a4a2a"), Mathf.Max(1, length * .04f), true);
    }

    /// <summary>An open hand, raised as when it is given to greet.</summary>
    private void DrawHand(Vector2 c, float s)
    {
        var skin = new Color("f2c9a0");
        var line = new Color("9a6b45");
        var palm = new Rect2(c.X - s * .26f, c.Y - s * .1f, s * .52f, s * .5f);
        DrawRect(palm, skin);
        for (int i = 0; i < 4; i++)
        {
            float x = palm.Position.X + s * .03f + i * s * .125f;
            var finger = new Rect2(x, c.Y - s * (.46f - (i == 0 || i == 3 ? .06f : 0)), s * .1f, s * .38f);
            DrawRect(finger, skin);
            DrawCircle(new Vector2(x + s * .05f, finger.Position.Y), s * .05f, skin);
        }
        DrawLine(
            new Vector2(palm.End.X, c.Y + s * .12f),
            new Vector2(palm.End.X + s * .16f, c.Y - s * .06f),
            skin,
            s * .11f
        );
        DrawRect(palm, line, false, Mathf.Max(1, s * .02f));
    }

    private void DrawHeart(Vector2 c, float s)
    {
        var red = new Color("e2533f");
        DrawCircle(c + new Vector2(-s * .22f, -s * .12f), s * .26f, red);
        DrawCircle(c + new Vector2(s * .22f, -s * .12f), s * .26f, red);
        DrawColoredPolygon(
            new[]
            {
                c + new Vector2(-s * .46f, -s * .04f),
                c + new Vector2(s * .46f, -s * .04f),
                c + new Vector2(0, s * .5f),
            },
            red
        );
    }

    /// <summary>The round green stamp with a white check mark.</summary>
    private void DrawStamp(Vector2 c, float r)
    {
        DrawCircle(c, r, new Color("4f9d5e"));
        DrawArc(c, r, 0, Mathf.Tau, 24, Colors.White, Mathf.Max(1, r * .14f), true);
        DrawPolyline(
            new[]
            {
                c + new Vector2(-r * .45f, 0),
                c + new Vector2(-r * .1f, r * .4f),
                c + new Vector2(r * .5f, -r * .4f),
            },
            Colors.White,
            Mathf.Max(1, r * .2f),
            true
        );
    }
}

/// <summary>
/// The speedometer of a lesson of the traffic park: a half circle from the snail (slowly) on the left to the hare (fast)
/// on the right, green as far as the speed allowed by the nursery and red beyond it, and a needle at the car's speed.
/// By the nursery the green part glows.
/// </summary>
public partial class TrafficDial : Control
{
    private float speed;
    private bool slow;

    /// <summary>The fastest speed the dial shows (m/s).</summary>
    private const float Top = 16;

    internal void Show(float speed, bool slow)
    {
        if (Mathf.Abs(speed - this.speed) < .05f && slow == this.slow)
            return;
        this.speed = speed;
        this.slow = slow;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float r = Mathf.Min(Size.X / 2, Size.Y) * .78f;
        var c = new Vector2(Size.X / 2, Size.Y - 6);
        float limit = Mathf.Pi + Mathf.Pi * TrafficParkPlans.SlowLimit / Top;
        DrawArc(c, r, Mathf.Pi, limit, 24, new Color(slow ? "62e07a" : "4f9d5e"), r * (slow ? .3f : .22f), true);
        DrawArc(c, r, limit, Mathf.Tau, 24, new Color("d1695c"), r * .22f, true);
        float a = Mathf.Pi + Mathf.Pi * Mathf.Clamp(speed / Top, 0, 1);
        DrawLine(c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.05f, Colors.White, 4, true);
        DrawCircle(c, 6, Colors.White);
        // The snail on the left end, the hare on the right.
        var snail = c + new Vector2(-r - r * .05f, -r * .05f);
        DrawCircle(snail + new Vector2(0, -r * .14f), r * .14f, new Color("c98a4b"));
        DrawArc(snail + new Vector2(0, -r * .14f), r * .07f, 0, Mathf.Tau, 12, new Color("7a4e26"), 2, true);
        DrawLine(snail + new Vector2(-r * .2f, 0), snail + new Vector2(r * .18f, 0), new Color("b5c96a"), r * .07f);
        var hare = c + new Vector2(r + r * .05f, -r * .1f);
        var grey = new Color("c9c2b8");
        DrawCircle(hare, r * .12f, grey);
        DrawLine(hare + new Vector2(-r * .04f, -r * .08f), hare + new Vector2(-r * .08f, -r * .36f), grey, r * .06f);
        DrawLine(hare + new Vector2(r * .04f, -r * .08f), hare + new Vector2(r * .06f, -r * .36f), grey, r * .06f);
    }
}

/// <summary>A row of rings, one for each time the lesson's rule must be kept; the kept ones are filled green.</summary>
public partial class TrafficDots : Control
{
    private int kept,
        goal;

    internal void Show(int kept, int goal)
    {
        if (kept == this.kept && goal == this.goal)
            return;
        this.kept = kept;
        this.goal = goal;
        CustomMinimumSize = new(goal * 30, 30);
        QueueRedraw();
    }

    public override void _Draw()
    {
        for (int i = 0; i < goal; i++)
        {
            var c = new Vector2(15 + i * 30, Size.Y / 2);
            if (i < kept)
                DrawCircle(c, 11, new Color("4f9d5e"));
            DrawArc(c, 11, 0, Mathf.Tau, 24, Colors.White, 3, true);
        }
    }
}
