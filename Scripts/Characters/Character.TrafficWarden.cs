using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the stork warden of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>): white feathers with black wings, a
    /// long red beak and red feet, a white warden's cap with a black visor and a golden badge, white gloves and a silver
    /// whistle on a cord round his neck.
    /// </summary>
    internal void DressAsStork()
    {
        const string white = "f4f2ec",
            black = "23252a",
            red = "d9452f";
        // A stork has no round ears, muzzle or nose of the animals; its feet are red.
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
        {
            var p = part.Position;
            bool ear = p.Y > 2.3f && p.Y < 2.5f && Mathf.Abs(Mathf.Abs(p.X) - .36f) < .01f;
            bool snout =
                Mathf.Abs(p.X) < .01f && (p.IsEqualApprox(new(0, 1.5f, .5f)) || p.IsEqualApprox(new(0, 1.58f, .76f)));
            if (ear || snout)
                part.Visible = false;
            else if (Mathf.Abs(p.Y - .24f) < .01f)
                part.MaterialOverride = Art.Mat(red);
        }
        // The long red beak.
        var beak = Art.Block(model, new(0, 1.72f, 1.05f), new(.15f, .13f, .9f), red);
        beak.RotationDegrees = new Vector3(8, 0, 0);
        // The black wings folded at his sides, their long feathers reaching down behind.
        foreach (int side in new[] { -1, 1 })
        {
            var wing = Art.Ball(model, new(side * .6f, .85f, -.12f), new(.22f, .62f, .48f), black);
            wing.RotationDegrees = new Vector3(-10, 0, side * 6);
        }
        // The cap: a white crown, a black band and visor, a golden badge.
        Art.Cylinder(model, new(0, 2.5f, 0), .6f, .66f, .26f, white);
        Art.Cylinder(model, new(0, 2.39f, 0), .62f, .62f, .08f, black);
        Art.Block(model, new(0, 2.36f, .58f), new(.76f, .05f, .34f), black);
        Art.Ball(model, new(0, 2.52f, .63f), new(.11f, .11f, .04f), "e0b04a");
        // White gloves on both hands, the waving one too.
        Art.Ball(wavingArm, new(.8f, -.24f, 0), new(.2f, .2f, .2f), white);
        Art.Ball(model, new(-.7f, .7f, 0), new(.2f, .2f, .2f), white);
        // The whistle on its cord.
        Art.Block(model, new(0, 1.3f, .52f), new(.5f, .03f, .03f), red).RotationDegrees = new Vector3(0, 0, 0);
        Art.Cylinder(model, new(.1f, 1.12f, .6f), .06f, .06f, .2f, "c9ced4").RotationDegrees = new Vector3(0, 0, 90);
    }
}
