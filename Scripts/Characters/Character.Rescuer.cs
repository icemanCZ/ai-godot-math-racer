using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the St. Bernard rescuer of the rescue station (<c>docs/RESCUE_PLAN.md</c>): a white blaze and muzzle on
    /// his brown head, dark floppy ears over the round ones, an orange rescuer's jacket with silver stripes that shine in
    /// the headlights, a white helmet with a blue lamp, and the little wooden barrel of his breed on his collar.
    /// </summary>
    internal void DressAsStBernard()
    {
        const string white = "fbf6ea",
            dark = "6b3f1f",
            orange = "f07a1f",
            silver = "dfe4ea";
        Art.Ball(model, new(0, 1.95f, .48f), new(.2f, .42f, .16f), white);
        Art.Ball(model, new(0, 1.52f, .58f), new(.46f, .3f, .26f), white);
        foreach (int side in new[] { -1, 1 })
        {
            var ear = Art.Ball(model, new(side * .62f, 1.85f, .05f), new(.2f, .45f, .16f), dark);
            ear.RotationDegrees = new Vector3(0, 0, side * 12);
            Art.Ball(model, new(side * .34f, 2.02f, .5f), new(.16f, .1f, .08f), dark);
        }
        // The jacket over the body, its stripes round it and up the front.
        Art.Ball(model, new(0, .95f, 0), new(.7f, .72f, .6f), orange);
        foreach (float y in new[] { .72f, 1.12f })
            Art.Cylinder(model, new(0, y, 0), .7f, .7f, .1f, silver);
        Art.Block(model, new(0, .95f, .59f), new(.08f, .8f, .04f), "c9ccd2");
        // The helmet with its blue lamp in front.
        Art.Ball(model, new(0, 2.38f, 0), new(.78f, .42f, .7f), "f4f2ec");
        Art.Cylinder(model, new(0, 2.28f, 0), .8f, .8f, .06f, "2f62c9");
        Art.Lamp(model, new(0, 2.5f, .62f), new(.18f, .12f, .08f), "4a7dff");
        // The collar and the little barrel under the chin.
        Art.Cylinder(model, new(0, 1.3f, 0), .5f, .5f, .1f, "c0392b");
        var barrel = Art.Cylinder(model, new(0, 1.18f, .62f), .13f, .13f, .3f, "a86a34");
        barrel.RotationDegrees = new Vector3(0, 0, 90);
        foreach (int side in new[] { -1, 1 })
        {
            var hoop = Art.Cylinder(model, new(side * .1f, 1.18f, .62f), .14f, .14f, .03f, "3a3d44");
            hoop.RotationDegrees = new Vector3(0, 0, 90);
        }
    }
}
