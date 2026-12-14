using Godot;
using MathRacer.Graphics;

namespace MathRacer.Characters;

/// <summary>
/// The dormouse kit Hajánek, the dormouse Matylda's son from the wheel of the year (<c>docs/SEASONS_PLAN.md</c>): a
/// little grey dormouse sitting up, with big black eyes, round ears, a white belly and a bushy tail bigger than he is,
/// curled up behind him.
/// </summary>
internal static class DormouseKitModel
{
    public const string Fur = "a39b92",
        Belly = "f1ebe2",
        Tail = "8f867c";

    /// <summary>The kit on the model node of a pet, or on any node, looking along +Z.</summary>
    internal static void Build(Node3D model)
    {
        Art.Ball(model, new(0, .2f, 0), new(.3f, .32f, .28f), Fur);
        Art.Ball(model, new(0, .2f, .08f), new(.2f, .24f, .16f), Belly);
        Art.Ball(model, new(0, .44f, .04f), new(.26f, .24f, .24f), Fur);
        foreach (int side in new[] { -1, 1 })
        {
            Art.Ball(model, new(side * .12f, .58f, 0), new(.12f, .12f, .05f), Fur);
            Art.Ball(model, new(side * .12f, .58f, .02f), new(.07f, .07f, .03f), "e8b9b0");
            Art.Ball(model, new(side * .07f, .47f, .15f), new(.07f, .08f, .05f), "1f1a17");
            Art.Ball(model, new(side * .06f, .49f, .17f), new(.025f, .025f, .02f), "ffffff");
            Art.Ball(model, new(side * .08f, .05f, .1f), new(.08f, .05f, .1f), Fur);
        }
        Art.Ball(model, new(0, .41f, .17f), new(.04f, .03f, .03f), "e8b9b0");
        // The bushy tail curls up behind him, higher than his head.
        for (int i = 0; i < 5; i++)
        {
            float a = i * .55f;
            Art.Ball(
                model,
                new(0, .14f + Mathf.Sin(a) * .32f, -.2f - Mathf.Cos(a) * .12f + i * .02f),
                new(.16f + i * .02f, .16f + i * .02f, .16f),
                Tail
            );
        }
    }
}
