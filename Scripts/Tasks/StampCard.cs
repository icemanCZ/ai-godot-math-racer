using System;
using System.Linq;

namespace MathRacer.Tasks;

/// <summary>
/// The card of stamps of a task of lessons, without a scene: the stork's licence, the cat's card, the St. Bernard's
/// card and the others. A lesson has its stamp only after the one before it, and the card remembers what was ever
/// earned on it. A card begun again (<see cref="Clear"/>, the child's own choice in the character's panel) loses its
/// stamps, so that the lessons are driven for them once more, but keeps what it earned: the pet of a full card, what a
/// full card opens, and the stamp coins, which each lesson pays only once.
/// </summary>
internal sealed class StampCard
{
    private readonly bool[] stamps;
    private readonly bool[] earned;

    internal StampCard(int lessons)
    {
        stamps = new bool[lessons];
        earned = new bool[lessons];
    }

    internal int Lessons => stamps.Length;

    /// <summary>Whether the lesson has its stamp on the card now.</summary>
    internal bool this[int lesson] => lesson >= 0 && lesson < stamps.Length && stamps[lesson];

    internal int Count => stamps.Count(stamped => stamped);

    internal bool Full => Count == Lessons;

    /// <summary>How many lessons ever had their stamp, which holds the pet of the card.</summary>
    internal int EarnedCount => earned.Count(stamped => stamped);

    /// <summary>The card was full once: what a full card opens stays open after the card is begun again.</summary>
    internal bool EverFull => EarnedCount == Lessons;

    /// <summary>The stamps now, a copy.</summary>
    internal bool[] Stamps => (bool[])stamps.Clone();

    /// <summary>The stamps ever earned, a copy.</summary>
    internal bool[] Earned => (bool[])earned.Clone();

    /// <summary>
    /// Whether the lesson ever had its stamp: its tasks then pay only what a lesson driven again pays, also on a card
    /// begun again.
    /// </summary>
    internal bool WasEarned(int lesson) => lesson >= 0 && lesson < earned.Length && earned[lesson];

    /// <summary>A lesson is open once the one before it has its stamp.</summary>
    internal bool Open(int lesson) => lesson == 0 || lesson > 0 && lesson <= Lessons && stamps[lesson - 1];

    /// <summary>
    /// Gives the lesson its stamp. <c>New</c>: the card had no stamp there (the stamp is celebrated); <c>Paid</c>: it
    /// never had one (the stamp coins are paid).
    /// </summary>
    internal (bool New, bool Paid) Stamp(int lesson)
    {
        bool fresh = !stamps[lesson];
        bool paid = !earned[lesson];
        stamps[lesson] = true;
        earned[lesson] = true;
        return (fresh, paid);
    }

    /// <summary>The card is begun again: no stamp is left, what was earned stays.</summary>
    internal void Clear() => Array.Clear(stamps);

    /// <summary>
    /// Puts the card back from a save. A save from before the card could be begun again has no earned stamps: its
    /// stamps are what it earned.
    /// </summary>
    internal void Restore(bool[] savedStamps, bool[]? savedEarned)
    {
        Array.Clear(stamps);
        Array.Clear(earned);
        for (int i = 0; i < stamps.Length && i < savedStamps.Length; i++)
            stamps[i] = savedStamps[i];
        var merged = EarnedOf(stamps, savedEarned ?? Array.Empty<bool>());
        Array.Copy(merged, earned, earned.Length);
    }

    /// <summary>The stamps ever earned of a saved card: those it says it earned and those it has.</summary>
    internal static bool[] EarnedOf(bool[] savedStamps, bool[] savedEarned) =>
        Enumerable
            .Range(0, savedStamps.Length)
            .Select(i => savedStamps[i] || i < savedEarned.Length && savedEarned[i])
            .ToArray();

    /// <summary>Whether a saved card was ever full, which keeps open what a full card opens.</summary>
    internal static bool WasFull(bool[] savedStamps, bool[] savedEarned) =>
        EarnedOf(savedStamps, savedEarned).All(stamped => stamped);

    /// <summary>
    /// Whether a saved card holds together: as many earned marks as stamps, and the stamps and the earned marks each
    /// only after the one before them.
    /// </summary>
    internal static bool Valid(bool[] savedStamps, bool[] savedEarned) =>
        savedEarned.Length == savedStamps.Length
        && InOrder(savedStamps)
        && InOrder(EarnedOf(savedStamps, savedEarned));

    /// <summary>Each mark only after the one before it.</summary>
    internal static bool InOrder(bool[] marks) => marks.SkipWhile(mark => mark).All(mark => !mark);
}
