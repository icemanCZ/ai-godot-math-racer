using System;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Ui;

/// <summary>What a <see cref="MarketPicture"/> shows.</summary>
internal enum MarketPictureKind
{
    /// <summary>The seed lesson: a sprout in a mound of soil, a drop of water and the sun.</summary>
    Seed,

    /// <summary>The bumblebee lesson: a bumblebee over a flower.</summary>
    Bee,

    /// <summary>Under and above the ground: a carrot under the line of the ground and an apple over it.</summary>
    Harvest,

    /// <summary>The koruny: three coins.</summary>
    Coins,

    /// <summary>Paying exactly: a coin going onto the dish.</summary>
    Pay,

    /// <summary>The shopping list: a paper with three lines.</summary>
    List,

    /// <summary>Change: a coin and an arrow coming back.</summary>
    Change,

    /// <summary>The child's stall: a stall with a pink awning.</summary>
    Stall,

    /// <summary>The free garden: a watering can and a coin.</summary>
    Free,

    /// <summary>The market book.</summary>
    Book,

    /// <summary>An item (<see cref="MarketSketch.Item"/>), several of it, with what is loaded and its price.</summary>
    Item,

    /// <summary>A flower of the bumblebee's box (<see cref="MarketSketch.Flower"/>).</summary>
    Flower,

    /// <summary>A coin (<see cref="MarketSketch.Coin"/>).</summary>
    Coin,

    /// <summary>The well.</summary>
    Well,

    /// <summary>The hamster's counter.</summary>
    Counter,

    /// <summary>Small coins changed for a big one: so many of one coin, an arrow and the big coin.</summary>
    Exchange,

    /// <summary>The wallet with the koruny in it (<see cref="MarketSketch.Price"/>).</summary>
    Wallet,

    /// <summary>The dish of a payment: the price with its dots and what lies on the dish.</summary>
    Price,

    /// <summary>The frame of dots for change: the price grey, the change on the dish gold, up to the coin paid with.</summary>
    Frame,

    /// <summary>A decoration of the child's stall (<see cref="MarketSketch.Count"/>: 0 bunting, 1 balloons, 2 crown).</summary>
    Decor,
}

/// <summary>A line of the shopping list: what, how many, how many are on the trailer, and whether it is paid.</summary>
internal readonly record struct MarketLine(MarketItem Item, int Count, int Have, bool Done);

/// <summary>What a corner panel, a book or the dish draws: a kind and what it is drawn for.</summary>
internal sealed record MarketSketch(MarketPictureKind Kind)
{
    public MarketItem Item { get; init; }

    public int Count { get; init; } = 1;

    /// <summary>How many of the item, or of the coins, are loaded already.</summary>
    public int Given { get; init; } = -1;

    public int Flower { get; init; }

    public int Coin { get; init; }

    public int Price { get; init; }

    public int Paid { get; init; }

    public MarketLine[] Lines { get; init; } = Array.Empty<MarketLine>();

    public override int GetHashCode() => HashCode.Combine(Kind, Item, Count, Given, Flower, Coin, Price, Paid);

    public bool Equals(MarketSketch? other) =>
        other != null
        && other.Kind == Kind
        && other.Item == Item
        && other.Count == Count
        && other.Given == Given
        && other.Flower == Flower
        && other.Coin == Coin
        && other.Price == Price
        && other.Paid == Paid
        && Lines.SequenceEqual(other.Lines);
}

/// <summary>
/// The pictures of the garden and market (<c>docs/MARKET_PLAN.md</c>), drawn for a child who cannot read: the lessons of
/// the market book, the crops and the goods, the Czech coins in their colours with their numbers, a price with its dots,
/// the frame of dots for change and the shopping list. Only numbers are written. A picture may be faded and may carry the
/// green stamp of a lesson done.
/// </summary>
public partial class MarketPicture : Control
{
    private static readonly Color Ink = new("2a2c30");
    private static readonly Color Gold = new("ffc928");
    private static readonly Color Paper = new("fbf6ea");
    private static readonly Color Soil = new("6b4a2e");
    private static readonly Color Leaf = new("5fae3e");
    private static readonly Color Wood = new("b07a45");

    private MarketSketch sketch = new(MarketPictureKind.Book);

    internal MarketSketch Sketch
    {
        get => sketch;
        set
        {
            if (sketch != value)
                QueueRedraw();
            sketch = value;
        }
    }

    internal MarketPictureKind Kind
    {
        get => sketch.Kind;
        set => Sketch = new MarketSketch(value);
    }

    internal bool Faded { get; init; }

    internal bool Stamped { get; init; }

    /// <summary>The picture of a lesson in the order of <see cref="MarketLessonKind"/>.</summary>
    internal static MarketPictureKind OfLesson(int lesson) =>
        lesson is >= 0 and <= (int)MarketLessonKind.Free ? (MarketPictureKind)lesson : MarketPictureKind.Book;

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
            case MarketPictureKind.Seed:
                DrawCircle(c + new Vector2(s * .3f, -s * .28f), s * .12f, Gold);
                Oval(c + new Vector2(0, s * .34f), new(s * .36f, s * .1f), Soil);
                DrawLine(c + new Vector2(0, s * .3f), c + new Vector2(0, -s * .02f), Leaf, Mathf.Max(2, s * .05f));
                Oval(c + new Vector2(-s * .1f, s * .02f), new(s * .12f, s * .05f), Leaf);
                Oval(c + new Vector2(s * .1f, -s * .04f), new(s * .12f, s * .05f), Leaf);
                Drop(c + new Vector2(-s * .3f, -s * .2f), s * .1f);
                break;
            case MarketPictureKind.Bee:
                DrawFlower(c + new Vector2(-s * .08f, s * .18f), s * .22f, new Color("f59ac0"));
                DrawBee(c + new Vector2(s * .2f, -s * .2f), s * .16f);
                break;
            case MarketPictureKind.Harvest:
                DrawRect(new Rect2(c.X - s * .44f, c.Y, s * .88f, s * .4f), Soil);
                DrawItem(MarketItem.Carrot, c + new Vector2(-s * .18f, s * .3f), s * .34f, true);
                DrawItem(MarketItem.Apple, c + new Vector2(s * .2f, -s * .04f), s * .3f);
                break;
            case MarketPictureKind.Coins:
                DrawCoin(1, c + new Vector2(-s * .26f, s * .1f), s * .15f);
                DrawCoin(5, c + new Vector2(0, -s * .12f), s * .18f);
                DrawCoin(20, c + new Vector2(s * .26f, s * .12f), s * .2f);
                break;
            case MarketPictureKind.Pay:
                Oval(c + new Vector2(0, s * .3f), new(s * .4f, s * .1f), new Color("cfd3d8"));
                DrawCoin(10, c + new Vector2(0, -s * .14f), s * .18f);
                DrawArrow(c + new Vector2(0, s * .06f), c + new Vector2(0, s * .24f), s * .05f, Gold);
                break;
            case MarketPictureKind.List:
                if (k.Lines.Length > 0)
                    DrawList(k.Lines, c, s);
                else
                {
                    DrawRect(new Rect2(c.X - s * .3f, c.Y - s * .4f, s * .6f, s * .8f), Paper);
                    for (int i = 0; i < 3; i++)
                    {
                        DrawItem(
                            MarketPlans.StallItems[i],
                            c + new Vector2(-s * .14f, -s * .16f + i * s * .24f),
                            s * .16f
                        );
                        DrawLine(
                            c + new Vector2(0, -s * .22f + i * s * .24f),
                            c + new Vector2(s * .22f, -s * .22f + i * s * .24f),
                            Ink,
                            Mathf.Max(2, s * .02f)
                        );
                    }
                }
                break;
            case MarketPictureKind.Change:
                DrawCoin(10, c + new Vector2(-s * .2f, -s * .12f), s * .18f);
                DrawCoin(2, c + new Vector2(s * .22f, s * .16f), s * .14f);
                DrawArrow(c + new Vector2(-s * .02f, s * .02f), c + new Vector2(s * .1f, s * .1f), s * .05f, Gold);
                break;
            case MarketPictureKind.Stall:
                DrawStall(c, s, new Color("f59ac0"));
                break;
            case MarketPictureKind.Free:
                DrawCan(c + new Vector2(-s * .1f, s * .08f), s * .5f);
                DrawCoin(20, c + new Vector2(s * .28f, -s * .24f), s * .14f);
                break;
            case MarketPictureKind.Book:
                DrawRect(new Rect2(c.X - s * .38f, c.Y - s * .3f, s * .76f, s * .6f), new Color("4f9a3c"));
                DrawRect(new Rect2(c.X - s * .34f, c.Y - s * .26f, s * .68f, s * .52f), Paper);
                DrawLine(c + new Vector2(0, -s * .26f), c + new Vector2(0, s * .26f), Wood, Mathf.Max(2, s * .02f));
                DrawItem(MarketItem.Carrot, c + new Vector2(-s * .17f, s * .14f), s * .26f);
                DrawCoin(5, c + new Vector2(s * .17f, 0), s * .12f);
                break;
            case MarketPictureKind.Item:
                DrawItems(k, c, s);
                break;
            case MarketPictureKind.Flower:
                DrawFlower(c + new Vector2(0, s * .12f), s * .32f, new Color(MarketPlans.FlowerHex[k.Flower]));
                break;
            case MarketPictureKind.Coin:
                DrawCoin(k.Coin, c, s * .36f);
                break;
            case MarketPictureKind.Well:
                DrawRect(new Rect2(c.X - s * .3f, c.Y, s * .6f, s * .34f), new Color("a3a3a0"));
                DrawRect(new Rect2(c.X - s * .26f, c.Y - s * .34f, s * .04f, s * .34f), Wood);
                DrawRect(new Rect2(c.X + s * .22f, c.Y - s * .34f, s * .04f, s * .34f), Wood);
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .36f, -s * .3f),
                        c + new Vector2(0, -s * .46f),
                        c + new Vector2(s * .36f, -s * .3f),
                    },
                    new Color("d8352a")
                );
                Drop(c + new Vector2(0, -s * .1f), s * .1f);
                break;
            case MarketPictureKind.Counter:
                DrawStall(c, s, Gold);
                DrawHamster(c + new Vector2(0, -s * .02f), s * .16f);
                break;
            case MarketPictureKind.Exchange:
                DrawExchange(k, c, s);
                break;
            case MarketPictureKind.Wallet:
                DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .24f, s * .8f, s * .5f), new Color("8a5a32"));
                DrawRect(new Rect2(c.X - s * .4f, c.Y - s * .24f, s * .8f, s * .12f), new Color("6e4526"));
                DrawCoin(20, c + new Vector2(-s * .22f, s * .06f), s * .13f);
                Label(c + new Vector2(s * .14f, s * .06f), s * .5f, (int)(s * .3f), k.Price.ToString(), Paper);
                break;
            case MarketPictureKind.Price:
                DrawPrice(k.Price, c, s);
                break;
            case MarketPictureKind.Frame:
                DrawFrame(k.Price, k.Given, k.Paid, c, s);
                break;
            case MarketPictureKind.Decor:
                DrawDecor(k.Count, c, s);
                break;
        }
        if (Stamped)
            DrawStamp(c + new Vector2(s * .3f, s * .3f), s * .18f);
    }

    // ---- The goods ----

    /// <summary>An item about <paramref name="w"/> wide, standing on <paramref name="c"/> as its middle.</summary>
    private void DrawItem(MarketItem item, Vector2 c, float w, bool upsideDown = false)
    {
        float r = w / 2;
        switch (item)
        {
            case MarketItem.Carrot:
            {
                float dir = upsideDown ? -1 : 1;
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-r * .35f, -r * .5f * dir),
                        c + new Vector2(r * .35f, -r * .5f * dir),
                        c + new Vector2(0, r * dir),
                    },
                    new Color("f08a2c")
                );
                for (int i = -1; i <= 1; i++)
                    DrawLine(
                        c + new Vector2(0, -r * .5f * dir),
                        c + new Vector2(i * r * .3f, -r * dir),
                        Leaf,
                        Mathf.Max(2, r * .14f)
                    );
                break;
            }
            case MarketItem.Potato:
                Oval(c, new(r * .9f, r * .62f), new Color("c9a46b"));
                DrawCircle(c + new Vector2(r * .3f, -r * .1f), r * .07f, new Color("8a6a45"));
                DrawCircle(c + new Vector2(-r * .3f, r * .15f), r * .07f, new Color("8a6a45"));
                break;
            case MarketItem.Radish:
                DrawCircle(c + new Vector2(0, r * .2f), r * .55f, new Color("e0435c"));
                var radishTail = c + new Vector2(0, r * .7f);
                DrawLine(radishTail, c + new Vector2(0, r), new Color("fbfbf7"), Mathf.Max(1, r * .08f));
                Oval(c + new Vector2(-r * .25f, -r * .55f), new(r * .2f, r * .4f), Leaf);
                Oval(c + new Vector2(r * .25f, -r * .55f), new(r * .2f, r * .4f), Leaf);
                break;
            case MarketItem.Tomato:
                DrawCircle(c, r * .7f, new Color("e0352a"));
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.Tau / 5 - Mathf.Pi / 2;
                    DrawLine(
                        c + new Vector2(0, -r * .62f),
                        c + new Vector2(Mathf.Cos(a) * r * .3f, -r * .62f + Mathf.Sin(a) * r * .2f),
                        new Color("3f8a2f"),
                        Mathf.Max(2, r * .1f)
                    );
                }
                break;
            case MarketItem.Cucumber:
                Oval(c, new(r, r * .32f), new Color("3f8a2f"));
                DrawCircle(c + new Vector2(-r * .3f, -r * .08f), r * .05f, new Color("a5d96e"));
                DrawCircle(c + new Vector2(r * .3f, r * .06f), r * .05f, new Color("a5d96e"));
                break;
            case MarketItem.Pea:
                Oval(c, new(r, r * .36f), new Color("7cc35a"));
                for (int i = -1; i <= 1; i++)
                    DrawCircle(c + new Vector2(i * r * .5f, 0), r * .22f, new Color("a5d96e"));
                break;
            case MarketItem.Apple:
                DrawCircle(c + new Vector2(0, r * .1f), r * .7f, new Color("d8352a"));
                var appleStem = c + new Vector2(0, -r * .5f);
                DrawLine(appleStem, c + new Vector2(r * .08f, -r * .85f), Ink, Mathf.Max(2, r * .09f));
                Oval(c + new Vector2(r * .3f, -r * .7f), new(r * .22f, r * .1f), Leaf);
                break;
            case MarketItem.Pear:
                DrawCircle(c + new Vector2(0, r * .3f), r * .55f, new Color("c9d24a"));
                DrawCircle(c + new Vector2(0, -r * .25f), r * .34f, new Color("c9d24a"));
                var pearStem = c + new Vector2(0, -r * .55f);
                DrawLine(pearStem, c + new Vector2(r * .06f, -r * .85f), Ink, Mathf.Max(2, r * .09f));
                break;
            case MarketItem.Strawberry:
                DrawColoredPolygon(Points(c, r, new(-.6f, -.3f), new(.6f, -.3f), new(0, .8f)), new Color("e0352a"));
                DrawCircle(c + new Vector2(0, -r * .3f), r * .6f, new Color("e0352a"));
                Oval(c + new Vector2(0, -r * .75f), new(r * .45f, r * .14f), Leaf);
                for (int i = 0; i < 5; i++)
                    DrawCircle(
                        c + new Vector2((i % 3 - 1) * r * .3f, -r * .2f + (i / 3) * r * .35f),
                        r * .05f,
                        new Color("f7d93a")
                    );
                break;
            case MarketItem.Roll:
                Oval(c, new(r, r * .45f), new Color("e0a64e"));
                for (int i = -1; i <= 1; i++)
                    DrawLine(
                        c + new Vector2(i * r * .4f - r * .1f, -r * .3f),
                        c + new Vector2(i * r * .4f + r * .1f, r * .3f),
                        new Color("c98a3c"),
                        Mathf.Max(2, r * .08f)
                    );
                break;
            case MarketItem.Milk:
                DrawRect(new Rect2(c.X - r * .45f, c.Y - r * .6f, r * .9f, r * 1.5f), new Color("fbfbf7"));
                DrawRect(new Rect2(c.X - r * .45f, c.Y - r * .1f, r * .9f, r * .4f), new Color("3a74d8"));
                DrawColoredPolygon(Points(c, r, new(-.45f, -.6f), new(0, -.95f), new(.45f, -.6f)), new Color("e3e6ea"));
                break;
        }
    }

    /// <summary>
    /// So many of an item, the ones on the trailer whole and the rest faded, with the price as a number and its dots.
    /// </summary>
    private void DrawItems(MarketSketch k, Vector2 c, float s)
    {
        int count = Math.Max(1, k.Count);
        bool priced = k.Price > 0;
        float w = Mathf.Min(s * .5f, Size.X * .8f / count);
        var middle = c + new Vector2(priced ? -Size.X * .2f : 0, -s * .02f);
        for (int i = 0; i < count; i++)
        {
            var at = middle + new Vector2((i - (count - 1) / 2f) * w, 0);
            bool have = k.Given < 0 || i < k.Given;
            if (!have)
                DrawCircle(at, w * .42f, new Color(1, 1, 1, .5f));
            DrawItem(k.Item, at, w * (have ? .8f : .55f));
        }
        if (priced)
            DrawPrice(k.Price, c + new Vector2(Size.X * .24f, 0), s * .8f);
    }

    private void DrawList(MarketLine[] lines, Vector2 c, float s)
    {
        float h = Mathf.Min(s * .3f, Size.Y / Math.Max(1, lines.Length));
        var box = new Rect2(c.X - Size.X * .46f, c.Y - h * lines.Length / 2 - 4, Size.X * .92f, h * lines.Length + 8);
        DrawRect(box, Paper);
        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            float y = c.Y - h * lines.Length / 2 + h * (i + .5f);
            DrawItem(line.Item, new Vector2(box.Position.X + h * .6f, y), h * .7f);
            Label(new Vector2(box.Position.X + h * 1.5f, y), h, (int)(h * .6f), line.Count.ToString(), Ink);
            for (int d = 0; d < line.Count; d++)
            {
                var at = new Vector2(box.Position.X + h * 2.2f + d * h * .36f, y);
                if (d < line.Have)
                    DrawCircle(at, h * .13f, line.Done ? new Color("4f9d5e") : Gold);
                DrawArc(at, h * .13f, 0, Mathf.Tau, 16, Ink, Mathf.Max(1, h * .03f), true);
            }
            if (line.Done)
                DrawStamp(new Vector2(box.End.X - h * .4f, y), h * .3f);
        }
    }

    // ---- The coins ----

    /// <summary>A coin of radius <paramref name="r"/>: silver, copper or golden, with its number.</summary>
    private void DrawCoin(int value, Vector2 c, float r)
    {
        var color = new Color(MarketModels.CoinHex(value));
        DrawCircle(c, r, color.Darkened(.25f));
        DrawCircle(c, r * .86f, color);
        DrawArc(c, r * .7f, 0, Mathf.Tau, 24, color.Lightened(.3f), Mathf.Max(1, r * .05f), true);
        Label(c, r * 2, (int)(r * (value >= 10 ? .9f : 1.1f)), value.ToString(), Ink);
    }

    /// <summary>A price: its number big and as many dots under it, in rows of five.</summary>
    private void DrawPrice(int price, Vector2 c, float s)
    {
        Label(c + new Vector2(0, -s * .16f), s * .6f, (int)(s * .34f), price.ToString(), Ink);
        float d = Mathf.Min(s * .08f, Size.X * .4f / 5);
        int rows = (price + 4) / 5;
        for (int i = 0; i < price; i++)
        {
            var at = c + new Vector2((i % 5 - 2) * d * 1.3f, s * .12f + (i / 5) * d * 1.3f - (rows - 1) * d * .4f);
            DrawCircle(at, d * .5f, Gold);
            DrawArc(at, d * .5f, 0, Mathf.Tau, 12, Ink, 1, true);
        }
    }

    /// <summary>
    /// The frame of dots for change: rows of five up to the coin paid with, the price grey, what lies on the dish gold
    /// and the rest empty, so that the child sees what is still missing.
    /// </summary>
    private void DrawFrame(int price, int given, int paid, Vector2 c, float s)
    {
        int rows = Math.Max(1, paid / 5);
        float cell = Mathf.Min(Size.X * .9f / 5, Size.Y * .9f / rows);
        var origin = c - new Vector2(cell * 2.5f, cell * rows / 2f);
        for (int i = 0; i < paid; i++)
        {
            var box = new Rect2(origin + new Vector2(i % 5 * cell, i / 5 * cell), new Vector2(cell, cell));
            DrawRect(box.Grow(-2), Paper);
            DrawRect(box.Grow(-2), Ink, false, 2);
            var at = box.GetCenter();
            if (i < price)
                DrawCircle(at, cell * .34f, new Color("8a8f96"));
            else if (i < price + Math.Max(0, given))
                DrawCircle(at, cell * .34f, Gold);
        }
    }

    private void DrawExchange(MarketSketch k, Vector2 c, float s)
    {
        int count = Math.Max(1, k.Count);
        float r = Mathf.Min(s * .12f, Size.X * .55f / (count * 2.2f));
        for (int i = 0; i < count; i++)
        {
            var at = c + new Vector2(-Size.X * .44f + r * 1.1f + i * r * 2.2f, 0);
            DrawCoin(k.Coin, at, r);
            // A coin not loaded yet is pale.
            if (k.Given >= 0 && i >= k.Given)
                DrawCircle(at, r, new Color(1, 1, 1, .6f));
        }
        DrawArrow(c + new Vector2(Size.X * .1f, 0), c + new Vector2(Size.X * .22f, 0), s * .05f, Gold);
        DrawCoin(k.Paid, c + new Vector2(Size.X * .36f, 0), s * .2f);
    }

    // ---- The garden and the stalls ----

    private void DrawFlower(Vector2 c, float r, Color color)
    {
        DrawLine(c, c + new Vector2(0, r * 1.4f), new Color("3f8a2f"), Mathf.Max(2, r * .12f));
        Oval(c + new Vector2(r * .3f, r * .9f), new(r * .3f, r * .1f), Leaf);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6;
            DrawCircle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * .55f, r * .38f, color);
        }
        DrawCircle(c, r * .3f, new Color("f2c933"));
    }

    private void DrawBee(Vector2 c, float r)
    {
        Oval(c + new Vector2(-r * .2f, -r * .7f), new(r * .4f, r * .3f), new Color(1, 1, 1, .8f));
        Oval(c + new Vector2(r * .3f, -r * .7f), new(r * .4f, r * .3f), new Color(1, 1, 1, .8f));
        Oval(c, new(r, r * .7f), new Color("f2c933"));
        for (int i = -1; i <= 1; i += 2)
            DrawRect(new Rect2(c.X + i * r * .3f - r * .12f, c.Y - r * .65f, r * .24f, r * 1.3f), Ink);
        DrawCircle(c + new Vector2(r * .9f, 0), r * .4f, Ink);
    }

    private void DrawHamster(Vector2 c, float r)
    {
        DrawCircle(c + new Vector2(-r * .7f, -r * .8f), r * .3f, new Color("e3a75c"));
        DrawCircle(c + new Vector2(r * .7f, -r * .8f), r * .3f, new Color("e3a75c"));
        DrawCircle(c, r, new Color("e3a75c"));
        DrawCircle(c + new Vector2(-r * .6f, r * .2f), r * .4f, new Color("f0c086"));
        DrawCircle(c + new Vector2(r * .6f, r * .2f), r * .4f, new Color("f0c086"));
        DrawCircle(c + new Vector2(-r * .3f, -r * .2f), r * .1f, Ink);
        DrawCircle(c + new Vector2(r * .3f, -r * .2f), r * .1f, Ink);
        DrawCircle(c + new Vector2(0, r * .05f), r * .1f, new Color("eab4ad"));
    }

    private void DrawStall(Vector2 c, float s, Color awning)
    {
        DrawRect(new Rect2(c.X - s * .38f, c.Y + s * .1f, s * .76f, s * .3f), Wood);
        DrawRect(new Rect2(c.X - s * .36f, c.Y - s * .3f, s * .04f, s * .4f), new Color("8a5a32"));
        DrawRect(new Rect2(c.X + s * .32f, c.Y - s * .3f, s * .04f, s * .4f), new Color("8a5a32"));
        for (int i = 0; i < 6; i++)
            DrawRect(
                new Rect2(c.X - s * .42f + i * s * .14f, c.Y - s * .42f, s * .14f, s * .14f),
                i % 2 == 0 ? awning : Paper
            );
    }

    private void DrawCan(Vector2 c, float s)
    {
        var blue = new Color("3a74d8");
        DrawRect(new Rect2(c.X - s * .25f, c.Y - s * .2f, s * .5f, s * .45f), blue);
        DrawLine(c + new Vector2(s * .25f, 0), c + new Vector2(s * .5f, -s * .25f), blue, Mathf.Max(2, s * .08f));
        float handle = Mathf.Max(2, s * .05f);
        DrawArc(c + new Vector2(-s * .25f, 0), s * .15f, Mathf.Pi / 2, Mathf.Pi * 1.5f, 10, blue, handle);
        for (int i = 0; i < 3; i++)
            Drop(c + new Vector2(s * (.55f + i * .06f), -s * (.12f - i * .12f)), s * .05f);
    }

    private void DrawDecor(int decor, Vector2 c, float s)
    {
        switch (decor)
        {
            case 0:
                DrawLine(c + new Vector2(-s * .42f, -s * .2f), c + new Vector2(s * .42f, -s * .2f), Ink, 2);
                for (int i = 0; i < 5; i++)
                    DrawColoredPolygon(
                        new[]
                        {
                            c + new Vector2(-s * .4f + i * s * .17f, -s * .2f),
                            c + new Vector2(-s * .26f + i * s * .17f, -s * .2f),
                            c + new Vector2(-s * .33f + i * s * .17f, s * .08f),
                        },
                        new Color(MarketModels.BuntingHex[i % 3])
                    );
                break;
            case 1:
                for (int i = 0; i < 3; i++)
                {
                    var at = c + new Vector2((i - 1) * s * .24f, -s * .1f - (i % 2) * s * .1f);
                    DrawLine(at, c + new Vector2(0, s * .4f), Ink, 1.5f);
                    Oval(at, new(s * .13f, s * .16f), new Color(MarketModels.BalloonHex[i]));
                }
                break;
            default:
                DrawColoredPolygon(
                    new[]
                    {
                        c + new Vector2(-s * .34f, s * .2f),
                        c + new Vector2(-s * .34f, -s * .16f),
                        c + new Vector2(-s * .17f, 0),
                        c + new Vector2(0, -s * .26f),
                        c + new Vector2(s * .17f, 0),
                        c + new Vector2(s * .34f, -s * .16f),
                        c + new Vector2(s * .34f, s * .2f),
                    },
                    new Color("e2b13c")
                );
                break;
        }
    }

    // ---- Little helpers ----

    private void Drop(Vector2 c, float r)
    {
        var blue = new Color("3a9ad8");
        DrawCircle(c + new Vector2(0, r * .3f), r * .7f, blue);
        DrawColoredPolygon(
            new[] { c + new Vector2(-r * .6f, r * .1f), c + new Vector2(0, -r), c + new Vector2(r * .6f, r * .1f) },
            blue
        );
    }

    private void DrawArrow(Vector2 from, Vector2 to, float width, Color color)
    {
        var d = (to - from).Normalized();
        var n = new Vector2(-d.Y, d.X);
        DrawLine(from, to - d * width * 1.5f, color, width);
        var back = to - d * width * 2;
        var side = n * width * 1.4f;
        DrawColoredPolygon(new[] { to, back + side, back - side }, color);
    }

    private void Label(Vector2 c, float width, int size, string text, Color color) =>
        DrawString(
            ThemeDB.FallbackFont,
            c + new Vector2(-width / 2, size * .36f),
            text,
            HorizontalAlignment.Center,
            width,
            Math.Max(8, size),
            color
        );

    /// <summary>Points around <paramref name="c"/>, each given in radii <paramref name="r"/>.</summary>
    private static Vector2[] Points(Vector2 c, float r, params Vector2[] offsets) =>
        offsets.Select(o => c + o * r).ToArray();

    private void Oval(Vector2 c, Vector2 radius, Color color)
    {
        var points = new Vector2[24];
        for (int i = 0; i < points.Length; i++)
        {
            float a = i * Mathf.Tau / points.Length;
            points[i] = c + new Vector2(Mathf.Cos(a) * radius.X, Mathf.Sin(a) * radius.Y);
        }
        DrawColoredPolygon(points, color);
    }

    private void DrawStamp(Vector2 c, float r)
    {
        DrawCircle(c, r, new Color("4f9d5e"));
        DrawArc(c, r, 0, Mathf.Tau, 24, Colors.White, Mathf.Max(1, r * .14f), true);
        DrawPolyline(
            Points(c, r, new(-.45f, 0), new(-.1f, .4f), new(.5f, -.4f)),
            Colors.White,
            Mathf.Max(1, r * .2f),
            true
        );
    }
}
