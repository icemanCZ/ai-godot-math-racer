using System.Collections.Generic;
using Godot;

namespace MathRacer.Valley;

/// <summary>
/// What the seasons put in the meadows (<c>docs/ARCHITECTURE.md</c>, "The year of the valley"): the flowers of the
/// spring (<see cref="SpringFlowers"/>), the heaps of leaves of the autumn (<see cref="LeafHeaps"/>) and the snowmen of
/// the winter (<see cref="Snowmen"/>), each made the first time its season comes; they grow and go with the year
/// (<see cref="YearLook"/>) rather than come and go at once. The cars play with all of them: they lay the flowers flat,
/// scatter the heaps and knock the snowmen down, and all of it stands again a while later. Nothing of it is saved or
/// solid, and no world fingerprint changes.
/// </summary>
internal sealed partial class YearScenery : Node3D
{
    private World world = null!;

    internal SpringFlowers Flowers { get; } = new() { Name = "SpringFlowers" };
    internal LeafHeaps? Leaves { get; private set; }
    internal Snowmen? Snowmen { get; private set; }

    /// <summary>How many snowmen the cars knocked down and heaps they scattered, for the checks.</summary>
    internal int Knocked { get; private set; }

    internal int Scattered { get; private set; }

    internal void Setup(World valley)
    {
        world = valley;
        Name = "YearScenery";
        Flowers.Setup(world);
        AddChild(Flowers);
    }

    /// <summary>
    /// A moment of the year as <paramref name="look"/> says it, under <paramref name="snow"/>: the flowers come up and
    /// wither, the heaps of leaves grow as the leaves fall and sink into the ground after the thaw, the snowmen grow and
    /// melt with the snow, each made the first time it is needed, and the <paramref name="cars"/> play with them.
    /// Returns whether a car knocked a snowman down now.
    /// </summary>
    internal bool Tick(
        float dt,
        YearLook look,
        float snow,
        Vector3 focus,
        IReadOnlyList<(Vector3 Position, float Speed)> cars
    )
    {
        Flowers.Tick(dt, look.Flowers, focus, cars);
        if (look.Heaps > .01f && Leaves == null)
        {
            Leaves = new LeafHeaps { Name = "LeafHeaps" };
            AddChild(Leaves);
            Leaves.Generate(world);
        }
        if (Leaves != null)
        {
            // A heap under the snow is a hump of snow, which no car scatters.
            bool wasShown = Leaves.Visible;
            Leaves.Show(look.Heaps);
            if (Leaves.Visible && !wasShown)
                Leaves.Gather();
            if (snow < .3f)
                Scattered += Leaves.Tick(dt, cars);
        }
        if (snow > .3f && Snowmen == null)
        {
            Snowmen = new Snowmen { Name = "Snowmen" };
            AddChild(Snowmen);
            Snowmen.Generate(world);
        }
        if (Snowmen == null)
            return false;
        Snowmen.Show(snow);
        bool knocked = Snowmen.Tick(dt, cars);
        Knocked += knocked ? 1 : 0;
        return knocked;
    }
}
