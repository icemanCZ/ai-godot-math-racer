using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// The things of waste of the collection yard (<c>docs/RECYCLING_PLAN.md</c>) as small models, three of each kind: a
/// heap of one of them lies by a road, rides on the trailer and is tipped into its container. Each heap fits on the bed
/// of the trailer (1.75 × 2.15 m) round its origin, with its foot at the origin's height. They are made to be told apart
/// at a glance: a plastic bottle has a coloured cap and label, a glass bottle is dark green, a can is silver.
/// </summary>
internal static class WasteModels
{
    /// <summary>A heap of the <paramref name="item"/>-th thing of a kind, its foot at the origin.</summary>
    internal static Node3D Heap(WasteKind kind, int item)
    {
        var heap = new Node3D { Name = $"Waste{kind}{item}" };
        switch (kind)
        {
            case WasteKind.Plastic:
                Plastic(heap, item);
                break;
            case WasteKind.Paper:
                Paper(heap, item);
                break;
            case WasteKind.Glass:
                Glass(heap, item);
                break;
            case WasteKind.Bio:
                Bio(heap, item);
                break;
            case WasteKind.Metal:
                Metal(heap, item);
                break;
            case WasteKind.Carton:
                Carton(heap, item);
                break;
            case WasteKind.Clothes:
                Clothes(heap, item);
                break;
        }
        return heap;
    }

    /// <summary>Spots of a heap of up to nine things over the bed, from its middle outward.</summary>
    private static readonly Vector2[] Spots =
    {
        new(0, 0),
        new(-.45f, -.5f),
        new(.45f, .5f),
        new(.45f, -.55f),
        new(-.45f, .55f),
        new(0, -.85f),
        new(0, .85f),
        new(-.55f, 0),
        new(.55f, 0),
    };

    private static Vector3 Spot(int i, float y) => new(Spots[i % Spots.Length].X, y, Spots[i % Spots.Length].Y);

    /// <summary>A bottle lying on its side along <paramref name="yaw"/>: a body, a neck, a cap and a band of label.</summary>
    private static void Bottle(
        Node3D parent,
        Vector3 at,
        float yaw,
        float radius,
        float length,
        string body,
        string cap,
        string? label
    )
    {
        var bottle = new Node3D { Position = at, Rotation = new Vector3(0, yaw, Mathf.Pi / 2) };
        parent.AddChild(bottle);
        Art.Cylinder(bottle, Vector3.Zero, radius, radius, length, body);
        Art.Cylinder(bottle, new(0, length * .5f + .06f, 0), radius * .8f, radius * .35f, .12f, body);
        Art.Cylinder(bottle, new(0, length * .5f + .16f, 0), radius * .4f, radius * .4f, .07f, cap);
        if (label != null)
            Art.Cylinder(bottle, new(0, -length * .05f, 0), radius * 1.04f, radius * 1.04f, length * .4f, label);
    }

    private static void Plastic(Node3D heap, int item)
    {
        string[] caps = { "e0453a", "2f6fd0", "3fae5a", "f2c230" };
        switch (item)
        {
            case 0:
                // Plastic bottles of lemonade: pale blue bodies with coloured caps and labels.
                for (int i = 0; i < 7; i++)
                    Bottle(
                        heap,
                        Spot(i, .14f + i / 4 * .2f),
                        i * 1.1f,
                        .12f,
                        .55f,
                        "cfe8f2",
                        caps[i % 4],
                        caps[(i + 2) % 4]
                    );
                break;
            case 1:
                // Yoghurt cups: small white cups with a coloured rim, some lying, some standing.
                for (int i = 0; i < 9; i++)
                {
                    var cup = Art.Cylinder(heap, Spot(i, .12f + i / 5 * .16f), .1f, .13f, .2f, "fbfaf5");
                    cup.RotationDegrees = new(i % 3 == 0 ? 0 : 90, i * 37, 0);
                    Art.Cylinder(cup, new(0, .1f, 0), .14f, .14f, .03f, caps[i % 4]);
                }
                break;
            default:
                // Plastic bags crumpled into soft balls.
                for (int i = 0; i < 7; i++)
                    Art.Ball(heap, Spot(i, .2f + i / 4 * .15f), new(.42f, .3f, .38f), caps[i % 4]);
                break;
        }
    }

    private static void Paper(Node3D heap, int item)
    {
        switch (item)
        {
            case 0:
                // Bundles of newspapers tied with string: grey-white stacks with dark lines of print.
                for (int i = 0; i < 4; i++)
                {
                    var bundle = new Node3D
                    {
                        Position = Spot(i, .12f + i / 3 * .26f),
                        Rotation = new Vector3(0, i * .4f, 0),
                    };
                    heap.AddChild(bundle);
                    Art.Block(bundle, Vector3.Zero, new(.6f, .24f, .45f), "e9e6dc");
                    Art.Block(bundle, new(0, .121f, -.05f), new(.45f, .005f, .04f), "4a4a4a");
                    Art.Block(bundle, new(0, .121f, .07f), new(.45f, .005f, .03f), "8a8a8a");
                    Art.Block(bundle, Vector3.Zero, new(.04f, .26f, .47f), "b58a4f");
                }
                break;
            case 1:
                // Paper boxes, folded flat and whole.
                for (int i = 0; i < 5; i++)
                    Art.Block(
                        heap,
                        Spot(i, .2f + i / 3 * .38f),
                        new(.6f, .38f, .5f),
                        i % 2 == 0 ? "c8a06a" : "b78c55"
                    ).RotationDegrees = new(0, i * 23, 0);
                break;
            default:
                // Old exercise books in coloured covers.
                string[] covers = { "e05a4a", "4a86d4", "f2c23a", "5fae62" };
                for (int i = 0; i < 9; i++)
                    Art.Block(heap, Spot(i, .05f + i / 4 * .07f), new(.42f, .05f, .3f), covers[i % 4]).RotationDegrees =
                        new(0, i * 31, 0);
                break;
        }
    }

    private static void Glass(Node3D heap, int item)
    {
        switch (item)
        {
            case 0:
                // Pickle jars: short green glass jars with golden lids.
                for (int i = 0; i < 7; i++)
                {
                    var at = Spot(i, .14f + i / 5 * .28f);
                    Art.Cylinder(heap, at, .15f, .15f, .28f, "9fd0a6");
                    Art.Cylinder(heap, at + new Vector3(0, .16f, 0), .15f, .15f, .05f, "d7b04a");
                }
                break;
            case 1:
                // Glass bottles: dark green, long, without labels.
                for (int i = 0; i < 6; i++)
                    Bottle(heap, Spot(i, .12f + i / 4 * .2f), i * 1.3f, .11f, .6f, "2f6b3a", "2f6b3a", null);
                break;
            default:
                // Little bottles of syrup: clear glass with red syrup inside and a white cap.
                for (int i = 0; i < 7; i++)
                {
                    var at = Spot(i, .16f);
                    Art.Cylinder(heap, at, .1f, .1f, .32f, "f0b8b8");
                    Art.Cylinder(heap, at + new Vector3(0, .2f, 0), .05f, .05f, .08f, "fbfaf5");
                }
                break;
        }
    }

    private static void Bio(Node3D heap, int item)
    {
        switch (item)
        {
            case 0:
                // Apple cores and banana skins on a heap of peel.
                Art.Ball(heap, new(0, .12f, 0), new(1.2f, .3f, 1.5f), "9b7a3a");
                for (int i = 0; i < 4; i++)
                {
                    var core = Spot(i + 1, .3f);
                    Art.Ball(heap, core, new(.13f, .2f, .13f), "f3e7b5");
                    Art.Ball(heap, core + new Vector3(0, .12f, 0), new(.12f, .06f, .12f), "c94b3a");
                    Art.Cylinder(heap, core + new Vector3(0, .2f, 0), .015f, .015f, .08f, "6b4a2a");
                }
                for (int i = 0; i < 3; i++)
                    Art.Ball(heap, Spot(i + 5, .3f), new(.12f, .07f, .45f), "f2d34a").RotationDegrees = new(
                        0,
                        i * 50,
                        20
                    );
                break;
            case 1:
                // Leaves and grass: a soft mound of green and autumn colours.
                Art.Ball(heap, new(0, .15f, 0), new(1.3f, .5f, 1.6f), "6a9a3a");
                for (int i = 0; i < 8; i++)
                    Art.Ball(
                        heap,
                        Spot(i, .38f),
                        new(.22f, .05f, .16f),
                        i % 2 == 0 ? "d98a2a" : "b9442a"
                    ).RotationDegrees = new(0, i * 45, 10);
                break;
            default:
                // Egg shells: white halves lying open.
                Art.Ball(heap, new(0, .08f, 0), new(1, .2f, 1.3f), "8a6a3a");
                for (int i = 0; i < 9; i++)
                    Art.Ball(heap, Spot(i, .2f), new(.13f, .09f, .16f), i % 3 == 0 ? "efe2c8" : "fbf6ea");
                break;
        }
    }

    private static void Metal(Node3D heap, int item)
    {
        string[] labels = { "d9452f", "2f6fd0", "f2c230", "3fae5a" };
        switch (item)
        {
            case 0:
                // Cans of lemonade: silver with a coloured band, some lying down.
                for (int i = 0; i < 9; i++)
                {
                    var can = Art.Cylinder(heap, Spot(i, .1f + i / 5 * .2f), .09f, .09f, .24f, "c9ced4");
                    can.RotationDegrees = new(i % 2 == 0 ? 90 : 0, i * 40, 0);
                    Art.Cylinder(can, Vector3.Zero, .093f, .093f, .14f, labels[i % 4]);
                }
                break;
            case 1:
                // Tins of beans: grey tins with a paper label and a ribbed lid.
                for (int i = 0; i < 7; i++)
                {
                    var tin = Art.Cylinder(heap, Spot(i, .13f + i / 5 * .26f), .13f, .13f, .26f, "a7adb3");
                    Art.Cylinder(tin, Vector3.Zero, .133f, .133f, .16f, i % 2 == 0 ? "e07a3a" : "f2e0b0");
                }
                break;
            default:
                // Kitchen foil squeezed into shiny balls.
                for (int i = 0; i < 6; i++)
                    Art.Ball(heap, Spot(i, .22f + i / 4 * .14f), Vector3.One * .36f, "e6e9ec");
                break;
        }
    }

    private static void Carton(Node3D heap, int item)
    {
        // A carton is a box with a gabled top; milk is white and blue, juice orange with a straw, cocoa brown.
        (string Body, string Band) look = item switch
        {
            0 => ("fbfaf5", "4a86d4"),
            1 => ("f08a2c", "5fae62"),
            _ => ("8a5a3a", "f2d6a0"),
        };
        float height = item == 1 ? .26f : .42f;
        for (int i = 0; i < (item == 1 ? 9 : 6); i++)
        {
            var box = new Node3D { Position = Spot(i, height / 2 + i / 5 * .2f), Rotation = new(0, i * .5f, 0) };
            heap.AddChild(box);
            if (i % 3 == 2)
                box.RotationDegrees = new(90, i * 30, 0);
            Art.Block(box, Vector3.Zero, new(.2f, height, .2f), look.Body);
            Art.Block(box, new(0, -height * .1f, 0), new(.205f, height * .35f, .205f), look.Band);
            if (item == 1)
                Art.Cylinder(box, new(.05f, height / 2 + .07f, 0), .012f, .012f, .16f, "f4f2ec");
            else
                Art.Block(box, new(0, height / 2 + .04f, 0), new(.2f, .08f, .03f), look.Body);
        }
    }

    private static void Clothes(Node3D heap, int item)
    {
        string[] colors = { "e05a4a", "4a86d4", "f2c23a", "5fae62", "a46ad4" };
        switch (item)
        {
            case 0:
                // Shirts and trousers folded and tied into bundles.
                for (int i = 0; i < 6; i++)
                    Art.Block(heap, Spot(i, .1f + i / 4 * .18f), new(.55f, .16f, .42f), colors[i % 5]).RotationDegrees =
                        new(0, i * 27, 0);
                break;
            case 1:
                // Shoes tied in pairs by their laces.
                for (int i = 0; i < 4; i++)
                {
                    var pair = new Node3D { Position = Spot(i, .09f), Rotation = new(0, i * .8f, 0) };
                    heap.AddChild(pair);
                    foreach (float x in new[] { -.1f, .1f })
                    {
                        Art.Block(pair, new(x, 0, 0), new(.16f, .16f, .38f), colors[i % 5]);
                        Art.Block(pair, new(x, -.07f, 0), new(.17f, .04f, .4f), "f4f2ec");
                    }
                    Art.Block(pair, new(0, .09f, .05f), new(.22f, .02f, .02f), "f4f2ec");
                }
                break;
            default:
                // A teddy bear sitting on a heap of soft toys.
                for (int i = 1; i < 5; i++)
                    Art.Ball(heap, Spot(i, .14f), new(.32f, .26f, .32f), colors[i % 5]);
                var bear = new Node3D { Position = new(0, .1f, 0) };
                heap.AddChild(bear);
                Art.Ball(bear, new(0, .22f, 0), new(.36f, .4f, .32f), "a5734a");
                Art.Ball(bear, new(0, .55f, 0), new(.3f, .28f, .28f), "a5734a");
                foreach (float x in new[] { -.13f, .13f })
                {
                    Art.Ball(bear, new(x, .7f, 0), Vector3.One * .1f, "a5734a");
                    Art.Ball(bear, new(x * .5f, .6f, .14f), Vector3.One * .04f, "2a2522");
                }
                Art.Ball(bear, new(0, .52f, .15f), new(.12f, .09f, .06f), "e8c9a0");
                break;
        }
    }
}
