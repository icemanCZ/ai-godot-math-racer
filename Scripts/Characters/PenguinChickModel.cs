using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The penguin chick Kopeček of the ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>): a little round penguin, fluffy
/// grey with a white face, who holds a small cone with a pink scoop in his flipper.
/// </summary>
internal static class PenguinChickModel
{
    /// <summary>The chick on the model node of a pet, or on any node, looking along +Z.</summary>
    internal static void Build(Node3D parent)
    {
        Art.Ball(parent, new(0, .3f, 0), new(.4f, .46f, .38f), "7d8590");
        Art.Ball(parent, new(0, .28f, .12f), new(.28f, .34f, .2f), "f6f4ee");
        Art.Ball(parent, new(0, .62f, 0), new(.32f, .3f, .3f), "2f3540");
        Art.Ball(parent, new(0, .6f, .1f), new(.24f, .2f, .16f), "f6f4ee");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(parent, new(side * .07f, .64f, .17f), new(.05f, .06f, .03f), "1f1a17");
            Art.Ball(parent, new(side * .08f, .03f, .08f), new(.08f, .04f, .12f), "f29a2e");
            var flipper = Art.Ball(parent, new(side * .2f, .32f, 0), new(.07f, .24f, .14f), "5b636e");
            flipper.RotationDegrees = new(0, 0, side * 20);
        }
        var beak = Art.Cylinder(parent, new(0, .58f, .22f), .04f, .01f, .1f, "f29a2e");
        beak.RotationDegrees = new(90, 0, 0);
        // A little cone held in front of him.
        Art.Cylinder(parent, new(.2f, .3f, .16f), .01f, .06f, .16f, "d9a35b");
        Art.Ball(parent, new(.2f, .41f, .16f), new(.12f, .1f, .12f), "f28aa6");
    }
}
