using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the raccoon dustman of the collection yard (<c>docs/RECYCLING_PLAN.md</c>): grey fur with the black mask of
    /// a raccoon over his eyes and a white face round it, a bushy tail with black rings and a black tip, an orange vest
    /// with silver stripes that shine, yellow work gloves and a broom in his hand.
    /// </summary>
    internal void DressAsRaccoon()
    {
        const string black = "2a2c30",
            white = "f4f2ec",
            orange = "f08a2c",
            silver = "e6e9ec",
            yellow = "f2c230";
        // The tip of the tail of an animal of this kind is pale; a raccoon's is black.
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>())
            if (part.Position.IsEqualApprox(new(.8f, 1, -1.1f)))
                part.MaterialOverride = Art.Mat(black);
        // The mask: a black band behind the eyes, so they look out of it, white brows and cheeks round it.
        Art.Ball(model, new(0, 1.93f, .5f), new(.8f, .27f, .1f), black);
        foreach (float x in new[] { -.36f, .36f })
        {
            Art.Ball(model, new(x, 2.13f, .5f), new(.3f, .1f, .1f), white);
            Art.Ball(model, new(x * 1.1f, 1.66f, .5f), new(.28f, .16f, .14f), white);
        }
        // The rings of the tail.
        for (int i = 0; i < 3; i++)
        {
            float t = .25f + i * .22f;
            var ring = Art.Ball(
                model,
                new Vector3(.5f, .7f, -.65f).Lerp(new(.8f, 1, -1.1f), t),
                new(.31f, .31f, .2f),
                black
            );
            ring.RotationDegrees = new(25, 30, 0);
        }
        // The orange vest with two silver stripes round the body.
        Art.Ball(model, new(0, .95f, 0), new(.7f, .7f, .6f), orange);
        foreach (float y in new[] { .78f, 1.02f })
            Art.Cylinder(model, new(0, y, 0), .34f, .34f, .07f, silver);
        // Yellow work gloves on both hands, the waving one too.
        Art.Ball(wavingArm, new(.6f, -.22f, 0), new(.28f, .28f, .28f), yellow);
        Art.Ball(model, new(-.7f, .9f, .05f), new(.27f, .27f, .27f), yellow);
        // The broom in his other hand: a long handle and a bundle of twigs at its foot.
        var broom = new Node3D { Position = new(-.75f, .9f, .12f), RotationDegrees = new(0, 0, 8) };
        model.AddChild(broom);
        Art.Cylinder(broom, new(0, .2f, 0), .04f, .04f, 2, "b58a4f");
        Art.Cylinder(broom, new(0, -.85f, 0), .1f, .24f, .5f, "d9b26a");
        Art.Cylinder(broom, new(0, -.62f, 0), .11f, .11f, .05f, "c0504d");
    }
}
