using System;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="SeasonsPicture"/> shows.</summary>
internal enum SeasonsPictureKind
{
    /// <summary>The picture of a lesson of the calendar (<see cref="SeasonsSketch.Number"/> is its index).</summary>
    Lesson,

    /// <summary>The calendar: a wheel of four quarters.</summary>
    Calendar,

    /// <summary>The sign of a season (<see cref="SeasonsSketch.Season"/>).</summary>
    Season,

    /// <summary>The tree of the year in a season's look (<see cref="SeasonsSketch.Season"/>).</summary>
    Tree,

    /// <summary>A thing of the year's basket (<see cref="SeasonsSketch.Thing"/>).</summary>
    Thing,

    /// <summary>An animal (<see cref="SeasonsSketch.Animal"/>).</summary>
    Animal,

    /// <summary>A weather (<see cref="SeasonsSketch.Sky"/>).</summary>
    Sky,

    /// <summary>A piece of clothing (<see cref="SeasonsSketch.Clothes"/>).</summary>
    Clothes,

    /// <summary>A weather for dressing (<see cref="SeasonsSketch.Dress"/>).</summary>
    Dress,

    /// <summary>The house of a day with its dots (<see cref="SeasonsSketch.Number"/>).</summary>
    Day,

    /// <summary>The strip of the seasons with a gap (<see cref="SeasonsSketch.Season"/> first, <see cref="SeasonsSketch.Number"/> the gap).</summary>
    Strip,

    /// <summary>The thermometer, warm or cold (<see cref="SeasonsSketch.Number"/> 1 for warm).</summary>
    Thermometer,

    /// <summary>The wheel with an arrow round it.</summary>
    Round,

    /// <summary>The schoolbag.</summary>
    Schoolbag,

    /// <summary>A season of the whole valley (<see cref="SeasonsSketch.Number"/> as <c>ValleySeason</c>).</summary>
    Valley,

    /// <summary>The green check mark of the wardrobe: the trailer.</summary>
    Load,
}

/// <summary>What a corner panel or a button of the wheel of the year draws.</summary>
internal sealed record SeasonsSketch(SeasonsPictureKind Kind)
{
    public Season Season { get; init; }

    public YearThing Thing { get; init; }

    public WinterAnimal Animal { get; init; }

    public SkyWeather Sky { get; init; }

    public Clothes Clothes { get; init; }

    public DressWeather Dress { get; init; }

    public int Number { get; init; }
}

/// <summary>
/// The pictures of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>), drawn for a child who cannot read: the lessons
/// of the calendar, the signs of the seasons, the tree in its four looks, the things of the year's basket, the animals,
/// the weathers, the clothes, the houses of the week with their dots and the seasons of the valley. Only numbers are
/// written. A picture may be faded and may carry the green stamp of a lesson done.
/// </summary>
public partial class SeasonsPicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Paper = new("fbf6ea");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Bark = new("7a5232");
    private static readonly Color Leaf = new("4f9a3c");
    private static readonly Color Snow = new("f4f7fb");
    private static readonly Color SkyBlue = new("6fa8dc");

    private SeasonsSketch sketch = new(SeasonsPictureKind.Calendar);

    internal SeasonsSketch Sketch
    {
        get => sketch;
        set
        {
            if (sketch != value)
                QueueRedraw();
            sketch = value;
        }
    }

    internal SeasonsPictureKind Kind => sketch.Kind;

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    internal static Color ColorOf(Season season) => new(SeasonsModels.ColorOf(season));

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        var k = Sketch;
        switch (k.Kind)
        {
            case SeasonsPictureKind.Lesson:
                DrawLesson(k.Number, c, s);
                break;
            case SeasonsPictureKind.Calendar:
                DrawWheel(c, s * .38f);
                break;
            case SeasonsPictureKind.Season:
                DrawSeason(k.Season, c, s * .8f);
                break;
            case SeasonsPictureKind.Tree:
                DrawTree(k.Season, c, s);
                break;
            case SeasonsPictureKind.Thing:
                DrawThing(k.Thing, c, s);
                break;
            case SeasonsPictureKind.Animal:
                DrawAnimal(k.Animal, c, s);
                break;
            case SeasonsPictureKind.Sky:
                DrawSky(k.Sky, c, s);
                break;
            case SeasonsPictureKind.Clothes:
                DrawClothes(k.Clothes, c, s);
                break;
            case SeasonsPictureKind.Dress:
                DrawSky(
                    k.Dress switch
                    {
                        DressWeather.Frost => SkyWeather.Snow,
                        DressWeather.Sun => SkyWeather.Sun,
                        DressWeather.Rain => SkyWeather.Rain,
                        _ => SkyWeather.Wind,
                    },
                    c,
                    s
                );
                break;
            case SeasonsPictureKind.Day:
                DrawDay(k.Number, c, s);
                break;
            case SeasonsPictureKind.Strip:
                for (int i = 0; i < 4; i++)
                {
                    var at = c + new Vector2((i - 1.5f) * s * .24f, 0);
                    if (i == k.Number)
                    {
                        DrawRect(
                            new Rect2(at - new Vector2(s * .1f, s * .1f), new Vector2(s * .2f, s * .2f)),
                            Ink,
                            false,
                            3
                        );
                        DrawString(
                            ThemeDB.FallbackFont,
                            at + new Vector2(-s * .03f, s * .05f),
                            "?",
                            fontSize: (int)(s * .14f),
                            modulate: Ink
                        );
                    }
                    else
                        DrawSeason((Season)(((int)k.Season + i) % 4), at, s * .2f);
                }
                break;
            case SeasonsPictureKind.Thermometer:
                DrawThermometer(c, s, k.Number == 1);
                break;
            case SeasonsPictureKind.Round:
                DrawWheel(c, s * .3f);
                DrawArc(c, s * .42f, -Mathf.Pi * .9f, Mathf.Pi * .7f, 32, Ink, Mathf.Max(2, s * .03f));
                DrawArrowHead(
                    c + new Vector2(Mathf.Cos(Mathf.Pi * .7f), Mathf.Sin(Mathf.Pi * .7f)) * s * .42f,
                    new Vector2(-1, -.3f),
                    s * .08f,
                    Ink
                );
                break;
            case SeasonsPictureKind.Schoolbag:
                DrawSchoolbag(c, s);
                break;
            case SeasonsPictureKind.Valley:
                DrawValley((ValleySeason)k.Number, c, s);
                break;
            case SeasonsPictureKind.Load:
                DrawCircle(c, s * .38f, Leaf);
                DrawPolyline(
                    new[]
                    {
                        c + new Vector2(-s * .18f, 0),
                        c + new Vector2(-s * .04f, s * .14f),
                        c + new Vector2(s * .2f, -s * .14f),
                    },
                    Paper,
                    Mathf.Max(3, s * .06f)
                );
                break;
        }
        if (Stamped)
        {
            var at = c + new Vector2(s * .26f, s * .26f);
            DrawCircle(at, s * .16f, Leaf);
            DrawPolyline(
                new[]
                {
                    at + new Vector2(-s * .08f, 0),
                    at + new Vector2(-s * .02f, s * .06f),
                    at + new Vector2(s * .09f, -s * .07f),
                },
                Paper,
                Mathf.Max(2, s * .035f)
            );
        }
    }

    private void DrawLesson(int lesson, Vector2 c, float s)
    {
        switch (lesson)
        {
            case 0:
                for (int i = 0; i < 4; i++)
                    DrawSeason((Season)i, c + new Vector2((i % 2 - .5f) * s * .4f, (i / 2 - .5f) * s * .4f), s * .3f);
                break;
            case 1:
                DrawWheel(c, s * .3f);
                DrawArc(c, s * .4f, -Mathf.Pi * .9f, Mathf.Pi * .7f, 32, Ink, Mathf.Max(2, s * .025f));
                break;
            case 2:
                DrawTree(Season.Spring, c + new Vector2(-s * .2f, 0), s * .6f);
                DrawTree(Season.Autumn, c + new Vector2(s * .2f, 0), s * .6f);
                break;
            case 3:
                DrawAnimal(WinterAnimal.Hedgehog, c + new Vector2(-s * .16f, s * .1f), s * .6f);
                DrawSnowflake(c + new Vector2(s * .22f, -s * .2f), s * .12f, SkyBlue);
                break;
            case 4:
                DrawSky(SkyWeather.Sun, c + new Vector2(-s * .16f, -s * .1f), s * .55f);
                DrawSky(SkyWeather.Rain, c + new Vector2(s * .16f, s * .12f), s * .55f);
                break;
            case 5:
                DrawClothes(Clothes.WinterHat, c + new Vector2(-s * .18f, -s * .14f), s * .5f);
                DrawClothes(Clothes.Scarf, c + new Vector2(s * .16f, -s * .1f), s * .5f);
                DrawClothes(Clothes.Wellies, c + new Vector2(0, s * .2f), s * .5f);
                break;
            case 6:
                for (int i = 0; i < 7; i++)
                    DrawRect(
                        new Rect2(c.X - s * .42f + i * s * .12f, c.Y - s * .1f, s * .1f, s * .2f),
                        new Color(SeasonsModels.DayColors[i])
                    );
                break;
            default:
                DrawWheel(c, s * .34f);
                DrawStar(c, s * .14f, Gold);
                break;
        }
    }

    // ---- The parts ----

    private void DrawWheel(Vector2 c, float r)
    {
        for (int i = 0; i < 4; i++)
        {
            // Spring at the bottom (the gate), the year turning to the left, as the yard is seen from the gate.
            float a0 = Mathf.Pi / 2 + Mathf.Pi / 4 + i * Mathf.Pi / 2;
            var points = new Vector2[10];
            points[0] = c;
            for (int j = 0; j < 9; j++)
            {
                float a = a0 - j * (Mathf.Pi / 2) / 8;
                points[j + 1] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            DrawColoredPolygon(points, ColorOf((Season)i));
            float mid = a0 - Mathf.Pi / 4;
            DrawSeason((Season)i, c + new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * r * .6f, r * .5f);
        }
        DrawArc(c, r, 0, Mathf.Tau, 48, Ink, Mathf.Max(2, r * .04f));
        DrawCircle(c, r * .12f, Bark);
    }

    /// <summary>The sign of a season: a snowdrop, a sun, a maple leaf, a snowflake.</summary>
    private void DrawSeason(Season season, Vector2 c, float s)
    {
        switch (season)
        {
            case Season.Spring:
                DrawLine(c + new Vector2(0, s * .35f), c + new Vector2(0, -s * .1f), Leaf, Mathf.Max(2, s * .06f));
                DrawCircle(c + new Vector2(s * .06f, -s * .16f), s * .14f, Paper);
                DrawArc(c + new Vector2(s * .06f, -s * .16f), s * .14f, 0, Mathf.Tau, 16, new Color("a9b4c0"), 1.5f);
                DrawCircle(c + new Vector2(-s * .1f, s * .15f), s * .08f, Leaf);
                break;
            case Season.Summer:
                DrawSun(c, s * .22f);
                break;
            case Season.Autumn:
                DrawMapleLeaf(c, s * .4f, new Color("e07a2c"));
                break;
            default:
                DrawSnowflake(c, s * .36f, SkyBlue);
                break;
        }
    }

    private void DrawSun(Vector2 c, float r)
    {
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.Tau / 8;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            DrawLine(c + d * r * 1.2f, c + d * r * 1.7f, new Color("f08a2c"), Mathf.Max(2, r * .25f));
        }
        DrawCircle(c, r, new Color("f2c933"));
    }

    private void DrawMapleLeaf(Vector2 c, float r, Color color)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Tau / 10;
            float rr = i % 2 == 0 ? r : r * .45f;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
        }
        DrawColoredPolygon(points, color);
        DrawLine(c, c + new Vector2(0, r * 1.1f), Bark, Mathf.Max(2, r * .1f));
    }

    private void DrawSnowflake(Vector2 c, float r, Color color)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = i * Mathf.Pi / 3;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            DrawLine(c - d, c + d, color, Mathf.Max(2, r * .16f));
        }
        DrawCircle(c, r * .15f, color);
    }

    private void DrawStar(Vector2 c, float r, Color color)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Tau / 10;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * .45f);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawArrowHead(Vector2 at, Vector2 direction, float size, Color color)
    {
        var d = direction.Normalized();
        var side = new Vector2(-d.Y, d.X);
        DrawColoredPolygon(
            new[] { at + d * size, at - d * size * .5f + side * size * .7f, at - d * size * .5f - side * size * .7f },
            color
        );
    }

    private void DrawTree(Season season, Vector2 c, float s)
    {
        var foot = c + new Vector2(0, s * .4f);
        DrawRect(new Rect2(foot.X - s * .05f, foot.Y - s * .38f, s * .1f, s * .38f), Bark);
        var crown = c + new Vector2(0, -s * .1f);
        switch (season)
        {
            case Season.Spring:
                DrawCircle(crown, s * .28f, new Color("9fd36a"));
                for (int i = 0; i < 9; i++)
                    DrawCircle(
                        crown + new Vector2(Mathf.Cos(i * 2.3f), Mathf.Sin(i * 2.3f)) * s * (.08f + (i % 3) * .07f),
                        s * .04f,
                        i % 2 == 0 ? Paper : new Color("f59ac0")
                    );
                break;
            case Season.Summer:
                DrawCircle(crown, s * .3f, new Color("3f8a34"));
                for (int i = 0; i < 6; i++)
                    DrawCircle(
                        crown + new Vector2(Mathf.Cos(i * 1.9f), Mathf.Sin(i * 1.9f)) * s * (.1f + (i % 2) * .1f),
                        s * .045f,
                        new Color("e0433a")
                    );
                break;
            case Season.Autumn:
                DrawCircle(crown + new Vector2(-s * .08f, 0), s * .2f, new Color("e07a2c"));
                DrawCircle(crown + new Vector2(s * .1f, -s * .04f), s * .18f, new Color("f2c933"));
                DrawCircle(crown + new Vector2(0, -s * .14f), s * .15f, new Color("c9482c"));
                for (int i = 0; i < 3; i++)
                    DrawCircle(foot + new Vector2((i - 1) * s * .14f, -s * .02f), s * .04f, new Color("e07a2c"));
                break;
            default:
                foreach (float a in new[] { -2.4f, -1.9f, -1.2f, -.7f })
                {
                    var tip = crown + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .3f;
                    DrawLine(crown + new Vector2(0, s * .1f), tip, Bark, Mathf.Max(2, s * .03f));
                    DrawCircle(tip + new Vector2(0, -s * .02f), s * .04f, Snow);
                }
                DrawRect(new Rect2(c.X - s * .4f, foot.Y - s * .02f, s * .8f, s * .05f), Snow);
                break;
        }
    }

    private void DrawThing(YearThing thing, Vector2 c, float s)
    {
        switch (thing)
        {
            case YearThing.Snowdrop:
                DrawSeason(Season.Spring, c, s * .8f);
                break;
            case YearThing.EasterEgg:
                DrawEllipse(c, new Vector2(s * .22f, s * .3f), new Color("e0609a"));
                DrawRect(new Rect2(c.X - s * .2f, c.Y - s * .04f, s * .4f, s * .08f), new Color("f2c933"));
                break;
            case YearThing.Chick:
                DrawCircle(c + new Vector2(0, s * .08f), s * .22f, new Color("f8dc3a"));
                DrawCircle(c + new Vector2(0, -s * .18f), s * .14f, new Color("f8dc3a"));
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(s * .12f, -s * .2f),
                        c + new Vector2(s * .22f, -s * .16f),
                        c + new Vector2(s * .12f, -s * .13f),
                    },
                    new Color("f08a2c")
                );
                DrawCircle(c + new Vector2(s * .05f, -s * .21f), s * .025f, Ink);
                break;
            case YearThing.Strawberries:
                for (int i = 0; i < 3; i++)
                {
                    var at = c + new Vector2((i - 1) * s * .2f, (i % 2) * s * .08f);
                    DrawColoredPolygon(
                        new[]
                        {
                            at + new Vector2(-s * .1f, -s * .08f),
                            at + new Vector2(s * .1f, -s * .08f),
                            at + new Vector2(0, s * .16f),
                        },
                        new Color("e0433a")
                    );
                    DrawCircle(at + new Vector2(0, -s * .1f), s * .05f, Leaf);
                }
                break;
            case YearThing.IceCream:
                DrawColoredPolygon(
                    new[] { c + new Vector2(-s * .12f, 0), c + new Vector2(s * .12f, 0), c + new Vector2(0, s * .36f) },
                    new Color("e2b06a")
                );
                DrawCircle(c + new Vector2(0, -s * .06f), s * .14f, new Color("f59ac0"));
                DrawCircle(c + new Vector2(0, -s * .22f), s * .11f, new Color("fbf1e0"));
                break;
            case YearThing.Bucket:
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .2f, -s * .14f),
                        c + new Vector2(s * .2f, -s * .14f),
                        c + new Vector2(s * .15f, s * .22f),
                        c + new Vector2(-s * .15f, s * .22f),
                    },
                    new Color("3a74d8")
                );
                DrawArc(c + new Vector2(0, -s * .14f), s * .2f, Mathf.Pi, Mathf.Tau, 12, Ink, 2);
                break;
            case YearThing.Kite:
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(0, -s * .32f),
                        c + new Vector2(s * .2f, -s * .06f),
                        c + new Vector2(0, s * .14f),
                        c + new Vector2(-s * .2f, -s * .06f),
                    },
                    new Color("e0433a")
                );
                DrawPolyline(
                    new[]
                    {
                        c + new Vector2(0, s * .14f),
                        c + new Vector2(s * .06f, s * .24f),
                        c + new Vector2(-s * .04f, s * .32f),
                        c + new Vector2(s * .04f, s * .4f),
                    },
                    Ink,
                    2
                );
                break;
            case YearThing.Pumpkin:
                DrawEllipse(c + new Vector2(0, s * .04f), new Vector2(s * .3f, s * .22f), new Color("f08a2c"));
                DrawRect(new Rect2(c.X - s * .03f, c.Y - s * .26f, s * .06f, s * .1f), new Color("5a7a2e"));
                break;
            case YearThing.Chestnuts:
                for (int i = 0; i < 3; i++)
                {
                    var at = c + new Vector2((i - 1) * s * .2f, (i % 2) * s * .06f);
                    DrawCircle(at, s * .11f, new Color("6b3a1f"));
                    DrawEllipse(at + new Vector2(0, s * .06f), new Vector2(s * .08f, s * .03f), new Color("d9b98a"));
                }
                break;
            case YearThing.Sled:
                DrawRect(new Rect2(c.X - s * .3f, c.Y - s * .06f, s * .56f, s * .08f), new Color("c9482c"));
                DrawPolyline(
                    new[]
                    {
                        c + new Vector2(-s * .3f, s * .12f),
                        c + new Vector2(s * .3f, s * .12f),
                        c + new Vector2(s * .36f, s * .04f),
                    },
                    new Color("8a8f96"),
                    Mathf.Max(2, s * .03f)
                );
                break;
            case YearThing.Snowman:
                DrawCircle(c + new Vector2(0, s * .2f), s * .18f, Snow);
                DrawCircle(c + new Vector2(0, -s * .04f), s * .13f, Snow);
                DrawCircle(c + new Vector2(0, -s * .22f), s * .1f, Snow);
                DrawArc(c + new Vector2(0, s * .2f), s * .18f, 0, Mathf.Tau, 20, new Color("a9b4c0"), 1.5f);
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(0, -s * .24f),
                        c + new Vector2(s * .14f, -s * .21f),
                        c + new Vector2(0, -s * .19f),
                    },
                    new Color("f08a2c")
                );
                break;
            default:
                for (int i = 0; i < 3; i++)
                    DrawColoredPolygon(
                        new[]
                        {
                            c + new Vector2(0, -s * (.36f - i * .14f)),
                            c + new Vector2(s * (.14f + i * .06f), -s * (.12f - i * .14f)),
                            c + new Vector2(-s * (.14f + i * .06f), -s * (.12f - i * .14f)),
                        },
                        new Color("2f6b34")
                    );
                DrawRect(new Rect2(c.X - s * .04f, c.Y + s * .3f, s * .08f, s * .08f), Bark);
                DrawStar(c + new Vector2(0, -s * .38f), s * .07f, Gold);
                break;
        }
    }

    private void DrawEllipse(Vector2 c, Vector2 r, Color color)
    {
        var points = new Vector2[24];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            points[i] = c + new Vector2(Mathf.Cos(a) * r.X, Mathf.Sin(a) * r.Y);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawAnimal(WinterAnimal animal, Vector2 c, float s)
    {
        switch (animal)
        {
            case WinterAnimal.Hedgehog:
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.Pi + i * Mathf.Pi / 6;
                    var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    DrawLine(c + d * s * .15f, c + d * s * .3f, new Color("3a2a1c"), Mathf.Max(2, s * .03f));
                }
                DrawEllipse(c, new Vector2(s * .26f, s * .16f), new Color("6b4a2e"));
                DrawEllipse(c + new Vector2(s * .24f, s * .04f), new Vector2(s * .1f, s * .08f), new Color("d9b98a"));
                DrawCircle(c + new Vector2(s * .33f, s * .05f), s * .025f, Ink);
                break;
            case WinterAnimal.Frog:
                DrawEllipse(c, new Vector2(s * .26f, s * .16f), new Color("5fae3e"));
                foreach (int side in new[] { -1, 1 })
                {
                    DrawCircle(c + new Vector2(side * s * .12f, -s * .14f), s * .07f, new Color("5fae3e"));
                    DrawCircle(c + new Vector2(side * s * .12f, -s * .15f), s * .03f, Ink);
                }
                break;
            case WinterAnimal.Swallow:
            case WinterAnimal.Tit:
            {
                bool tit = animal == WinterAnimal.Tit;
                var back = new Color(tit ? "4f9a3c" : "1f2a4a");
                DrawEllipse(c, new Vector2(s * .22f, s * .14f), back);
                DrawEllipse(
                    c + new Vector2(0, s * .05f),
                    new Vector2(s * .16f, s * .08f),
                    new Color(tit ? "f2c933" : "fbfbf7")
                );
                DrawCircle(c + new Vector2(s * .2f, -s * .08f), s * .1f, tit ? Ink : back);
                if (tit)
                    DrawCircle(c + new Vector2(s * .22f, -s * .07f), s * .045f, Paper);
                else
                    DrawCircle(c + new Vector2(s * .26f, -s * .03f), s * .04f, new Color("c9482c"));
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .18f, -s * .02f),
                        c + new Vector2(-s * .42f, -s * (tit ? .06f : .16f)),
                        c + new Vector2(-s * .34f, 0),
                        c + new Vector2(-s * .42f, s * (tit ? .04f : .12f)),
                    },
                    back
                );
                break;
            }
            case WinterAnimal.Stork:
                DrawLine(
                    c + new Vector2(-s * .04f, s * .1f),
                    c + new Vector2(-s * .04f, s * .4f),
                    new Color("e0433a"),
                    3
                );
                DrawLine(
                    c + new Vector2(s * .04f, s * .1f),
                    c + new Vector2(s * .04f, s * .4f),
                    new Color("e0433a"),
                    3
                );
                DrawEllipse(c, new Vector2(s * .22f, s * .12f), Paper);
                DrawEllipse(c + new Vector2(-s * .1f, -s * .02f), new Vector2(s * .14f, s * .08f), Ink);
                DrawLine(
                    c + new Vector2(s * .14f, -s * .04f),
                    c + new Vector2(s * .2f, -s * .28f),
                    Paper,
                    Mathf.Max(3, s * .05f)
                );
                DrawCircle(c + new Vector2(s * .2f, -s * .3f), s * .06f, Paper);
                DrawLine(
                    c + new Vector2(s * .24f, -s * .3f),
                    c + new Vector2(s * .42f, -s * .26f),
                    new Color("e0433a"),
                    Mathf.Max(2, s * .03f)
                );
                break;
            case WinterAnimal.Deer:
                foreach (float x in new[] { -.14f, -.06f, .08f, .16f })
                    DrawLine(
                        c + new Vector2(x * s, s * .08f),
                        c + new Vector2(x * s, s * .36f),
                        new Color("8a5a32"),
                        Mathf.Max(2, s * .03f)
                    );
                DrawEllipse(c, new Vector2(s * .24f, s * .12f), new Color("a66a3a"));
                DrawLine(
                    c + new Vector2(s * .18f, -s * .04f),
                    c + new Vector2(s * .24f, -s * .24f),
                    new Color("a66a3a"),
                    Mathf.Max(3, s * .06f)
                );
                DrawEllipse(c + new Vector2(s * .28f, -s * .28f), new Vector2(s * .09f, s * .07f), new Color("a66a3a"));
                DrawEllipse(c + new Vector2(s * .22f, -s * .38f), new Vector2(s * .03f, s * .07f), new Color("8a5a32"));
                DrawCircle(c + new Vector2(-s * .22f, -s * .02f), s * .05f, Paper);
                break;
            default:
                DrawEllipse(c + new Vector2(0, s * .06f), new Vector2(s * .22f, s * .16f), new Color("a3907a"));
                DrawCircle(c + new Vector2(s * .16f, -s * .08f), s * .11f, new Color("a3907a"));
                DrawEllipse(c + new Vector2(s * .12f, -s * .3f), new Vector2(s * .04f, s * .14f), new Color("a3907a"));
                DrawEllipse(c + new Vector2(s * .2f, -s * .3f), new Vector2(s * .04f, s * .14f), new Color("a3907a"));
                DrawCircle(c + new Vector2(s * .2f, -s * .1f), s * .022f, Ink);
                DrawCircle(c + new Vector2(-s * .22f, s * .04f), s * .06f, Paper);
                break;
        }
    }

    private void DrawCloud(Vector2 c, float s, Color color)
    {
        DrawCircle(c + new Vector2(-s * .16f, s * .04f), s * .14f, color);
        DrawCircle(c + new Vector2(s * .04f, -s * .04f), s * .18f, color);
        DrawCircle(c + new Vector2(s * .2f, s * .05f), s * .12f, color);
        DrawRect(new Rect2(c.X - s * .16f, c.Y + s * .02f, s * .36f, s * .15f), color);
    }

    private void DrawSky(SkyWeather sky, Vector2 c, float s)
    {
        switch (sky)
        {
            case SkyWeather.Sun:
                DrawSun(c, s * .2f);
                break;
            case SkyWeather.Rain:
                DrawCloud(c + new Vector2(0, -s * .1f), s * .8f, new Color("a9b4c0"));
                for (int i = 0; i < 3; i++)
                    DrawLine(
                        c + new Vector2((i - 1) * s * .14f, s * .12f),
                        c + new Vector2((i - 1) * s * .14f - s * .04f, s * .3f),
                        new Color("3a74d8"),
                        Mathf.Max(2, s * .04f)
                    );
                break;
            case SkyWeather.Wind:
                for (int i = 0; i < 3; i++)
                {
                    float y = (i - 1) * s * .16f;
                    DrawLine(
                        c + new Vector2(-s * .34f, y),
                        c + new Vector2(s * (.2f - i * .06f), y),
                        new Color("3a74d8"),
                        Mathf.Max(2, s * .04f)
                    );
                    DrawArc(
                        c + new Vector2(s * (.2f - i * .06f), y - s * .06f),
                        s * .06f,
                        Mathf.Pi / 2,
                        Mathf.Pi * 2,
                        10,
                        new Color("3a74d8"),
                        Mathf.Max(2, s * .04f)
                    );
                }
                break;
            case SkyWeather.Storm:
                DrawCloud(c + new Vector2(0, -s * .12f), s * .8f, new Color("6b6f76"));
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(s * .02f, s * .04f),
                        c + new Vector2(-s * .1f, s * .24f),
                        c + new Vector2(0, s * .22f),
                        c + new Vector2(-s * .06f, s * .4f),
                        c + new Vector2(s * .12f, s * .16f),
                        c + new Vector2(s * .02f, s * .18f),
                    },
                    new Color("f2c933")
                );
                break;
            default:
                DrawCloud(c + new Vector2(0, -s * .12f), s * .8f, new Color("a9b4c0"));
                for (int i = 0; i < 3; i++)
                    DrawSnowflake(
                        c + new Vector2((i - 1) * s * .18f, s * .22f + (i % 2) * s * .06f),
                        s * .07f,
                        SkyBlue
                    );
                break;
        }
    }

    private void DrawClothes(Clothes clothes, Vector2 c, float s)
    {
        var color = new Color(SeasonsModels.ColorOf(clothes));
        switch (clothes)
        {
            case Clothes.WinterHat:
            case Clothes.Beanie:
                DrawArc(c + new Vector2(0, s * .08f), s * .2f, Mathf.Pi, Mathf.Tau, 16, color, s * .18f);
                DrawRect(
                    new Rect2(c.X - s * .26f, c.Y + s * .06f, s * .52f, s * .08f),
                    clothes == Clothes.WinterHat ? Paper : color.Darkened(.2f)
                );
                if (clothes == Clothes.WinterHat)
                    DrawCircle(c + new Vector2(0, -s * .24f), s * .08f, Paper);
                break;
            case Clothes.Cap:
                DrawArc(c + new Vector2(0, s * .06f), s * .17f, Mathf.Pi, Mathf.Tau, 16, color, s * .15f);
                DrawRect(new Rect2(c.X, c.Y + s * .02f, s * .3f, s * .05f), color.Darkened(.2f));
                break;
            case Clothes.Scarf:
                DrawRect(new Rect2(c.X - s * .3f, c.Y - s * .08f, s * .6f, s * .12f), color);
                DrawRect(new Rect2(c.X + s * .1f, c.Y - s * .02f, s * .1f, s * .3f), color);
                for (int i = 0; i < 3; i++)
                    DrawLine(
                        c + new Vector2(-s * .2f + i * s * .14f, -s * .08f),
                        c + new Vector2(-s * .2f + i * s * .14f, s * .04f),
                        Paper,
                        2
                    );
                break;
            case Clothes.Mittens:
                foreach (int side in new[] { -1, 1 })
                {
                    DrawEllipse(c + new Vector2(side * s * .14f, 0), new Vector2(s * .1f, s * .15f), color);
                    DrawCircle(c + new Vector2(side * s * .24f, -s * .02f), s * .045f, color);
                }
                break;
            case Clothes.Umbrella:
                DrawArc(c, s * .3f, Mathf.Pi, Mathf.Tau, 16, color, s * .1f);
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .34f, 0),
                        c + new Vector2(0, -s * .32f),
                        c + new Vector2(s * .34f, 0),
                    },
                    color
                );
                DrawLine(c, c + new Vector2(0, s * .3f), Bark, Mathf.Max(2, s * .03f));
                DrawArc(c + new Vector2(-s * .05f, s * .3f), s * .05f, 0, Mathf.Pi, 8, Bark, Mathf.Max(2, s * .03f));
                break;
            case Clothes.WinterJacket:
            case Clothes.TShirt:
            case Clothes.Raincoat:
            case Clothes.Hoodie:
            {
                bool longSleeves = clothes != Clothes.TShirt;
                DrawRect(new Rect2(c.X - s * .16f, c.Y - s * .2f, s * .32f, s * .4f), color);
                foreach (int side in new[] { -1, 1 })
                    DrawColoredPolygon(
                        new[]
                        {
                            c + new Vector2(side * s * .16f, -s * .2f),
                            c + new Vector2(side * s * (longSleeves ? .34f : .28f), longSleeves ? s * .16f : -s * .02f),
                            c + new Vector2(side * s * (longSleeves ? .24f : .2f), longSleeves ? s * .18f : 0),
                            c + new Vector2(side * s * .16f, -s * .04f),
                        },
                        color
                    );
                if (clothes is Clothes.Hoodie or Clothes.Raincoat)
                    DrawArc(
                        c + new Vector2(0, -s * .2f),
                        s * .1f,
                        Mathf.Pi,
                        Mathf.Tau,
                        10,
                        color.Darkened(.2f),
                        s * .06f
                    );
                if (clothes == Clothes.WinterJacket)
                    DrawLine(c + new Vector2(0, -s * .2f), c + new Vector2(0, s * .2f), Paper, 2);
                break;
            }
            case Clothes.Shorts:
            case Clothes.Joggers:
            {
                float legs = clothes == Clothes.Shorts ? .14f : .34f;
                DrawRect(new Rect2(c.X - s * .16f, c.Y - s * .2f, s * .32f, s * .08f), color);
                DrawRect(new Rect2(c.X - s * .16f, c.Y - s * .12f, s * .14f, s * legs), color);
                DrawRect(new Rect2(c.X + s * .02f, c.Y - s * .12f, s * .14f, s * legs), color);
                break;
            }
            default:
            {
                bool high = clothes is Clothes.SnowBoots or Clothes.Wellies;
                foreach (int side in new[] { -1, 1 })
                {
                    var at = c + new Vector2(side * s * .14f, 0);
                    if (high)
                        DrawRect(new Rect2(at.X - s * .06f, at.Y - s * .22f, s * .12f, s * .24f), color);
                    DrawEllipse(
                        at + new Vector2(s * .03f, s * .06f),
                        new Vector2(s * .1f, s * .05f),
                        clothes == Clothes.Sandals ? new Color("6b4a2e") : color
                    );
                    if (clothes == Clothes.Sandals)
                        DrawLine(
                            at + new Vector2(-s * .04f, s * .02f),
                            at + new Vector2(s * .08f, s * .02f),
                            color,
                            Mathf.Max(2, s * .03f)
                        );
                }
                break;
            }
        }
    }

    private void DrawDay(int day, Vector2 c, float s)
    {
        var color = new Color(SeasonsModels.DayColors[Mathf.Clamp(day, 0, 6)]);
        DrawRect(new Rect2(c.X - s * .26f, c.Y - s * .06f, s * .52f, s * .36f), Paper);
        DrawColoredPolygon(
            new[]
            {
                c + new Vector2(-s * .32f, -s * .06f),
                c + new Vector2(0, -s * .34f),
                c + new Vector2(s * .32f, -s * .06f),
            },
            color
        );
        DrawRect(new Rect2(c.X - s * .06f, c.Y + s * .1f, s * .12f, s * .2f), Bark);
        for (int i = 0; i <= day; i++)
            DrawCircle(c + new Vector2((i - day / 2f) * s * .07f, s * .02f), s * .028f, color);
    }

    private void DrawThermometer(Vector2 c, float s, bool warm)
    {
        DrawRect(new Rect2(c.X - s * .06f, c.Y - s * .36f, s * .12f, s * .6f), Paper);
        DrawRect(new Rect2(c.X - s * .06f, c.Y - s * .36f, s * .12f, s * .6f), Ink, false, 2);
        float top = warm ? -.3f : .1f;
        DrawRect(new Rect2(c.X - s * .03f, c.Y + s * top, s * .06f, s * (.24f - top)), new Color("e0433a"));
        DrawCircle(c + new Vector2(0, s * .28f), s * .1f, new Color("e0433a"));
        if (warm)
            DrawSun(c + new Vector2(s * .26f, -s * .24f), s * .07f);
        else
            DrawSnowflake(c + new Vector2(s * .26f, -s * .24f), s * .1f, SkyBlue);
    }

    private void DrawSchoolbag(Vector2 c, float s)
    {
        DrawRect(new Rect2(c.X - s * .22f, c.Y - s * .2f, s * .44f, s * .44f), new Color("3a74d8"));
        DrawRect(new Rect2(c.X - s * .22f, c.Y - s * .06f, s * .44f, s * .16f), new Color("f2c933"));
        DrawArc(c + new Vector2(0, -s * .2f), s * .1f, Mathf.Pi, Mathf.Tau, 10, Ink, Mathf.Max(2, s * .03f));
    }

    private void DrawValley(ValleySeason season, Vector2 c, float s)
    {
        var (sky, hill, top) = season switch
        {
            ValleySeason.Spring => ("cfe8ff", "9fd36a", "f59ac0"),
            ValleySeason.Autumn => ("dfe6ec", "c98a4b", "e07a2c"),
            ValleySeason.Winter => ("dfeefc", "eef2f6", "f4f7fb"),
            _ => ("bfe0ff", "5fae3e", "3f8a34"),
        };
        DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .3f, s * .8f, s * .6f), new Color(sky));
        // The hill is the top of a circle, cut at the bottom and the left of the frame, which it would hang out of: the
        // arc above the bottom edge, from where the circle crosses it on the left to where it crosses it on the right.
        var hillPoints = new Vector2[17];
        float rise = Mathf.Asin(.4f);
        for (int i = 0; i < hillPoints.Length; i++)
        {
            float a = Mathf.Pi + rise + i * (Mathf.Pi - 2 * rise) / (hillPoints.Length - 1);
            var p = c + new Vector2(-s * .1f, s * .5f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .5f;
            hillPoints[i] = new Vector2(Mathf.Clamp(p.X, c.X - s * .4f, c.X + s * .4f), p.Y);
        }
        DrawColoredPolygon(hillPoints, new Color(hill));
        DrawRect(new Rect2(c.X - s * .4f, c.Y + s * .14f, s * .8f, s * .16f), new Color(hill));
        DrawRect(new Rect2(c.X + s * .18f, c.Y - s * .02f, s * .04f, s * .14f), Bark);
        DrawCircle(c + new Vector2(s * .2f, -s * .06f), s * .1f, new Color(top));
        if (season == ValleySeason.Winter)
            for (int i = 0; i < 4; i++)
                DrawCircle(c + new Vector2(-s * .3f + i * s * .14f, -s * .2f + (i % 2) * s * .1f), s * .02f, Paper);
        DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .3f, s * .8f, s * .6f), Ink, false, 2);
    }
}
