using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the penguin of the ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>): a dark grey body with a white belly
    /// and face, an orange beak and orange feet, a white paper boat for a hat, a pink apron and an ice-cream scoop in the
    /// waving flipper. A bird has no round ears, muzzle or nose of the animals.
    /// </summary>
    internal void DressAsPenguin()
    {
        const string orange = "f29a2e",
            white = "f6f4ee";
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
        {
            var p = part.Position;
            bool ear = p.Y > 2.3f && p.Y < 2.5f && Mathf.Abs(Mathf.Abs(p.X) - .36f) < .01f;
            bool snout =
                Mathf.Abs(p.X) < .01f && (p.IsEqualApprox(new(0, 1.5f, .5f)) || p.IsEqualApprox(new(0, 1.58f, .76f)));
            if (ear || snout)
                part.Visible = false;
            else if (Mathf.Abs(p.Y - .24f) < .01f)
                part.MaterialOverride = Art.Mat(orange);
        }
        // The white belly and the white face round the eyes.
        Art.Ball(model, new(0, .85f, .24f), new(.52f, .7f, .4f), white);
        Art.Ball(model, new(0, 1.82f, .3f), new(.6f, .5f, .42f), white);
        var beak = Art.Cylinder(model, new(0, 1.66f, .72f), .02f, .14f, .34f, orange);
        beak.RotationDegrees = new Vector3(90, 0, 0);
        // The paper boat on the head: two white slopes meeting at a ridge.
        foreach (int side in new[] { -1, 1 })
        {
            var slope = Art.Block(model, new(0, 2.6f, side * .16f), new(1.1f, .5f, .06f), white);
            slope.RotationDegrees = new Vector3(side * -22, 0, 0);
        }
        Art.Block(model, new(0, 2.36f, 0), new(1.18f, .1f, .5f), "e5e2da");
        // The pink apron over the belly, with its strap round the neck.
        Art.Block(model, new(0, .75f, .5f), new(.8f, .9f, .06f), "f28aa6");
        Art.Block(model, new(0, 1.28f, .46f), new(.5f, .16f, .06f), "f28aa6");
        // The scoop in the waving flipper, silver with a pink ball of ice cream in it.
        var scoop = new Node3D { Name = "Scoop", Position = new(.9f, -.45f, .1f) };
        wavingArm.AddChild(scoop);
        var handle = Art.Cylinder(scoop, new(0, .25f, 0), .03f, .03f, .5f, "b8bcc4");
        handle.RotationDegrees = new Vector3(20, 0, -15);
        Art.Ball(scoop, new(.08f, .52f, .04f), new(.2f, .2f, .2f), "f28aa6");
    }
}
