using System;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Saves;
using MathRacer.Tasks;

namespace MathRacer.Diagnostics;

/// <summary>
/// The card of stamps begun again (<see cref="StampCard"/>) without a scene, run by <see cref="UnitChecks"/>: a lesson
/// opens after the one before it, a stamp pays its coins only the first time it is ever earned, a card begun again has
/// no stamp but keeps what it earned, a save from before the cards could be begun again counts its stamps as earned,
/// and the rules of the saves keep what a full card opened once it was begun again, and turn down earned marks that do
/// not hold together.
/// </summary>
internal static class StampCardUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Card(check);
        Restored(check);
        Rules(check);
    }

    private static void Card(Action<bool, string> check)
    {
        var card = new StampCard(3);
        check(card.Open(0) && !card.Open(1) && !card.Open(3), "a new card opens only its first lesson");
        check(card.Count == 0 && !card.Full && !card.EverFull, "a new card has no stamp");
        check(card.Stamp(0) == (true, true), "the first stamp is new and pays");
        check(card.Stamp(0) == (false, false), "a lesson driven again is neither new nor paid");
        check(card.Open(1) && !card.Open(2), "a stamp opens the next lesson");
        card.Stamp(1);
        card.Stamp(2);
        check(card.Full && card.EverFull && card.EarnedCount == 3, "three stamps fill the card");
        card.Clear();
        check(card.Count == 0 && !card.Full, "a card begun again has no stamp");
        check(card.EverFull && card.EarnedCount == 3, "a card begun again keeps what it earned");
        check(card.Open(0) && !card.Open(1), "a card begun again opens only its first lesson");
        check(card.WasEarned(1) && !card[1], "a lesson earned once is earned, though its stamp is gone");
        check(card.Stamp(0) == (true, false), "a stamp earned again is new, but its coins came once");
        check(card.Stamps.SequenceEqual(new[] { true, false, false }), "the card shows the stamp earned again");
    }

    private static void Restored(Action<bool, string> check)
    {
        var card = new StampCard(3);
        card.Restore(new[] { true, true, false }, Array.Empty<bool>());
        check(
            card.Count == 2 && card.Earned.SequenceEqual(new[] { true, true, false }),
            "a save from before has its stamps as earned"
        );
        card.Restore(new[] { true, false, false }, new[] { true, true, true });
        check(card.Count == 1 && card.EverFull, "a card begun again comes back from a save");
        card.Restore(new[] { true, true, true, true }, null);
        check(card.Full && card.Lessons == 3, "a save of a longer card fills only its lessons");
        check(StampCard.Valid(new[] { true, false }, new[] { true, true }), "a card begun again holds together");
        check(StampCard.Valid(new[] { true, false }, new[] { false, false }), "an older card's earned marks may lag");
        check(!StampCard.Valid(new[] { false, true }, new[] { true, true }), "a stamp before the one before it");
        check(!StampCard.Valid(new[] { true, false }, new[] { false, false, true }), "earned marks of another card");
        check(!StampCard.Valid(new[] { false, false }, new[] { false, true }), "an earned mark out of order");
        check(StampCard.WasFull(new[] { false, false }, new[] { true, true }), "a card begun again was full");
    }

    /// <summary>What a full card opened stays allowed in a save of a card begun again, and only then.</summary>
    private static void Rules(Action<bool, string> check)
    {
        var data = new SaveData();
        data.Rescue.Beacon = true;
        check(OutlandRules.HasInvalidRescue(data), "the beacon needs a card that was full");
        data.Rescue.Earned = Enumerable.Repeat(true, RescuePlans.Lessons).ToArray();
        check(!OutlandRules.HasInvalidRescue(data), "the beacon stays on a card begun again");
        data.Seasons.Valley = (int)ValleySeason.Winter;
        check(OutlandRules.HasInvalidSeasons(data), "the season of the valley needs a calendar that was full");
        data.Seasons.Earned = Enumerable.Repeat(true, SeasonsPlans.Lessons).ToArray();
        check(!OutlandRules.HasInvalidSeasons(data), "the season of the valley stays on a calendar begun again");
        data.Maze.Free = 2;
        data.Maze.Earned = Enumerable.Repeat(true, MazePlans.Gardens).ToArray();
        check(!OutlandRules.HasInvalidMaze(data), "the free gardens stay on a card begun again");
        data.ClockTower.Earned = new bool[ClockPlans.Lessons - 1];
        check(OutlandRules.HasInvalidClockTower(data), "earned marks of a card of another length are turned down");
    }
}
