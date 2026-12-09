using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The chick Míček, the referee's pet from the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): a round yellow
/// chick with a little orange beak, two dots of eyes, small wings and orange feet, who kicks a tiny ball before him.
/// </summary>
internal static class ChickModel
{
    private const string Yellow = "ffd84a",
        Orange = "f08c1e";

    /// <summary>The chick on the model node of a pet.</summary>
    internal static void Build(Node3D model)
    {
        Art.Ball(model, new(0, .42f, 0), new(.36f, .34f, .36f), Yellow);
        Art.Ball(model, new(0, .82f, .06f), new(.26f, .25f, .25f), Yellow);
        Art.Ball(model, new(0, 1.07f, .02f), new(.05f, .08f, .05f), Yellow);
        var beak = Art.Cylinder(model, new(0, .8f, .33f), .01f, .07f, .14f, Orange);
        beak.RotationDegrees = new Vector3(90, 0, 0);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .1f, .88f, .26f), new(.035f, .045f, .03f), "1f1a17");
            var wing = Art.Ball(model, new(side * .34f, .45f, -.02f), new(.08f, .18f, .2f), "f2c43a");
            wing.RotationDegrees = new Vector3(0, 0, side * 20);
            Art.Cylinder(model, new(side * .12f, .07f, .02f), .025f, .025f, .14f, Orange);
            Art.Ball(model, new(side * .12f, .02f, .1f), new(.07f, .02f, .1f), Orange);
        }
        // The tiny ball he plays with.
        Art.Ball(model, new(.18f, .1f, .42f), Vector3.One * .1f, "f8f8f4");
        Art.Ball(model, new(.18f, .19f, .42f), Vector3.One * .04f, "23252a");
    }
}
