using System;
using Godot;

namespace MathRacer.Ui;

/// <summary>What a <see cref="SidePicture"/> shows.</summary>
internal enum SidePictureKind
{
    /// <summary>A round blue sign with a white arrow: turning left, straight on or turning right (<c>Turn</c>).</summary>
    Arrow,

    /// <summary>A girl seen from the front or from the back with a balloon in one hand (<c>Back</c>, <c>HeldLeft</c>).</summary>
    Figure,

    /// <summary>A shoe seen from above, its toe up, the left one (<c>HeldLeft</c>) or the right one.</summary>
    Shoe,
}

/// <summary>
/// The pictures of the questions of left and right that the dance meadow has not drawn already: the signs that order a
/// turn, as on a Czech road, and a girl holding a balloon. Seen from the front the girl's left hand is on the right of
/// the picture; seen from the back, where her school bag shows, it is on the left. A red heart on her left sleeve is
/// seen from both sides, because the heart is the left everywhere in the game.
/// </summary>
public partial class SidePicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Blue = new("1f5fb0");
    private static readonly Color Skin = new("f2c59a");
    private static readonly Color Hair = new("7a4a26");
    private static readonly Color Shirt = new("4f9a3c");
    private static readonly Color Trousers = new("3a4f8a");
    private static readonly Color Heart = new("e0433a");
    private static readonly Color Balloon = new("9a5ad0");
    private static readonly Color Bag = new("f28b2c");

    internal SidePictureKind Kind { get; init; }

    /// <summary>The way of an arrow: −1 a turn to the left, 0 straight on, 1 a turn to the right.</summary>
    internal int Turn { get; init; }

    /// <summary>The girl is seen from the back.</summary>
    internal bool Back { get; init; }

    /// <summary>The girl holds the balloon in her own left hand; a shoe is the left one.</summary>
    internal bool HeldLeft { get; init; }

    /// <summary>
    /// The outline of a left shoe from above, toe up, x to the right, shaped like a footprint: the toe leans to the inner
    /// side, where the big toe is, and the inner side curves in under the arch while the outer side runs straight, so
    /// that a child sees which foot it fits.
    /// </summary>
    private static readonly Vector2[] LeftSole =
    {
        new(0, 78),
        new(13, 74),
        new(19, 62),
        new(17, 42),
        new(13, 24),
        new(16, 4),
        new(24, -16),
        new(29, -36),
        new(29, -56),
        new(23, -72),
        new(12, -82),
        new(0, -82),
        new(-12, -74),
        new(-22, -60),
        new(-29, -40),
        new(-31, -18),
        new(-29, 4),
        new(-26, 30),
        new(-24, 52),
        new(-20, 68),
        new(-12, 76),
    };

    public override void _Ready() => Resized += QueueRedraw;

    public override void _Draw()
    {
        if (Kind == SidePictureKind.Arrow)
            DrawSign();
        else if (Kind == SidePictureKind.Shoe)
            DrawShoe();
        else
            DrawFigure();
    }

    private void DrawShoe()
    {
        float scale = Math.Min(Size.X / 110, Size.Y / 170);
        // A right shoe is the left one in a mirror.
        float mirror = HeldLeft ? 1 : -1;
        DrawSetTransform(Size / 2, 0, new Vector2(scale * mirror, scale));
        var leather = new Color("8a4b2a");
        DrawColoredPolygon(LeftSole, leather);
        DrawPolyline([.. LeftSole, LeftSole[0]], leather.Darkened(.35f), 3, true);
        // The opening for the foot near the heel and the laces in front of it.
        var opening = new Vector2[16];
        for (int i = 0; i < opening.Length; i++)
        {
            float a = i * Mathf.Tau / opening.Length;
            opening[i] = new Vector2(-4 + Mathf.Cos(a) * 11, 48 + Mathf.Sin(a) * 20);
        }
        DrawColoredPolygon(opening, leather.Darkened(.5f));
        for (int i = 0; i < 3; i++)
            DrawLine(new Vector2(-12, 10 - i * 11), new Vector2(8, 10 - i * 11), Colors.White, 3, true);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawSign()
    {
        float s = Math.Min(Size.X, Size.Y);
        var c = Size / 2;
        DrawCircle(c, s * .44f, Colors.White);
        DrawCircle(c, s * .4f, Blue);
        float width = s * .09f;
        if (Turn == 0)
        {
            DrawLine(c + new Vector2(0, s * .27f), c + new Vector2(0, -s * .12f), Colors.White, width);
            Head(c + new Vector2(0, -s * .3f), new Vector2(0, -1));
            return;
        }
        float side = Math.Sign(Turn);
        // The stem rises on the other side and bends a quarter round into the way of the turn.
        float x0 = -side * s * .1f,
            r = s * .15f,
            top = -s * .02f;
        var centre = c + new Vector2(x0 + side * r, top);
        var points = new Vector2[12];
        points[0] = c + new Vector2(x0, s * .27f);
        for (int i = 1; i < points.Length - 1; i++)
        {
            float t = (i - 1) / (float)(points.Length - 3);
            float angle = (side > 0 ? Mathf.Pi : 0) + side * t * Mathf.Pi / 2;
            points[i] = centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
        }
        points[^1] = centre + new Vector2(side * s * .06f, -r);
        DrawPolyline(points, Colors.White, width, true);
        Head(points[^1] + new Vector2(side * s * .1f, 0), new Vector2(side, 0));

        void Head(Vector2 tip, Vector2 along)
        {
            var across = new Vector2(-along.Y, along.X) * s * .12f;
            var back = tip - along * s * .16f;
            DrawColoredPolygon(new[] { tip, back + across, back - across }, Colors.White);
        }
    }

    private void DrawFigure()
    {
        // Drawn in a box of 220 by 220 with x = 0 in the middle.
        float scale = Math.Min(Size.X / 220, Size.Y / 220);
        DrawSetTransform(new Vector2(Size.X / 2, (Size.Y - 220 * scale) / 2), 0, Vector2.One * scale);
        // The side of the picture where the girl's own left is.
        float left = Back ? -1 : 1;
        float held = HeldLeft ? left : -left;

        foreach (float x in new[] { -1f, 1f })
        {
            DrawRect(new Rect2(x * 16 - 8, 150, 16, 50), Trousers);
            DrawCircle(new Vector2(x * 18, 202), 10, Ink);
        }
        foreach (float x in new[] { -1f, 1f })
        {
            DrawLine(new Vector2(x * 28, 96), new Vector2(x * 66, 136), Shirt, 16, true);
            DrawCircle(new Vector2(x * 68, 138), 10, Skin);
        }
        DrawColoredPolygon(
            new Vector2[] { new(-32, 88), new(32, 88), new(40, 158), new(-40, 158) },
            Shirt
        );
        DrawHeart(new Vector2(left * 40, 104), 9);
        if (Back)
        {
            DrawRect(new Rect2(-26, 100, 52, 48), Bag);
            DrawRect(new Rect2(-26, 100, 52, 16), Bag.Darkened(.2f));
            DrawCircle(new Vector2(0, 116), 4, Colors.White);
        }
        else
        {
            // From the front only the straps of the bag show.
            DrawLine(new Vector2(-20, 90), new Vector2(-18, 134), Bag.Darkened(.2f), 5);
            DrawLine(new Vector2(20, 90), new Vector2(18, 134), Bag.Darkened(.2f), 5);
        }
        // Two pigtails stick out on both sides; seen from the back the hair covers the whole head.
        foreach (float x in new[] { -1f, 1f })
            DrawCircle(new Vector2(x * 34, 56), 11, Hair);
        if (Back)
            DrawCircle(new Vector2(0, 52), 30, Hair);
        else
        {
            DrawCircle(new Vector2(0, 50), 31, Hair);
            DrawCircle(new Vector2(0, 58), 26, Skin);
            DrawCircle(new Vector2(-9, 55), 3.5f, Ink);
            DrawCircle(new Vector2(9, 55), 3.5f, Ink);
            DrawArc(new Vector2(0, 62), 10, .4f, Mathf.Pi - .4f, 10, Ink, 2.5f, true);
        }
        // The balloon flies above the hand that holds its string, below the loudspeaker in the corner.
        var hand = new Vector2(held * 68, 134);
        var balloon = new Vector2(held * 82, 66);
        DrawLine(hand, balloon + new Vector2(0, 24), Ink, 2, true);
        DrawCircle(balloon, 24, Balloon);
        DrawCircle(balloon + new Vector2(-8, -8), 6, new Color(1, 1, 1, .5f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawHeart(Vector2 at, float r)
    {
        DrawCircle(at + new Vector2(-r * .5f, -r * .2f), r * .55f, Heart);
        DrawCircle(at + new Vector2(r * .5f, -r * .2f), r * .55f, Heart);
        DrawColoredPolygon(
            new[] { at + new Vector2(-r * 1.02f, 0), at + new Vector2(r * 1.02f, 0), at + new Vector2(0, r * 1.05f) },
            Heart
        );
    }
}
