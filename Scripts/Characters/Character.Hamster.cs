using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

public partial class Character
{
    /// <summary>
    /// Dresses the hamster stallholder of the garden and market (<c>docs/MARKET_PLAN.md</c>): two big round cheeks full
    /// of what she harvested, a white belly, a red headscarf with white dots knotted under the chin, a green apron with
    /// two pockets (a carrot looks out of one, a coin out of the other) and a little basket of apples in the waving hand.
    /// </summary>
    internal void DressAsHamster()
    {
        const string cheek = "f0c086",
            scarf = "d8352a",
            dot = "fbfbf7",
            apron = "4f9a3c",
            wicker = "b07a45";
        // The cheeks, stuffed full, and the white belly.
        foreach (int side in new[] { -1, 1 })
            Art.Ball(model, new(side * .62f, 1.62f, .3f), new(.42f, .38f, .38f), cheek);
        Art.Ball(model, new(0, .85f, .42f), new(.48f, .62f, .2f), "fbf1e0");
        // The headscarf over the head and its knot under the chin, with white dots.
        var cloth = Art.Ball(model, new(0, 2.2f, -.04f), new(.86f, .5f, .7f), scarf);
        cloth.RotationDegrees = new Vector3(-12, 0, 0);
        for (int i = 0; i < 5; i++)
        {
            float angle = -1.1f + i * .55f;
            Art.Ball(model, new(Mathf.Sin(angle) * .7f, 2.42f, Mathf.Cos(angle) * .34f), new(.07f, .07f, .05f), dot);
        }
        Art.Ball(model, new(0, 1.22f, .52f), new(.14f, .1f, .1f), scarf);
        // The green apron with two pockets: a carrot in one and a golden coin in the other.
        Art.Block(model, new(0, .82f, .52f), new(.9f, .9f, .1f), apron);
        Art.Block(model, new(0, 1.32f, .46f), new(.5f, .06f, .06f), apron);
        foreach (int side in new[] { -1, 1 })
            Art.Block(model, new(side * .24f, .66f, .58f), new(.3f, .24f, .03f), "3d7a2e");
        var carrot = Art.Cylinder(model, new(-.24f, .82f, .6f), .02f, .06f, .26f, "f08a2c");
        carrot.RotationDegrees = new Vector3(0, 0, 12);
        Art.Ball(model, new(-.27f, .97f, .6f), new(.06f, .08f, .03f), "5fae3e");
        var coin = Art.Cylinder(model, new(.24f, .8f, .6f), .08f, .08f, .02f, "e2b13c");
        coin.RotationDegrees = new Vector3(90, 0, 0);
        // A little basket of apples in the waving hand.
        Art.Cylinder(wavingArm, new(.9f, -.52f, 0), .2f, .15f, .2f, wicker);
        var handle = Art.Block(wavingArm, new(.9f, -.32f, 0), new(.04f, .3f, .04f), wicker);
        handle.RotationDegrees = new Vector3(0, 0, 8);
        foreach (float x in new[] { .82f, .96f })
            Art.Ball(wavingArm, new(x, -.4f, .03f), new(.08f, .08f, .08f), "e0433a");
    }
}
