using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the rooster referee of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): white feathers, a red
    /// comb and wattle, a short yellow beak and yellow feet, a tail of dark green and copper feathers, the referee's black
    /// shirt with a white collar, a silver whistle on a red cord and a yellow card in the waving hand.
    /// </summary>
    internal void DressAsRooster()
    {
        const string red = "d9302a",
            yellow = "f2b632",
            black = "23252a";
        // A rooster has no round ears, muzzle or nose of the animals; his feet are yellow.
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
        {
            var p = part.Position;
            bool ear = p.Y > 2.3f && p.Y < 2.5f && Mathf.Abs(Mathf.Abs(p.X) - .36f) < .01f;
            bool snout =
                Mathf.Abs(p.X) < .01f && (p.IsEqualApprox(new(0, 1.5f, .5f)) || p.IsEqualApprox(new(0, 1.58f, .76f)));
            if (ear || snout)
                part.Visible = false;
            else if (Mathf.Abs(p.Y - .24f) < .01f)
                part.MaterialOverride = Art.Mat(yellow);
        }
        // The comb in three lobes on the head, the wattle under the beak and the short beak.
        foreach (var (z, y, size) in new[] { (.3f, 2.5f, .2f), (0f, 2.62f, .24f), (-.3f, 2.5f, .2f) })
            Art.Ball(model, new(0, y, z), new(.09f, size, size * .8f), red);
        Art.Ball(model, new(0, 1.42f, .62f), new(.1f, .2f, .1f), red);
        var beak = Art.Cylinder(model, new(0, 1.72f, .72f), .02f, .16f, .34f, yellow);
        beak.RotationDegrees = new Vector3(90, 0, 0);
        // The tail: feathers fanned up behind him.
        for (int i = 0; i < 5; i++)
        {
            float angle = -40 + i * 20;
            var feather = Art.Ball(
                model,
                new(Mathf.Sin(Mathf.DegToRad(angle)) * .3f, 1.35f, -.7f),
                new(.12f, .62f, .2f),
                i % 2 == 0 ? "2f5d3a" : "b5622a"
            );
            feather.RotationDegrees = new Vector3(-35, 0, -angle);
        }
        // The referee's black shirt over the belly, its white collar, and the whistle on a red cord.
        Art.Cylinder(model, new(0, .95f, 0), .68f, .7f, .9f, black);
        Art.Cylinder(model, new(0, 1.42f, 0), .52f, .62f, .1f, "f4f2ec");
        Art.Block(model, new(0, 1.3f, .55f), new(.5f, .03f, .03f), red);
        Art.Cylinder(model, new(.1f, 1.12f, .66f), .06f, .06f, .2f, "c9ced4").RotationDegrees = new Vector3(0, 0, 90);
        // A yellow card held up in the waving hand.
        Art.Block(wavingArm, new(.85f, -.05f, 0), new(.05f, .4f, .28f), "ffd60a");
    }
}
