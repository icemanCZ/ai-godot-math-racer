using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="WastePicture"/> shows.</summary>
internal enum WastePictureKind
{
    /// <summary>A thing of waste: <see cref="WastePicture.Waste"/> and <see cref="WastePicture.Item"/>.</summary>
    Thing,

    /// <summary>The container of <see cref="WastePicture.Waste"/>, in its colour, with its lid.</summary>
    Container,

    /// <summary>A container under the dark green tarp of a row that is still shut.</summary>
    Covered,

    /// <summary>The golden cup of the big clean-up.</summary>
    Cup,

    /// <summary>A stamp of the eco card: a ring in a colour, filled once the pile is in, with a star at the first try.</summary>
    Stamp,
}

/// <summary>
/// The pictures of the collection yard (<c>docs/RECYCLING_PLAN.md</c>), drawn for a child who cannot read: the things of
/// waste, the containers in their colours and the stamps of the eco card.
/// </summary>
public partial class WastePicture : Control
{
    internal WastePictureKind Kind { get; set; }

    internal WasteKind Waste { get; set; }

    internal int Item { get; set; }

    /// <summary>A stamp that is filled (its pile is in), or a cup that is won.</summary>
    internal bool Done { get; set; }

    /// <summary>A filled stamp with a golden star: the pile went in at the first try.</summary>
    internal bool Star { get; set; }

    public override void _Ready() => Resized += QueueRedraw;

    private static Color C(string hex) => new(hex);

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        switch (Kind)
        {
            case WastePictureKind.Thing:
                DrawThing(c, s);
                break;
            case WastePictureKind.Container:
                DrawContainer(c, s, C(RecyclingPlans.Of(Waste).Color));
                break;
            case WastePictureKind.Covered:
                DrawContainer(c, s, C("4d5e3a"));
                break;
            case WastePictureKind.Cup:
                DrawCup(c, s);
                break;
            case WastePictureKind.Stamp:
                DrawStamp(c, s);
                break;
        }
    }

    private void Box(Vector2 c, float w, float h, Color color) =>
        DrawRect(new Rect2(c.X - w / 2, c.Y - h / 2, w, h), color);

    private void Outline(Vector2 c, float w, float h, float width) =>
        DrawRect(new Rect2(c.X - w / 2, c.Y - h / 2, w, h), C("2a2522"), false, width);

    private void DrawContainer(Vector2 c, float s, Color color)
    {
        var dark = color.Darkened(.35f);
        Box(c + new Vector2(0, s * .08f), s * .66f, s * .6f, color);
        Outline(c + new Vector2(0, s * .08f), s * .66f, s * .6f, s * .025f);
        Box(c + new Vector2(0, -s * .26f), s * .74f, s * .1f, dark);
        Box(c + new Vector2(0, s * .08f), s * .66f, s * .06f, dark);
        foreach (float x in new[] { -.2f, .2f })
            DrawCircle(c + new Vector2(x * s, s * .42f), s * .06f, C("2a2c30"));
    }

    private void DrawCup(Vector2 c, float s)
    {
        var gold = Done ? C("f2c230") : C("c9c3b6");
        DrawCircle(c + new Vector2(0, -s * .12f), s * .26f, gold);
        Box(c + new Vector2(0, -s * .26f), s * .56f, s * .28f, gold);
        Box(c + new Vector2(0, s * .18f), s * .1f, s * .2f, gold);
        Box(c + new Vector2(0, s * .32f), s * .4f, s * .08f, gold);
        foreach (int side in new[] { -1, 1 })
            DrawArc(c + new Vector2(side * s * .28f, -s * .18f), s * .1f, 0, Mathf.Tau, 16, gold, s * .04f, true);
        if (Done)
            DrawStar(c + new Vector2(0, -s * .2f), s * .1f, C("fff6c8"));
    }

    private void DrawStamp(Vector2 c, float s)
    {
        var color = C(RecyclingPlans.Of(Waste).Color);
        if (Done)
            DrawCircle(c, s * .4f, color);
        DrawArc(c, s * .4f, 0, Mathf.Tau, 32, Done ? C("2a2522") : C("f4f2ec"), s * .06f, true);
        // A white star with a dark rim, seen on every colour of the stamps, the yellow and the white included.
        if (Star)
        {
            DrawStar(c, s * .3f, C("2a2522"));
            DrawStar(c, s * .22f, C("fffdf2"));
        }
    }

    private void DrawStar(Vector2 c, float r, Color color)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            float radius = i % 2 == 0 ? r : r * .45f;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        DrawColoredPolygon(points, color);
    }

    /// <summary>An upright bottle: a body, a shoulder, a neck and a cap, and a band of label.</summary>
    private void Bottle(Vector2 c, float s, Color body, Color cap, Color? label)
    {
        Box(c + new Vector2(0, s * .12f), s * .26f, s * .5f, body);
        DrawCircle(c + new Vector2(0, -s * .13f), s * .13f, body);
        Box(c + new Vector2(0, -s * .26f), s * .1f, s * .14f, body);
        Box(c + new Vector2(0, -s * .35f), s * .13f, s * .07f, cap);
        if (label is { } band)
            Box(c + new Vector2(0, s * .14f), s * .27f, s * .16f, band);
    }

    private void DrawThing(Vector2 c, float s)
    {
        switch (Waste, Item)
        {
            case (WasteKind.Plastic, 0):
                Bottle(c, s, C("cfe8f2"), C("e0453a"), C("2f6fd0"));
                break;
            case (WasteKind.Plastic, 1):
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .22f, -s * .2f),
                        c + new Vector2(s * .22f, -s * .2f),
                        c + new Vector2(s * .16f, s * .3f),
                        c + new Vector2(-s * .16f, s * .3f),
                    },
                    C("fbfaf5")
                );
                Box(c + new Vector2(0, -s * .22f), s * .5f, s * .07f, C("3fae5a"));
                break;
            case (WasteKind.Plastic, _):
                DrawCircle(c + new Vector2(0, s * .06f), s * .3f, C("f2c230"));
                foreach (int side in new[] { -1, 1 })
                    Box(c + new Vector2(side * s * .14f, -s * .28f), s * .08f, s * .18f, C("f2c230"));
                break;
            case (WasteKind.Paper, 0):
                Box(c, s * .7f, s * .5f, C("e9e6dc"));
                for (int i = 0; i < 4; i++)
                    Box(c + new Vector2(0, -s * .15f + i * s * .1f), s * .56f, s * .03f, C("6a6a6a"));
                break;
            case (WasteKind.Paper, 1):
                Box(c, s * .66f, s * .5f, C("c8a06a"));
                Box(c + new Vector2(0, -s * .2f), s * .66f, s * .04f, C("8a6a3a"));
                Box(c, s * .04f, s * .5f, C("8a6a3a"));
                break;
            case (WasteKind.Paper, _):
                Box(c + new Vector2(-s * .05f, s * .04f), s * .46f, s * .6f, C("4a86d4"));
                Box(c + new Vector2(s * .05f, -s * .04f), s * .46f, s * .6f, C("e05a4a"));
                Box(c + new Vector2(s * .05f, -s * .1f), s * .3f, s * .1f, C("fbfaf5"));
                break;
            case (WasteKind.Glass, 0):
                Box(c + new Vector2(0, s * .08f), s * .4f, s * .5f, C("9fd0a6"));
                Box(c + new Vector2(0, -s * .22f), s * .44f, s * .1f, C("d7b04a"));
                Box(c + new Vector2(-s * .05f, s * .1f), s * .06f, s * .3f, C("4f8a3a"));
                break;
            case (WasteKind.Glass, 1):
                Bottle(c, s, C("2f6b3a"), C("2f6b3a"), null);
                break;
            case (WasteKind.Glass, _):
                Bottle(c + new Vector2(0, s * .05f), s * .8f, C("f0b8b8"), C("fbfaf5"), C("c0303a"));
                break;
            case (WasteKind.Bio, 0):
                DrawCircle(c + new Vector2(-s * .14f, -s * .2f), s * .14f, C("f3e7b5"));
                DrawCircle(c + new Vector2(-s * .14f, s * .02f), s * .1f, C("f3e7b5"));
                DrawCircle(c + new Vector2(-s * .14f, s * .2f), s * .14f, C("f3e7b5"));
                Box(c + new Vector2(-s * .14f, -s * .36f), s * .03f, s * .08f, C("6b4a2a"));
                DrawArc(c + new Vector2(s * .1f, 0), s * .26f, -.9f, 1.2f, 16, C("f2d34a"), s * .1f, true);
                break;
            case (WasteKind.Bio, 1):
                foreach (
                    var (x, y, color) in new[] { (-.15f, -.1f, "6a9a3a"), (.12f, -.14f, "d98a2a"), (0, .14f, "b9442a") }
                )
                {
                    var leaf = c + new Vector2(x * s, y * s);
                    DrawColoredPolygon(
                        new[]
                        {
                            leaf + new Vector2(0, -s * .2f),
                            leaf + new Vector2(s * .12f, 0),
                            leaf + new Vector2(0, s * .2f),
                            leaf + new Vector2(-s * .12f, 0),
                        },
                        C(color)
                    );
                    DrawLine(leaf + new Vector2(0, -s * .18f), leaf + new Vector2(0, s * .18f), C("4a3a1a"), s * .02f);
                }
                break;
            case (WasteKind.Bio, _):
                // Two halves of an egg shell, open at the top with a jagged edge.
                foreach (float x in new[] { -.17f, .17f })
                {
                    var middle = c + new Vector2(x * s, 0);
                    var shell = new System.Collections.Generic.List<Vector2>();
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = i * Mathf.Pi / 12;
                        shell.Add(middle + new Vector2(Mathf.Cos(a) * s * .16f, Mathf.Sin(a) * s * .22f));
                    }
                    for (int i = 0; i < 4; i++)
                        shell.Add(middle + new Vector2(-s * .16f + (i + .5f) * s * .08f, i % 2 == 0 ? -s * .06f : 0));
                    DrawColoredPolygon(shell.ToArray(), C("fbf6ea"));
                }
                break;
            case (WasteKind.Metal, 0):
                Box(c, s * .34f, s * .6f, C("c9ced4"));
                Box(c, s * .35f, s * .26f, C("d9452f"));
                Box(c + new Vector2(0, -s * .31f), s * .3f, s * .04f, C("8a9096"));
                break;
            case (WasteKind.Metal, 1):
                Box(c, s * .46f, s * .52f, C("a7adb3"));
                Box(c, s * .47f, s * .3f, C("e07a3a"));
                for (int i = 0; i < 3; i++)
                    DrawCircle(c + new Vector2((i - 1) * s * .1f, 0), s * .04f, C("f2e0b0"));
                break;
            case (WasteKind.Metal, _):
                DrawCircle(c, s * .3f, C("e6e9ec"));
                DrawArc(c, s * .3f, 0, Mathf.Tau, 24, C("8a9096"), s * .03f, true);
                DrawLine(
                    c + new Vector2(-s * .15f, -s * .1f),
                    c + new Vector2(s * .1f, s * .12f),
                    C("b9bec4"),
                    s * .03f
                );
                break;
            case (WasteKind.Carton, var item):
                var body = item switch
                {
                    0 => C("fbfaf5"),
                    1 => C("f08a2c"),
                    _ => C("8a5a3a"),
                };
                var band = item switch
                {
                    0 => C("4a86d4"),
                    1 => C("5fae62"),
                    _ => C("f2d6a0"),
                };
                Box(c + new Vector2(0, s * .08f), s * .36f, s * .56f, body);
                Box(c + new Vector2(0, s * .12f), s * .37f, s * .2f, band);
                if (item == 1)
                    DrawLine(
                        c + new Vector2(s * .08f, -s * .2f),
                        c + new Vector2(s * .16f, -s * .4f),
                        C("f4f2ec"),
                        s * .04f
                    );
                else
                    DrawColoredPolygon(
                        new[]
                        {
                            c + new Vector2(-s * .18f, -s * .2f),
                            c + new Vector2(0, -s * .36f),
                            c + new Vector2(s * .18f, -s * .2f),
                        },
                        body.Darkened(.1f)
                    );
                if (item == 0)
                    DrawCircle(c + new Vector2(0, s * .12f), s * .07f, C("fbfaf5"));
                break;
            case (WasteKind.Clothes, 0):
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .12f, -s * .3f),
                        c + new Vector2(-s * .38f, -s * .14f),
                        c + new Vector2(-s * .28f, 0),
                        c + new Vector2(-s * .2f, -s * .06f),
                        c + new Vector2(-s * .2f, s * .32f),
                        c + new Vector2(s * .2f, s * .32f),
                        c + new Vector2(s * .2f, -s * .06f),
                        c + new Vector2(s * .28f, 0),
                        c + new Vector2(s * .38f, -s * .14f),
                        c + new Vector2(s * .12f, -s * .3f),
                    },
                    C("e05a4a")
                );
                break;
            case (WasteKind.Clothes, 1):
                foreach (float y in new[] { -.12f, .14f })
                {
                    Box(c + new Vector2(-s * .06f, y * s), s * .4f, s * .14f, C("4a86d4"));
                    Box(c + new Vector2(s * .14f, (y - .06f) * s), s * .14f, s * .14f, C("4a86d4"));
                    Box(c + new Vector2(-s * .02f, (y + .07f) * s), s * .5f, s * .04f, C("f4f2ec"));
                }
                break;
            case (WasteKind.Clothes, _):
                foreach (int side in new[] { -1, 1 })
                    DrawCircle(c + new Vector2(side * s * .16f, -s * .3f), s * .08f, C("a5734a"));
                DrawCircle(c + new Vector2(0, -s * .16f), s * .18f, C("a5734a"));
                DrawCircle(c + new Vector2(0, s * .18f), s * .22f, C("a5734a"));
                DrawCircle(c + new Vector2(0, -s * .1f), s * .07f, C("e8c9a0"));
                foreach (int side in new[] { -1, 1 })
                    DrawCircle(c + new Vector2(side * s * .07f, -s * .2f), s * .025f, C("2a2522"));
                break;
        }
    }
}
