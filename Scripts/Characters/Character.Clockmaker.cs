using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the cat clockmaker of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>): ginger fur with darker stripes on
    /// his head and a striped tail, white whiskers, round glasses with golden rims, a green waistcoat with golden buttons
    /// and a pocket watch on a golden chain.
    /// </summary>
    internal void DressAsCat()
    {
        const string stripe = "b86a2e",
            green = "3f7a4a",
            gold = "e6b43c",
            white = "fbf6ea";
        // The tip of the tail of an animal of this kind is pale; a ginger cat's is striped like the rest.
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
            if (part.Position.IsEqualApprox(new(.8f, 1, -1.1f)))
                part.MaterialOverride = Art.Mat(stripe);
        // Three stripes over the forehead and rings round the tail.
        for (int i = -1; i <= 1; i++)
        {
            var mark = Art.Ball(model, new(i * .2f, 2.35f, .42f), new(.06f, .2f, .06f), stripe);
            mark.RotationDegrees = new Vector3(-30, 0, i * 12);
        }
        for (int i = 0; i < 3; i++)
        {
            float t = .2f + i * .25f;
            var ring = Art.Ball(
                model,
                new Vector3(.5f, .7f, -.65f).Lerp(new(.8f, 1, -1.1f), t),
                new(.31f, .31f, .16f),
                stripe
            );
            ring.RotationDegrees = new(25, 30, 0);
        }
        // White whiskers on both cheeks.
        foreach (int side in new[] { -1, 1 })
            for (int w = 0; w < 3; w++)
            {
                var whisker = Art.Block(
                    model,
                    new(side * .42f, 1.55f + (w - 1) * .07f, .66f),
                    new(.42f, .015f, .015f),
                    white
                );
                whisker.RotationDegrees = new Vector3(0, side * 12, side * (w - 1) * 10);
            }
        // Round glasses with golden rims and a bridge over the nose.
        foreach (float x in new[] { -.36f, .36f })
        {
            var rim = Art.Cylinder(model, new(x, 1.92f, .74f), .2f, .2f, .03f, gold);
            rim.RotationDegrees = new Vector3(90, 0, 0);
            var glass = Art.Cylinder(model, new(x, 1.92f, .755f), .17f, .17f, .02f, "dff2fb");
            glass.RotationDegrees = new Vector3(90, 0, 0);
            glass.Transparency = .6f;
        }
        Art.Block(model, new(0, 1.95f, .75f), new(.3f, .03f, .03f), gold);
        // The green waistcoat with golden buttons, and the pocket watch on its chain.
        Art.Ball(model, new(0, .95f, 0), new(.69f, .7f, .59f), green);
        for (int i = 0; i < 3; i++)
            Art.Ball(model, new(0, .75f + i * .22f, .58f), Vector3.One * .05f, gold);
        var chain = Art.Block(model, new(.22f, .88f, .6f), new(.4f, .025f, .025f), gold);
        chain.RotationDegrees = new Vector3(0, 0, -20);
        var watch = Art.Cylinder(model, new(.42f, .76f, .6f), .12f, .12f, .04f, gold);
        watch.RotationDegrees = new Vector3(90, 0, 0);
        var dial = Art.Cylinder(model, new(.42f, .76f, .625f), .095f, .095f, .02f, white);
        dial.RotationDegrees = new Vector3(90, 0, 0);
    }
}
