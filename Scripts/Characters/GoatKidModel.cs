using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The goat kid Mekulka, the goat gardener's pet from the garden maze for two (<c>docs/MAZE_PLAN.md</c>): a small white
/// kid on four thin legs with little hooves, floppy ears, two stubs of horns, a short tail and a leaf in her mouth.
/// </summary>
internal static class GoatKidModel
{
    private const string Fur = "f4efe4",
        Hoof = "5e4a3a";

    /// <summary>The kid on the model node of a pet.</summary>
    internal static void Build(Node3D model)
    {
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
        {
            Art.Cylinder(model, new(sx * .14f, .22f, sz * .22f), .045f, .055f, .44f, Fur);
            Art.Cylinder(model, new(sx * .14f, .03f, sz * .22f), .06f, .06f, .06f, Hoof);
        }
        Art.Ball(model, new(0, .55f, 0), new(.26f, .22f, .38f), Fur);
        var tail = Art.Ball(model, new(0, .66f, -.38f), new(.05f, .1f, .05f), Fur);
        tail.RotationDegrees = new Vector3(-30, 0, 0);
        Art.Ball(model, new(0, .82f, .34f), new(.17f, .17f, .2f), Fur);
        Art.Ball(model, new(0, .76f, .5f), new(.1f, .08f, .08f), "f2d6d0");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .08f, .87f, .5f), new(.03f, .04f, .02f), "1f1a17");
            var ear = Art.Ball(model, new(side * .2f, .86f, .3f), new(.12f, .04f, .06f), Fur);
            ear.RotationDegrees = new Vector3(0, 0, side * -25);
            Art.Cylinder(model, new(side * .06f, .99f, .3f), .03f, .015f, .1f, "b8a888");
        }
        // A leaf in her mouth, as a gardener's kid would have.
        Art.Ball(model, new(.06f, .73f, .58f), new(.08f, .02f, .05f), "7cc35a");
    }
}
