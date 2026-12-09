using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// An ant standing upright as the valley's animals do (<c>docs/DUO_PLAN.md</c>): a round abdomen behind, a narrow
/// waist, a chest with four arms, a big head with eyes and two feelers, a red cap and a scarf of its own colour. The
/// ant carriers Tik and Tak are two of them; the little ants Drobek and Zrnko are small ones.
/// </summary>
internal static class AntModel
{
    private const string Body = "3a2a22",
        Shine = "5a463a",
        Cap = "e0433a";

    /// <summary>The little ant that follows a car, on the model node of a pet; <paramref name="scarf"/> is its colour.</summary>
    internal static void Build(Node3D model, string scarf) => Upright(model, Vector3.Zero, scarf, .38f);

    /// <summary>An ant <paramref name="size"/> times the size of the carriers, standing at <paramref name="at"/>.</summary>
    internal static Node3D Upright(Node3D parent, Vector3 at, string scarf, float size)
    {
        var ant = new Node3D
        {
            Name = "Ant",
            Position = at,
            Scale = Vector3.One * size,
        };
        parent.AddChild(ant);
        // Two legs to stand on, the abdomen behind and the chest on the waist.
        foreach (int side in new[] { -1, 1 })
        {
            Art.Cylinder(ant, new(side * .22f, .4f, 0), .07f, .08f, .8f, Body);
            Art.Ball(ant, new(side * .22f, .05f, .1f), new(.14f, .07f, .2f), Body);
        }
        Art.Ball(ant, new(0, .95f, -.45f), new(.5f, .55f, .62f), Body);
        Art.Ball(ant, new(.12f, 1.15f, -.62f), new(.16f, .14f, .16f), Shine);
        Art.Ball(ant, new(0, 1.05f, 0), new(.16f, .16f, .16f), Body);
        Art.Ball(ant, new(0, 1.45f, .05f), new(.3f, .38f, .28f), Body);
        // The scarf of its colour round the neck.
        Art.Cylinder(ant, new(0, 1.78f, .05f), .27f, .3f, .14f, scarf);
        Art.Ball(ant, new(.12f, 1.66f, .3f), new(.1f, .16f, .05f), scarf);
        // Four arms, the upper ones held out a little as if to carry something.
        foreach (int side in new[] { -1, 1 })
        foreach (var (y, z, tilt) in new[] { (1.55f, .05f, 55f), (1.3f, .02f, 30f) })
        {
            var arm = Art.Cylinder(ant, new(side * .42f, y - .08f, z + .05f), .05f, .06f, .55f, Body);
            arm.RotationDegrees = new(0, 0, side * tilt);
            Art.Ball(ant, new(side * .62f, y - .25f, z + .1f), Vector3.One * .07f, Shine);
        }
        // The big head with its eyes, a smile, the feelers and the red cap.
        Art.Ball(ant, new(0, 2.2f, .08f), new(.46f, .42f, .42f), Body);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(ant, new(side * .17f, 2.27f, .4f), new(.13f, .15f, .07f), "fffaf0");
            Art.Ball(ant, new(side * .17f, 2.26f, .46f), new(.065f, .08f, .04f), "1f1a17");
            Art.Ball(ant, new(side * .15f, 2.3f, .49f), Vector3.One * .022f, "ffffff");
            var feeler = Art.Cylinder(ant, new(side * .2f, 2.78f, .15f), .025f, .025f, .6f, Body);
            feeler.RotationDegrees = new(-18, 0, side * -28);
            Art.Ball(ant, new(side * .36f, 3.05f, .25f), Vector3.One * .07f, Body);
        }
        Art.Ball(ant, new(0, 2.05f, .48f), new(.12f, .04f, .03f), "c46a5a");
        Art.Cylinder(ant, new(0, 2.55f, 0), .4f, .34f, .22f, Cap);
        Art.Block(ant, new(0, 2.47f, .4f), new(.5f, .05f, .3f), Cap);
        Art.Ball(ant, new(0, 2.69f, 0), Vector3.One * .07f, "fff5df");
        return ant;
    }
}
