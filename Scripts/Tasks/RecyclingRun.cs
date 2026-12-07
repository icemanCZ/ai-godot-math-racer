using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What a step of a <see cref="RecyclingRun"/> did.</summary>
internal enum RecyclingEventKind
{
    /// <summary>The car stood by a pile and its waste went onto the trailer.</summary>
    Loaded,

    /// <summary>The car stood on the pad of the container where the load belongs: it is tipped in.</summary>
    Tipped,

    /// <summary>The car stood on the pad of a container where the load does not belong: the lid stays shut.</summary>
    Wrong,

    /// <summary>A thing of the mixed bag went into its container.</summary>
    Thrown,

    /// <summary>The car stood at a container where nothing of the mixed bag belongs.</summary>
    MixedWrong,

    /// <summary>Every thing of the mixed bag is in its container.</summary>
    CleanupDone,
}

/// <summary>
/// One event of a run: its kind, the kind of waste it is about (the load, or the thing thrown), the kind of the container
/// the car stood at, the pile loaded and whether a load went in at the first try.
/// </summary>
internal readonly record struct RecyclingEvent(
    RecyclingEventKind Kind,
    WasteKind Waste = WasteKind.Plastic,
    WasteKind At = WasteKind.Plastic,
    int Pile = -1,
    bool FirstTry = false
);

/// <summary>
/// The raccoon's run with the trailer (<c>docs/RECYCLING_PLAN.md</c>), without nodes of the scene: in the piles' run the
/// car fetches a pile from the verge (it stands by it), carries it to the yard and stands on the pad of a container; the
/// load is tipped in when it belongs there, and the run goes on to the next pile. In the big clean-up the car carries
/// the mixed bag and stands at one container after another until each thing is in its own. A car stands when it is
/// slower than <see cref="RecyclingPlans.StopSpeed"/> for <see cref="RecyclingPlans.StopSeconds"/>; after a container
/// answered, the car must leave its pad before another one answers. The game turns the events into the raccoon's words,
/// the sounds, the stamps and the coins.
/// </summary>
internal sealed class RecyclingRun
{
    private readonly Vector3[] piles;
    private readonly int[] slots;
    private readonly List<WasteKind> remaining = new();
    private float still;

    /// <summary>The pad of the container that last answered, until the car has left it; -1 when none.</summary>
    private int answeredSlot = -1;

    /// <summary>Whether this is the big clean-up with the mixed bag rather than the piles' run.</summary>
    internal bool Cleanup { get; }

    /// <summary>The pile on the trailer, or -1 while the car goes for one (and always in the big clean-up).</summary>
    internal int Pile { get; private set; } = -1;

    /// <summary>The kind of the pile on the trailer.</summary>
    internal WasteKind? Cargo => Pile >= 0 ? RecyclingPlans.PileKind(Pile) : null;

    /// <summary>The load was tipped in and the trailer is still pouring it out; nothing answers meanwhile.</summary>
    internal bool Tipping { get; private set; }

    /// <summary>The things of the mixed bag that are still on the trailer.</summary>
    internal IReadOnlyList<WasteKind> Remaining => remaining;

    /// <summary>How many times a container did not take the load (the load on the trailer, or the whole clean-up).</summary>
    internal int Mistakes { get; private set; }

    /// <summary>The things of the mixed bag that went in at the first try (the clean-up pays for them when driven again).</summary>
    internal int FirstTries { get; private set; }

    private bool mistakeSinceThrow;

    /// <summary>A run for the piles at <paramref name="piles"/>, with the containers in <paramref name="slots"/>.</summary>
    internal RecyclingRun(Vector3[] piles, int[] slots)
    {
        this.piles = piles;
        this.slots = slots;
    }

    /// <summary>The big clean-up with the mixed bag of <paramref name="mixed"/> on the trailer.</summary>
    internal RecyclingRun(Vector3[] piles, int[] slots, WasteKind[] mixed)
        : this(piles, slots)
    {
        Cleanup = true;
        remaining.AddRange(mixed);
    }

    /// <summary>
    /// The nearest pile to <paramref name="car"/> of those that lie by the roads (<paramref name="lying"/>), or -1 when
    /// none does.
    /// </summary>
    internal int NearestPile(Vector3 car, bool[] lying)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < piles.Length; i++)
        {
            if (!lying[i])
                continue;
            float d = new Vector2(piles[i].X - car.X, piles[i].Z - car.Z).Length();
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    /// <summary>The trailer has poured the load out: the car may go for the next pile.</summary>
    internal void Emptied()
    {
        Tipping = false;
        Pile = -1;
        Mistakes = 0;
    }

    /// <summary>
    /// A step of the run: the car at <paramref name="car"/> in the world and <paramref name="local"/> in the yard's frame,
    /// moving at <paramref name="speed"/>. <paramref name="lying"/> tells the piles that lie by the roads, and
    /// <paramref name="rowTwoOpen"/> whether the containers of the second row answer.
    /// </summary>
    internal List<RecyclingEvent> Tick(Vector3 car, Vector2 local, float speed, float dt, bool[] lying, bool rowTwoOpen)
    {
        var events = new List<RecyclingEvent>();
        still = Mathf.Abs(speed) < RecyclingPlans.StopSpeed ? still + dt : 0;
        int slot = PadUnder(local, rowTwoOpen);
        if (answeredSlot >= 0 && slot != answeredSlot)
            answeredSlot = -1;
        if (still < RecyclingPlans.StopSeconds || Tipping)
            return events;
        if (!Cleanup && Pile < 0)
        {
            int pile = NearestPile(car, lying);
            if (
                pile >= 0
                && new Vector2(piles[pile].X - car.X, piles[pile].Z - car.Z).Length() <= RecyclingPlans.PileReach
            )
            {
                Pile = pile;
                Mistakes = 0;
                events.Add(new(RecyclingEventKind.Loaded, RecyclingPlans.PileKind(pile), Pile: pile));
            }
            return events;
        }
        if (slot < 0 || slot == answeredSlot)
            return events;
        answeredSlot = slot;
        var at = RecyclingPlans.KindIn(slots, slot);
        if (!Cleanup)
        {
            var cargo = Cargo!.Value;
            if (at == cargo)
            {
                Tipping = true;
                events.Add(new(RecyclingEventKind.Tipped, cargo, at, Pile, Mistakes == 0));
            }
            else
            {
                Mistakes++;
                events.Add(new(RecyclingEventKind.Wrong, cargo, at, Pile));
            }
            return events;
        }
        if (remaining.Remove(at))
        {
            if (!mistakeSinceThrow)
                FirstTries++;
            mistakeSinceThrow = false;
            events.Add(new(RecyclingEventKind.Thrown, at, at, FirstTry: true));
            if (remaining.Count == 0)
                events.Add(new(RecyclingEventKind.CleanupDone, at, at, FirstTry: Mistakes == 0));
        }
        else
        {
            Mistakes++;
            mistakeSinceThrow = true;
            events.Add(new(RecyclingEventKind.MixedWrong, at, at));
        }
        return events;
    }

    /// <summary>The slot whose pad is under the car, of the open rows; -1 when none.</summary>
    private static int PadUnder(Vector2 local, bool rowTwoOpen)
    {
        for (int slot = 0; slot < RecyclingPlans.Slots; slot++)
            if ((rowTwoOpen || slot < RecyclingPlans.RowOneKinds) && RecyclingPlans.OnPad(slot, local))
                return slot;
        return -1;
    }
}
