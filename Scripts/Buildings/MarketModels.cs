using System.Collections.Generic;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of the garden and market (<c>docs/MARKET_PLAN.md</c>) as simple models: each crop and item, the Czech
/// coins in their colours, the barrel of water, a plant at each part of its growth, what lies on the trailer, and the
/// stalls. Every model is new for its place, so nothing is shared between nodes that come and go.
/// </summary>
internal static class MarketModels
{
    public const string Soil = "6b4a2e",
        Leaf = "5fae3e",
        DarkLeaf = "3f8a2f",
        Wood = "b07a45";

    /// <summary>The colours of the stall's bunting, flag after flag, and of its three balloons.</summary>
    public static readonly string[] BuntingHex =  { "e0433a", "f2c933", "3a74d8" },
        BalloonHex =  { "e0433a", "3a74d8", "f59ac0" };

    /// <summary>The colour of each coin: the silver ones, the copper ten and the golden twenty.</summary>
    public static string CoinHex(int value) =>
        value switch
        {
            10 => "c8794a",
            20 => "e2b13c",
            _ => "cfd3d8",
        };

    /// <summary>The radius of each coin, about as they differ in the hand.</summary>
    public static float CoinRadius(int value) =>
        value switch
        {
            1 => .16f,
            2 => .18f,
            5 => .21f,
            10 => .2f,
            _ => .22f,
        };

    /// <summary>An item about <paramref name="size"/> metres big, standing on its node.</summary>
    internal static Node3D Item(MarketItem item, float size = .5f)
    {
        var root = new Node3D { Name = item.ToString(), Scale = Vector3.One * size / .5f };
        switch (item)
        {
            case MarketItem.Carrot:
            {
                var body = Art.Cylinder(root, new(0, .22f, 0), .02f, .1f, .44f, "f08a2c");
                body.RotationDegrees = new Vector3(0, 0, 0);
                Tuft(root, new(0, .48f, 0), .08f);
                break;
            }
            case MarketItem.Potato:
                Art.Ball(root, new(0, .12f, 0), new(.2f, .13f, .15f), "c9a46b");
                Art.Ball(root, new(.07f, .2f, .05f), new(.02f, .02f, .02f), "8a6a45");
                break;
            case MarketItem.Radish:
                Art.Ball(root, new(0, .12f, 0), new(.12f, .12f, .12f), "e0435c");
                Art.Cylinder(root, new(0, .02f, 0), .005f, .03f, .06f, "fbfbf7");
                Tuft(root, new(0, .24f, 0), .07f);
                break;
            case MarketItem.Tomato:
                Art.Ball(root, new(0, .12f, 0), new(.14f, .12f, .14f), "e0352a");
                Art.Ball(root, new(0, .235f, 0), new(.06f, .02f, .06f), DarkLeaf);
                break;
            case MarketItem.Cucumber:
            {
                var body = Art.Ball(root, new(0, .08f, 0), new(.08f, .08f, .24f), "3f8a2f");
                body.RotationDegrees = new Vector3(0, 30, 0);
                break;
            }
            case MarketItem.Pea:
            {
                var pod = Art.Ball(root, new(0, .06f, 0), new(.06f, .05f, .2f), "7cc35a");
                pod.RotationDegrees = new Vector3(0, -20, 0);
                for (int i = -1; i <= 1; i++)
                    Art.Ball(root, new(i * .03f, .1f, i * .08f), new(.035f, .035f, .035f), "a5d96e");
                break;
            }
            case MarketItem.Apple:
                Art.Ball(root, new(0, .13f, 0), new(.14f, .13f, .14f), "d8352a");
                Art.Cylinder(root, new(0, .27f, 0), .01f, .01f, .06f, "6b3f1f");
                Art.Ball(root, new(.04f, .28f, 0), new(.04f, .015f, .025f), Leaf);
                break;
            case MarketItem.Pear:
                Art.Ball(root, new(0, .1f, 0), new(.13f, .11f, .13f), "c9d24a");
                Art.Ball(root, new(0, .22f, 0), new(.08f, .1f, .08f), "c9d24a");
                Art.Cylinder(root, new(0, .33f, 0), .01f, .01f, .06f, "6b3f1f");
                break;
            case MarketItem.Strawberry:
            {
                var berry = Art.Cylinder(root, new(0, .1f, 0), .1f, .02f, .2f, "e0352a");
                berry.RotationDegrees = new Vector3(180, 0, 0);
                Art.Ball(root, new(0, .2f, 0), new(.08f, .02f, .08f), Leaf);
                break;
            }
            case MarketItem.Roll:
            {
                var roll = Art.Ball(root, new(0, .07f, 0), new(.08f, .07f, .2f), "e0a64e");
                roll.RotationDegrees = new Vector3(0, 0, 0);
                for (int i = -1; i <= 1; i++)
                    Art.Ball(root, new(0, .12f, i * .08f), new(.07f, .025f, .02f), "c98a3c");
                break;
            }
            case MarketItem.Milk:
                Art.Block(root, new(0, .16f, 0), new(.16f, .32f, .16f), "fbfbf7");
                Art.Block(root, new(0, .16f, .081f), new(.14f, .12f, .005f), "3a74d8");
                var top = Art.Block(root, new(0, .34f, 0), new(.16f, .06f, .12f), "fbfbf7");
                top.RotationDegrees = new Vector3(0, 0, 0);
                break;
        }
        return root;
    }

    private static void Tuft(Node3D root, Vector3 at, float size)
    {
        for (int i = 0; i < 3; i++)
        {
            var place = at + new Vector3((i - 1) * size * .4f, size * .6f, 0);
            var leaf = Art.Ball(root, place, new(size * .25f, size, size * .12f), Leaf);
            leaf.RotationDegrees = new Vector3(0, i * 60, (i - 1) * 22);
        }
    }

    /// <summary>A coin lying flat, its value shown by dots on its face: one, two or five, a ten or two tens of dots.</summary>
    internal static Node3D Coin(int value, float scale = 1)
    {
        var root = new Node3D { Name = $"Coin{value}", Scale = Vector3.One * scale };
        float r = CoinRadius(value);
        Art.Cylinder(root, new(0, .02f, 0), r, r, .04f, CoinHex(value));
        string face = value switch
        {
            20 => "f2cf68",
            10 => "dd915c",
            _ => "e3e6ea",
        };
        Art.Cylinder(root, new(0, .042f, 0), r * .82f, r * .82f, .005f, face);
        int dots = value switch
        {
            10 => 10,
            20 => 10,
            _ => value,
        };
        for (int i = 0; i < dots; i++)
        {
            float turn = i * Mathf.Tau / dots;
            Vector3 at =
                dots == 1 ? Vector3.Zero
                : dots <= 5 ? new(Mathf.Sin(turn) * r * .45f, 0, Mathf.Cos(turn) * r * .45f)
                : new((i % 5 - 2) * r * .28f, 0, (i / 5 - .5f) * r * .5f);
            Art.Ball(root, at + new Vector3(0, .047f, 0), new(r * .1f, r * .04f, r * .1f), "2a2c30");
        }
        return root;
    }

    /// <summary>The barrel of water from the well.</summary>
    internal static Node3D Barrel()
    {
        var root = new Node3D { Name = "Barrel" };
        Art.Cylinder(root, new(0, .3f, 0), .3f, .3f, .6f, "6b8fb8");
        foreach (float y in new[] { .1f, .5f })
            Art.Cylinder(root, new(0, y, 0), .315f, .315f, .05f, "4a4f55");
        Art.Cylinder(root, new(0, .6f, 0), .27f, .27f, .01f, "7fc4ef");
        return root;
    }

    /// <summary>What the trailer carries for the market, heaped on it.</summary>
    internal static Node3D Cargo(IReadOnlyList<(MarketItem Item, int Coin, bool Water)> loads)
    {
        var root = new Node3D { Name = "MarketCargo" };
        for (int i = 0; i < loads.Count; i++)
        {
            var (item, coin, water) = loads[i];
            Node3D piece =
                water ? Barrel()
                : coin > 0 ? Coin(coin, 1.6f)
                : Item(item, .42f);
            float x = (i % 3 - 1) * .5f,
                z = (i / 3 % 3 - 1) * .55f,
                y = coin > 0 ? i * .07f : 0;
            piece.Position = water ? Vector3.Zero : new Vector3(x, y, z);
            if (coin > 0)
                piece.Position = new Vector3((i % 2) * .2f - .1f, i * .07f, 0);
            root.AddChild(piece);
        }
        return root;
    }

    /// <summary>
    /// A plant of a bed at a part of its growth: a seed in a little mound (0), a root under the ground with a tip (1), a
    /// stem (2), its leaves (3), its flower (4), then ripe with what it gives (5); it droops while it waits for water.
    /// </summary>
    internal static Node3D Plant(MarketItem crop, int part, bool drooping)
    {
        var root = new Node3D { Name = $"Plant{part}" };
        if (part < 0)
            return root;
        Art.Ball(root, new(0, .05f, 0), new(.5f, .12f, .5f), Soil);
        if (part == 0)
        {
            Art.Ball(root, new(0, .16f, 0), new(.07f, .05f, .05f), "c9a46b");
            return root;
        }
        // The root is drawn white just above the soil, as a picture book cuts the ground open.
        Art.Cylinder(root, new(0, .1f, .45f), .015f, .04f, .25f, "f2ead8").RotationDegrees = new Vector3(90, 0, 0);
        if (part == 1)
            return root;
        float tall = drooping ? .5f : .9f;
        var stem = Art.Cylinder(root, new(0, .1f + tall / 2, 0), .04f, .05f, tall, DarkLeaf);
        if (drooping)
            stem.RotationDegrees = new Vector3(0, 0, 30);
        if (part == 2)
            return root;
        for (int i = 0; i < 4; i++)
        {
            float y = .3f + i * .16f;
            var leaf = Art.Ball(root, new((i % 2 == 0 ? 1 : -1) * .2f, y, 0), new(.22f, .05f, .12f), Leaf);
            leaf.RotationDegrees = new Vector3(0, i * 40, (i % 2 == 0 ? -1 : 1) * (drooping ? 40 : 15));
        }
        if (part == 3)
            return root;
        if (part == 4)
        {
            var top = new Vector3(0, .15f + tall, 0);
            for (int i = 0; i < 5; i++)
                Art.Ball(
                    root,
                    top + new Vector3(Mathf.Sin(i * 1.26f) * .1f, 0, Mathf.Cos(i * 1.26f) * .1f),
                    new(.08f, .04f, .08f),
                    FlowerHexOf(crop)
                );
            Art.Ball(root, top, new(.06f, .05f, .06f), "f2c933");
            return root;
        }
        // Ripe: what it gives shows where it grows, under the ground at the foot or on the plant.
        if (MarketPlans.Growth(crop) == MarketGrowth.Under)
            for (int i = 0; i < 3; i++)
            {
                var item = Item(crop, .45f);
                item.Position = new Vector3((i - 1) * .3f, .02f, .25f);
                item.RotationDegrees = new Vector3(crop == MarketItem.Carrot ? 180 : 0, 0, 0);
                if (crop == MarketItem.Carrot)
                    item.Position += new Vector3(0, .4f, 0);
                root.AddChild(item);
            }
        else
            for (int i = 0; i < 3; i++)
            {
                var item = Item(crop, .4f);
                item.Position = new Vector3((i - 1) * .24f, .45f + (i % 2) * .25f, .15f);
                root.AddChild(item);
            }
        return root;
    }

    /// <summary>The flower of a crop of the beds, white or yellow as most of them are.</summary>
    private static string FlowerHexOf(MarketItem crop) =>
        crop switch
        {
            MarketItem.Potato => "c9a6e8",
            MarketItem.Tomato or MarketItem.Cucumber => "f7d93a",
            MarketItem.Pea => "fbfbf7",
            _ => "fbfbf7",
        };

    /// <summary>A flower of the bumblebee's box, of its colour, on a stem with two leaves; or the fruit grown from it.</summary>
    internal static Node3D Flower(int flower, bool fruit)
    {
        var root = new Node3D { Name = $"Flower{flower}" };
        Art.Cylinder(root, new(0, .6f, 0), .04f, .05f, 1.2f, DarkLeaf);
        foreach (int side in new[] { -1, 1 })
        {
            var leaf = Art.Ball(root, new(side * .2f, .5f, 0), new(.2f, .05f, .1f), Leaf);
            leaf.RotationDegrees = new Vector3(0, 0, side * -20);
        }
        var top = new Vector3(0, 1.3f, 0);
        if (fruit)
        {
            var item = Item(MarketPlans.FlowerFruit(flower), .6f);
            item.Position = top - new Vector3(0, .15f, 0);
            root.AddChild(item);
            return root;
        }
        for (int i = 0; i < 6; i++)
            Art.Ball(
                root,
                top + new Vector3(Mathf.Sin(i * Mathf.Tau / 6) * .22f, Mathf.Cos(i * Mathf.Tau / 6) * .22f, 0),
                new(.16f, .16f, .05f),
                MarketPlans.FlowerHex[flower]
            );
        Art.Ball(root, top + new Vector3(0, 0, .03f), new(.12f, .12f, .06f), "f2c933");
        return root;
    }

    /// <summary>
    /// A stall of the market facing +Z: a counter of boards, two posts and a striped awning of its colour, with its goods
    /// heaped on the counter and a board with the picture of what it sells.
    /// </summary>
    internal static Node3D Stall(string color, MarketItem goods, float width = 3.6f)
    {
        var root = new Node3D { Name = "Stall" };
        Art.Block(root, new(0, .55f, 0), new(width, 1.1f, 1.2f), Wood);
        Art.Block(root, new(0, 1.12f, 0), new(width + .2f, .06f, 1.4f), "8a5a32");
        foreach (int side in new[] { -1, 1 })
        foreach (float z in new[] { -.55f, .55f })
            Art.Block(root, new(side * (width / 2 - .05f), 1.6f, z), new(.12f, 3.2f, .12f), "8a5a32");
        for (int i = 0; i < 6; i++)
        {
            var stripe = Art.Block(
                root,
                new(-width / 2 + width / 12 + i * width / 6, 3.15f, .2f),
                new(width / 6, .08f, 1.9f),
                i % 2 == 0 ? color : "fbfbf7"
            );
            stripe.RotationDegrees = new Vector3(14, 0, 0);
        }
        for (int i = 0; i < 6; i++)
        {
            var item = Item(goods, .38f);
            item.Position = new Vector3(-width / 2 + .5f + (i % 3) * .55f, 1.15f, -.25f + (i / 3) * .4f);
            root.AddChild(item);
        }
        // The board over the awning with what the stall sells, big enough to see from the gate.
        Art.Block(root, new(0, 3.75f, .7f), new(1.3f, .9f, .06f), "fbf6ea");
        var sign = Item(goods, .8f);
        sign.Position = new Vector3(0, 3.45f, .76f);
        root.AddChild(sign);
        return root;
    }
}
