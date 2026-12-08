using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The model of the giraffe calf Kostička (<c>docs/SHAPES_PLAN.md</c>), the world pet of the shape yard, built on the
/// model node of a <see cref="CollectorPet"/>.
/// </summary>
internal static class GiraffeCalfModel
{
    internal static void Build(Node3D model)
    {
        // A giraffe calf standing on four long legs, spotted, with a long neck and two little horns, and a red cube
        // hanging on a ribbon round her neck: Kostička, the little cube.
        const string fur = "f4c95a",
            spot = "a8642a";
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
        {
            Art.Cylinder(model, new(sx * .14f, .3f, sz * .2f), .045f, .055f, .6f, fur);
            Ball(model, new(sx * .14f, .03f, sz * .2f), new(.11f, .07f, .11f), "5e3d22");
        }
        Ball(model, new(0, .7f, 0), new(.42f, .36f, .66f), fur);
        foreach (var (x, y, z) in new[] { (.18f, .78f, .12f), (-.18f, .7f, -.14f), (.12f, .64f, -.24f) })
            Ball(model, new(x, y, z), new(.1f, .1f, .12f), spot);
        var neckBone = Art.Cylinder(model, new(0, 1.05f, .26f), .07f, .1f, .7f, fur);
        neckBone.RotationDegrees = new(18, 0, 0);
        Ball(model, new(.06f, 1.1f, .3f), new(.08f, .1f, .08f), spot);
        Ball(model, new(0, 1.45f, .4f), new(.28f, .26f, .38f), fur);
        Ball(model, new(0, 1.41f, .6f), new(.18f, .14f, .14f), "e9b86a");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Cylinder(model, new(side * .07f, 1.63f, .36f), .02f, .02f, .14f, fur);
            Ball(model, new(side * .07f, 1.71f, .36f), Vector3.One * .06f, "5e3d22");
            Ball(model, new(side * .17f, 1.55f, .32f), new(.14f, .06f, .08f), fur);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .09f, 1.5f, .55f), new(.052f, .063f, .039f), "34404a");
            Art.Ball(model, new(side * .09f - .014f, 1.52f, .578f), Vector3.One * .016f, "fff5e1");
        }
        Art.Cylinder(model, new(0, .9f, .3f), .1f, .1f, .03f, "e0433a");
        Art.Block(model, new(0, .76f, .42f), new(.12f, .12f, .12f), "e0433a");
        var tail = Art.Cylinder(model, new(0, .72f, -.38f), .015f, .015f, .3f, fur);
        tail.RotationDegrees = new(-30, 0, 0);
    }

    /// <summary>A ball of the given full size (the spheres of <see cref="Art"/> are scaled by their radius).</summary>
    private static MeshInstance3D Ball(Node3D model, Vector3 position, Vector3 size, string color) =>
        Art.Ball(model, position, size * .5f, color);
}
