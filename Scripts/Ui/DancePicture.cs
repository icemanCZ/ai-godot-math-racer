using System;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="DancePicture"/> shows.</summary>
internal enum DancePictureKind
{
    /// <summary>Lesson 1: a heart and a pencil with a balloon between them.</summary>
    Sides,

    /// <summary>Lesson 2: a left and a right shoe.</summary>
    Shoes,

    /// <summary>Lesson 3: three boards in a row with an arrow to the right.</summary>
    Row,

    /// <summary>Lesson 4: the mirror with a shoe on each side of it.</summary>
    Mirror,

    /// <summary>Lesson 5: three cards of dance steps.</summary>
    Steps,

    /// <summary>Lesson 6: two faces looking at each other.</summary>
    Face,

    /// <summary>Lesson 7: the pup and a card.</summary>
    Program,

    /// <summary>Lesson 8: the great ball, lanterns over the stage.</summary>
    Ball,

    /// <summary>The free dances: the pup and a flower.</summary>
    Free,

    /// <summary>The dance card.</summary>
    Card,

    /// <summary>A side: the heart (<see cref="DanceSketch.Side"/> heart) or the pencil.</summary>
    Side,

    /// <summary>A thing of the trailer (<see cref="DanceSketch.Thing"/>, with its number and whether it is turned).</summary>
    Thing,

    /// <summary>A strip of cards (<see cref="DanceSketch.Cards"/>) with the first <see cref="DanceSketch.Done"/> danced.</summary>
    Strip,

    /// <summary>The bench of five guests with the one to count to (<see cref="DanceSketch.Number"/>) from a side.</summary>
    Seats,

    /// <summary>The six boards: the pictures of a story or the numbers with gaps.</summary>
    Boards,

    /// <summary>The dance floor from above with the pup, the flower and the pots.</summary>
    Floor,

    /// <summary>One card (<see cref="DanceSketch.Card"/>).</summary>
    OneCard,

    /// <summary>The green "go".</summary>
    Go,

    /// <summary>A card taken back: an arrow back.</summary>
    Undo,

    /// <summary>The dancer, looking at the car (<see cref="DanceSketch.Facing"/>) or with her back to it.</summary>
    Dancer,
}

/// <summary>What a corner panel, the card or the panel of the strip draws: a kind and what it is drawn for.</summary>
internal sealed record DanceSketch(DancePictureKind Kind)
{
    public DanceSide Side { get; init; }

    public DanceThing Thing { get; init; }

    public int Number { get; init; }

    public bool Mirrored { get; init; }

    public DanceCard Card { get; init; }

    public DanceCard[] Cards { get; init; } = Array.Empty<DanceCard>();

    public int Done { get; init; }

    /// <summary>How many places the strip has (empty ones are drawn as frames).</summary>
    public int Slots { get; init; }

    public bool FromLeft { get; init; } = true;

    public bool Facing { get; init; }

    public int Story { get; init; } = -1;

    public int[] Numbers { get; init; } = Array.Empty<int>();

    /// <summary>The pup on the floor: its tile and facing, the flower and the pots (−1 none).</summary>
    public int PupTile { get; init; } = -1;

    public int PupFacing { get; init; }

    public int Goal { get; init; } = -1;

    public int[] Pots { get; init; } = Array.Empty<int>();

    public override int GetHashCode() => HashCode.Combine(Kind, Side, Thing, Number, Card, Done, PupTile, Goal);

    public bool Equals(DanceSketch? other) =>
        other != null
        && other.Kind == Kind
        && other.Side == Side
        && other.Thing == Thing
        && other.Number == Number
        && other.Mirrored == Mirrored
        && other.Card == Card
        && other.Done == Done
        && other.Slots == Slots
        && other.FromLeft == FromLeft
        && other.Facing == Facing
        && other.Story == Story
        && other.PupTile == PupTile
        && other.PupFacing == PupFacing
        && other.Goal == Goal
        && Cards.SequenceEqual(other.Cards)
        && Numbers.SequenceEqual(other.Numbers)
        && Pots.SequenceEqual(other.Pots);
}

/// <summary>
/// The pictures of the dance meadow (<c>docs/DANCE_PLAN.md</c>), drawn for a child who cannot read: the lessons of the
/// dance card, the red heart of the left and the yellow pencil of the right, the cards of dance steps (straight on, a
/// turn to the heart, a turn to the pencil), the shoes and gloves in their left and right forms, the boards, the bench of
/// guests and the floor seen from above with the pup. Only numbers are written. A picture may be faded and may carry the
/// green stamp of a lesson done.
/// </summary>
public partial class DancePicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Paper = new("fbf6ea");
    private static readonly Color Heart = new("e0433a");
    private static readonly Color Pencil = new("f2c933");
    private static readonly Color Wood = new("b07a45");
    private static readonly Color Body = new("7cc24a");
    private static readonly Color Pink = new("f59ac0");
    private static readonly Color Leather = new("8a4b2a");

    private DanceSketch sketch = new(DancePictureKind.Card);

    internal DanceSketch Sketch
    {
        get => sketch;
        set
        {
            if (sketch != value)
                QueueRedraw();
            sketch = value;
        }
    }

    internal DancePictureKind Kind
    {
        get => sketch.Kind;
        set => Sketch = new DanceSketch(value);
    }

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="DanceLessonKind"/>.</summary>
    internal static DancePictureKind OfLesson(int lesson) =>
        lesson is >= 0 and <= (int)DanceLessonKind.Free ? (DancePictureKind)lesson : DancePictureKind.Card;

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
        var k = Sketch;
        switch (k.Kind)
        {
            case DancePictureKind.Sides:
                DrawHeart(c + new Vector2(-s * .26f, 0), s * .2f);
                DrawPencil(c + new Vector2(s * .28f, 0), s * .36f);
                DrawBalloon(c + new Vector2(0, -s * .1f), s * .14f, new Color("3a74d8"));
                break;
            case DancePictureKind.Shoes:
                DrawShoe(c + new Vector2(-s * .16f, 0), s * .36f, true);
                DrawShoe(c + new Vector2(s * .16f, 0), s * .36f, false);
                break;
            case DancePictureKind.Row:
                for (int i = 0; i < 3; i++)
                {
                    var at = c + new Vector2((i - 1) * s * .28f, -s * .06f);
                    DrawRect(new Rect2(at - new Vector2(s * .11f, s * .13f), new Vector2(s * .22f, s * .26f)), Paper);
                    DrawRect(
                        new Rect2(at - new Vector2(s * .11f, s * .13f), new Vector2(s * .22f, s * .26f)),
                        Wood,
                        false,
                        Mathf.Max(2, s * .02f)
                    );
                    DrawString(
                        ThemeDB.FallbackFont,
                        at + new Vector2(-s * .05f, s * .07f),
                        (i + 1).ToString(),
                        fontSize: (int)(s * .2f),
                        modulate: Ink
                    );
                }
                DrawArrow(c + new Vector2(-s * .36f, s * .3f), c + new Vector2(s * .36f, s * .3f), s * .05f, Gold);
                break;
            case DancePictureKind.Mirror:
                DrawRect(new Rect2(c.X - s * .05f, c.Y - s * .38f, s * .1f, s * .76f), new Color("cfe6ff"));
                DrawRect(
                    new Rect2(c.X - s * .07f, c.Y - s * .4f, s * .14f, s * .8f),
                    new Color("9a5ad0"),
                    false,
                    Mathf.Max(2, s * .03f)
                );
                DrawShoe(c + new Vector2(-s * .28f, s * .04f), s * .3f, true);
                DrawShoe(c + new Vector2(s * .28f, s * .04f), s * .3f, false);
                break;
            case DancePictureKind.Steps:
                DrawCard(c + new Vector2(-s * .3f, 0), s * .3f, DanceCard.Heart, false);
                DrawCard(c, s * .3f, DanceCard.Forward, false);
                DrawCard(c + new Vector2(s * .3f, 0), s * .3f, DanceCard.Pencil, false);
                break;
            case DancePictureKind.Face:
                DrawFace(c + new Vector2(-s * .2f, 0), s * .18f, new Color("f2c59a"), true);
                DrawFace(c + new Vector2(s * .2f, 0), s * .18f, Body, false);
                break;
            case DancePictureKind.Program:
                DrawPup(c + new Vector2(-s * .14f, s * .1f), s * .2f, new Vector2(0, -1));
                DrawCard(c + new Vector2(s * .24f, -s * .06f), s * .3f, DanceCard.Pencil, false);
                break;
            case DancePictureKind.Ball:
                DrawRect(new Rect2(c.X - s * .4f, c.Y + s * .18f, s * .8f, s * .14f), Wood);
                for (int i = 0; i < 5; i++)
                    DrawCircle(
                        c + new Vector2((i - 2) * s * .18f, -s * .26f + (i % 2) * s * .06f),
                        s * .06f,
                        i % 2 == 0 ? Gold : Pink
                    );
                DrawHeart(c + new Vector2(0, -s * .02f), s * .12f);
                break;
            case DancePictureKind.Free:
                DrawPup(c + new Vector2(-s * .16f, s * .1f), s * .2f, new Vector2(1, 0));
                DrawFlower(c + new Vector2(s * .24f, s * .02f), s * .18f);
                break;
            case DancePictureKind.Card:
                DrawRect(new Rect2(c.X - s * .38f, c.Y - s * .3f, s * .76f, s * .6f), Pink);
                DrawRect(new Rect2(c.X - s * .34f, c.Y - s * .26f, s * .68f, s * .52f), Paper);
                DrawHeart(c + new Vector2(-s * .15f, 0), s * .12f);
                DrawPencil(c + new Vector2(s * .16f, 0), s * .24f);
                break;
            case DancePictureKind.Side:
                if (k.Side == DanceSide.Heart)
                    DrawHeart(c, s * .32f);
                else
                    DrawPencil(c, s * .7f);
                break;
            case DancePictureKind.Thing:
                DrawThing(k, c, s);
                break;
            case DancePictureKind.Strip:
                DrawStrip(k, c, s);
                break;
            case DancePictureKind.Seats:
                DrawSeats(k, c, s);
                break;
            case DancePictureKind.Boards:
                DrawBoards(k, c, s);
                break;
            case DancePictureKind.Floor:
                DrawFloor(k, c, s);
                break;
            case DancePictureKind.OneCard:
                DrawCard(c, s * .8f, k.Card, false);
                break;
            case DancePictureKind.Go:
                DrawCircle(c, s * .38f, new Color("4f9a3c"));
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .12f, -s * .2f),
                        c + new Vector2(s * .22f, 0),
                        c + new Vector2(-s * .12f, s * .2f),
                    },
                    Paper
                );
                break;
            case DancePictureKind.Undo:
                DrawArrow(c + new Vector2(s * .3f, 0), c + new Vector2(-s * .3f, 0), s * .1f, Ink);
                break;
            case DancePictureKind.Dancer:
                DrawFace(c, s * .3f, Body, !k.Facing);
                break;
        }
        if (Stamped)
        {
            var at = c + new Vector2(s * .26f, s * .26f);
            DrawCircle(at, s * .16f, new Color("4f9a3c"));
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

    // ---- The parts ----

    private void DrawHeart(Vector2 at, float r)
    {
        DrawCircle(at + new Vector2(-r * .5f, -r * .2f), r * .55f, Heart);
        DrawCircle(at + new Vector2(r * .5f, -r * .2f), r * .55f, Heart);
        DrawColoredPolygon(
            new[] { at + new Vector2(-r * 1.02f, 0), at + new Vector2(r * 1.02f, 0), at + new Vector2(0, r * 1.05f) },
            Heart
        );
    }

    /// <summary>A yellow pencil standing slanted, its point down, about <paramref name="length"/> long.</summary>
    private void DrawPencil(Vector2 at, float length)
    {
        var along = new Vector2(.35f, 1).Normalized();
        var across = new Vector2(along.Y, -along.X) * length * .1f;
        var top = at - along * length * .4f;
        var bottom = at + along * length * .3f;
        DrawColoredPolygon(new[] { top + across, bottom + across, bottom - across, top - across }, Pencil);
        DrawColoredPolygon(
            new[] { bottom + across, bottom - across, bottom + along * length * .2f },
            new Color("e8c39e")
        );
        DrawCircle(bottom + along * length * .18f, length * .025f, Ink);
        DrawColoredPolygon(
            new[]
            {
                top + across,
                top - across,
                top - across - along * length * .1f,
                top + across - along * length * .1f,
            },
            Pink
        );
    }

    private void DrawBalloon(Vector2 at, float r, Color color)
    {
        DrawLine(at + new Vector2(0, r), at + new Vector2(0, r * 2.6f), Ink, Mathf.Max(1, r * .08f));
        DrawCircle(at, r, color);
        DrawCircle(at + new Vector2(-r * .35f, -r * .35f), r * .2f, new Color(1, 1, 1, .6f));
    }

    /// <summary>A shoe seen from above, its toe up, the big toe's bulge on the inner side (right for a left shoe).</summary>
    private void DrawShoe(Vector2 at, float size, bool left)
    {
        float inner = left ? 1 : -1;
        var points = new Vector2[18];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            float x = Mathf.Sin(a),
                y = -Mathf.Cos(a);
            // The front is wider on the inner side, where the big toe is.
            float w = size * (.18f + (y < 0 && x * inner > 0 ? .06f : 0));
            points[i] = at + new Vector2(x * w + (y < 0 ? inner * size * .04f : 0), y * size * .42f);
        }
        DrawColoredPolygon(points, Leather);
        DrawCircle(at + new Vector2(inner * size * .07f, -size * .32f), size * .05f, new Color("a65d34"));
        for (int i = 0; i < 3; i++)
            DrawLine(
                at + new Vector2(-size * .07f, -size * .05f + i * size * .07f),
                at + new Vector2(size * .07f, -size * .05f + i * size * .07f),
                Paper,
                Mathf.Max(1, size * .02f)
            );
    }

    private void DrawGlove(Vector2 at, float size, bool left)
    {
        var blue = new Color("3a74d8");
        float inner = left ? 1 : -1;
        DrawCircle(at + new Vector2(0, size * .05f), size * .2f, blue);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * size * .09f - inner * size * .02f;
            DrawRect(new Rect2(at.X + x - size * .04f, at.Y - size * .32f, size * .08f, size * .3f), blue);
            DrawCircle(new Vector2(at.X + x, at.Y - size * .32f), size * .04f, blue);
        }
        DrawColoredPolygon(
            new[]
            {
                at + new Vector2(inner * size * .12f, size * .05f),
                at + new Vector2(inner * size * .32f, -size * .12f),
                at + new Vector2(inner * size * .36f, -size * .06f),
                at + new Vector2(inner * size * .18f, size * .14f),
            },
            blue
        );
        DrawRect(new Rect2(at.X - size * .2f, at.Y + size * .2f, size * .4f, size * .1f), Paper);
    }

    private void DrawThing(DanceSketch k, Vector2 c, float s)
    {
        switch (k.Thing)
        {
            case DanceThing.ShoeLeft or DanceThing.ShoeRight:
                DrawShoe(c, s * .8f, k.Thing == DanceThing.ShoeLeft);
                break;
            case DanceThing.GloveLeft or DanceThing.GloveRight:
                DrawGlove(c, s * .8f, k.Thing == DanceThing.GloveLeft);
                break;
            case DanceThing.Sock:
                DrawRect(new Rect2(c.X - s * .1f, c.Y - s * .34f, s * .2f, s * .44f), Pink);
                DrawCircle(c + new Vector2(s * .04f, s * .14f), s * .14f, Pink);
                for (int i = 0; i < 3; i++)
                    DrawRect(new Rect2(c.X - s * .1f, c.Y - s * .3f + i * s * .1f, s * .2f, s * .03f), Paper);
                break;
            case DanceThing.Cap:
                DrawCircle(c + new Vector2(0, s * .06f), s * .26f, new Color("4f9a3c"));
                DrawRect(new Rect2(c.X - s * .3f, c.Y + s * .06f, s * .6f, s * .14f), Paper);
                DrawCircle(c + new Vector2(0, -s * .24f), s * .07f, Paper);
                break;
            case DanceThing.Number:
                DrawNumberBoard(c, s * .6f, k.Number, k.Mirrored);
                break;
            case DanceThing.Wing:
                DrawWing(c, s * .7f, !k.Mirrored);
                break;
            default:
                DrawCircle(c + new Vector2(-s * .14f, 0), s * .12f, Pink);
                DrawCircle(c + new Vector2(s * .14f, 0), s * .12f, Pink);
                DrawCircle(c, s * .06f, new Color("e0609a"));
                break;
        }
    }

    /// <summary>A white board with a number, written the right way or as in a mirror.</summary>
    private void DrawNumberBoard(Vector2 at, float size, int number, bool mirrored)
    {
        DrawRect(new Rect2(at - Vector2.One * size / 2, Vector2.One * size), Wood);
        DrawRect(new Rect2(at - Vector2.One * size * .44f, Vector2.One * size * .88f), Paper);
        var font = ThemeDB.FallbackFont;
        int fontSize = (int)(size * .7f);
        string text = number.ToString();
        var width = font.GetStringSize(text, fontSize: fontSize).X;
        if (mirrored)
            DrawSetTransform(new Vector2(at.X * 2, 0), 0, new Vector2(-1, 1));
        DrawString(font, new Vector2(at.X - width / 2, at.Y + size * .26f), text, fontSize: fontSize, modulate: Ink);
        if (mirrored)
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawWing(Vector2 at, float size, bool left)
    {
        // The butterfly looks at the child, as on the stage: its left wing spreads to the right of the picture.
        float side = left ? 1 : -1;
        DrawRect(new Rect2(at.X - size * .03f, at.Y - size * .3f, size * .06f, size * .6f), Ink);
        DrawCircle(at + new Vector2(side * size * .22f, -size * .1f), size * .2f, new Color("f28b2c"));
        DrawCircle(at + new Vector2(side * size * .16f, size * .16f), size * .13f, Pencil);
        DrawCircle(at + new Vector2(side * size * .28f, -size * .14f), size * .05f, Ink);
        DrawCircle(at + new Vector2(side * size * .16f, size * .17f), size * .04f, Heart);
    }

    private void DrawFlower(Vector2 at, float r)
    {
        DrawLine(at, at + new Vector2(0, r * 1.6f), new Color("4f9a3c"), Mathf.Max(2, r * .15f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6;
            DrawCircle(at + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r * .5f, r * .36f, Pink);
        }
        DrawCircle(at, r * .32f, Gold);
    }

    /// <summary>A face: with <paramref name="back"/> only the back of the head is seen.</summary>
    private void DrawFace(Vector2 at, float r, Color skin, bool back)
    {
        DrawCircle(at, r, skin);
        if (back)
        {
            DrawCircle(at + new Vector2(0, -r * .2f), r * .8f, skin.Darkened(.2f));
            return;
        }
        DrawCircle(at + new Vector2(-r * .35f, -r * .15f), r * .12f, Ink);
        DrawCircle(at + new Vector2(r * .35f, -r * .15f), r * .12f, Ink);
        DrawArc(at + new Vector2(0, r * .1f), r * .4f, .3f, Mathf.Pi - .3f, 12, Ink, Mathf.Max(1, r * .08f));
    }

    /// <summary>The pup from above: a few green segments behind its head, which looks along <paramref name="look"/>, and its heart on its left.</summary>
    private void DrawPup(Vector2 at, float r, Vector2 look)
    {
        look = look.Normalized();
        for (int i = 3; i >= 1; i--)
            DrawCircle(at - look * r * .55f * i, r * (.55f - i * .05f), i % 2 == 0 ? Body : new Color("6ab33c"));
        DrawCircle(at, r * .62f, Body);
        // Its left, seen from above with the screen's y going down: the look turned a quarter to the left.
        var left = new Vector2(look.Y, -look.X);
        DrawCircle(at + look * r * .4f + left * r * .22f, r * .13f, Paper);
        DrawCircle(at + look * r * .4f - left * r * .22f, r * .13f, Paper);
        DrawCircle(at + look * r * .46f + left * r * .22f, r * .06f, Ink);
        DrawCircle(at + look * r * .46f - left * r * .22f, r * .06f, Ink);
        var heart = at - look * r * .55f + left * r * .55f;
        DrawCircle(heart, r * .18f, Heart);
    }

    /// <summary>A card of a dance step: an arrow up, or a turn to the heart (left) or to the pencil (right).</summary>
    private void DrawCard(Vector2 at, float size, DanceCard card, bool highlighted)
    {
        var half = new Vector2(size * .34f, size * .46f);
        DrawRect(new Rect2(at - half, half * 2), highlighted ? Gold : Paper);
        DrawRect(new Rect2(at - half, half * 2), Ink, false, Mathf.Max(1.5f, size * .025f));
        float w = Mathf.Max(2, size * .06f);
        switch (card)
        {
            case DanceCard.Forward:
                DrawArrow(
                    at + new Vector2(0, size * .3f),
                    at + new Vector2(0, -size * .3f),
                    size * .1f,
                    new Color("4f9a3c")
                );
                break;
            default:
                float side = card == DanceCard.Heart ? -1 : 1;
                var color = card == DanceCard.Heart ? Heart : new Color("d9a400");
                var arc = new Vector2[10];
                for (int i = 0; i < arc.Length; i++)
                {
                    float a = i / (float)(arc.Length - 1) * Mathf.Pi / 2;
                    arc[i] =
                        at
                        + new Vector2(
                            side * (size * .2f - Mathf.Cos(a) * size * .2f),
                            size * .3f - Mathf.Sin(a) * size * .3f
                        );
                }
                DrawPolyline(arc, color, w);
                var tip = arc[^1] + new Vector2(side * size * .1f, 0);
                DrawColoredPolygon(
                    new[] { tip, arc[^1] + new Vector2(0, -size * .08f), arc[^1] + new Vector2(0, size * .08f) },
                    color
                );
                if (card == DanceCard.Heart)
                    DrawHeart(at + new Vector2(size * .1f, -size * .26f), size * .08f);
                else
                    DrawPencil(at + new Vector2(-size * .12f, -size * .24f), size * .2f);
                break;
        }
    }

    private void DrawArrow(Vector2 from, Vector2 to, float head, Color color)
    {
        var dir = (to - from).Normalized();
        var across = new Vector2(-dir.Y, dir.X) * head;
        DrawLine(from, to - dir * head, color, Mathf.Max(2, head * .5f));
        DrawColoredPolygon(new[] { to, to - dir * head * 1.6f + across, to - dir * head * 1.6f - across }, color);
    }

    private void DrawStrip(DanceSketch k, Vector2 c, float s)
    {
        int slots = Math.Max(k.Slots, k.Cards.Length);
        if (slots == 0)
            return;
        float card = Math.Min(Size.X / (slots + .4f), Size.Y * .7f);
        float x0 = c.X - card * slots / 2 + card / 2;
        for (int i = 0; i < slots; i++)
        {
            var at = new Vector2(x0 + i * card, c.Y);
            if (i >= k.Cards.Length)
            {
                var half = new Vector2(card * .34f, card * .46f);
                DrawRect(new Rect2(at - half, half * 2), new Color(Ink, .35f), false, 2);
                continue;
            }
            DrawCard(at, card, k.Cards[i], i == k.Done);
            if (i < k.Done)
                DrawRect(
                    new Rect2(at - new Vector2(card * .34f, card * .46f), new Vector2(card * .68f, card * .92f)),
                    new Color(1, 1, 1, .55f)
                );
        }
    }

    private void DrawSeats(DanceSketch k, Vector2 c, float s)
    {
        float w = Size.X / 6.4f;
        int target = k.FromLeft ? k.Number - 1 : 5 - k.Number;
        for (int i = 0; i < DancePlans.Seats; i++)
        {
            var at = new Vector2(c.X + (i - 2) * w, c.Y);
            DrawCircle(at, w * .32f, i == target ? Gold : new Color("cfd3d8"));
            DrawCircle(at + new Vector2(0, -w * .3f), w * .18f, new Color("a0783c"));
        }
        // The side counted from: the heart on the left or the pencil on the right, with an arrow inward.
        float edge = c.X + (k.FromLeft ? -1 : 1) * w * 2.9f;
        if (k.FromLeft)
            DrawHeart(new Vector2(edge, c.Y + w * .7f), w * .2f);
        else
            DrawPencil(new Vector2(edge, c.Y + w * .7f), w * .5f);
        DrawString(
            ThemeDB.FallbackFont,
            new Vector2(edge - w * .12f, c.Y - w * .5f),
            k.Number.ToString(),
            fontSize: (int)(w * .5f),
            modulate: Ink
        );
    }

    private void DrawBoards(DanceSketch k, Vector2 c, float s)
    {
        float w = Size.X / 6.4f;
        for (int i = 0; i < DancePlans.Boards; i++)
        {
            var at = new Vector2(c.X + (i - 2.5f) * w, c.Y);
            DrawRect(new Rect2(at - new Vector2(w * .42f, w * .42f), new Vector2(w * .84f, w * .84f)), Paper);
            DrawRect(new Rect2(at - new Vector2(w * .42f, w * .42f), new Vector2(w * .84f, w * .84f)), Wood, false, 2);
            if (i < k.Numbers.Length && k.Numbers[i] >= 0)
                DrawString(
                    ThemeDB.FallbackFont,
                    at + new Vector2(-w * .14f, w * .16f),
                    k.Numbers[i].ToString(),
                    fontSize: (int)(w * .46f),
                    modulate: Ink
                );
            else if (i < k.Numbers.Length)
                DrawString(
                    ThemeDB.FallbackFont,
                    at + new Vector2(-w * .1f, w * .16f),
                    "?",
                    fontSize: (int)(w * .46f),
                    modulate: Heart
                );
        }
        DrawHeart(new Vector2(c.X - w * 3.05f, c.Y), w * .14f);
        DrawPencil(new Vector2(c.X + w * 3.05f, c.Y), w * .4f);
    }

    /// <summary>The floor from above as seen from the gate: row 0 at the bottom, the heart's side on the left.</summary>
    private void DrawFloor(DanceSketch k, Vector2 c, float s)
    {
        float tile = s * .9f / DancePlans.Columns;
        var origin = c - new Vector2(tile * DancePlans.Columns, tile * DancePlans.Rows) / 2;
        Vector2 Center(int t) =>
            origin
            + new Vector2(
                (t % DancePlans.Columns + .5f) * tile,
                (DancePlans.Rows - t / DancePlans.Columns - .5f) * tile
            );
        for (int t = 0; t < DancePlans.Tiles; t++)
        {
            bool dark = (t % DancePlans.Columns + t / DancePlans.Columns) % 2 == 1;
            var at = Center(t);
            DrawRect(
                new Rect2(at - Vector2.One * tile * .48f, Vector2.One * tile * .96f),
                dark ? new Color("c99d62") : new Color("e2c28e")
            );
        }
        foreach (int pot in k.Pots)
            if (pot >= 0)
            {
                DrawCircle(Center(pot), tile * .34f, new Color("c76b3c"));
                DrawCircle(Center(pot), tile * .24f, new Color("4f9a3c"));
            }
        if (k.Goal >= 0)
            DrawFlower(Center(k.Goal) - new Vector2(0, tile * .12f), tile * .24f);
        if (k.PupTile >= 0)
        {
            var (dc, dr) = DancePlans.StepOf(k.PupFacing);
            DrawPup(Center(k.PupTile), tile * .36f, new Vector2(dc, -dr));
        }
        // Below the floor, the gate and where the car watches from.
        DrawRect(
            new Rect2(c.X - tile * .7f, origin.Y + tile * DancePlans.Rows + tile * .08f, tile * 1.4f, tile * .12f),
            Pink
        );
    }
}
