using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The hamster pup Grošík, the hamster stallholder's pet from the garden and market (<c>docs/MARKET_PLAN.md</c>): a round
/// golden pup with a white belly and muzzle, little round ears, puffed cheeks, short paws and a golden coin held up in
/// front of him.
/// </summary>
internal static class HamsterPupModel
{
    private const string Fur = "e3a75c",
        Belly = "fbf1e0";

    /// <summary>The pup on the model node of a pet.</summary>
    internal static void Build(Node3D model)
    {
        Art.Ball(model, new(0, .3f, 0), new(.3f, .28f, .34f), Fur);
        Art.Ball(model, new(0, .27f, .12f), new(.2f, .2f, .2f), Belly);
        Art.Ball(model, new(0, .55f, .14f), new(.22f, .2f, .2f), Fur);
        Art.Ball(model, new(0, .5f, .3f), new(.1f, .08f, .07f), Belly);
        Art.Ball(model, new(0, .52f, .37f), new(.03f, .025f, .02f), "6c5557");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .14f, .5f, .22f), new(.1f, .09f, .09f), "f0c086");
            Art.Ball(model, new(side * .07f, .6f, .32f), new(.03f, .035f, .02f), "1f1a17");
            Art.Ball(model, new(side * .14f, .72f, .1f), new(.06f, .06f, .03f), Fur);
            Art.Ball(model, new(side * .14f, .72f, .115f), new(.035f, .035f, .02f), "eab4ad");
            Art.Ball(model, new(side * .14f, .05f, .12f), new(.07f, .05f, .09f), Belly);
            Art.Ball(model, new(side * .1f, .36f, .3f), new(.05f, .05f, .05f), Belly);
        }
        // A golden coin held up in both paws.
        var coin = Art.Cylinder(model, new(0, .4f, .36f), .08f, .08f, .025f, "e2b13c");
        coin.RotationDegrees = new Vector3(90, 0, 0);
    }
}
