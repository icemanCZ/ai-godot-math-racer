using System;
using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>
/// The seven kinds of waste of the collection yard (<c>docs/RECYCLING_PLAN.md</c>), each with a container of its colour.
/// The first four stand in the first row, which is open from the start; the last three in the second row, which opens
/// once the first row has every stamp. The order is part of the world (the kinds of the piles) and never changes.
/// </summary>
internal enum WasteKind
{
    Plastic,
    Paper,
    Glass,
    Bio,
    Metal,
    Carton,
    Clothes,
}

/// <summary>
/// One kind of waste: the colour of its container as the Czech towns paint it, what it is called, the three things of it
/// that lie by the roads, the rule the raccoon says, his praise and what is made of it once its container is full.
/// </summary>
internal sealed record WasteSpec(
    WasteKind Kind,
    string Color,
    string Name,
    string[] Items,
    string Rule,
    string Praise,
    string Product
);

/// <summary>
/// The plan of the collection yard of the raccoon dustman (<c>docs/RECYCLING_PLAN.md</c>) in its own frame
/// (<see cref="Valley.RecyclingSite"/>), X across and Y along from the road: a fence with a wide gate, a one-way loop
/// shaped like a U, in along the lane on −X and back along the lane on +X (both on the right, as Czechs drive: a driver
/// facing +Y has −X on the right hand), with the containers on the outer side of each lane, on the driver's right, and a
/// coloured pad in the lane in front of each; the kinds, the piles by the roads, the coins and the speeds.
/// </summary>
internal static class RecyclingPlans
{
    public static readonly WasteSpec[] Kinds =
    {
        new(
            WasteKind.Plastic,
            "ffdc2e",
            "plast",
            new[] { "plastové lahve od limonády", "kelímky od jogurtu", "igelitové sáčky" },
            "Plast patří do žlutého kontejneru.",
            "Plast je ve žlutém kontejneru.",
            "Z plastu se udělala nová lavička!"
        ),
        new(
            WasteKind.Paper,
            "2f6fd0",
            "papír",
            new[] { "staré noviny", "papírové krabice", "staré sešity" },
            "Papír patří do modrého kontejneru.",
            "Papír je v modrém kontejneru.",
            "Z papíru se udělaly nové sešity!"
        ),
        new(
            WasteKind.Glass,
            "3f9a4a",
            "sklo",
            new[] { "sklenice od okurek", "skleněné lahve", "lahvičky od sirupu" },
            "Sklo patří do zeleného kontejneru.",
            "Sklo je v zeleném kontejneru.",
            "Ze skla se udělaly nové sklenice!"
        ),
        new(
            WasteKind.Bio,
            "7a4b2a",
            "bioodpad",
            new[] { "ohryzky a slupky od banánů", "listí a trávu", "skořápky od vajíček" },
            "Slupky, listí a ohryzky patří do hnědého kontejneru.",
            "Bioodpad je v hnědém kontejneru.",
            "Z bioodpadu je kompost a vyrostly z něj kytičky!"
        ),
        new(
            WasteKind.Metal,
            "8a9096",
            "kovy",
            new[] { "plechovky od limonády", "konzervy od fazolí", "kouli z alobalu" },
            "Plechovky a kovy patří do šedého kontejneru.",
            "Kovy jsou v šedém kontejneru.",
            "Z plechovek se udělala nová konvička na zalévání!"
        ),
        new(
            WasteKind.Carton,
            "f08a2c",
            "nápojové kartony",
            new[] { "krabice od mléka", "krabičky od džusu", "krabice od kakaa" },
            "Krabice od mléka a džusu patří do oranžového kontejneru.",
            "Kartony jsou v oranžovém kontejneru.",
            "Z krabic od mléka se udělala střecha na kůlnu!"
        ),
        new(
            WasteKind.Clothes,
            "f4f2ec",
            "oblečení",
            new[] { "staré oblečení", "boty svázané do páru", "plyšového medvídka" },
            "Oblečení, boty a plyšáky patří do bílého kontejneru. Musí být čisté a suché a ještě je někdo rád ponosí.",
            "Oblečení je v bílém kontejneru.",
            "Z oblečení je deka do pelíšku a ostatní si někdo rád obleče!"
        ),
    };

    public static WasteSpec Of(WasteKind kind) => Kinds[(int)kind];

    /// <summary>The kinds of the first row, open from the start.</summary>
    public const int RowOneKinds = 4;

    /// <summary>Whether a kind stands in the second row, which opens later.</summary>
    public static bool InRowTwo(WasteKind kind) => (int)kind >= RowOneKinds;

    // ---- The piles by the roads ----

    /// <summary>How many piles of waste lie by the roads: two of each kind.</summary>
    public const int Piles = 14;

    /// <summary>The piles of the first row's kinds come first: two of each.</summary>
    public const int RowOnePiles = 8;

    /// <summary>The kind of a pile, by its number: the first eight of the first row, then six of the second.</summary>
    public static WasteKind PileKind(int pile) =>
        pile < RowOnePiles ? (WasteKind)(pile % RowOneKinds) : (WasteKind)(RowOneKinds + (pile - RowOnePiles) % 3);

    /// <summary>Which of the three things of its kind a pile is: the first or the second (the third is in the bag).</summary>
    public static int PileItem(int pile) => pile < RowOnePiles ? pile / RowOneKinds : (pile - RowOnePiles) / 3;

    /// <summary>The piles of a kind.</summary>
    public static IEnumerable<int> PilesOf(WasteKind kind)
    {
        for (int pile = 0; pile < Piles; pile++)
            if (PileKind(pile) == kind)
                yield return pile;
    }

    /// <summary>How far from the middle of the road a pile lies: on the verge, beside the road.</summary>
    public const float PileVerge = 5.4f;

    /// <summary>The piles lie this far from the yard at least and at most, along a straight line.</summary>
    public const float PileNearest = 80,
        PileFarthest = 500;

    /// <summary>Two piles lie this far apart at least.</summary>
    public const float PileSpacing = 50;

    /// <summary>A pile is loaded once the car stands this near to it.</summary>
    public const float PileReach = 7;

    // ---- The big clean-up ----

    /// <summary>The things in the mixed bag of the big clean-up, each of another kind.</summary>
    public const int MixedItems = 5;

    /// <summary>The cup of the big clean-up is earned with at most this many mistakes.</summary>
    public const int CleanupMistakes = 1;

    /// <summary>
    /// The kinds of the mixed bag of the big clean-up: two of the second row and three of the first, picked from
    /// <paramref name="seed"/>, in the order they lie on the trailer.
    /// </summary>
    public static WasteKind[] MixedKinds(int seed)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)seed * 7919UL + 4421UL };
        var one = new List<WasteKind> { WasteKind.Plastic, WasteKind.Paper, WasteKind.Glass, WasteKind.Bio };
        var two = new List<WasteKind> { WasteKind.Metal, WasteKind.Carton, WasteKind.Clothes };
        var picked = new List<WasteKind>();
        for (int i = 0; i < 3; i++)
        {
            int at = rng.RandiRange(0, one.Count - 1);
            picked.Add(one[at]);
            one.RemoveAt(at);
        }
        for (int i = 0; i < 2; i++)
        {
            int at = rng.RandiRange(0, two.Count - 1);
            picked.Add(two[at]);
            two.RemoveAt(at);
        }
        for (int i = picked.Count - 1; i > 0; i--)
        {
            int j = rng.RandiRange(0, i);
            (picked[i], picked[j]) = (picked[j], picked[i]);
        }
        return picked.ToArray();
    }

    // ---- Coins ----

    /// <summary>Coins for each pile tipped into its container, the first time.</summary>
    public const int LoadCoins = 4;

    /// <summary>Coins for the cup of the big clean-up, the first time.</summary>
    public const int CleanupCoins = 15;

    /// <summary>Coins for each thing of a big clean-up driven again that went into its container at the first try.</summary>
    public const int ReplayCoins = 1;

    // ---- Standing still ----

    /// <summary>Below this speed (m/s) the car stands, as at the warden's STOP.</summary>
    public const float StopSpeed = .6f;

    /// <summary>How long the car must stand on a pad or by a pile (s).</summary>
    public const float StopSeconds = .5f;

    // ---- The yard ----

    /// <summary>Half the width of the yard inside its fence.</summary>
    public const float FenceAcross = 16;

    /// <summary>The near side of the fence, with the gate, and the far side.</summary>
    public const float FenceNear = 8,
        FenceFar = 50;

    /// <summary>Half the width of the gate, wide enough for both lanes.</summary>
    public const float GateHalf = 10;

    /// <summary>The middle of the lane in (on −X) and of the lane out (on +X), across.</summary>
    public const float Lane = 6;

    /// <summary>Half the width of a lane.</summary>
    public const float HalfLane = 3;

    /// <summary>Where the containers stand across, on the outer side of their lanes.</summary>
    public const float ContainerAcross = 11.8f;

    /// <summary>The size of a container: across, high and along.</summary>
    public static readonly Vector3 ContainerSize = new(1.9f, 1.7f, 2.6f);

    /// <summary>Half the size of a coloured pad in the lane: across and along. A car is 1.85 × 3.1 m.</summary>
    public static readonly Vector2 PadHalf = new(2.4f, 2.6f);

    /// <summary>Where the pads and containers of the seven slots lie along: four in, three on the way back out.</summary>
    private static readonly float[] SlotAlong = { 16, 23, 30, 37, 37, 30, 23 };

    public const int Slots = 7;

    /// <summary>The middle of the pad of a slot, in the yard's frame.</summary>
    public static Vector2 Pad(int slot) => new(slot < RowOneKinds ? -Lane : Lane, SlotAlong[slot]);

    /// <summary>The middle of the container of a slot, on the ground.</summary>
    public static Vector2 Container(int slot) =>
        new(slot < RowOneKinds ? -ContainerAcross : ContainerAcross, SlotAlong[slot]);

    /// <summary>Where the thing made of a slot's waste stands: beside its container, between it and the next.</summary>
    public static Vector2 Product(int slot) =>
        new(slot < RowOneKinds ? -13.6f : 13.6f, SlotAlong[slot] + (slot < RowOneKinds ? 3.5f : -3.5f));

    /// <summary>The way a car on the pad of a slot faces: inward on the lane in, outward on the lane out.</summary>
    public static Vector2 PadDirection(int slot) => slot < RowOneKinds ? new(0, 1) : new(0, -1);

    /// <summary>Whether a point of the frame is on the pad of a slot.</summary>
    public static bool OnPad(int slot, Vector2 p)
    {
        var d = p - Pad(slot);
        return Mathf.Abs(d.X) <= PadHalf.X && Mathf.Abs(d.Y) <= PadHalf.Y;
    }

    /// <summary>The grass island between the two lanes.</summary>
    public static readonly Rect2 Island = new(-2.6f, 12, 5.2f, 29);

    /// <summary>Where the raccoon stands: outside the fence beside the gate, by the road.</summary>
    public static readonly Vector2 RecyclerSpot = new(-12.5f, 4.6f);

    /// <summary>The gate, where the arrows lead when a pile is on the trailer.</summary>
    public static readonly Vector2 Gate = new(-Lane, FenceNear);

    /// <summary>The rectangle of the yard, its gate and the way in from the road where nothing else grows or stands.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = 52,
        ZoneAcross = 18.5f;

    /// <summary>
    /// The order of the containers in their slots, picked from <paramref name="seed"/>: the first row's kinds shuffled
    /// among the four slots of the lane in, the second row's among the three of the lane out. The child learns the colour,
    /// not the place. <c>result[kind]</c> is the slot of the kind.
    /// </summary>
    public static int[] SlotsOf(int seed)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)seed * 104729UL + 977UL };
        var slots = new int[Slots];
        var one = new List<int> { 0, 1, 2, 3 };
        var two = new List<int> { 4, 5, 6 };
        for (int kind = 0; kind < Slots; kind++)
        {
            var from = kind < RowOneKinds ? one : two;
            int at = rng.RandiRange(0, from.Count - 1);
            slots[kind] = from[at];
            from.RemoveAt(at);
        }
        return slots;
    }

    /// <summary>The kind whose container stands in a slot.</summary>
    public static WasteKind KindIn(int[] slotsOf, int slot) => (WasteKind)Array.IndexOf(slotsOf, slot);
}
