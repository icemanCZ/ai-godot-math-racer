using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the goat gardener of the garden maze for two (<c>docs/MAZE_PLAN.md</c>): long ears that hang to the
    /// sides instead of the round ones, two horns curved back, a little beard under the muzzle, a green gardener's apron
    /// with a pocket and a leaf in it, and hedge shears in the waving hand.
    /// </summary>
    internal void DressAsGoat()
    {
        const string horn = "b8a888",
            beard = "d6cfbf",
            apron = "4f8f3a",
            steel = "c9ced4";
        // A goat has long ears that hang to the sides, not the round ears of the valley's animals.
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
        {
            var p = part.Position;
            if (p.Y > 2.3f && p.Y < 2.5f && Mathf.Abs(Mathf.Abs(p.X) - .36f) < .01f)
                part.Visible = false;
        }
        foreach (int side in new[] { -1, 1 })
        {
            var ear = Art.Ball(model, new(side * .78f, 2.05f, .02f), new(.34f, .12f, .17f), FurColor);
            ear.RotationDegrees = new Vector3(0, 0, side * -22);
            Art.Ball(model, new(side * .8f, 2.04f, .1f), new(.24f, .07f, .08f), "eab4ad").RotationDegrees = new Vector3(
                0,
                0,
                side * -22
            );
            // The horns: two pieces each, bent back over the head.
            var root = Art.Cylinder(model, new(side * .24f, 2.62f, -.05f), .1f, .07f, .42f, horn);
            root.RotationDegrees = new Vector3(-28, 0, side * -8);
            var tip = Art.Cylinder(model, new(side * .27f, 2.86f, -.28f), .07f, .025f, .34f, horn);
            tip.RotationDegrees = new Vector3(-75, 0, side * -8);
        }
        // The beard under the muzzle.
        Art.Ball(model, new(0, 1.2f, .55f), new(.11f, .24f, .09f), beard);
        // The apron over the belly, its strap round the neck and a pocket with a leaf.
        Art.Block(model, new(0, .95f, .5f), new(.82f, 1.05f, .1f), apron);
        Art.Block(model, new(0, 1.52f, .42f), new(.5f, .06f, .06f), apron);
        Art.Block(model, new(.18f, .72f, .56f), new(.3f, .26f, .03f), "3d7230");
        Art.Ball(model, new(.18f, .9f, .57f), new(.07f, .14f, .03f), "7cc35a");
        // Hedge shears in the waving hand: two long blades and red handles.
        foreach (int blade in new[] { -1, 1 })
        {
            var edge = Art.Block(wavingArm, new(.95f, -.05f + blade * .05f, 0), new(.7f, .04f, .07f), steel);
            edge.RotationDegrees = new Vector3(0, 0, blade * 6);
        }
        Art.Block(wavingArm, new(.55f, -.22f, 0), new(.08f, .3f, .08f), "d9302a");
    }
}
