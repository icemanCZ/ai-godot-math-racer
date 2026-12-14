using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="ClockPicture"/> shows.</summary>
internal enum ClockPictureKind
{
    /// <summary>The round: a dial with an arrow running round it clockwise.</summary>
    Round,

    /// <summary>The little hand: a dial with a golden hour hand and a car at its tip.</summary>
    Hand,

    /// <summary>What time is it: the tower with its dial.</summary>
    Tower,

    /// <summary>Listen to the cuckoo: the bird out of its door, with the arcs of its call.</summary>
    Cuckoo,

    /// <summary>My day: a sun and a moon on a dial.</summary>
    Day,

    /// <summary>The stopped clocks: a clock on a post with a little cobweb.</summary>
    Stopped,

    /// <summary>The big day: the sun over the hills of the valley and a dial.</summary>
    BigDay,

    /// <summary>A dial with the hour hand at <see cref="ClockPicture.Hour"/> and the minute hand at twelve.</summary>
    Dial,

    /// <summary>The number <see cref="ClockPicture.Hour"/> with as many dots under it.</summary>
    Number,

    /// <summary>The sun: the valley's day.</summary>
    Sun,

    /// <summary>The moon and stars: the valley's evening and night.</summary>
    Moon,

    /// <summary>The clockmaker's card: a sheet with a dial and a star.</summary>
    Card,

    /// <summary>A scene of the day of the kitten Tomík (<see cref="ClockPicture.Activity"/>).</summary>
    Scene,

    /// <summary>
    /// The valley now: a dial with its hour hand at <see cref="ClockPicture.Hours"/> of the whole day and a sun or a moon
    /// beside it (<see cref="ClockPicture.Night"/>).
    /// </summary>
    Now,
}

/// <summary>
/// The pictures of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>), drawn for a child who cannot read: the lessons of
/// the clockmaker's card, a dial with an hour, a number with its dots, the sun and the moon and the six scenes of a day.
/// A picture may be faded (a lesson not open yet) and may carry the round green stamp of a lesson done.
/// </summary>
public partial class ClockPicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Face = new("f6f1e2");
    private static readonly Color Rim = new("8a5a2b");
    private static readonly Color Gold = new("ffc928");

    private ClockPictureKind kind;
    private int hour;
    private DayActivity activity;
    private float hours;
    private bool night;

    internal ClockPictureKind Kind
    {
        get => kind;
        set
        {
            if (kind != value)
                QueueRedraw();
            kind = value;
        }
    }

    /// <summary>The hour of a dial or a number, 1 to 12; 0 draws a dial without its hour hand.</summary>
    internal int Hour
    {
        get => hour;
        set
        {
            if (hour != value)
                QueueRedraw();
            hour = value;
        }
    }

    internal DayActivity Activity
    {
        get => activity;
        set
        {
            if (activity != value)
                QueueRedraw();
            activity = value;
        }
    }

    /// <summary>The hour of the whole day, 0 to 24, of a <see cref="ClockPictureKind.Now"/> dial.</summary>
    internal float Hours
    {
        get => hours;
        set
        {
            if (hours != value)
                QueueRedraw();
            hours = value;
        }
    }

    /// <summary>Whether a <see cref="ClockPictureKind.Now"/> dial has the moon beside it instead of the sun.</summary>
    internal bool Night
    {
        get => night;
        set
        {
            if (night != value)
                QueueRedraw();
            night = value;
        }
    }

    /// <summary>Drawn pale: a lesson that is not open yet.</summary>
    internal bool Faded { get; init; }

    /// <summary>The round stamp of a lesson done lies over the picture.</summary>
    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="ClockLessonKind"/>.</summary>
    internal static ClockPictureKind OfLesson(int lesson) =>
        lesson switch
        {
            0 => ClockPictureKind.Round,
            1 => ClockPictureKind.Hand,
            2 => ClockPictureKind.Tower,
            3 => ClockPictureKind.Cuckoo,
            4 => ClockPictureKind.Day,
            5 => ClockPictureKind.Stopped,
            _ => ClockPictureKind.BigDay,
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
            case ClockPictureKind.Round:
                DrawDial(c, s * .34f, 0, false);
                DrawRoundArrow(c, s * .45f);
                break;
            case ClockPictureKind.Hand:
                DrawDial(c, s * .44f, 3, true);
                DrawCar(c + new Vector2(s * .34f, 0), s * .16f);
                break;
            case ClockPictureKind.Tower:
                DrawTower(c, s);
                break;
            case ClockPictureKind.Cuckoo:
                DrawCuckoo(c, s);
                break;
            case ClockPictureKind.Day:
                DrawDial(c, s * .44f, 0, false);
                DrawSun(c + new Vector2(0, -s * .17f), s * .1f);
                DrawMoon(c + new Vector2(0, s * .17f), s * .09f);
                break;
            case ClockPictureKind.Stopped:
                DrawStopped(c, s);
                break;
            case ClockPictureKind.BigDay:
                DrawBigDay(c, s);
                break;
            case ClockPictureKind.Dial:
                DrawDial(c, s * .46f, Hour, true);
                break;
            case ClockPictureKind.Now:
                DrawNow(c, s);
                break;
            case ClockPictureKind.Number:
                DrawNumber(c, s, Hour);
                break;
            case ClockPictureKind.Sun:
                DrawSky(c, s, false);
                DrawSun(c, s * .24f);
                break;
            case ClockPictureKind.Moon:
                DrawSky(c, s, true);
                DrawMoon(c, s * .24f);
                DrawStar(c + new Vector2(-s * .3f, -s * .28f), s * .05f);
                DrawStar(c + new Vector2(s * .32f, s * .26f), s * .04f);
                break;
            case ClockPictureKind.Card:
                DrawCard(c, s);
                break;
            case ClockPictureKind.Scene:
                DrawScene(c, s, Activity);
                break;
        }
        if (Stamped)
            DrawStamp(c + new Vector2(s * .3f, s * .3f), s * .18f);
    }

    /// <summary>A point at an angle clockwise from twelve, as on a dial.</summary>
    private static Vector2 OnDial(Vector2 c, float r, float angle) =>
        c + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * r;

    /// <summary>A dial: twelve marks, the numbers 12, 3, 6 and 9, the minute hand at twelve and the hour hand.</summary>
    private void DrawDial(Vector2 c, float r, int hourShown, bool hands)
    {
        DrawCircle(c, r, Rim);
        DrawCircle(c, r * .88f, Face);
        for (int i = 0; i < 12; i++)
        {
            float a = i * Mathf.Tau / 12;
            float inner = i % 3 == 0 ? .66f : .74f;
            DrawLine(OnDial(c, r * inner, a), OnDial(c, r * .82f, a), Ink, Mathf.Max(1, r * .05f), true);
        }
        if (r > 30)
        {
            int size = (int)(r * .3f);
            foreach (int n in new[] { 12, 3, 6, 9 })
            {
                var at = OnDial(c, r * .5f, n % 12 * Mathf.Tau / 12);
                DrawString(
                    ThemeDB.FallbackFont,
                    at + new Vector2(-r * .3f, size * .36f),
                    n.ToString(),
                    HorizontalAlignment.Center,
                    r * .6f,
                    size,
                    Ink
                );
            }
        }
        if (hands)
            DrawLine(c, OnDial(c, r * .74f, 0), new Color("3a6fb7"), Mathf.Max(2, r * .07f), true);
        if (hands && hourShown > 0)
        {
            var tip = OnDial(c, r * .52f, hourShown % 12 * Mathf.Tau / 12);
            DrawLine(c, tip, Gold.Darkened(.25f), Mathf.Max(3, r * .14f), true);
            DrawLine(c, tip, Gold, Mathf.Max(2, r * .09f), true);
        }
        DrawCircle(c, Mathf.Max(2, r * .07f), Ink);
    }

    /// <summary>An arrow running round a dial clockwise, as the car drives round the ring.</summary>
    private void DrawRoundArrow(Vector2 c, float r)
    {
        float width = Mathf.Max(2, r * .09f);
        DrawArc(c, r, -Mathf.Pi / 2 + .3f, Mathf.Pi * 1.3f, 32, Gold, width, true);
        // The head at the end of the arc, pointing on clockwise (screen y grows downwards).
        float end = Mathf.Pi * 1.3f;
        var tip = c + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * r;
        var along = new Vector2(-Mathf.Sin(end), Mathf.Cos(end));
        var side = new Vector2(Mathf.Cos(end), Mathf.Sin(end));
        DrawColoredPolygon(new[] { tip + along * r * .28f, tip + side * r * .2f, tip - side * r * .2f }, Gold);
    }

    private void DrawCar(Vector2 c, float r)
    {
        DrawRect(new Rect2(c.X - r, c.Y - r * .45f, r * 2, r * .9f), new Color("d9473b"));
        DrawRect(new Rect2(c.X - r * .5f, c.Y - r * .95f, r * 1.1f, r * .55f), new Color("d9473b"));
        DrawRect(new Rect2(c.X - r * .35f, c.Y - r * .85f, r * .8f, r * .38f), new Color("bfe3f5"));
        DrawCircle(c + new Vector2(-r * .55f, r * .5f), r * .3f, Ink);
        DrawCircle(c + new Vector2(r * .55f, r * .5f), r * .3f, Ink);
    }

    private void DrawTower(Vector2 c, float s)
    {
        var body = new Rect2(c.X - s * .2f, c.Y - s * .22f, s * .4f, s * .62f);
        DrawRect(body, new Color("d8cbb2"));
        DrawColoredPolygon(
            new[]
            {
                new Vector2(c.X - s * .26f, c.Y - s * .22f),
                new Vector2(c.X + s * .26f, c.Y - s * .22f),
                new Vector2(c.X, c.Y - s * .48f),
            },
            new Color("b5523b")
        );
        DrawDial(c + new Vector2(0, -s * .02f), s * .16f, 3, true);
        DrawRect(new Rect2(c.X - s * .07f, c.Y + s * .24f, s * .14f, s * .16f), new Color("6b4426"));
    }

    private void DrawCuckoo(Vector2 c, float s)
    {
        // The little house with an open door.
        DrawRect(new Rect2(c.X - s * .28f, c.Y - s * .1f, s * .4f, s * .44f), new Color("8a5a2b"));
        DrawColoredPolygon(
            new[]
            {
                new Vector2(c.X - s * .34f, c.Y - s * .1f),
                new Vector2(c.X + s * .18f, c.Y - s * .1f),
                new Vector2(c.X - s * .08f, c.Y - s * .34f),
            },
            new Color("5d3a1c")
        );
        DrawRect(new Rect2(c.X - s * .17f, c.Y, s * .18f, s * .2f), Ink);
        // The bird leaning out of it.
        var bird = c + new Vector2(-s * .04f, s * .1f);
        DrawCircle(bird, s * .1f, new Color("7a5536"));
        DrawCircle(bird + new Vector2(s * .1f, -s * .06f), s * .07f, new Color("7a5536"));
        DrawCircle(bird + new Vector2(s * .12f, -s * .08f), s * .015f, Colors.White);
        DrawColoredPolygon(
            new[]
            {
                bird + new Vector2(s * .15f, -s * .08f),
                bird + new Vector2(s * .26f, -s * .05f),
                bird + new Vector2(s * .15f, -s * .02f),
            },
            new Color("f0a830")
        );
        // The arcs of the call.
        for (int i = 0; i < 3; i++)
            DrawArc(
                bird + new Vector2(s * .2f, -s * .05f),
                s * (.12f + i * .08f),
                -.7f,
                .7f,
                12,
                new Color("3a6fb7"),
                Mathf.Max(1.5f, s * .025f),
                true
            );
    }

    private void DrawStopped(Vector2 c, float s)
    {
        DrawRect(new Rect2(c.X - s * .04f, c.Y, s * .08f, s * .46f), new Color("8a5a2b"));
        DrawDial(c + new Vector2(0, -s * .1f), s * .3f, 7, true);
        // A cobweb across a corner: the clock has stood still for a long time.
        var corner = c + new Vector2(s * .3f, -s * .4f);
        var grey = new Color("8f9399");
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Pi / 2 + i * Mathf.Pi / 6;
            DrawLine(corner, corner + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .26f, grey, 1.5f, true);
        }
        for (int ring = 1; ring <= 3; ring++)
            DrawArc(corner, s * .08f * ring, Mathf.Pi / 2, Mathf.Pi, 6, grey, 1.5f, true);
    }

    private void DrawBigDay(Vector2 c, float s)
    {
        DrawSky(c, s, false);
        DrawSun(c + new Vector2(-s * .18f, -s * .16f), s * .14f);
        DrawCircle(c + new Vector2(-s * .25f, s * .55f), s * .42f, new Color("6fae4f"));
        DrawCircle(c + new Vector2(s * .3f, s * .6f), s * .4f, new Color("5a9a42"));
        DrawDial(c + new Vector2(s * .22f, -s * .14f), s * .2f, 7, true);
    }

    /// <summary>The number of an hour, with as many dots under it in rows of up to four.</summary>
    private void DrawNumber(Vector2 c, float s, int n)
    {
        DrawCircle(c, s * .46f, Gold);
        DrawString(
            ThemeDB.FallbackFont,
            new Vector2(c.X - s * .4f, c.Y + s * .06f),
            n.ToString(),
            HorizontalAlignment.Center,
            s * .8f,
            (int)(s * .42f),
            Ink
        );
        int perRow =
            n > 8 ? 4
            : n > 3 ? 4
            : n;
        int rows = (n + perRow - 1) / Mathf.Max(1, perRow);
        float dot = s * .045f;
        for (int i = 0; i < n; i++)
        {
            int row = i / perRow,
                column = i % perRow;
            int inRow = Mathf.Min(perRow, n - row * perRow);
            var at = new Vector2(
                c.X + (column - (inRow - 1) / 2f) * dot * 2.6f,
                c.Y + s * .16f + (row - (rows - 1) / 2f) * dot * 2.4f + s * .05f
            );
            DrawCircle(at, dot, Ink);
        }
    }

    /// <summary>
    /// The dial of the valley now: only the golden hour hand, which a child reads first, and a sun on a blue sky or a moon on
    /// a night sky at its upper right.
    /// </summary>
    private void DrawNow(Vector2 c, float s)
    {
        float r = s * .44f;
        DrawDial(c, r, 0, false);
        var tip = OnDial(c, r * .52f, hours % 12 * Mathf.Tau / 12);
        DrawLine(c, tip, Gold.Darkened(.25f), Mathf.Max(3, r * .14f), true);
        DrawLine(c, tip, Gold, Mathf.Max(2, r * .09f), true);
        DrawCircle(c, Mathf.Max(2, r * .07f), Ink);
        var badge = c + new Vector2(s * .38f, -s * .34f);
        DrawCircle(badge, s * .17f, night ? new Color("1f2a55") : new Color("9fd3f2"));
        if (night)
            DrawMoon(badge, s * .1f);
        else
            DrawSun(badge, s * .07f);
    }

    private void DrawSky(Vector2 c, float s, bool night)
    {
        DrawCircle(c, s * .48f, night ? new Color("1f2a55") : new Color("9fd3f2"));
    }

    private void DrawSun(Vector2 c, float r)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            DrawLine(c + d * r * 1.2f, c + d * r * 1.6f, new Color("f2a516"), Mathf.Max(2, r * .18f), true);
        }
        DrawCircle(c, r, new Color("ffd23f"));
    }

    private void DrawMoon(Vector2 c, float r)
    {
        DrawCircle(c, r, new Color("f4ecc0"));
        DrawCircle(c + new Vector2(r * .45f, -r * .3f), r * .85f, new Color("1f2a55"));
    }

    private void DrawStar(Vector2 c, float r)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * .45f);
        }
        DrawColoredPolygon(points, new Color("fff3a0"));
    }

    private void DrawCard(Vector2 c, float s)
    {
        DrawRect(new Rect2(c.X - s * .36f, c.Y - s * .44f, s * .72f, s * .88f), new Color("fbf4dc"));
        DrawRect(new Rect2(c.X - s * .36f, c.Y - s * .44f, s * .72f, s * .88f), Rim, false, Mathf.Max(2, s * .04f));
        DrawDial(c + new Vector2(0, -s * .1f), s * .22f, 3, true);
        var star = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            star[i] =
                c
                + new Vector2(0, s * .27f)
                + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 1 : .45f) * s * .12f;
        }
        DrawColoredPolygon(star, Gold);
    }

    /// <summary>A scene of the kitten's day on a round of the sky of its hour.</summary>
    private void DrawScene(Vector2 c, float s, DayActivity scene)
    {
        bool night = scene is DayActivity.Supper or DayActivity.Sleep;
        DrawSky(c, s, night);
        if (night)
            DrawMoon(c + new Vector2(s * .26f, -s * .26f), s * .09f);
        else
            DrawSun(
                c
                    + new Vector2(
                        scene == DayActivity.Lunch ? 0
                            : scene == DayActivity.Play ? s * .24f
                            : -s * .26f,
                        -s * .28f
                    ),
                s * .08f
            );
        var cat = new Color("e0a05a");
        switch (scene)
        {
            case DayActivity.Wake:
            case DayActivity.Sleep:
                // A bed with the kitten; awake it sits up, asleep it lies with Z over it.
                DrawRect(new Rect2(c.X - s * .34f, c.Y + s * .1f, s * .68f, s * .14f), new Color("8a5a2b"));
                DrawRect(new Rect2(c.X - s * .3f, c.Y + s * .02f, s * .6f, s * .1f), new Color("e8eef7"));
                if (scene == DayActivity.Wake)
                {
                    DrawCircle(c + new Vector2(-s * .12f, -s * .06f), s * .1f, cat);
                    DrawCircle(c + new Vector2(-s * .15f, -s * .08f), s * .015f, Ink);
                    DrawCircle(c + new Vector2(-s * .09f, -s * .08f), s * .015f, Ink);
                }
                else
                {
                    DrawCircle(c + new Vector2(-s * .2f, 0), s * .08f, cat);
                    DrawString(
                        ThemeDB.FallbackFont,
                        c + new Vector2(-s * .05f, -s * .1f),
                        "z Z",
                        HorizontalAlignment.Left,
                        -1,
                        (int)(s * .16f),
                        Colors.White
                    );
                }
                break;
            case DayActivity.School:
                DrawRect(new Rect2(c.X - s * .3f, c.Y - s * .08f, s * .6f, s * .34f), new Color("e7c48f"));
                DrawColoredPolygon(
                    new[]
                    {
                        new Vector2(c.X - s * .36f, c.Y - s * .08f),
                        new Vector2(c.X + s * .36f, c.Y - s * .08f),
                        new Vector2(c.X, c.Y - s * .28f),
                    },
                    new Color("b5523b")
                );
                DrawDial(c + new Vector2(0, -s * .15f), s * .06f, 8, true);
                DrawRect(new Rect2(c.X - s * .06f, c.Y + s * .08f, s * .12f, s * .18f), new Color("6b4426"));
                DrawRect(new Rect2(c.X - s * .24f, c.Y, s * .1f, s * .08f), new Color("bfe3f5"));
                DrawRect(new Rect2(c.X + s * .14f, c.Y, s * .1f, s * .08f), new Color("bfe3f5"));
                break;
            case DayActivity.Lunch:
            case DayActivity.Supper:
                DrawCircle(c + new Vector2(0, s * .1f), s * .22f, Colors.White);
                DrawCircle(
                    c + new Vector2(0, s * .1f),
                    s * .15f,
                    new Color(scene == DayActivity.Lunch ? "e88a3a" : "d9c26a")
                );
                DrawLine(
                    c + new Vector2(-s * .32f, -s * .02f),
                    c + new Vector2(-s * .32f, s * .26f),
                    new Color("c9ccd1"),
                    3,
                    true
                );
                DrawLine(
                    c + new Vector2(s * .32f, -s * .02f),
                    c + new Vector2(s * .32f, s * .26f),
                    new Color("c9ccd1"),
                    3,
                    true
                );
                break;
            case DayActivity.Play:
                DrawRect(new Rect2(c.X - s * .48f, c.Y + s * .22f, s * .96f, s * .1f), new Color("6fae4f"));
                DrawCircle(c + new Vector2(s * .08f, s * .06f), s * .14f, new Color("e2463b"));
                DrawArc(c + new Vector2(s * .08f, s * .06f), s * .14f, -1, 1, 10, Colors.White, 3, true);
                DrawCircle(c + new Vector2(-s * .2f, s * .08f), s * .1f, cat);
                break;
        }
    }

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
