using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What an <see cref="IceCreamPicture"/> shows.</summary>
internal enum IceCreamPictureKind
{
    /// <summary>A cone of a flavour (<see cref="IceCreamPicture.Flavour"/>) with <see cref="IceCreamPicture.Scoops"/>.</summary>
    Cone,

    /// <summary>A mug of hot chocolate.</summary>
    Mug,

    /// <summary>The cart with its striped awning.</summary>
    Cart,

    /// <summary>A clock with a cone: the rush of ice cream.</summary>
    Clock,

    /// <summary>A stamp of the card (<see cref="IceCreamPicture.Stamp"/>).</summary>
    Stamp,
}

/// <summary>
/// The pictures of the ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>), drawn for a child who cannot read: a cone, a
/// mug, the cart, the clock of the rush and the eight stamps of the card. Nothing is written but a number. A picture may
/// be faded and may carry the green check mark of a stamp earned.
/// </summary>
public partial class IceCreamPicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Paper = new("fbf6ea");
    private static readonly Color Wafer = new("d9a35b");
    private static readonly Color Pink = new("f28aa6");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Mint = new("bfe6d8");

    private IceCreamPictureKind kind;
    private Flavour flavour;
    private int scoops = 1;
    private IceCreamStamp stamp;

    internal IceCreamPictureKind Kind
    {
        get => kind;
        set => Set(ref kind, value);
    }

    internal Flavour Flavour
    {
        get => flavour;
        set => Set(ref flavour, value);
    }

    internal int Scoops
    {
        get => scoops;
        set => Set(ref scoops, value);
    }

    internal IceCreamStamp Stamp
    {
        get => stamp;
        set => Set(ref stamp, value);
    }

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    private void Set<T>(ref T field, T value)
    {
        if (!Equals(field, value))
            QueueRedraw();
        field = value;
    }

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
        switch (kind)
        {
            case IceCreamPictureKind.Cone:
                DrawCone(c, s, flavour, scoops);
                break;
            case IceCreamPictureKind.Mug:
                DrawMug(c, s);
                break;
            case IceCreamPictureKind.Cart:
                DrawCart(c, s);
                break;
            case IceCreamPictureKind.Clock:
                DrawClock(c, s);
                break;
            case IceCreamPictureKind.Stamp:
                DrawStamp(c, s);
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

    private static Vector2 At(Vector2 c, float s, float x, float y) => c + new Vector2(x * s, y * s);

    private static Color ScoopColor(Flavour f) => new(IceCreamPlans.ScoopColor(f));

    /// <summary>A cone, its scoops piled up; the picture of <paramref name="s"/> holds it whole.</summary>
    private void DrawCone(Vector2 c, float s, Flavour f, int count)
    {
        count = Mathf.Clamp(count, 1, 5);
        float scale = count > 2 ? 1.6f / (count + 1.2f) : 1;
        float r = s * .17f * scale;
        var tip = At(c, s, 0, .44f);
        float top = tip.Y - s * .42f * scale;
        DrawColoredPolygon(
            new[] { tip, new Vector2(c.X - r * 1.15f, top), new Vector2(c.X + r * 1.15f, top) },
            Wafer
        );
        DrawLine(new Vector2(c.X - r * .6f, top + r * .9f), new Vector2(c.X + r * .3f, tip.Y - r), Ink, Line(s) * .6f);
        DrawLine(new Vector2(c.X + r * .6f, top + r * .9f), new Vector2(c.X - r * .3f, tip.Y - r), Ink, Line(s) * .6f);
        for (int i = 0; i < count; i++)
        {
            var at = new Vector2(c.X, top - r * .55f - i * r * 1.45f);
            var color = ScoopColor(i == 0 ? f : (Flavour)(((int)f + i) % 5));
            DrawCircle(at, r * 1.08f, color);
            DrawArc(at, r * 1.08f, 0, Mathf.Tau, 28, Ink, Line(s) * .6f);
        }
        var cherry = new Vector2(c.X + r * .2f, top - r * .55f - (count - 1) * r * 1.45f - r * 1.1f);
        DrawCircle(cherry, r * .3f, new Color("d8352a"));
    }

    private void DrawMug(Vector2 c, float s)
    {
        var body = new Rect2(At(c, s, -.24f, -.12f), new Vector2(s * .44f, s * .5f));
        DrawRect(body, new Color(IceCreamPlans.MugColor));
        DrawRect(
            new Rect2(At(c, s, -.24f, -.14f), new Vector2(s * .44f, s * .06f)),
            new Color(IceCreamPlans.CocoaColor)
        );
        DrawArc(
            At(c, s, .24f, .12f),
            s * .1f,
            -Mathf.Pi / 2,
            Mathf.Pi / 2,
            16,
            new Color(IceCreamPlans.MugColor),
            s * .05f
        );
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * .12f;
            DrawPolyline(
                new[]
                {
                    At(c, s, x, -.2f),
                    At(c, s, x + .04f, -.28f),
                    At(c, s, x - .02f, -.36f),
                    At(c, s, x + .03f, -.44f),
                },
                new Color("cfcac0"),
                Line(s)
            );
        }
    }

    private void DrawCart(Vector2 c, float s)
    {
        DrawRect(new Rect2(At(c, s, -.36f, -.02f), new Vector2(s * .72f, s * .3f)), new Color("bfe6f2"));
        for (int i = 0; i < 6; i++)
            DrawRect(
                new Rect2(At(c, s, -.4f + i * .8f / 6, -.28f), new Vector2(s * .8f / 6 + 1, s * .1f)),
                i % 2 == 0 ? Pink : Paper
            );
        DrawLine(At(c, s, -.34f, -.18f), At(c, s, -.34f, -.02f), Ink, Line(s));
        DrawLine(At(c, s, .34f, -.18f), At(c, s, .34f, -.02f), Ink, Line(s));
        foreach (float x in new[] { -.22f, .22f })
        {
            DrawCircle(At(c, s, x, .32f), s * .08f, Ink);
            DrawCircle(At(c, s, x, .32f), s * .035f, new Color("b8bcc4"));
        }
        DrawCone(At(c, s, 0, -.42f), s * .4f, Flavour.Strawberry, 1);
    }

    private void DrawClock(Vector2 c, float s)
    {
        DrawCircle(c, s * .42f, Paper);
        DrawArc(c, s * .42f, 0, Mathf.Tau, 40, new Color("d8352a"), Line(s) * 1.8f);
        DrawLine(c, At(c, s, 0, -.3f), Ink, Line(s) * 1.4f);
        DrawLine(c, At(c, s, .2f, .08f), Ink, Line(s) * 1.4f);
        DrawCone(At(c, s, .3f, .22f), s * .4f, Flavour.Pistachio, 1);
    }

    /// <summary>A stamp of the card: its own picture in a ring of the parlour's pink.</summary>
    private void DrawStamp(Vector2 c, float s)
    {
        DrawCircle(c, s * .46f, Paper);
        DrawArc(c, s * .46f, 0, Mathf.Tau, 40, Pink, Line(s) * 1.5f);
        switch (stamp)
        {
            case IceCreamStamp.FirstCustomer:
                DrawCone(At(c, s, -.08f, 0), s * .7f, Flavour.Strawberry, 1);
                DrawNumber(At(c, s, .2f, -.05f), s, "1");
                break;
            case IceCreamStamp.FullShift:
                DrawCart(c, s * .8f);
                break;
            case IceCreamStamp.Guest:
                DrawCone(At(c, s, -.08f, 0), s * .7f, Flavour.Vanilla, 1);
                DrawStar(At(c, s, .2f, -.16f), s * .12f);
                break;
            case IceCreamStamp.AllBorders:
                DrawBorders(c, s);
                break;
            case IceCreamStamp.Fever:
                DrawClock(c, s * .8f);
                break;
            case IceCreamStamp.Dragon:
                DrawCone(c, s * .8f, Flavour.Pistachio, 5);
                break;
            case IceCreamStamp.Many:
                DrawCone(At(c, s, -.16f, .04f), s * .55f, Flavour.Chocolate, 1);
                DrawCone(At(c, s, .02f, 0), s * .55f, Flavour.Blueberry, 1);
                DrawNumber(At(c, s, .24f, -.05f), s * .8f, IceCreamPlans.ManyServed.ToString());
                break;
            case IceCreamStamp.AllGuests:
                DrawStar(At(c, s, -.18f, -.1f), s * .11f);
                DrawStar(At(c, s, 0, -.22f), s * .11f);
                DrawStar(At(c, s, .18f, -.1f), s * .11f);
                DrawCone(At(c, s, 0, .1f), s * .55f, Flavour.Strawberry, 2);
                break;
        }
    }

    /// <summary>The four borders round a cone: the mountains up, the sea down, the river and the forest at the sides.</summary>
    private void DrawBorders(Vector2 c, float s)
    {
        DrawColoredPolygon(
            new[] { At(c, s, -.2f, -.2f), At(c, s, -.08f, -.36f), At(c, s, .04f, -.2f) },
            new Color("8a8f98")
        );
        DrawColoredPolygon(
            new[] { At(c, s, 0, -.2f), At(c, s, .12f, -.34f), At(c, s, .24f, -.2f) },
            new Color("8a8f98")
        );
        DrawRect(new Rect2(At(c, s, -.26f, .26f), new Vector2(s * .52f, s * .08f)), new Color("3f8fd1"));
        DrawRect(new Rect2(At(c, s, -.38f, -.16f), new Vector2(s * .07f, s * .36f)), new Color("63b0e3"));
        DrawCircle(At(c, s, .34f, -.04f), s * .07f, new Color("4f9a3c"));
        DrawCircle(At(c, s, .34f, .1f), s * .07f, new Color("4f9a3c"));
        DrawCone(c, s * .45f, Flavour.Strawberry, 1);
    }

    private void DrawStar(Vector2 c, float r)
    {
        var points = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            float d = i % 2 == 0 ? r : r * .45f;
            points[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
        }
        DrawColoredPolygon(points, Gold);
    }

    private void DrawNumber(Vector2 at, float s, string number)
    {
        var font = ThemeDB.FallbackFont;
        int size = Mathf.Max(10, (int)(s * .3f));
        var width = font.GetStringSize(number, HorizontalAlignment.Left, -1, size).X;
        DrawString(font, at + new Vector2(-width / 2, size * .35f), number, HorizontalAlignment.Left, -1, size, Ink);
    }

    /// <summary>The mint background of the corner panel's pictures.</summary>
    internal static Color Background => Mint;
}
