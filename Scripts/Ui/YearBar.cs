using System;
using Godot;
using MathRacer.Buildings;
using MathRacer.Valley;

namespace MathRacer.Ui;

/// <summary>
/// The year as a bar for a child who cannot read: four parts in the year's order (<see cref="Year.Order"/>), each in
/// its colour with its picture (a blossom, the sun, a leaf, a snowflake), filled up to now, and a marker that walks
/// through the season of the valley over its day until the morning brings the next one.
/// </summary>
public partial class YearBar : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Track = new("e9dfc6");

    private ValleySeason season = ValleySeason.Summer;
    private float progress;

    /// <summary>The season of the valley now.</summary>
    internal ValleySeason Season
    {
        get => season;
        set
        {
            if (season != value)
                QueueRedraw();
            season = value;
        }
    }

    /// <summary>How far the season has gone, 0 in its morning to 1 just before the next one.</summary>
    internal float Progress
    {
        get => progress;
        set
        {
            value = Mathf.Clamp(value, 0, 1);
            if (progress != value)
                QueueRedraw();
            progress = value;
        }
    }

    /// <summary>Where the marker stands on the whole bar, 0 to 1: the parts before the season and its progress.</summary>
    internal float Position => (Array.IndexOf(Year.Order, season) + progress) / Year.Order.Length;

    public override void _Ready() => Resized += QueueRedraw;

    private static Color ColorOf(ValleySeason each) =>
        each switch
        {
            ValleySeason.Spring => new Color("f59ac0"),
            ValleySeason.Autumn => new Color("e07a2c"),
            ValleySeason.Winter => new Color("9cc8ea"),
            _ => new Color("5fae3e"),
        };

    public override void _Draw()
    {
        float height = Size.Y * .62f,
            top = (Size.Y - height) / 2,
            width = Size.X - 8,
            left = 4,
            part = width / Year.Order.Length,
            now = left + width * Position;
        int current = Array.IndexOf(Year.Order, season);
        DrawRect(new Rect2(left, top, width, height), Track);
        for (int i = 0; i < Year.Order.Length; i++)
        {
            var each = Year.Order[i];
            var color = ColorOf(each);
            float x = left + i * part;
            // The past and the season now are filled; what is still to come is pale.
            DrawRect(new Rect2(x, top, part, height), i < current ? color : color.Lerp(Track, .6f));
            if (i == current)
                DrawRect(new Rect2(x, top, now - x, height), color);
            DrawSign(each, new Vector2(x + part / 2, top + height / 2), height * .34f);
            if (i > 0)
                DrawLine(new Vector2(x, top), new Vector2(x, top + height), Ink, 2);
        }
        DrawRect(new Rect2(left + current * part, top, part, height), Gold, false, 3);
        DrawRect(new Rect2(left, top, width, height), Ink, false, 2);
        // The marker: a little flag post over the bar where the year is now.
        DrawLine(new Vector2(now, 1), new Vector2(now, Size.Y - 1), Ink, 3);
        DrawColoredPolygon(new[] { new Vector2(now - 6, 0), new Vector2(now + 6, 0), new Vector2(now, 8) }, Ink);
        DrawColoredPolygon(
            new[] { new Vector2(now - 6, Size.Y), new Vector2(now + 6, Size.Y), new Vector2(now, Size.Y - 8) },
            Ink
        );
    }

    /// <summary>The picture of a season: a blossom, the sun, a leaf or a snowflake.</summary>
    private void DrawSign(ValleySeason each, Vector2 c, float r)
    {
        switch (each)
        {
            case ValleySeason.Spring:
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.Tau / 5;
                    DrawCircle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .55f, r * .42f, new Color("fff0f5"));
                }
                DrawCircle(c, r * .32f, Gold);
                break;
            case ValleySeason.Summer:
                for (int i = 0; i < 8; i++)
                {
                    var d = Vector2.FromAngle(i * Mathf.Tau / 8);
                    DrawLine(c + d * r * .75f, c + d * r * 1.1f, Gold.Darkened(.1f), Mathf.Max(2, r * .2f), true);
                }
                DrawCircle(c, r * .6f, Gold);
                break;
            case ValleySeason.Autumn:
                var leaf = new Vector2[12];
                for (int i = 0; i < leaf.Length; i++)
                {
                    float a = i * Mathf.Tau / leaf.Length;
                    leaf[i] = c + new Vector2(Mathf.Cos(a) * r * .55f, Mathf.Sin(a) * r).Rotated(.6f);
                }
                DrawColoredPolygon(leaf, new Color("b8461f"));
                DrawLine(
                    c + new Vector2(-r * .5f, r * .8f),
                    c + new Vector2(r * .35f, -r * .55f),
                    new Color("6b3518"),
                    2
                );
                break;
            default:
                for (int i = 0; i < 3; i++)
                {
                    var d = Vector2.FromAngle(i * Mathf.Pi / 3 + Mathf.Pi / 2) * r;
                    DrawLine(c - d, c + d, Colors.White, Mathf.Max(2, r * .22f), true);
                }
                DrawCircle(c, r * .2f, Colors.White);
                break;
        }
    }
}
