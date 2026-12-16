using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the blackbird bandmaster of the music glade (<c>docs/MUSIC_PLAN.md</c>): all black, with a yellow beak and
    /// yellow rings round his eyes, a white bow tie, the tails of a bandmaster's coat behind him and a baton in the waving
    /// hand. A bird has no round ears, muzzle or nose of the animals; his feet are yellow.
    /// </summary>
    internal void DressAsBlackbird()
    {
        const string yellow = "f2b632",
            black = "2a2a2e";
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
        // The yellow rings round the eyes and the yellow beak.
        foreach (int side in new[] { -1, 1 })
            Art.Ball(model, new(side * .3f, 1.95f, .56f), new(.28f, .26f, .08f), yellow);
        var beak = Art.Cylinder(model, new(0, 1.72f, .72f), .02f, .17f, .4f, "f0a020");
        beak.RotationDegrees = new Vector3(90, 0, 0);
        // The tails of the coat fall behind him, and a white bow tie sits under the beak.
        foreach (int side in new[] { -1, 1 })
        {
            var tail = Art.Block(model, new(side * .2f, .7f, -.6f), new(.3f, 1, .08f), black);
            tail.RotationDegrees = new Vector3(-15, 0, side * 6);
            var bow = Art.Ball(model, new(side * .14f, 1.36f, .6f), new(.22f, .16f, .08f), "f6efe0");
            bow.RotationDegrees = new Vector3(0, 0, side * 20);
        }
        Art.Ball(model, new(0, 1.36f, .64f), new(.08f, .08f, .06f), "f6efe0");
        // The baton in the waving hand, white with a black grip.
        var baton = new Node3D { Name = "Baton", Position = new(.9f, -.45f, .1f) };
        wavingArm.AddChild(baton);
        var stick = Art.Cylinder(baton, new(0, .3f, 0), .015f, .025f, .6f, "f6efe0");
        stick.RotationDegrees = new Vector3(20, 0, -15);
        Art.Ball(baton, new(0, 0, 0), new(.08f, .1f, .08f), black);
    }
}
