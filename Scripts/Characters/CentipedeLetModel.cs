using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The centipede pup Cupitko, the centipede dancer's pet from the dance meadow (<c>docs/DANCE_PLAN.md</c>): a little green
/// centipede of five round segments with ten pairs of tiny legs, big eyes, two feelers, a pink bow and a red heart on its
/// left side, which the pup of the program lesson also wears.
/// </summary>
internal static class CentipedeLetModel
{
    private const string Body = "7cc24a";

    /// <summary>The pup on the model node of a pet, or on any node, looking along +Z.</summary>
    internal static void Build(Node3D model)
    {
        for (int i = 0; i < 5; i++)
        {
            float z = .3f - i * .19f;
            Art.Ball(model, new(0, .16f, z), new(.17f, .15f, .14f), i % 2 == 0 ? Body : "6ab33c");
            foreach (int side in new[] { -1, 1 })
            {
                var leg = Art.Cylinder(model, new(side * .17f, .07f, z), .02f, .02f, .14f, "3d7a2e");
                leg.RotationDegrees = new Vector3(0, 0, side * 35);
                var second = Art.Cylinder(model, new(side * .16f, .07f, z - .08f), .02f, .02f, .14f, "3d7a2e");
                second.RotationDegrees = new Vector3(0, 0, side * 35);
            }
        }
        // The head: big eyes, feelers and a bow.
        Art.Ball(model, new(0, .3f, .42f), new(.2f, .19f, .18f), Body);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .08f, .36f, .56f), new(.07f, .08f, .04f), "fffaf0");
            Art.Ball(model, new(side * .08f, .36f, .6f), new(.035f, .045f, .02f), "1f1a17");
            var feeler = Art.Cylinder(model, new(side * .09f, .52f, .42f), .012f, .012f, .22f, "3d7a2e");
            feeler.RotationDegrees = new Vector3(20, 0, side * -25);
            Art.Ball(model, new(side * .14f, .62f, .46f), new(.04f, .04f, .04f), "f59ac0");
        }
        Art.Ball(model, new(0, .48f, .32f), new(.1f, .06f, .05f), "f59ac0");
        // The heart on its left side (+X of a pet that looks along +Z).
        Art.Ball(model, new(.19f, .2f, .3f), new(.05f, .05f, .03f), "e0433a");
    }
}
