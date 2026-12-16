using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;
using MathRacer.Valley;

namespace MathRacer.Tasks;

/// <summary>
/// What the ice-cream parlour has done in all, as it is saved (<c>SaveData.IceCream</c>): the customers served, the
/// shifts driven to their end, the guests served (a bit for each <see cref="IceCreamGuest"/>), whether a shift ever had
/// customers by all four borders, the best rush and the dragon's giant cones.
/// </summary>
internal readonly record struct IceCreamTally(
    int Served,
    int Shifts,
    int Guests,
    bool AllBorders,
    int BestFever,
    int Dragons
);

/// <summary>
/// The rules of the ice-cream parlour without a scene (<c>docs/ICECREAM_PLAN.md</c>): where the next customer waits,
/// who it is, which flavour it wants and which stamps of the card the tally earns.
/// </summary>
internal static class IceCreamRules
{
    /// <summary>All guests' bits.</summary>
    internal static readonly int AllGuestBits = (1 << Enum.GetValues<IceCreamGuest>().Length) - 1;

    /// <summary>
    /// The stamps the tally holds, in the order of the card; <paramref name="guests"/> are the bits of the guests this
    /// valley has, all of whom the last stamp wants.
    /// </summary>
    internal static bool[] Stamps(IceCreamTally tally, int guests) =>
        new[]
        {
            tally.Served >= 1,
            tally.Shifts >= 1,
            tally.Guests != 0,
            tally.AllBorders,
            tally.BestFever >= IceCreamPlans.FeverStamp,
            tally.Dragons >= 1,
            tally.Served >= IceCreamPlans.ManyServed,
            guests != 0 && (tally.Guests & guests) == guests,
        };

    internal static int Count(bool[] stamps)
    {
        int count = 0;
        foreach (bool stamp in stamps)
            if (stamp)
                count++;
        return count;
    }

    /// <summary>Whether a shift's customers stood by all four borders (a bit for each <see cref="Border"/>).</summary>
    internal static bool AllSides(int sides) => (sides & 15) == 15;

    /// <summary>The random numbers of a customer: the same seed, shift and number give the same customer.</summary>
    internal static Random Draw(int seed, int shift, int number) =>
        new(unchecked(seed * 7919 + shift * 104729 + number * 613 + 17));

    /// <summary>
    /// The place of the next customer: a place of <paramref name="spots"/> between
    /// <see cref="IceCreamPlans.CustomerNear"/> and <see cref="IceCreamPlans.CustomerFar"/> from the car, at least
    /// <see cref="IceCreamPlans.CustomerNear"/> from every customer who waits (<paramref name="taken"/>), by a border no
    /// customer of the shift has stood by yet if there is one (<paramref name="sides"/>, a bit for each border), else by
    /// the border with fewest waiting. Where none fits, the nearest rule is let go one by one; -1 without places.
    /// </summary>
    internal static int NextSpot(
        IReadOnlyList<IceCreamSpot> spots,
        Vector3 car,
        IReadOnlyList<Vector3> taken,
        int sides,
        Random draw
    )
    {
        if (spots.Count == 0)
            return -1;
        foreach (
            var (near, far, apart, side) in new[]
            {
                (IceCreamPlans.CustomerNear, IceCreamPlans.CustomerFar, IceCreamPlans.CustomerNear, true),
                (IceCreamPlans.CustomerNear, IceCreamPlans.CustomerFar, IceCreamPlans.CustomerNear, false),
                (120f, 1400f, 120f, false),
                (40f, 4000f, 40f, false),
            }
        )
        {
            var fits = new List<int>();
            for (int i = 0; i < spots.Count; i++)
            {
                float d = Flat(spots[i].At, car);
                if (d < near || d > far)
                    continue;
                if (side && (sides & (1 << (int)spots[i].Side)) != 0)
                    continue;
                bool alone = true;
                foreach (var other in taken)
                    if (Flat(spots[i].At, other) < apart)
                    {
                        alone = false;
                        break;
                    }
                if (alone)
                    fits.Add(i);
            }
            if (fits.Count > 0)
                return fits[draw.Next(fits.Count)];
        }
        return draw.Next(spots.Count);
    }

    /// <summary>A flavour for a customer.</summary>
    internal static Flavour NextFlavour(Random draw) => (Flavour)draw.Next(Enum.GetValues<Flavour>().Length);

    /// <summary>
    /// Which guest comes, of <paramref name="available"/> (bits of the guests who stand at home now): one never served
    /// first (<paramref name="served"/>), else any; null when none is available.
    /// </summary>
    internal static IceCreamGuest? NextGuest(int available, int served, Random draw)
    {
        var fresh = new List<IceCreamGuest>();
        var any = new List<IceCreamGuest>();
        foreach (var guest in Enum.GetValues<IceCreamGuest>())
        {
            if ((available & (1 << (int)guest)) == 0)
                continue;
            any.Add(guest);
            if ((served & (1 << (int)guest)) == 0)
                fresh.Add(guest);
        }
        var from = fresh.Count > 0 ? fresh : any;
        return from.Count == 0 ? null : from[draw.Next(from.Count)];
    }

    /// <summary>
    /// Whether the dragon wants his giant cone in a shift: never in a rush, and as the fifth customer of the second
    /// shift and of every third after it (by the shifts driven to their end before it).
    /// </summary>
    internal static bool DragonTurn(bool fever, int shiftsDone, int number) =>
        !fever && shiftsDone % 3 == 1 && number == 4;

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}
