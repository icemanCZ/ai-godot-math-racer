using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;

namespace MathRacer.App;

/// <summary>
/// The raccoon dustman's collection yard (<c>docs/RECYCLING_PLAN.md</c>), a task without a question: Mýval popelář
/// Metoděj's panel (state <see cref="GameState.RecyclingStatus"/>) shows the eco card, a stamp for each pile by the roads
/// taken to its container and the cup of the big clean-up. A green check mark hitches the trailer and sends the car for
/// the piles one after another (<see cref="RecyclingRun"/>); here the run's events become the raccoon's words, the golden
/// arrow over the pad of a kind carried for the first time, the blinking of the right container after a mistake, the
/// sounds, the stamps, the coins, the flowers where a pile was, the things made of the waste, the second row of
/// containers and the cub. Only the card is saved (<c>SaveData.Recycling</c>); a run under way is not, and a load ends it.
/// </summary>
public partial class Game
{
    private bool[] recyclingCleared = new bool[RecyclingPlans.Piles];
    private bool[] recyclingFirstTry = new bool[RecyclingPlans.Piles];
    private bool recyclingCup;
    private RecyclingRun? recyclingRun;
    private RecyclingTrip? recyclingTrip;

    /// <summary>How many big clean-ups were begun since the game started, which picks each one's mixed bag.</summary>
    private int recyclingCleanups;

    /// <summary>After a mistake: the colour shown in the corner panel beside the load (every colour of the bag).</summary>
    private bool recyclingHint;

    private string recyclingFlash = "";
    private double recyclingFlashTime;

    private bool RecyclingWanted => world.RecyclingYard != null && world.Recycler != null && world.LitterPiles != null;

    /// <summary>The second row opens once every pile of the first row's kinds is in its container.</summary>
    private bool RecyclingRowTwoOpen => recyclingCleared.Take(RecyclingPlans.RowOnePiles).All(cleared => cleared);

    private bool RecyclingAllCleared => recyclingCleared.All(cleared => cleared);

    /// <summary>The stamps of the card and the cup: fifteen bring the cub.</summary>
    private int RecyclingStampCount => recyclingCleared.Count(cleared => cleared) + (recyclingCup ? 1 : 0);

    /// <summary>The trailer is free for the raccoon: no trailer trip or delivery is under way.</summary>
    private bool RecyclingFree =>
        Haul == null
        && Delivery == null
        && !ClockUsesTrailer
        && !RescueUsesTrailer
        && !ShapesUseTrailer
        && !MarketUsesTrailer
        && !DanceUsesTrailer
        && !SeasonsUseTrailer
        && !MusicUseTrailer
        && !IceCreamUsesTrailer;

    /// <summary>The raccoon shows his mark while the card is not full and no run is under way.</summary>
    private bool RecyclerAwaits =>
        RecyclingWanted && recyclingRun == null && RecyclingFree && RecyclingStampCount < RecyclingPlans.Piles + 1;

    /// <summary>The piles that lie by the roads now: not taken yet, of an open row and not on the trailer.</summary>
    private bool[] RecyclingLying()
    {
        bool rowTwo = RecyclingRowTwoOpen;
        var lying = new bool[RecyclingPlans.Piles];
        for (int i = 0; i < lying.Length; i++)
            lying[i] =
                !recyclingCleared[i]
                && (rowTwo || !RecyclingPlans.InRowTwo(RecyclingPlans.PileKind(i)))
                && recyclingRun?.Pile != i;
        return lying;
    }

    /// <summary>The card, for the checks.</summary>
    internal bool[] RecyclingCleared => (bool[])recyclingCleared.Clone();

    internal bool[] RecyclingFirstTries => (bool[])recyclingFirstTry.Clone();

    internal bool RecyclingCup => recyclingCup;

    /// <summary>The run under way, for the checks.</summary>
    internal RecyclingRun? RecyclingRunNow => recyclingRun;

    /// <summary>Where the arrows of the run lead, for the checks.</summary>
    internal Vector3? RecyclingArrowsTo => recyclingTrip?.Target;

    /// <summary>The raccoon's panel: the eco card, and the run or the big clean-up to begin.</summary>
    internal void OpenRecycler(Character raccoon)
    {
        if (raccoon.Role is not RecyclerRole || !RecyclingWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.RecyclingStatus, raccoon);
        ShowRecycling();
        Speak(
            recyclingRun != null ? OutlandTexts.RecyclingUnderWay
                : !RecyclingFree ? OutlandTexts.RecyclingBusy
                : RecyclingStampCount == 0 ? raccoon.Greeting + "\n" + OutlandTexts.RecyclingWanted
                : recyclingCup ? OutlandTexts.RecyclingAllDone
                : RecyclingAllCleared ? OutlandTexts.RecyclingCleanupWanted
                : OutlandTexts.RecyclingAgain,
            raccoon
        );
    }

    private void ShowRecycling()
    {
        if (nearby is not { Role: RecyclerRole } raccoon)
            return;
        bool free = RecyclingFree && recyclingRun == null;
        ui.RecyclingPanel(
            raccoon,
            recyclingCleared,
            recyclingFirstTry,
            recyclingCup,
            RecyclingRowTwoOpen,
            free && !RecyclingAllCleared,
            free && RecyclingAllCleared,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Raccoon)
        );
    }

    /// <summary>The green check mark of the card: the trailer is hitched and the arrows lead to the nearest pile.</summary>
    internal void BeginRecycling()
    {
        if (
            State != GameState.RecyclingStatus
            || nearby is not { Role: RecyclerRole } raccoon
            || world.RecyclingPlace is not { } site
            || !RecyclingWanted
            || recyclingRun != null
            || !RecyclingFree
            || RecyclingAllCleared
        )
            return;
        recyclingRun = new RecyclingRun(site.Piles, site.Slots);
        StartRecyclingRun(raccoon, OutlandTexts.RecyclingStartIntro);
    }

    /// <summary>The check mark of the big clean-up: the mixed bag goes onto the trailer at the gate.</summary>
    internal void BeginRecyclingCleanup()
    {
        if (
            State != GameState.RecyclingStatus
            || nearby is not { Role: RecyclerRole } raccoon
            || world.RecyclingPlace is not { } site
            || !RecyclingWanted
            || recyclingRun != null
            || !RecyclingFree
            || !RecyclingAllCleared
        )
            return;
        var mixed = RecyclingPlans.MixedKinds(Settings.Seed * 31 + recyclingCleanups++);
        recyclingRun = new RecyclingRun(site.Piles, site.Slots, mixed);
        var bag = new Node3D { Name = "MixedBag" };
        for (int i = 0; i < mixed.Length; i++)
        {
            var thing = WasteModels.Heap(mixed[i], 2);
            thing.Scale = Vector3.One * .42f;
            thing.Position = new Vector3(i % 2 == 0 ? -.4f : .4f, 0, -.8f + i * .4f);
            bag.AddChild(thing);
        }
        StartRecyclingRun(raccoon, OutlandTexts.RecyclingCleanupIntro);
        trailer.SetCargo(bag);
    }

    private void StartRecyclingRun(Character raccoon, string words)
    {
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        recyclingHint = false;
        recyclingFlashTime = 0;
        world.RecyclingYard!.GuideTo(null);
        world.RecyclingYard.Blink(null);
        raccoon.Celebrate();
        CloseInteraction();
        recyclingTrip = new RecyclingTrip(world, vehicle, RecyclingTarget());
        world.AddChild(recyclingTrip);
        UpdatePostGuides();
        Speak(words, raccoon);
    }

    /// <summary>Where the arrows lead: the nearest pile while the trailer is empty, else the gate of the yard.</summary>
    private Vector3 RecyclingTarget()
    {
        var site = world.RecyclingPlace!;
        if (recyclingRun is { Cleanup: false, Pile: < 0 } run)
        {
            int pile = run.NearestPile(vehicle.Position, RecyclingLying());
            if (pile >= 0)
                return site.Piles[pile];
        }
        return site.Local(RecyclingPlans.Gate);
    }

    /// <summary>
    /// The yard moves on: the lids, the arrow, the blinking container and the butterflies; while the car is driven, the
    /// run under way is told where it is and what it did is said, stamped and paid; and the corner panel of the run.
    /// </summary>
    private void TickRecycling(double delta)
    {
        if (State is GameState.Title || world.RecyclingYard is not { } yard || world.RecyclingPlace is not { } site)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        yard.Tick(dt);
        world.LitterPiles?.Tick(dt);
        if (exploring && recyclingFlashTime > 0)
            recyclingFlashTime -= delta;
        if (recyclingRun != null && !RecyclingFree)
            EndRecycling(null);
        if (exploring && dt > 0 && recyclingRun is { } going)
        {
            var events = going.Tick(
                vehicle.Position,
                site.ToLocal(vehicle.Position),
                vehicle.Speed,
                dt,
                RecyclingLying(),
                RecyclingRowTwoOpen
            );
            foreach (var happened in events)
                HandleRecyclingEvent(happened);
        }
        string flash = recyclingFlashTime > 0 ? recyclingFlash : "";
        if (recyclingRun is not { } shown)
        {
            ui.RecyclingHud(exploring && flash != "", System.Array.Empty<(WasteKind, int)>(), false, flash);
            return;
        }
        recyclingTrip?.Lead(RecyclingTarget());
        bool carrying = shown.Cleanup || shown.Pile >= 0;
        recyclingTrip?.Tick(delta, exploring && !(carrying && world.InRecyclingZone(vehicle.Position)));
        var things =
            shown.Cleanup ? shown.Remaining.Select(kind => (kind, 2)).ToArray()
            : shown.Pile >= 0 ? new[] { (RecyclingPlans.PileKind(shown.Pile), RecyclingPlans.PileItem(shown.Pile)) }
            : System.Array.Empty<(WasteKind, int)>();
        string note =
            flash != "" ? flash
            : !carrying ? OutlandTexts.RecyclingNextPile
            : OutlandTexts.RecyclingWhichColour;
        ui.RecyclingHud(exploring, things, recyclingHint, note);
    }

    /// <summary>What a step of the run did: the raccoon's words, the lids, the stamps and the coins.</summary>
    private void HandleRecyclingEvent(RecyclingEvent happened)
    {
        var yard = world.RecyclingYard!;
        var spec = RecyclingPlans.Of(happened.Waste);
        switch (happened.Kind)
        {
            case RecyclingEventKind.Loaded:
            {
                int item = RecyclingPlans.PileItem(happened.Pile);
                world.LitterPiles!.Lift(happened.Pile, true);
                trailer.SetCargo(WasteModels.Heap(happened.Waste, item));
                recyclingHint = false;
                // A kind carried for the first time: the golden arrow leads to its pad and the raccoon says the rule.
                bool teach = RecyclingPlans.PilesOf(happened.Waste).All(pile => !recyclingCleared[pile]);
                yard.GuideTo(teach ? happened.Waste : null);
                Speak(
                    OutlandTexts.RecyclingLoaded(spec.Items[item])
                        + " "
                        + (teach ? spec.Rule + " " + OutlandTexts.RecyclingToYard : OutlandTexts.RecyclingWhichColour),
                    world.Recycler
                );
                break;
            }
            case RecyclingEventKind.Wrong:
                yard.Refuse();
                yard.Blink(happened.Waste);
                recyclingHint = true;
                FlashRecycling(OutlandTexts.RecyclingWrong(spec.Rule));
                Speak(OutlandTexts.RecyclingWrong(spec.Rule), world.Recycler);
                break;
            case RecyclingEventKind.Tipped:
                TipRecycling(happened);
                break;
            case RecyclingEventKind.Thrown:
            {
                var bag = trailer.Cargo;
                var thing = bag?.GetNodeOrNull<Node3D>($"Waste{happened.Waste}2");
                yard.Throw(happened.Waste, 2, thing?.GlobalPosition ?? trailer.GlobalPosition + Vector3.Up);
                thing?.QueueFree();
                yard.Accept(happened.Waste);
                yard.Blink(null);
                recyclingHint = false;
                Speak(OutlandTexts.RecyclingThrown(spec.Praise, recyclingRun!.Remaining.Count), world.Recycler);
                break;
            }
            case RecyclingEventKind.MixedWrong:
                yard.Refuse();
                recyclingHint = true;
                FlashRecycling(OutlandTexts.RecyclingNothingHere);
                Speak(OutlandTexts.RecyclingNothingHere, world.Recycler);
                break;
            case RecyclingEventKind.CleanupDone:
                FinishRecyclingCleanup();
                break;
        }
    }

    /// <summary>
    /// A pile is in its container: the trailer tips, the pile gets its stamp and the coins, flowers grow where it lay, the
    /// thing made of the kind's waste appears with the second load, the second row opens with the eighth pile and the run
    /// goes on to the next pile, or ends when none is left.
    /// </summary>
    private void TipRecycling(RecyclingEvent happened)
    {
        var yard = world.RecyclingYard!;
        var spec = RecyclingPlans.Of(happened.Waste);
        bool rowTwoBefore = RecyclingRowTwoOpen;
        recyclingCleared[happened.Pile] = true;
        recyclingFirstTry[happened.Pile] = happened.FirstTry;
        yard.Accept(happened.Waste);
        yard.GuideTo(null);
        yard.Blink(null);
        recyclingHint = false;
        AddCoins(RecyclingPlans.LoadCoins);
        var words = new List<string> { OutlandTexts.RecyclingTipped(spec.Praise) };
        if (RecyclingPlans.PilesOf(happened.Waste).All(pile => recyclingCleared[pile]))
        {
            yard.ShowProduct(happened.Waste, true);
            words.Add(spec.Product);
        }
        bool opened = !rowTwoBefore && RecyclingRowTwoOpen;
        if (opened)
        {
            yard.SetRowTwoOpen(true);
            words.Add(OutlandTexts.RecyclingRowOpened);
        }
        bool done = RecyclingAllCleared;
        if (done)
            words.Add(OutlandTexts.RecyclingPilesDone);
        else if (!opened)
            words.Add(OutlandTexts.RecyclingNextPile);
        RefreshRecyclingWorld();
        string message = OutlandTexts.RecyclingStamp(spec.Name, RecyclingPlans.LoadCoins);
        CelebrateAt(yard.Site.Middle + Vector3.Up * 4, WithPets(message, EarnPets()));
        Speak(string.Join(" ", words), world.Recycler);
        var run = recyclingRun!;
        void Emptied()
        {
            if (recyclingRun != run)
                return;
            run.Emptied();
            if (done)
                EndRecycling(null);
        }
        if (trailer.Attached && trailer.Cargo != null)
            trailer.Dump(Emptied);
        else
            Emptied();
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The mixed bag is sorted: the cup (with at most one mistake), its coins the first time or a coin for each thing at
    /// the first try when driven again, and the cub, who comes with the cup.
    /// </summary>
    private void FinishRecyclingCleanup()
    {
        var run = recyclingRun!;
        var yard = world.RecyclingYard!;
        EndRecycling(null);
        if (run.Mistakes > RecyclingPlans.CleanupMistakes)
        {
            FlashRecycling(OutlandTexts.RecyclingCleanupAgain);
            Speak(OutlandTexts.RecyclingCleanupAgain, world.Recycler);
            return;
        }
        bool first = !recyclingCup;
        recyclingCup = true;
        int coins = first ? RecyclingPlans.CleanupCoins : run.FirstTries * RecyclingPlans.ReplayCoins;
        if (coins > 0)
            AddCoins(coins);
        RefreshRecyclingWorld();
        string message = first ? OutlandTexts.RecyclingCup(coins) : OutlandTexts.RecyclingCleanupRepeated;
        CelebrateAt(yard.Site.Middle + Vector3.Up * 4, WithPets(message, EarnPets()));
        Speak(first ? OutlandTexts.RecyclingCupSpoken : OutlandTexts.RecyclingCleanupRepeatedSpoken, world.Recycler);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The run ends: done, or with a note; a pile still on the trailer goes back to its verge.</summary>
    private void EndRecycling(string? note)
    {
        recyclingRun = null;
        recyclingHint = false;
        if (recyclingTrip != null)
        {
            recyclingTrip.GetParent()?.RemoveChild(recyclingTrip);
            recyclingTrip.QueueFree();
            recyclingTrip = null;
        }
        if (trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        world.RecyclingYard?.GuideTo(null);
        world.RecyclingYard?.Blink(null);
        RefreshRecyclingWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashRecycling(note);
        Speak(note, world.Recycler);
    }

    private void FlashRecycling(string note)
    {
        recyclingFlash = note;
        recyclingFlashTime = 5;
    }

    /// <summary>The yard and the verges show the card: the second row, the things made, the piles and the flowers.</summary>
    private void RefreshRecyclingWorld()
    {
        if (world.RecyclingYard is not { } yard)
            return;
        bool rowTwo = RecyclingRowTwoOpen;
        yard.SetRowTwoOpen(rowTwo);
        foreach (var spec in RecyclingPlans.Kinds)
            yard.ShowProduct(spec.Kind, RecyclingPlans.PilesOf(spec.Kind).All(pile => recyclingCleared[pile]));
        yard.Stamps = RecyclingStampCount;
        if (world.LitterPiles is { } piles)
        {
            piles.Show(recyclingCleared, rowTwo);
            if (recyclingRun?.Pile is >= 0 and var carried)
                piles.Lift(carried, true);
        }
    }

    /// <summary>Puts the card back from a save, before the pets are, so that the cub knows whether he is owned.</summary>
    private void RestoreRecycling(RecyclingSave save)
    {
        recyclingCleared = new bool[RecyclingPlans.Piles];
        recyclingFirstTry = new bool[RecyclingPlans.Piles];
        for (int i = 0; i < RecyclingPlans.Piles && i < save.Cleared.Length; i++)
            recyclingCleared[i] = save.Cleared[i];
        for (int i = 0; i < RecyclingPlans.Piles && i < save.FirstTry.Length; i++)
            recyclingFirstTry[i] = save.FirstTry[i];
        recyclingCup = save.Cup;
        recyclingFlashTime = 0;
        EndRecycling(null);
    }

    private RecyclingSave CaptureRecycling() =>
        new()
        {
            Cleared = (bool[])recyclingCleared.Clone(),
            FirstTry = (bool[])recyclingFirstTry.Clone(),
            Cup = recyclingCup,
        };

    /// <summary>Whether the corner panel of the run shows, and its note, for the checks.</summary>
    internal bool RecyclingHudShown => ui.RecyclingHudShown;

    internal string RecyclingHudNote => ui.RecyclingHudNote;
}
