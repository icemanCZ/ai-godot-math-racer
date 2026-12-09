using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The raccoon dustman's collection yard (<c>docs/RECYCLING_PLAN.md</c>): the yard stands beside a road with its lanes
/// clear of trees and of other characters, its containers in a shuffled order of their rows, and fourteen piles lie on
/// the verges round it; the raccoon's eco card sends the car for the piles, as a child would drive: a pile is loaded when
/// the car stands by it, the golden arrow shows the pad of a kind carried for the first time, a wrong container stays
/// shut and lets the right one blink, the right one takes the load with its stamp and its coins, flowers grow where the
/// pile was, the thing made of a kind appears with its second load and the second row opens with the eighth pile; the big
/// clean-up sorts the mixed bag, gives the cup only with at most one mistake and brings the cub; a load ends a run and
/// puts its pile back; a save from before the yard loads with an empty card; the damaged saves are turned down.
/// </summary>
public partial class RecyclingChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public RecyclingChecks(Game game, World world, Vehicle car)
    {
        this.game = game;
        this.world = world;
        this.car = car;
    }

    private static void Check(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    private bool Has(string name) => game.FindChildren(name, "", true, false).Any(node => !node.IsQueuedForDeletion());

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            Run();
            GD.Print("RECYCLING_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private void Run()
    {
        string path = DiagnosticArtifacts.PathFor("recycling-checks/progress.json");
        void RoundTrip(string what)
        {
            var saved = game.CaptureProgress();
            Check(SaveStore.Write(saved, path), "save written");
            foreach (var rule in SaveRules.All.Where(rule => rule.Invalid(saved)))
                GD.Print($"BROKEN RULE: {rule.Name}");
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), $"save accepted: {what}");
            var loaded = SaveStore.Read(path);
            Check(loaded != null, $"save read back: {what}");
            game.RestoreProgress(loaded!);
            Check(
                JsonSerializer.Serialize(saved) == JsonSerializer.Serialize(game.CaptureProgress()),
                $"the eco card restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"recycling-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The yard, its raccoon and its piles ----
        var yard = world.RecyclingYard;
        var site = world.RecyclingPlace;
        var raccoon = world.Recycler;
        var piles = world.LitterPiles;
        Check(
            yard != null && site != null && raccoon != null && piles != null,
            "the valley has the yard and its raccoon"
        );
        Check(world.ActorId(raccoon!) == World.RecyclerId, $"the raccoon has the ID {World.RecyclerId}");
        Check(raccoon!.Role is RecyclerRole, "the raccoon has the dustman's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the yard opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == raccoon || !world.InRecyclingZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        foreach (float x in new[] { -RecyclingPlans.Lane, RecyclingPlans.Lane })
            for (float y = RecyclingPlans.FenceNear - 4; y <= RecyclingPlans.FenceFar - 2; y += 2)
                trees += Trunk(site.Local(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in a lane of the yard or in its gate");
        var sorted = site.Slots.OrderBy(slot => slot).ToArray();
        Check(sorted.SequenceEqual(Enumerable.Range(0, RecyclingPlans.Slots)), "each container has a slot of its own");
        Check(
            Enumerable.Range(0, RecyclingPlans.Slots).All(kind => site.Slots[kind] < 4 == kind < 4),
            "the first row's containers stand along the lane in, the second row's along the lane out"
        );
        Check(site.Piles.Length == RecyclingPlans.Piles, "fourteen piles lie by the roads");
        for (int i = 0; i < site.Piles.Length; i++)
        {
            var p = site.Piles[i];
            float road = world.OutlandRoutes.Distance(p);
            Check(road > 3 && road < 8, $"pile {i} lies on the verge of a road ({road:0.0} m from its middle)");
            Check(
                !world.InRecyclingZone(p) && !world.InTrafficParkZone(p),
                $"pile {i} lies outside the yard and the park"
            );
            for (int j = 0; j < i; j++)
                Check(Flat(p, site.Piles[j]) >= 24.9f, $"piles {j} and {i} lie apart");
        }
        Check(
            Enumerable.Range(0, 8).Max(i => Flat(site.Piles[i], site.Middle))
                <= Enumerable.Range(8, 6).Min(i => Flat(site.Piles[i], site.Middle)) + .01f,
            "the piles of the first row are the nearest to the yard"
        );
        var cub = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Raccoon);
        Check(cub != null && !cub.IsOwned && cub.Collector == raccoon, "the cub waits by the raccoon");
        Check(game.RecyclingCleared.All(pile => !pile) && !game.RecyclingCup, "the eco card has no stamp yet");
        Check(!yard!.RowTwoOpen, "the second row is under its tarp");
        Check(
            Enumerable.Range(0, 14).All(i => piles!.PileShown(i) == i < RecyclingPlans.RowOnePiles),
            "only the piles of the first row lie by the roads"
        );

        var trailer = game.Trailer;
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        void Pose(Vector3 p, float heading)
        {
            car.SetPose(p, heading);
            game._Process(.05f);
        }
        void AtRecycler()
        {
            Pose(world.Ground.At(site.Local(-8, 1).X, site.Local(-8, 1).Z, .15f), site.Heading(new(-1, 0)));
        }
        void Open()
        {
            AtRecycler();
            game.OpenRecycler(raccoon);
            Check(game.State == GameState.RecyclingStatus && Has("RecyclingCard"), "the raccoon shows the eco card");
        }
        void OnPad(WasteKind kind)
        {
            int slot = site.Slots[(int)kind];
            Pose(yard.WorldAt(RecyclingPlans.Pad(slot), .15f), site.Heading(RecyclingPlans.PadDirection(slot)));
            Stand(1.5f);
        }
        void OffPads()
        {
            Pose(yard.WorldAt(new(-RecyclingPlans.Lane, 10), .15f), site.Heading(new(0, 1)));
            Stand(.5f);
        }
        int Target()
        {
            var to = game.RecyclingArrowsTo;
            Check(to != null, "the arrows of the run lead somewhere");
            int pile = Array.FindIndex(site.Piles, p => Flat(p, to!.Value) < .5f);
            Check(pile >= 0, "the arrows lead to a pile by the road");
            return pile;
        }
        void Fetch(int pile)
        {
            var p = site.Piles[pile];
            Pose(world.Ground.At(p.X, p.Z, .15f), 0);
            Stand(1.5f);
            Check(game.RecyclingRunNow?.Pile == pile, $"pile {pile} is loaded when the car stands by it");
            Check(trailer.Cargo != null && !piles!.PileShown(pile), "it rides on the trailer, not on the verge");
        }
        // The right container takes the load: its stamp and coins, the trailer tips it out and the run goes on.
        void TipIn(int pile, bool firstTry)
        {
            var kind = RecyclingPlans.PileKind(pile);
            int coins = game.Coins,
                clinks = yard.Clinks;
            OnPad(kind);
            Check(yard.Clinks == clinks + 1, $"the {kind} container takes pile {pile}");
            Check(game.RecyclingCleared[pile], $"pile {pile} has its stamp");
            Check(game.RecyclingFirstTries[pile] == firstTry, $"its stamp {(firstTry ? "has" : "has no")} star");
            Check(game.Coins == coins + RecyclingPlans.LoadCoins, $"and pays {RecyclingPlans.LoadCoins} coins");
            Stand(3);
            Check(trailer.Cargo == null, "the trailer tipped the load out");
            Check(piles!.FlowersShown(pile) && !piles.PileShown(pile), "flowers grow where the pile lay");
            OffPads();
        }

        // ---- The eco card and the run ----
        AtRecycler();
        Check(raccoon.Guided, "the raccoon shows his mark");
        Open();
        Check(Has("RecyclingStart") && !Has("RecyclingCleanupStart"), "the card offers the run, not the clean-up");
        RoundTrip("the eco card");
        game.BeginRecycling();
        Check(game.RecyclingRunNow is { Cleanup: false }, "the check mark begins the run");
        Check(game.State == GameState.Exploring && trailer.Attached, "the trailer is hitched and the car drives");
        Check(!raccoon.Guided, "the raccoon shows no mark while the run is under way");

        // A load in the middle of a run ends it and puts the pile back on its verge.
        int first = Target();
        Fetch(first);
        RoundTrip("a pile on the trailer");
        Check(game.RecyclingRunNow == null && trailer.Cargo == null, "a load ends the run");
        Check(piles!.PileShown(first) && !game.RecyclingCleared[first], "and the pile lies on its verge again");
        Open();
        game.BeginRecycling();
        Check(game.RecyclingRunNow != null, "the run begins again");

        // The first pile, with a mistake.
        first = Target();
        var firstKind = RecyclingPlans.PileKind(first);
        Fetch(first);
        Check(yard.GuidedTo == firstKind, "a kind carried for the first time has the golden arrow over its pad");
        Check(game.RecyclingHudShown, "the corner panel shows what the trailer carries");
        var wrong = (WasteKind)(((int)firstKind + 1) % RecyclingPlans.RowOneKinds);
        int buzzes = yard.Buzzes,
            coinsBefore = game.Coins;
        OnPad(wrong);
        Check(yard.Buzzes == buzzes + 1, "a wrong container stays shut");
        Check(yard.Blinking == firstKind, "and the right one blinks");
        Check(game.Coins == coinsBefore && trailer.Cargo != null, "no coins are lost and the load stays on");
        Stand(2);
        Check(yard.Buzzes == buzzes + 1, "standing on at the wrong container does not buzz again");
        // The second row does not answer while it is shut.
        OnPad(WasteKind.Metal);
        Check(yard.Buzzes == buzzes + 1, "a container under the tarp does not answer");
        TipIn(first, firstTry: false);
        Check(yard.Blinking == null && yard.GuidedTo == null, "the blinking and the arrow stop");
        RoundTrip("after the first stamp");
        Open();
        game.BeginRecycling();

        // The rest of the piles, as the arrows lead, each at the first try.
        for (int round = 1; round < RecyclingPlans.Piles; round++)
        {
            int pile = Target();
            var kind = RecyclingPlans.PileKind(pile);
            bool known = RecyclingPlans.PilesOf(kind).Any(other => game.RecyclingCleared[other]);
            Fetch(pile);
            Check(
                yard.GuidedTo == (known ? null : kind),
                known ? "a kind carried before has no arrow" : "a new kind has the golden arrow"
            );
            TipIn(pile, firstTry: true);
            bool both = RecyclingPlans.PilesOf(kind).All(other => game.RecyclingCleared[other]);
            Check(
                yard.ProductShown(kind) == both,
                both ? $"something is made of {kind}" : $"{kind} needs a second load"
            );
            if (round == RecyclingPlans.RowOnePiles - 1)
            {
                Check(yard.RowTwoOpen, "the eighth pile opens the second row");
                Check(
                    Enumerable.Range(8, 6).All(i => piles.PileShown(i)),
                    "and the piles of the second row lie by the roads"
                );
                RoundTrip("the second row open");
                Check(yard.RowTwoOpen && game.RecyclingRunNow == null, "the row stays open after a load");
                Open();
                game.BeginRecycling();
            }
            else if (round < RecyclingPlans.RowOnePiles - 1)
                Check(!yard.RowTwoOpen, "the second row stays shut");
        }
        Check(game.RecyclingRunNow == null, "the run ends with the last pile");
        Check(game.RecyclingCleared.All(pile => pile), "every pile has its stamp");
        Check(RecyclingPlans.Kinds.All(spec => yard.ProductShown(spec.Kind)), "something is made of every kind");
        Check(!cub!.IsOwned, "the cub waits for the cup");

        // ---- The big clean-up ----
        Open();
        Check(Has("RecyclingCleanupStart") && !Has("RecyclingStart"), "the card offers the big clean-up");
        game.BeginRecyclingCleanup();
        var cleanup = game.RecyclingRunNow;
        Check(
            cleanup is { Cleanup: true, Remaining.Count: RecyclingPlans.MixedItems } && trailer.Cargo != null,
            "the mixed bag is on the trailer"
        );
        Check(
            cleanup!.Remaining.Distinct().Count() == RecyclingPlans.MixedItems
                && cleanup.Remaining.Count(RecyclingPlans.InRowTwo) == 2,
            "it holds five kinds, two of the second row"
        );
        bool SortBag(int mistakes)
        {
            var run = game.RecyclingRunNow!;
            var outside = RecyclingPlans
                .Kinds.Select(spec => spec.Kind)
                .Where(k => !run.Remaining.Contains(k))
                .ToArray();
            for (int i = 0; i < mistakes; i++)
            {
                int before = yard.Buzzes;
                OnPad(outside[i % outside.Length]);
                Check(yard.Buzzes == before + 1, "a container where nothing of the bag belongs stays shut");
                OffPads();
            }
            foreach (var kind in run.Remaining.ToArray())
            {
                int clinks = yard.Clinks;
                OnPad(kind);
                Check(yard.Clinks == clinks + 1, $"the {kind} of the bag goes into its container");
                OffPads();
            }
            Stand(1);
            return game.RecyclingRunNow == null;
        }
        coinsBefore = game.Coins;
        Check(SortBag(1), "the bag is sorted with one mistake");
        Check(game.RecyclingCup, "the cup is won with one mistake");
        Check(game.Coins == coinsBefore + RecyclingPlans.CleanupCoins, "and pays its coins");
        Check(cub.IsOwned, "the cub comes with the cup");
        Check(trailer.Cargo == null, "the trailer is empty");
        AtRecycler();
        Check(!raccoon.Guided, "with a full card the raccoon shows no mark");
        RoundTrip("a full card");
        Check(cub.IsOwned && yard.RowTwoOpen, "the cub and the open row stay after a load");
        // The clean-up driven again: too many mistakes pay nothing, none pays a coin a thing.
        Open();
        game.BeginRecyclingCleanup();
        coinsBefore = game.Coins;
        Check(SortBag(2), "the bag is sorted again with two mistakes");
        Check(game.Coins == coinsBefore, "too many mistakes pay nothing");
        Open();
        game.BeginRecyclingCleanup();
        coinsBefore = game.Coins;
        Check(SortBag(0), "the bag is sorted again at the first try");
        Check(
            game.Coins == coinsBefore + RecyclingPlans.MixedItems * RecyclingPlans.ReplayCoins,
            "a clean-up driven again pays a coin a thing"
        );

        // ---- Saves ----
        Rejected(data => data.Recycling = null!, "no section of the collection yard");
        Rejected(data => data.Recycling.Cleared = null!, "no piles");
        Rejected(data => data.Recycling.Cleared = new bool[12], "twelve piles");
        Rejected(
            data =>
            {
                data.Recycling.Cleared = new bool[RecyclingPlans.Piles];
                data.Recycling.FirstTry = new bool[RecyclingPlans.Piles];
                data.Recycling.Cup = false;
                data.Recycling.FirstTry[3] = true;
            },
            "a star on a pile still by the road"
        );
        Rejected(
            data =>
            {
                data.Recycling.Cleared = new bool[RecyclingPlans.Piles];
                data.Recycling.FirstTry = new bool[RecyclingPlans.Piles];
                data.Recycling.Cup = false;
                data.Recycling.Cleared[10] = true;
            },
            "a pile of the second row before the first row is done"
        );
        Rejected(
            data =>
            {
                data.Recycling.Cleared[0] = false;
                data.Recycling.FirstTry[0] = false;
            },
            "the cup with a pile still by the road"
        );
        Rejected(
            data =>
            {
                data.State = GameState.RecyclingStatus;
                data.Nearby = World.ShepherdId;
            },
            "the eco card at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.TrafficParkStatus;
                data.Nearby = World.RecyclerId;
            },
            "the warden's panel at the raccoon"
        );
        // A save from before the yard: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Recycling");
            string file = DiagnosticArtifacts.PathFor("recycling-checks/before-the-yard.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Recycling.Cleared.Length: RecyclingPlans.Piles, Recycling.Cup: false }
                    && read.Recycling.Cleared.All(pile => !pile),
                "a save from before the yard loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.RecyclingCleared.All(pile => !pile) && !yard.RowTwoOpen && !yard.ProductShown(WasteKind.Plastic),
                "and the card is empty, the second row shut and nothing made yet"
            );
            Check(piles.PileShown(0) && !piles.FlowersShown(0), "and the piles lie by the roads again");
        }
    }

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    /// <summary>
    /// Whether a tree that is built stands at a point. The trees planned where the yard now stands stay in the plan (so
    /// nothing else of the valley moves) but are left out when their block is built.
    /// </summary>
    private bool Trunk(Vector3 q) =>
        world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
}
