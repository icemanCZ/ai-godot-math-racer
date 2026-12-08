using System.Linq;
using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>The giraffe's neck, which bends down towards the board when she sets a piece down.</summary>
    private Node3D? neck;

    private float neckBend;

    /// <summary>
    /// Dresses the giraffe crane driver of the shape yard (<c>docs/SHAPES_PLAN.md</c>): the round body of the valley's
    /// animals gives way to a giraffe's, four long legs, a spotted body in an orange vest with silver stripes, a long
    /// spotted neck and a head with two little horns, an orange helmet and a hook on a chain hanging from her mouth, for
    /// she is the yard's crane. Her name and her mark stand higher, over her head.
    /// </summary>
    internal void DressAsGiraffe()
    {
        const string fur = "f2c14e",
            spot = "a8642a",
            orange = "f07a1f",
            silver = "dfe4ea",
            hoof = "5e3d22";
        foreach (var part in model.GetChildren().OfType<MeshInstance3D>().ToList())
        {
            model.RemoveChild(part);
            part.QueueFree();
        }
        foreach (var part in wavingArm.GetChildren().ToList())
        {
            wavingArm.RemoveChild(part);
            part.QueueFree();
        }
        // Four long legs with dark hooves, and the body on them.
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
        {
            Art.Cylinder(model, new(sx * .34f, .95f, sz * .55f), .11f, .14f, 1.9f, fur);
            Art.Cylinder(model, new(sx * .34f, .08f, sz * .55f), .14f, .14f, .16f, hoof);
        }
        Art.Ball(model, new(0, 2.1f, 0), new(.62f, .55f, .95f), fur);
        foreach (
            var (x, y, z) in new[] { (.5f, 2.2f, .3f), (-.52f, 2.05f, -.3f), (.45f, 1.95f, -.55f), (-.4f, 2.3f, .45f) }
        )
            Art.Ball(model, new(x, y, z), new(.12f, .14f, .16f), spot);
        // The vest round the body with its silver stripes.
        Art.Cylinder(model, new(0, 2.05f, .05f), .64f, .64f, .5f, orange).RotationDegrees = new(90, 0, 0);
        foreach (float z in new[] { -.08f, .18f })
            Art.Cylinder(model, new(0, 2.05f, z), .66f, .66f, .06f, silver).RotationDegrees = new(90, 0, 0);
        var tail = Art.Cylinder(model, new(0, 2, -1), .04f, .04f, .9f, fur);
        tail.RotationDegrees = new(-25, 0, 0);
        Art.Ball(model, new(0, 1.6f, -1.2f), new(.1f, .16f, .1f), hoof);
        // The neck, from the front of the body up, and the head on it.
        neck = new Node3D { Name = "Neck", Position = new(0, 2.35f, .62f) };
        model.AddChild(neck);
        var column = Art.Cylinder(neck, new(0, 1.2f, .25f), .16f, .26f, 2.6f, fur);
        column.RotationDegrees = new(12, 0, 0);
        for (int i = 0; i < 5; i++)
            Art.Ball(
                neck,
                new((i % 2 == 0 ? 1 : -1) * .16f, .4f + i * .45f, .1f + i * .1f),
                new(.09f, .12f, .1f),
                spot
            );
        Art.Block(neck, new(0, 1.25f, -.04f), new(.06f, 2.3f, .12f), "8a5a32").RotationDegrees = new(12, 0, 0);
        var head = new Node3D { Name = "Head", Position = new(0, 2.55f, .55f) };
        neck.AddChild(head);
        Art.Ball(head, new(0, 0, .15f), new(.3f, .3f, .5f), fur);
        Art.Ball(head, new(0, -.06f, .58f), new(.24f, .2f, .22f), "e9b86a");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(head, new(side * .2f, .12f, .35f), new(.09f, .1f, .06f), "fffaf0");
            Art.Ball(head, new(side * .21f, .12f, .4f), new(.045f, .06f, .03f), "384d51");
            Art.Ball(head, new(side * .08f, -.04f, .78f), new(.03f, .025f, .02f), "6c5557");
            var ear = Art.Ball(head, new(side * .34f, .14f, -.05f), new(.16f, .06f, .08f), fur);
            ear.RotationDegrees = new(0, 0, side * -20);
        }
        // The helmet with the little horns coming through it.
        Art.Ball(head, new(0, .24f, .05f), new(.34f, .18f, .4f), orange);
        Art.Cylinder(head, new(0, .2f, .05f), .36f, .36f, .05f, silver);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Cylinder(head, new(side * .12f, .48f, -.05f), .04f, .04f, .3f, fur);
            Art.Ball(head, new(side * .12f, .64f, -.05f), Vector3.One * .07f, hoof);
        }
        // The crane's hook on a short chain, held in her mouth.
        Art.Cylinder(head, new(0, -.42f, .7f), .02f, .02f, .55f, "7a7f88");
        var hook = Art.Cylinder(head, new(0, -.72f, .72f), .07f, .07f, .14f, "f2c933");
        hook.RotationDegrees = new(90, 0, 0);
        nameLabel.Position = new Vector3(0, 6.4f, 0);
        markerLift = 2.6f;
        taskMarker.Position = new Vector3(0, 7.5f + markerLift, 0);
    }

    /// <summary>The neck bends down towards the board for a moment, as she sets a piece down or lifts one.</summary>
    internal void Lift() => neckBend = 1;

    /// <summary>Moves the giraffe's neck while it is bent; nothing for any other character.</summary>
    private void TickNeck(float dt)
    {
        if (neck == null || neckBend <= 0)
            return;
        neckBend = Mathf.Max(0, neckBend - dt * .8f);
        neck.Rotation = new Vector3(Mathf.Sin(neckBend * Mathf.Pi) * .7f, 0, 0);
    }
}
