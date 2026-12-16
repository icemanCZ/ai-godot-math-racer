using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The woodpecker chick Ťukálek of the music glade (<c>docs/MUSIC_PLAN.md</c>): a little pied woodpecker, black and
/// white with a red cap and a red patch under his tail, who taps the rhythm with his beak.
/// </summary>
internal static class WoodpeckerChickModel
{
    /// <summary>The chick on the model node of a pet, or on any node, looking along +Z.</summary>
    internal static void Build(Node3D parent)
    {
        Art.Ball(parent, new(0, .3f, 0), new(.36f, .44f, .34f), "2a2a2e");
        Art.Ball(parent, new(0, .27f, .1f), new(.26f, .32f, .2f), "f6efe0");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(parent, new(side * .17f, .32f, -.02f), new(.08f, .26f, .2f), "f6efe0");
            Art.Ball(parent, new(side * .07f, .6f, .14f), new(.06f, .06f, .03f), "1f1a17");
            Art.Ball(parent, new(side * .06f, .03f, .06f), new(.06f, .04f, .1f), "8a8f96");
        }
        Art.Ball(parent, new(0, .58f, .02f), new(.3f, .28f, .28f), "f6efe0");
        Art.Ball(parent, new(0, .7f, -.02f), new(.24f, .12f, .24f), "d23b37");
        var beak = Art.Cylinder(parent, new(0, .56f, .2f), .035f, .008f, .14f, "3a3d44");
        beak.RotationDegrees = new(90, 0, 0);
        Art.Ball(parent, new(0, .14f, .12f), new(.16f, .1f, .1f), "d23b37");
        var tail = Art.Block(parent, new(0, .18f, -.2f), new(.12f, .04f, .22f), "2a2a2e");
        tail.RotationDegrees = new(30, 0, 0);
    }
}
