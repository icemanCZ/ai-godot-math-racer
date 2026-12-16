using System;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="MusicPicture"/> shows.</summary>
internal enum MusicPictureKind
{
    /// <summary>The picture of a lesson of the card (<see cref="MusicSketch.Number"/> is its index).</summary>
    Lesson,

    /// <summary>The card of music: a sheet with notes.</summary>
    Card,

    /// <summary>An ear: listen.</summary>
    Ear,

    /// <summary>The bird up and the bear down (<see cref="MusicSketch.Number"/>: 0 the bear, 1 the bird, 2 both).</summary>
    HighLow,

    /// <summary>A singing animal (<see cref="MusicSketch.Animal"/>) between the bird and the bear.</summary>
    Animal,

    /// <summary>Three notes and the three ways: up, the same, down.</summary>
    Way,

    /// <summary>The big drum and the nest: loud and quiet.</summary>
    Loud,

    /// <summary>
    /// The tortoise, the heart and the hare with a needle at the car's speed (<see cref="MusicSketch.Number"/> is ten
    /// times the speed, or −1 for no needle).
    /// </summary>
    Tempo,

    /// <summary>The dots of a rhythm (<see cref="MusicSketch.Rhythm"/>), the first <see cref="MusicSketch.Number"/> lit.</summary>
    Rhythm,

    /// <summary>The band (<see cref="MusicSketch.Number"/>: 0 who plays deepest, 1 highest, −1 listen for one).</summary>
    Band,

    /// <summary>The tones of a tune as coloured bars (<see cref="MusicSketch.Rhythm"/>), the first played ticked.</summary>
    Tune,

    /// <summary>A song (<see cref="MusicSketch.Song"/>) by its picture.</summary>
    Song,
}

/// <summary>What a corner panel or a button of the music glade draws.</summary>
internal sealed record MusicSketch(MusicPictureKind Kind)
{
    public int Number { get; init; }

    public SingingAnimal Animal { get; init; }

    public MusicSong Song { get; init; }

    public int[] Rhythm { get; init; } = [];

    /// <summary>The tones of a tune are not shown, only how many there are.</summary>
    public bool Hidden { get; init; }

    /// <summary>The tune is the beginning of a known song, whose picture is shown too.</summary>
    public bool Known { get; init; }

    public bool Equals(MusicSketch? other) =>
        other is not null
        && Kind == other.Kind
        && Number == other.Number
        && Animal == other.Animal
        && Song == other.Song
        && Hidden == other.Hidden
        && Known == other.Known
        && Rhythm.AsSpan().SequenceEqual(other.Rhythm);

    public override int GetHashCode() => HashCode.Combine(Kind, Number, Animal, Song, Rhythm.Length, Hidden, Known);
}

/// <summary>
/// The pictures of the music glade (<c>docs/MUSIC_PLAN.md</c>), drawn for a child who cannot read: the lessons of the
/// card, the bird up high and the bear down low, the singing animals, the ways of a tune, the drum and the nest, the
/// tortoise and the hare, the dots of a rhythm, the band, the coloured tones of a tune and the songs. Nothing is
/// written but a question mark. A picture may be faded and may carry the green stamp of a lesson done.
/// </summary>
public partial class MusicPicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Paper = new("fbf6ea");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Brown = new("8a5a32");
    private static readonly Color Blue = new("3f8fd1");
    private static readonly Color Green = new("5fae3e");
    private static readonly Color Red = new("d23b37");
    private static readonly Color Pink = new("e7a7b0");

    private MusicSketch sketch = new(MusicPictureKind.Card);

    internal MusicSketch Sketch
    {
        get => sketch;
        set
        {
            if (sketch != value)
                QueueRedraw();
            sketch = value;
        }
    }

    internal MusicPictureKind Kind => sketch.Kind;

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    public override void _Ready()
    {
        Resized += QueueRedraw;
        if (Faded)
            Modulate = new Color(1, 1, 1, .35f);
    }

    private static Color BarColor(int tone) => new(ToneStairs.BarColors[Math.Clamp(tone, 0, 7)]);

    public override void _Draw()
    {
        float s = Mathf.Min(Size.X, Size.Y);
        var c = Size / 2;
        var k = Sketch;
        switch (k.Kind)
        {
            case MusicPictureKind.Lesson:
                DrawLesson(k.Number, c, s);
                break;
            case MusicPictureKind.Card:
                DrawCard(c, s);
                break;
            case MusicPictureKind.Ear:
                DrawEar(c, s);
                break;
            case MusicPictureKind.HighLow:
                DrawStairs(c, s * .9f);
                if (k.Number != 0)
                    DrawBird(c + new Vector2(s * .3f, -s * .3f), s * .3f);
                if (k.Number != 1)
                    DrawBear(c + new Vector2(-s * .32f, s * .26f), s * .3f);
                break;
            case MusicPictureKind.Animal:
                DrawAnimal(k.Animal, c, s * .55f);
                DrawArrow(c + new Vector2(s * .4f, s * .1f), c + new Vector2(s * .4f, -s * .3f), s);
                DrawArrow(c + new Vector2(-s * .4f, -s * .1f), c + new Vector2(-s * .4f, s * .3f), s);
                break;
            case MusicPictureKind.Way:
                DrawWays(c, s);
                break;
            case MusicPictureKind.Loud:
                DrawDrum(c + new Vector2(-s * .24f, 0), s * .5f);
                DrawNest(c + new Vector2(s * .28f, s * .05f), s * .36f);
                break;
            case MusicPictureKind.Tempo:
                DrawTempo(c, s, k.Number);
                break;
            case MusicPictureKind.Rhythm:
                DrawRhythm(k.Rhythm, k.Number, c, s);
                break;
            case MusicPictureKind.Band:
                DrawBand(c, s, k.Number);
                break;
            case MusicPictureKind.Tune:
                DrawTune(k, c, s);
                break;
            case MusicPictureKind.Song:
                DrawSong(k.Song, c, s);
                break;
        }
        if (Stamped)
        {
            var at = new Vector2(Size.X - s * .2f, Size.Y - s * .2f);
            DrawCircle(at, s * .17f, new Color("3fa34d"));
            DrawPolyline(
                new[] { At(at, s, -.08f, 0), At(at, s, -.02f, .06f), At(at, s, .09f, -.07f) },
                Paper,
                Mathf.Max(2, s * .04f)
            );
        }
    }

    private static float Line(float s) => Mathf.Max(2, s * .03f);

    /// <summary>A point <paramref name="x"/>, <paramref name="y"/> sizes of the picture from <paramref name="c"/>.</summary>
    private static Vector2 At(Vector2 c, float s, float x, float y) => c + new Vector2(x * s, y * s);

    private void DrawLesson(int lesson, Vector2 c, float s)
    {
        DrawCircle(c, s * .46f, Paper);
        DrawArc(c, s * .46f, 0, Mathf.Tau, 40, BarColor(lesson), Line(s) * 1.5f);
        switch (lesson)
        {
            case 0:
                DrawBird(c + new Vector2(s * .14f, -s * .2f), s * .3f);
                DrawBear(c + new Vector2(-s * .14f, s * .18f), s * .3f);
                break;
            case 1:
                for (int i = 0; i < 3; i++)
                    DrawNote(c + new Vector2((i - 1) * s * .22f, s * .12f - i * s * .14f), s * .3f, BarColor(i * 3));
                break;
            case 2:
                DrawDrum(c + new Vector2(-s * .12f, 0), s * .42f);
                DrawNest(c + new Vector2(s * .22f, s * .12f), s * .26f);
                break;
            case 3:
                DrawTortoise(c + new Vector2(-s * .16f, s * .1f), s * .28f);
                DrawHare(c + new Vector2(s * .16f, 0), s * .3f);
                break;
            case 4:
                DrawRhythm(new[] { 2, 2, 1, 1, 2 }, 0, c, s * .9f);
                break;
            case 5:
                DrawTrumpet(c + new Vector2(0, -s * .1f), s * .5f);
                DrawTriangle(c + new Vector2(0, s * .2f), s * .26f);
                break;
            case 6:
                for (int i = 0; i < 4; i++)
                    DrawRect(
                        new Rect2(At(c, s, (i - 2) * .18f + .02f, -.05f * i), new Vector2(s * .14f, s * .2f)),
                        BarColor(new[] { 0, 2, 4, 2 }[i] * 2 % 8)
                    );
                break;
            default:
                DrawShell(c, s);
                break;
        }
    }

    private void DrawCard(Vector2 c, float s)
    {
        DrawRect(new Rect2(c - new Vector2(s * .3f, s * .38f), new Vector2(s * .6f, s * .76f)), Paper);
        DrawRect(new Rect2(c - new Vector2(s * .3f, s * .38f), new Vector2(s * .6f, s * .76f)), Ink, false, Line(s));
        for (int i = 0; i < 4; i++)
            DrawLine(At(c, s, -.24f, -.2f + i * .1f), At(c, s, .24f, -.2f + i * .1f), Ink, 1);
        DrawNote(c + new Vector2(-s * .1f, -s * .02f), s * .3f, BarColor(0));
        DrawNote(c + new Vector2(s * .1f, -s * .12f), s * .3f, BarColor(5));
    }

    private void DrawEar(Vector2 c, float s)
    {
        DrawCircle(c, s * .3f, new Color("f3c7a0"));
        DrawCircle(c + new Vector2(s * .05f, s * .05f), s * .17f, new Color("e0a880"));
        DrawArc(c, s * .3f, -Mathf.Pi * .8f, Mathf.Pi * .5f, 24, Ink, Line(s));
        for (int i = 1; i <= 3; i++)
            DrawArc(c + new Vector2(s * .36f, 0), s * .08f * i, -.7f, .7f, 10, Blue, Line(s));
    }

    private void DrawStairs(Vector2 c, float s)
    {
        for (int i = 0; i < 8; i++)
        {
            var at = c + new Vector2(-s * .4f + i * s * .1f, s * .3f - i * s * .08f);
            DrawRect(new Rect2(at, new Vector2(s * .09f, s * .06f)), BarColor(i));
        }
    }

    private void DrawBird(Vector2 c, float s)
    {
        DrawCircle(c, s * .3f, Blue);
        DrawCircle(c + new Vector2(s * .08f, s * .08f), s * .18f, Gold);
        DrawCircle(c + new Vector2(s * .1f, -s * .08f), s * .05f, Ink);
        DrawColoredPolygon(
            new[] { At(c, s, .26f, -.05f), At(c, s, .46f, 0), At(c, s, .26f, .05f) },
            new Color("f08a24")
        );
    }

    private void DrawBear(Vector2 c, float s)
    {
        DrawCircle(c + new Vector2(-s * .22f, -s * .22f), s * .12f, Brown);
        DrawCircle(c + new Vector2(s * .22f, -s * .22f), s * .12f, Brown);
        DrawCircle(c, s * .32f, Brown);
        DrawCircle(c + new Vector2(0, s * .1f), s * .14f, new Color("c79a68"));
        DrawCircle(c + new Vector2(0, s * .06f), s * .05f, Ink);
        DrawCircle(c + new Vector2(-s * .12f, -s * .08f), s * .04f, Ink);
        DrawCircle(c + new Vector2(s * .12f, -s * .08f), s * .04f, Ink);
    }

    private void DrawAnimal(SingingAnimal animal, Vector2 c, float s)
    {
        var (fur, ears) = animal switch
        {
            SingingAnimal.Mouse => (new Color("a9a4a0"), true),
            SingingAnimal.Chick => (new Color("f5d63c"), false),
            SingingAnimal.Bird => (Blue, false),
            SingingAnimal.Cow => (new Color("fbfbf7"), true),
            SingingAnimal.Bear => (Brown, true),
            _ => (Green, false),
        };
        if (animal == SingingAnimal.Bird)
        {
            DrawBird(c, s);
            return;
        }
        if (animal == SingingAnimal.Bear)
        {
            DrawBear(c, s);
            return;
        }
        if (ears)
            foreach (int side in new[] { -1, 1 })
                DrawCircle(At(c, s, side * .26f, -.24f), s * .13f, animal == SingingAnimal.Mouse ? Pink : fur);
        DrawCircle(c, s * .32f, fur);
        DrawArc(c, s * .32f, 0, Mathf.Tau, 24, Ink, 1.5f);
        if (animal == SingingAnimal.Cow)
        {
            DrawCircle(c + new Vector2(s * .12f, -s * .14f), s * .08f, Ink);
            DrawCircle(c + new Vector2(0, s * .14f), s * .14f, new Color("e7a7b0"));
        }
        if (animal == SingingAnimal.Chick)
            DrawColoredPolygon(
                new[] { At(c, s, -.06f, .04f), At(c, s, .06f, .04f), At(c, s, 0, .14f) },
                new Color("f08a24")
            );
        if (animal == SingingAnimal.Frog)
        {
            DrawCircle(c + new Vector2(-s * .16f, -s * .26f), s * .1f, Green);
            DrawCircle(c + new Vector2(s * .16f, -s * .26f), s * .1f, Green);
            DrawArc(c + new Vector2(0, s * .06f), s * .16f, .3f, Mathf.Pi - .3f, 12, Ink, Line(s));
        }
        DrawCircle(c + new Vector2(-s * .12f, -s * .06f), s * .04f, Ink);
        DrawCircle(c + new Vector2(s * .12f, -s * .06f), s * .04f, Ink);
    }

    private void DrawArrow(Vector2 from, Vector2 to, float s)
    {
        DrawLine(from, to, Ink, Line(s));
        var way = (to - from).Normalized();
        var side = new Vector2(-way.Y, way.X);
        var back = to - way * s * .04f;
        DrawColoredPolygon(new[] { to + way * s * .06f, back + side * s * .05f, back - side * s * .05f }, Ink);
    }

    private void DrawNote(Vector2 c, float s, Color color)
    {
        DrawCircle(c, s * .14f, color);
        DrawArc(c, s * .14f, 0, Mathf.Tau, 16, Ink, 1.5f);
        DrawLine(c + new Vector2(s * .13f, 0), c + new Vector2(s * .13f, -s * .42f), Ink, Line(s));
    }

    private void DrawWays(Vector2 c, float s)
    {
        float w = s * .28f;
        DrawArrow(c + new Vector2(-w * 1.2f, s * .2f), c + new Vector2(-w * .6f, -s * .25f), s);
        DrawArrow(c + new Vector2(-w * .25f, 0), c + new Vector2(w * .35f, 0), s);
        DrawArrow(c + new Vector2(w * .7f, -s * .25f), c + new Vector2(w * 1.25f, s * .2f), s);
    }

    private void DrawDrum(Vector2 c, float s)
    {
        DrawRect(new Rect2(c - new Vector2(s * .32f, s * .2f), new Vector2(s * .64f, s * .44f)), Red);
        DrawCircle(c + new Vector2(0, -s * .2f), s * .32f, Paper);
        DrawArc(c + new Vector2(0, -s * .2f), s * .32f, 0, Mathf.Tau, 24, Ink, Line(s));
        DrawLine(c + new Vector2(-s * .3f, -s * .2f), c + new Vector2(s * .3f, s * .2f), Gold, Line(s));
        DrawLine(c + new Vector2(s * .3f, -s * .2f), c + new Vector2(-s * .3f, s * .2f), Gold, Line(s));
    }

    private void DrawNest(Vector2 c, float s)
    {
        DrawCircle(c, s * .4f, new Color("8a6a42"));
        for (int i = 0; i < 3; i++)
        {
            var head = c + new Vector2((i - 1) * s * .22f, -s * .22f);
            DrawCircle(head, s * .13f, new Color("3a3438"));
            var beak = new[] { At(head, s, -.05f, -.1f), At(head, s, .05f, -.1f), At(head, s, 0, -.24f) };
            DrawColoredPolygon(beak, Gold);
        }
    }

    private void DrawTortoise(Vector2 c, float s)
    {
        DrawCircle(c + new Vector2(s * .36f, s * .05f), s * .13f, new Color("b9c486"));
        DrawCircle(c, s * .32f, new Color("7a9a3c"));
        DrawCircle(c, s * .2f, new Color("9cbc52"));
        DrawCircle(c + new Vector2(s * .4f, 0), s * .03f, Ink);
    }

    private void DrawHare(Vector2 c, float s)
    {
        var fur = new Color("b08a5c");
        DrawCircle(c + new Vector2(-s * .1f, s * .1f), s * .26f, fur);
        DrawCircle(c + new Vector2(s * .2f, -s * .1f), s * .16f, fur);
        DrawRect(new Rect2(c + new Vector2(s * .14f, -s * .5f), new Vector2(s * .08f, s * .3f)), fur);
        DrawRect(new Rect2(c + new Vector2(s * .26f, -s * .46f), new Vector2(s * .08f, s * .28f)), fur);
        DrawCircle(c + new Vector2(s * .26f, -s * .12f), s * .03f, Ink);
    }

    private void DrawTempo(Vector2 c, float s, int tenths)
    {
        var dial = c + new Vector2(0, s * .25f);
        float r = s * .42f;
        DrawArc(dial, r, Mathf.Pi, Mathf.Tau, 32, Ink, Line(s));
        DrawTortoise(dial + new Vector2(-r * .8f, -r * .25f), s * .22f);
        DrawCircle(dial + new Vector2(0, -r * .8f), s * .07f, Red);
        DrawHare(dial + new Vector2(r * .8f, -r * .2f), s * .22f);
        if (tenths < 0)
            return;
        float speed = tenths / 10f;
        float t = Mathf.Clamp(speed / (MusicPlans.FastAbove + 3), 0, 1);
        float a = Mathf.Pi + t * Mathf.Pi;
        DrawLine(dial, dial + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .8f, Red, Line(s) * 1.4f);
        DrawCircle(dial, s * .04f, Ink);
    }

    private void DrawRhythm(int[] rhythm, int lit, Vector2 c, float s)
    {
        if (rhythm.Length == 0)
        {
            DrawEar(c, s);
            return;
        }
        int total = 0;
        foreach (int beat in rhythm)
            total += beat;
        float width = s * .9f,
            x = c.X - width / 2;
        for (int i = 0; i < rhythm.Length; i++)
        {
            float step = width * rhythm[i] / total;
            var at = new Vector2(x + Mathf.Min(step, width * 2 / total) / 2, c.Y);
            float r = rhythm[i] == 2 ? s * .08f : s * .05f;
            DrawCircle(at, r, i < lit ? Gold : Ink);
            x += step;
        }
    }

    private void DrawTrumpet(Vector2 c, float s)
    {
        DrawRect(new Rect2(c - new Vector2(s * .4f, s * .04f), new Vector2(s * .6f, s * .08f)), Gold);
        DrawColoredPolygon(
            new[] { At(c, s, .2f, -.04f), At(c, s, .45f, -.18f), At(c, s, .45f, .18f), At(c, s, .2f, .04f) },
            Gold
        );
    }

    private void DrawTriangle(Vector2 c, float s)
    {
        var top = c + new Vector2(0, -s * .4f);
        var left = c + new Vector2(-s * .35f, s * .3f);
        var right = c + new Vector2(s * .35f, s * .3f);
        DrawPolyline(new[] { left, top, right }, new Color("8a8f96"), Line(s) * 1.4f);
    }

    private void DrawBass(Vector2 c, float s)
    {
        DrawCircle(c + new Vector2(0, s * .15f), s * .26f, new Color("a0582c"));
        DrawCircle(c + new Vector2(0, -s * .1f), s * .2f, new Color("a0582c"));
        DrawRect(new Rect2(c + new Vector2(-s * .03f, -s * .55f), new Vector2(s * .06f, s * .5f)), Ink);
    }

    private void DrawBand(Vector2 c, float s, int ask)
    {
        DrawDrum(c + new Vector2(-s * .36f, s * .12f), s * .3f);
        DrawTriangle(c + new Vector2(-s * .1f, -s * .12f), s * .22f);
        DrawTrumpet(c + new Vector2(s * .1f, s * .22f), s * .3f);
        DrawBass(c + new Vector2(s * .36f, 0), s * .38f);
        if (ask < 0)
        {
            DrawEar(c + new Vector2(0, -s * .3f), s * .3f);
            return;
        }
        // The arrow shows which end of the band is asked: down to the deepest, up to the highest.
        DrawArrow(At(c, s, 0, ask == 0 ? -.25f : .1f), At(c, s, 0, ask == 0 ? .1f : -.3f), s);
    }

    private void DrawTune(MusicSketch k, Vector2 c, float s)
    {
        int count = k.Rhythm.Length;
        if (count == 0)
            return;
        float step = s * 1.1f / Mathf.Max(count, 4);
        float left = c.X - step * (count - 1) / 2;
        var top = k.Known ? c.Y + s * .1f : c.Y;
        if (k.Known)
            DrawSong(k.Song, new Vector2(c.X, c.Y - s * .26f), s * .5f);
        for (int i = 0; i < count; i++)
        {
            var at = new Vector2(left + i * step, top);
            var color = k.Hidden && i >= k.Number ? new Color("c9c6be") : BarColor(k.Rhythm[i]);
            float height = s * .12f + (k.Hidden ? 3 : k.Rhythm[i]) * s * .025f;
            DrawRect(new Rect2(at - new Vector2(step * .38f, height / 2), new Vector2(step * .76f, height)), color);
            if (i < k.Number)
                DrawCircle(at + new Vector2(0, -height / 2 - s * .06f), s * .04f, new Color("3fa34d"));
        }
    }

    private void DrawShell(Vector2 c, float s)
    {
        DrawArc(c + new Vector2(0, s * .2f), s * .38f, Mathf.Pi, Mathf.Tau, 24, new Color("c0396b"), s * .1f);
        DrawRect(new Rect2(c + new Vector2(-s * .38f, s * .2f), new Vector2(s * .76f, s * .06f)), Brown);
        for (int i = 0; i < 3; i++)
            DrawStar(c + new Vector2((i - 1) * s * .24f, -s * .02f), s * .07f, Gold);
    }

    private void DrawStar(Vector2 c, float r, Color color)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * .45f);
        }
        DrawColoredPolygon(points, color);
    }

    /// <summary>The picture of a song: the moon, the dancing hare, the bell, the star, the sun and the cuckoo.</summary>
    private void DrawSong(MusicSong song, Vector2 c, float s)
    {
        switch (song)
        {
            case MusicSong.Lullaby:
                DrawCircle(c, s * .3f, Gold);
                DrawCircle(c + new Vector2(s * .12f, -s * .08f), s * .26f, new Color("3c3a5a"));
                DrawStar(c + new Vector2(s * .3f, s * .2f), s * .06f, Gold);
                break;
            case MusicSong.Polka:
                DrawHare(c, s * .7f);
                DrawNote(c + new Vector2(-s * .3f, s * .1f), s * .4f, Red);
                break;
            case MusicSong.Kubo:
                DrawColoredPolygon(
                    new[] { At(c, s, -.1f, -.3f), At(c, s, .1f, -.3f), At(c, s, .28f, .18f), At(c, s, -.28f, .18f) },
                    Gold
                );
                DrawCircle(c + new Vector2(0, s * .24f), s * .07f, Brown);
                break;
            case MusicSong.Star:
                DrawStar(c, s * .36f, Gold);
                break;
            case MusicSong.Joy:
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.Tau / 8;
                    DrawLine(c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s * .4f, new Color("f08a24"), Line(s));
                }
                DrawCircle(c, s * .24f, Gold);
                DrawArc(c + new Vector2(0, s * .02f), s * .12f, .3f, Mathf.Pi - .3f, 12, Ink, Line(s));
                break;
            default:
                DrawRect(new Rect2(c - new Vector2(s * .26f, s * .2f), new Vector2(s * .52f, s * .5f)), Brown);
                DrawColoredPolygon(new[] { At(c, s, -.34f, -.2f), At(c, s, 0, -.44f), At(c, s, .34f, -.2f) }, Red);
                DrawBird(c + new Vector2(0, 0), s * .3f);
                break;
        }
    }
}
