using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// How the valley looks at a moment of its year (<c>docs/ARCHITECTURE.md</c>, "The year of the valley"), worked out
/// from the season, how far its day has gone (the stage, 0 in the morning to 1 at the next) and how deep the snow lies,
/// so that one season grows into the next with no jump: the end of each season looks as the start of the one after.
/// In the spring the snow melts first, then the grass greens, the trees leaf out and blossom and the flowers come up,
/// and late in the spring the blossom falls and the flowers wither into the summer; in the autumn the leaves turn, then
/// fall, thin the crowns and heap up under the trees; in the winter the frost whitens the grass and the last leaves
/// fall, and the heaps sleep under the snow until the thaw. The river and the ponds freeze over early in the winter,
/// from their shallows in, and thaw early in the spring once the deep snow is gone. Scene-free, so the unit checks read
/// it.
/// </summary>
/// <param name="Spring">The blossom of the trees and the fresh green, 0 to 1 (<c>valley_season.x</c>).</param>
/// <param name="Autumn">The orange and yellow of the leaves and the straw of the grass (<c>valley_season.y</c>).</param>
/// <param name="Winter">The frost on the grass and the ground (<c>valley_season.z</c>).</param>
/// <param name="Bare">How many leaves the broadleaf crowns have lost (<c>valley_season.w</c>).</param>
/// <param name="Flowers">How far the spring's flowers of the meadows have come up (<see cref="SpringFlowers"/>).</param>
/// <param name="Heaps">How big the heaps of leaves under the trees are (<see cref="LeafHeaps"/>).</param>
/// <param name="LeafFall">How many leaves fall about the car.</param>
/// <param name="Ice">How far the river and the ponds have frozen over (<c>valley_ice</c>).</param>
internal readonly record struct YearLook(
    float Spring,
    float Autumn,
    float Winter,
    float Bare,
    float Flowers,
    float Heaps,
    float LeafFall,
    float Ice
)
{
    /// <summary>The four weights the shaders get as the global uniform <c>valley_season</c>.</summary>
    internal Vector4 Weights => new(Spring, Autumn, Winter, Bare);

    /// <summary>
    /// The stage a season called by the witch or the dormouse begins at: its middle, when it is most itself (the
    /// trees in blossom, the leaves orange and heaped, the frost on the grass); the year goes on from there.
    /// </summary>
    internal static float Called(ValleySeason season) =>
        season switch
        {
            ValleySeason.Spring => .4f,
            ValleySeason.Autumn => .55f,
            ValleySeason.Winter => .3f,
            _ => 0,
        };

    private static float Step(float from, float to, float x) => Mathf.SmoothStep(from, to, x);

    /// <summary>The look of <paramref name="season"/> at <paramref name="stage"/> under <paramref name="snow"/>.</summary>
    internal static YearLook Of(ValleySeason season, float stage, float snow)
    {
        float p = Mathf.Clamp(stage, 0, 1);
        // While the snow lies the grass stays white, the crowns stay bare and the heaps stay under it, whatever the
        // season says; the thaw lets them go.
        float frost = Step(.15f, .6f, snow);
        float held = Step(.3f, .8f, snow);
        // Under a deep snow the water stays frozen too.
        float frozen = Step(.4f, .9f, snow);
        return season switch
        {
            ValleySeason.Spring => new YearLook(
                Spring: Step(.1f, .3f, p) * (1 - Step(.1f, .5f, snow)) * (1 - Step(.75f, 1, p)),
                Autumn: 0,
                Winter: Mathf.Max(1 - Step(0, .2f, p), frost),
                Bare: Mathf.Max(1 - Step(.05f, .3f, p), held),
                Flowers: Step(.15f, .4f, p) * (1 - Step(.05f, .3f, snow)) * (1 - Step(.8f, 1, p)),
                Heaps: Mathf.Max(1 - Step(.15f, .4f, p), held),
                LeafFall: 0,
                Ice: Mathf.Max(1 - Step(.08f, .3f, p), frozen)
            ),
            ValleySeason.Autumn => new YearLook(
                Spring: 0,
                Autumn: Step(0, .25f, p),
                Winter: frost,
                Bare: Mathf.Max(.85f * Step(.35f, 1, p), held),
                Flowers: 0,
                Heaps: Mathf.Max(Step(.3f, .7f, p), held),
                LeafFall: Step(0, .25f, p) * (.3f + .7f * Step(.3f, .5f, p)) * (1 - frost),
                Ice: frozen
            ),
            ValleySeason.Winter => new YearLook(
                Spring: 0,
                Autumn: 1 - Step(.1f, .3f, p),
                Winter: Mathf.Max(Step(0, .2f, p), frost),
                Bare: Mathf.Max(.85f + .15f * Step(0, .2f, p), held),
                Flowers: 0,
                Heaps: 1,
                LeafFall: (1 - Step(0, .15f, p)) * (1 - frost),
                Ice: Mathf.Max(Step(.05f, .3f, p), frozen)
            ),
            _ => new YearLook(0, 0, frost, held, 0, held, 0, frozen),
        };
    }

    /// <summary>
    /// One look moved toward <paramref name="target"/> by at most <paramref name="step"/> in each part. The flowers come
    /// up only in the spring and the heaps grow only in the autumn (<paramref name="season"/>); in any other season they
    /// can only go, so a winter called in the summer has no heaps to sleep under its snow.
    /// </summary>
    internal YearLook Toward(YearLook target, float step, ValleySeason season) =>
        new(
            Mathf.MoveToward(Spring, target.Spring, step),
            Mathf.MoveToward(Autumn, target.Autumn, step),
            Mathf.MoveToward(Winter, target.Winter, step),
            Mathf.MoveToward(Bare, target.Bare, step),
            Mathf.MoveToward(
                Flowers,
                season == ValleySeason.Spring ? target.Flowers : Mathf.Min(target.Flowers, Flowers),
                step
            ),
            Mathf.MoveToward(
                Heaps,
                season == ValleySeason.Autumn ? target.Heaps : Mathf.Min(target.Heaps, Heaps),
                step
            ),
            Mathf.MoveToward(LeafFall, target.LeafFall, step),
            Mathf.MoveToward(Ice, target.Ice, step)
        );

    /// <summary>The largest difference between two looks in any part.</summary>
    internal float Distance(YearLook other) =>
        Mathf.Max(
            Mathf.Max(
                Mathf.Max(Mathf.Abs(Spring - other.Spring), Mathf.Abs(Autumn - other.Autumn)),
                Mathf.Max(Mathf.Abs(Winter - other.Winter), Mathf.Abs(Bare - other.Bare))
            ),
            Mathf.Max(
                Mathf.Max(Mathf.Abs(Flowers - other.Flowers), Mathf.Abs(Heaps - other.Heaps)),
                Mathf.Max(Mathf.Abs(LeafFall - other.LeafFall), Mathf.Abs(Ice - other.Ice))
            )
        );
}
