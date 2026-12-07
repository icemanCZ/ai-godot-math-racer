using Godot;
using MathRacer.Graphics;

namespace MathRacer.Buildings;

/// <summary>
/// What the collection yard makes of each kind of waste (<c>docs/RECYCLING_PLAN.md</c>), shown beside its container once
/// two loads are in it, so that the child sees that waste becomes something new: a bench of plastic, a pile of exercise
/// books of paper, jars of glass, a bed of flowers on compost, a watering can of metal, a shed roofed with boards pressed
/// of cartons and, of clothes, a line of washing and a basket with a blanket. Each faces local +Z (towards the lane) and
/// keeps within 2.8 m along local X and 2.4 m along local Z of its origin, its foot at the origin's height.
/// </summary>
internal static class RecyclingProducts
{
    internal static Node3D Build(WasteKind kind)
    {
        var node = new Node3D();
        switch (kind)
        {
            case WasteKind.Plastic:
                Bench(node);
                break;
            case WasteKind.Paper:
                Books(node);
                break;
            case WasteKind.Glass:
                Jars(node);
                break;
            case WasteKind.Bio:
                Flowers(node);
                break;
            case WasteKind.Metal:
                WateringCan(node);
                break;
            case WasteKind.Carton:
                Shed(node);
                break;
            case WasteKind.Clothes:
                Washing(node);
                break;
        }
        return node;
    }

    /// <summary>A bench of coloured plastic boards: the plastic bottles became it.</summary>
    private static void Bench(Node3D node)
    {
        string[] boards = { "f2c230", "e05a4a", "4a86d4" };
        for (int i = 0; i < 3; i++)
            Art.Block(node, new(0, .5f, -.25f + i * .2f), new(2.2f, .07f, .17f), boards[i]);
        for (int i = 0; i < 2; i++)
            Art.Block(node, new(0, .78f + i * .2f, -.45f), new(2.2f, .14f, .06f), boards[(i + 1) % 3]);
        foreach (float x in new[] { -.95f, .95f })
        {
            Art.Block(node, new(x, .25f, 0), new(.1f, .5f, .55f), "5d6066");
            Art.Block(node, new(x, .7f, -.47f), new(.1f, .5f, .08f), "5d6066");
        }
    }

    /// <summary>A table with stacks of new exercise books in bright covers.</summary>
    private static void Books(Node3D node)
    {
        Art.Block(node, new(0, .6f, 0), new(1.8f, .08f, .9f), "c8a06a");
        foreach (float x in new[] { -.8f, .8f })
        foreach (float z in new[] { -.35f, .35f })
            Art.Block(node, new(x, .3f, z), new(.08f, .6f, .08f), "8a6a3a");
        string[] covers = { "e05a4a", "4a86d4", "f2c23a", "5fae62", "a46ad4" };
        for (int stack = 0; stack < 3; stack++)
        for (int i = 0; i < 6; i++)
            Art.Block(
                node,
                new(-.55f + stack * .55f, .67f + i * .06f, 0),
                new(.42f, .05f, .3f),
                covers[(i + stack) % 5]
            ).RotationDegrees = new(0, i * 7 - 18, 0);
    }

    /// <summary>A shelf with rows of new clean jars and glasses.</summary>
    private static void Jars(Node3D node)
    {
        foreach (float y in new[] { .35f, .85f })
            Art.Block(node, new(0, y, 0), new(2, .06f, .55f), "b58a4f");
        foreach (float x in new[] { -.95f, .95f })
            Art.Block(node, new(x, .55f, 0), new(.08f, 1.1f, .55f), "8a6a3a");
        for (int row = 0; row < 2; row++)
        for (int i = 0; i < 6; i++)
        {
            float x = -.75f + i * .3f,
                y = row == 0 ? .5f : 1;
            Art.Cylinder(node, new(x, y, 0), .11f, .11f, .24f, i % 2 == 0 ? "bfe3d0" : "d8eef4");
            Art.Cylinder(node, new(x, y + .14f, 0), .11f, .11f, .04f, i % 3 == 0 ? "e05a4a" : "d7b04a");
        }
    }

    /// <summary>A wooden compost bin and a bed of dark soil with flowers growing out of it.</summary>
    private static void Flowers(Node3D node)
    {
        for (int i = 0; i < 4; i++)
        {
            Art.Block(node, new(-.8f, .12f + i * .2f, -.5f), new(1.1f, .14f, .06f), "8a6a3a");
            Art.Block(node, new(-.8f, .12f + i * .2f, .5f), new(1.1f, .14f, .06f), "8a6a3a");
            Art.Block(node, new(-1.35f, .12f + i * .2f, 0), new(.06f, .14f, 1.06f), "8a6a3a");
        }
        Art.Ball(node, new(-.8f, .6f, 0), new(1, .5f, .9f), "5b3a22");
        Art.Ball(node, new(.6f, .06f, 0), new(1.5f, .22f, 1.4f), "4a2f1c");
        string[] petals = { "e05a8a", "f2c23a", "f4f2ec", "a46ad4", "e05a4a" };
        for (int i = 0; i < 9; i++)
        {
            float x = .1f + (i % 3) * .45f,
                z = -.45f + (i / 3) * .45f,
                h = .35f + (i * 7 % 4) * .06f;
            Art.Cylinder(node, new(x, h / 2, z), .02f, .02f, h, "4f8a3a");
            Art.Ball(node, new(x, h, z), new(.2f, .1f, .2f), petals[i % 5]);
            Art.Ball(node, new(x, h + .03f, z), Vector3.One * .07f, "f2d34a");
        }
    }

    /// <summary>A shiny new watering can standing by a little tub of water.</summary>
    private static void WateringCan(Node3D node)
    {
        var can = new Node3D { Position = new(-.3f, 0, 0) };
        node.AddChild(can);
        Art.Cylinder(can, new(0, .35f, 0), .32f, .3f, .7f, "c9ced4");
        Art.Cylinder(can, new(0, .7f, 0), .2f, .26f, .08f, "a7adb3");
        var spout = Art.Cylinder(can, new(.5f, .6f, 0), .05f, .08f, .8f, "c9ced4");
        spout.RotationDegrees = new(0, 0, -55);
        Art.Cylinder(can, new(.82f, .86f, 0), .14f, .1f, .08f, "a7adb3").RotationDegrees = new(0, 0, -55);
        var handle = Art.Block(can, new(-.1f, .92f, 0), new(.5f, .06f, .06f), "a7adb3");
        handle.RotationDegrees = new(0, 0, -20);
        Art.Cylinder(node, new(.8f, .2f, 0), .45f, .4f, .4f, "8a9096");
        Art.Cylinder(node, new(.8f, .38f, 0), .4f, .4f, .04f, "6fb7e0");
    }

    /// <summary>A small wooden shed whose roof is made of grey-green boards pressed of milk cartons.</summary>
    private static void Shed(Node3D node)
    {
        Art.Block(node, new(0, .9f, -.2f), new(2.4f, 1.8f, 1.6f), "c08a55");
        Art.Block(node, new(0, .7f, .61f), new(.8f, 1.4f, .04f), "8a5a3a");
        Art.Ball(node, new(.25f, .75f, .64f), Vector3.One * .07f, "d7b04a");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(node, new(0, 2.02f, -.2f + side * .5f), new(2.7f, .08f, 1.2f), "7a8a74");
            roof.RotationDegrees = new(side * 22, 0, 0);
            // The pressed boards show the colours of the cartons in little flecks.
            for (int i = 0; i < 5; i++)
                Art.Block(roof, new(-1.1f + i * .55f, .045f, (i % 2) * .2f - .1f), new(.12f, .01f, .1f), "f08a2c");
        }
    }

    /// <summary>A washing line between two posts with clean shirts on it and a basket with a folded blanket.</summary>
    private static void Washing(Node3D node)
    {
        foreach (float x in new[] { -1.2f, 1.2f })
            Art.Block(node, new(x, .9f, -.4f), new(.08f, 1.8f, .08f), "8a6a3a");
        Art.Block(node, new(0, 1.7f, -.4f), new(2.4f, .02f, .02f), "f4f2ec");
        string[] shirts = { "e05a4a", "4a86d4", "f2c23a", "5fae62" };
        for (int i = 0; i < 4; i++)
        {
            float x = -.85f + i * .57f;
            Art.Block(node, new(x, 1.42f, -.4f), new(.42f, .5f, .04f), shirts[i]);
            Art.Block(node, new(x, 1.58f, -.4f), new(.62f, .16f, .04f), shirts[i]);
        }
        Art.Cylinder(node, new(.4f, .2f, .45f), .45f, .35f, .4f, "c8a06a");
        Art.Block(node, new(.4f, .45f, .45f), new(.6f, .14f, .5f), "e3a0c8");
    }
}
