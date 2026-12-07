using Godot;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The piles of waste by the roads beyond the old valley (<c>docs/RECYCLING_PLAN.md</c>), one heap of a thing on the
/// verge for each of <see cref="RecyclingPlans.Piles"/>: the piles of the second row's kinds only once that row is open.
/// Where a pile was taken to the yard, a patch of flowers grows instead and a butterfly flutters over it. The car drives
/// through a pile; it is no obstacle.
/// </summary>
internal sealed partial class LitterPiles : Node3D
{
    private readonly Node3D[] piles = new Node3D[RecyclingPlans.Piles];
    private readonly Node3D[] patches = new Node3D[RecyclingPlans.Piles];
    private readonly Node3D[] butterflies = new Node3D[RecyclingPlans.Piles];
    private float time;

    internal LitterPiles(RecyclingSite site, Terrain ground)
    {
        Name = "LitterPiles";
        string[] petals = { "e05a8a", "f2c23a", "f4f2ec", "a46ad4", "e05a4a" };
        for (int i = 0; i < RecyclingPlans.Piles; i++)
        {
            var at = site.Piles[i];
            var foot = ground.At(at.X, at.Z);
            var pile = WasteModels.Heap(RecyclingPlans.PileKind(i), RecyclingPlans.PileItem(i));
            pile.Name = $"Pile{i}";
            pile.Position = foot;
            pile.Rotation = new Vector3(0, i * 1.7f, 0);
            // A torn black bag that the things fell out of lies by each pile.
            Art.Ball(pile, new(1.1f, .25f, .3f), new(.8f, .5f, .7f), "2a2c30");
            AddChild(pile);
            piles[i] = pile;
            var patch = new Node3D
            {
                Name = $"Flowers{i}",
                Position = foot,
                Visible = false,
            };
            for (int f = 0; f < 7; f++)
            {
                float a = f * 2.4f + i,
                    r = .3f + f % 3 * .35f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                float h = .25f + f % 3 * .07f;
                Art.Cylinder(patch, p + Vector3.Up * h / 2, .02f, .02f, h, "4f8a3a");
                Art.Ball(patch, p + Vector3.Up * h, new(.18f, .08f, .18f), petals[(f + i) % 5]);
            }
            var butterfly = new Node3D { Name = "Butterfly" };
            patch.AddChild(butterfly);
            foreach (int side in new[] { -1, 1 })
                Art.Ball(butterfly, new(side * .09f, 0, 0), new(.16f, .02f, .12f), petals[(i + 2) % 5]);
            Art.Ball(butterfly, Vector3.Zero, new(.03f, .03f, .12f), "2a2522");
            AddChild(patch);
            patches[i] = patch;
            butterflies[i] = butterfly;
        }
        // A new game: the piles of the second row wait until it opens.
        Show(new bool[RecyclingPlans.Piles], false);
    }

    /// <summary>Shows the piles that still lie by the roads and the flowers where one was taken away.</summary>
    internal void Show(bool[] cleared, bool rowTwoOpen)
    {
        for (int i = 0; i < RecyclingPlans.Piles; i++)
        {
            bool lies = !cleared[i] && (rowTwoOpen || !RecyclingPlans.InRowTwo(RecyclingPlans.PileKind(i)));
            piles[i].Visible = lies;
            patches[i].Visible = cleared[i];
        }
    }

    /// <summary>Takes a pile off the verge while it rides on the trailer, or puts it back.</summary>
    internal void Lift(int pile, bool lifted) => piles[pile].Visible = !lifted;

    internal bool PileShown(int pile) => piles[pile].Visible;

    internal bool FlowersShown(int pile) => patches[pile].Visible;

    /// <summary>The butterflies over the flowers flutter in small circles.</summary>
    internal void Tick(float delta)
    {
        time += delta;
        for (int i = 0; i < RecyclingPlans.Piles; i++)
        {
            if (!patches[i].Visible)
                continue;
            float a = time * 1.3f + i;
            butterflies[i].Position = new Vector3(
                Mathf.Cos(a) * .7f,
                .7f + .15f * Mathf.Sin(a * 3),
                Mathf.Sin(a) * .7f
            );
            butterflies[i].Rotation = new Vector3(0, -a, 0);
            float flap = .6f * Mathf.Sin(time * 18 + i);
            butterflies[i].GetChild<Node3D>(0).Rotation = new Vector3(0, 0, flap);
            butterflies[i].GetChild<Node3D>(1).Rotation = new Vector3(0, 0, -flap);
        }
    }
}
