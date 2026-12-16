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
/// The hamster's garden and market (<c>docs/MARKET_PLAN.md</c>): the yard stands beside a road with its fence clear of
/// trees and of other characters and nothing solid on its pads; the book opens its lessons one after another and each is
/// driven as a child would drive it, through the game's own entry points: a seed in a wrong bed and one that waits for
/// water, a wrong flower, a crate that is not the harvest's, a coin in a wrong box and too few coins at the counter, a
/// wrong stall, too much on the dish and a dish put away, the change counted on, and the child's own stall; eight stamps
/// bring the pup and the flag and open the wallet; the free garden harvests a ripe bed and sells it for koruny, which buy
/// a decoration; a car that drives away ends a lesson; the book, the wallet, the beds and the decorations are saved; a
/// save from before the market loads with an empty book; the damaged saves are turned down.
/// </summary>
public partial class MarketChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public MarketChecks(Game game, World world, Vehicle car)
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
            GD.Print("MARKET_CHECKS_PASSED");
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
        string path = DiagnosticArtifacts.PathFor("market-checks/progress.json");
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
                $"the book restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"market-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The yard, its hamster and the pup ----
        var yard = world.MarketYard;
        var site = world.MarketPlace;
        var hamster = world.Grocer;
        Check(yard != null && site != null && hamster != null, "the valley has the garden and market");
        Check(world.ActorId(hamster!) == World.GrocerId, $"the hamster has the ID {World.GrocerId}");
        Check(hamster!.Role is MarketRole, "the hamster has the stallholder's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the gate of the yard opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == hamster || !world.InMarketZone(actor.Position)),
            "no other character stands in the yard"
        );
        int trees = 0;
        for (float x = -MarketPlans.FenceAcross + 2; x < MarketPlans.FenceAcross - 1; x += 2)
        for (float y = 0; y < MarketPlans.FenceFar; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands in the yard or before its gate");
        var pads = MarketPlans.AllSpots().Select(MarketPlans.PadOf).Append(MarketPlans.Start).ToArray();
        var blocking = yard!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => pads.Any(pad => p.DistanceTo(pad) < 2))
            .ToList();
        Check(blocking.Count == 0, $"no obstacle stands on a pad ({blocking.Count})");
        var pup = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.HamsterPup);
        Check(pup != null && !pup.IsOwned && pup.Collector == hamster, "the pup waits by the hamster");
        Check(game.MarketStamps.All(stamp => !stamp), "the book has no stamp yet");
        Check(!yard.FlagShown && !yard.OwnOpen, "no flag and the child's stall is covered");

        // ---- How the checks drive ----
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        Vector2 Here() => site.ToLocal(car.Position);
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        void Go(Vector2 to, float speed = 5)
        {
            var from = Here();
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(from + direction * t, direction);
                game._Process(Step);
            }
        }
        // Stops at a pad: driven off a little first when the car stands near it, so that the stop is a new one.
        void Visit(MarketSpot spot, float seconds = 1.5f)
        {
            var pad = MarketPlans.PadOf(spot);
            if (Here().DistanceTo(pad) < 5)
                Go(pad + new Vector2(0, pad.Y > 30 ? -7 : 7));
            Go(pad);
            Stand(seconds);
        }
        MarketLesson Now() => game.MarketLessonNow!;
        bool DishOpen() => game.State == GameState.MarketStatus && Now().Phase != MarketPhase.Drive;
        // The coins wanted put on the dish one by one, the fewest that make it.
        void PayExactly()
        {
            Check(DishOpen() && Has("MarketDish"), "the hamster's panel is the dish");
            var coins = Coins.FewestFrom(Now().Purse, Now().Wanted);
            Check(coins != null, $"the purse can make {Now().Wanted} Kč");
            for (int i = 0; i < coins!.Length; i++)
            for (int n = 0; n < coins[i]; n++)
                game.PutMarketCoin(MarketPlans.Coins[i]);
            Check(game.State == GameState.Exploring, "the dish is done and the car drives on");
        }
        void AtHamster()
        {
            var p = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }
        void Open()
        {
            AtHamster();
            game.OpenGrocer(hamster);
            Check(game.State == GameState.MarketStatus && Has("MarketBook"), "the hamster shows the book");
        }
        MarketLesson Begin(int lesson)
        {
            Open();
            Check(Has($"MarketStart{lesson}") || lesson == 8 && Has("MarketFree"), $"lesson {lesson + 1} can begin");
            game.BeginMarketLesson(lesson);
            var begun = game.MarketLessonNow;
            Check(begun is { } now && (int)now.Kind == lesson, $"lesson {lesson + 1} begins");
            Check(Here().DistanceTo(MarketPlans.Start) < 1, "the car waits inside the gate");
            Check(game.State == GameState.Exploring && game.Trailer.Attached, "with the trailer hitched");
            return begun!;
        }
        void Stamped(int lesson, string what)
        {
            Check(game.MarketLessonNow == null, $"{what}: the lesson is over");
            Check(game.MarketStamps[lesson], $"{what} gives the stamp {lesson + 1}");
            Check(yard.Stamps == lesson + 1, $"the yard shows {lesson + 1} stamps");
        }
        // The right next stop of a task, driven as a child who knows the answer; the dish is paid at once.
        void Solve(MarketLesson lesson)
        {
            for (int guard = 0; guard < 200 && game.MarketLessonNow == lesson; guard++)
            {
                var task = lesson.Task!;
                int step = lesson.Step;
                switch (task.Kind)
                {
                    case MarketTaskKind.Plant:
                        if (step == 3)
                            Stand(MarketPlans.PartEvery);
                        else
                            Visit(step == 1 ? new MarketSpot(MarketSpotKind.Well) : new(MarketSpotKind.Bed, task.Bed));
                        break;
                    case MarketTaskKind.Flower:
                        Visit(new(MarketSpotKind.Flower, task.Flower));
                        break;
                    case MarketTaskKind.Harvest:
                        Visit(
                            step == 0
                                ? Place(MarketLesson.PlaceOf(task.Item))
                                : new(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, task.TwoCrates))
                        );
                        break;
                    case MarketTaskKind.Sort:
                        Visit(
                            step == 0
                                ? new MarketSpot(MarketSpotKind.Counter)
                                : new(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin))
                        );
                        break;
                    case MarketTaskKind.Exchange:
                        Visit(
                            step switch
                            {
                                0 => new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin)),
                                1 => new(MarketSpotKind.Counter),
                                _ => new(MarketSpotKind.Box, MarketPlans.CoinIndex(task.ToCoin)),
                            },
                            step == 0 ? MarketPlans.LoadEvery * task.Count + 1 : 1.5f
                        );
                        break;
                    case MarketTaskKind.Buy:
                    case MarketTaskKind.Fetch:
                        Visit(new(MarketSpotKind.Stall, task.Stall), MarketPlans.LoadEvery * task.Count + 1);
                        PayExactly();
                        break;
                    case MarketTaskKind.Deliver:
                        Visit(new MarketSpot(MarketSpotKind.Counter));
                        break;
                    case MarketTaskKind.Sell:
                        Visit(
                            step == 0 ? new MarketSpot(MarketSpotKind.Stall, task.Stall) : new(MarketSpotKind.Counter)
                        );
                        if (step == 1)
                            PayExactly();
                        break;
                    case MarketTaskKind.Customer:
                        if (step == 0)
                            Visit(
                                new(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, false)),
                                MarketPlans.LoadEvery * task.Count + 1
                            );
                        else
                        {
                            Visit(new MarketSpot(MarketSpotKind.Own));
                            if (DishOpen())
                                PayExactly();
                        }
                        break;
                }
            }
            Check(game.MarketLessonNow != lesson, $"the lesson {lesson.Kind} is driven to its end");
        }

        // ---- 1. The seed ----
        Open();
        Check(Has("MarketStart0") && !Has("MarketStart1") && !Has("MarketFree"), "only the first lesson is open");
        int coins = game.Coins;
        var lesson = Begin(0);
        Stand(.5f);
        var bed = new MarketSpot(MarketSpotKind.Bed, lesson.Task!.Bed);
        Check(yard.Glowing.Contains(bed), "the bed of the seed glows");
        Check(game.MarketHudShown && game.MarketHudWanted == Ui.MarketPictureKind.Seed, "the corner shows the seed");
        var other = new MarketSpot(MarketSpotKind.Bed, Enumerable.Range(0, 6).First(b => b != bed.Index));
        Visit(other);
        Check(lesson.Mistakes == 1 && lesson.Done == 0, "a seed in another bed is a mistake and asks again");
        Visit(bed);
        Check(lesson.Step == 1 && yard.Glowing.Contains(new MarketSpot(MarketSpotKind.Well)), "sown, the well glows");
        Visit(bed);
        Check(lesson.Step == 1 && lesson.Mistakes == 1, "the bed without water only says that it is thirsty");
        Solve(lesson);
        Stamped(0, "the seed");
        Check(game.Coins > coins, $"the seed pays its stamp and tasks ({game.Coins - coins})");

        // ---- 2. The bumblebee ----
        lesson = Begin(1);
        int wrongFlower = (lesson.Task!.Flower + 1) % MarketPlans.Flowers;
        Visit(new MarketSpot(MarketSpotKind.Flower, wrongFlower));
        Check(lesson.Mistakes == 1 && !lesson.Fruit(wrongFlower), "a wrong flower is a mistake and grows no fruit");
        int flower = lesson.Task!.Flower;
        Visit(new MarketSpot(MarketSpotKind.Flower, flower));
        Check(lesson.Fruit(flower) && lesson.Done == 1, "the flower visited grows its fruit");
        Solve(lesson);
        Stamped(1, "the bumblebee");

        // ---- 3. Under and above the ground ----
        lesson = Begin(2);
        var crop = lesson.Task!.Item;
        Visit(Place(MarketLesson.PlaceOf(crop)));
        Check(lesson.Cargo.Count == 1 && lesson.Cargo[0].Item == crop, "the harvest is on the trailer");
        int wrongCrate = (MarketPlans.CrateFor(crop, false) + 1) % MarketPlans.Crates;
        Visit(new MarketSpot(MarketSpotKind.Crate, wrongCrate));
        Check(lesson.Mistakes == 1 && lesson.Done == 0, "a wrong crate is a mistake");
        Solve(lesson);
        Stamped(2, "the harvest");

        // ---- 4. The koruny ----
        lesson = Begin(3);
        Visit(new MarketSpot(MarketSpotKind.Box, 0));
        Check(lesson.Mistakes == 0 && lesson.Done == 0, "a box with an empty trailer is no mistake");
        Visit(new MarketSpot(MarketSpotKind.Counter));
        int coin = lesson.Task!.Coin;
        Check(lesson.Cargo.Count == 1 && lesson.Cargo[0].Coin == coin, "the hamster gives a coin");
        Visit(new MarketSpot(MarketSpotKind.Box, (MarketPlans.CoinIndex(coin) + 1) % MarketPlans.Coins.Length));
        Check(lesson.Mistakes == 1, "a coin in a wrong box is a mistake");
        while (game.MarketLessonNow == lesson && lesson.Task!.Kind == MarketTaskKind.Sort)
            Solve1(lesson);
        var exchange = lesson.Task!;
        Visit(new MarketSpot(MarketSpotKind.Box, MarketPlans.CoinIndex(exchange.Coin)), .9f);
        Visit(new MarketSpot(MarketSpotKind.Counter));
        Check(lesson.Step == 0 && lesson.Cargo.Count < exchange.Count, "too few coins at the counter change nothing");
        Solve(lesson);
        Stamped(3, "the koruny");

        // ---- 5. Paying exactly ----
        lesson = Begin(4);
        var buy = lesson.Task!;
        int wrongStall = (buy.Stall + 1) % MarketPlans.Stalls;
        Visit(new MarketSpot(MarketSpotKind.Stall, wrongStall));
        Check(lesson.Mistakes == 1 && game.State == GameState.Exploring, "a wrong stall is a mistake, no dish");
        Visit(new MarketSpot(MarketSpotKind.Stall, buy.Stall));
        Check(DishOpen() && Now().Wanted == buy.Price, "the stall opens the dish with its price");
        // A coin worth more than the price, or the price and one more, is too much.
        int big = MarketPlans.Coins.FirstOrDefault(c => Now().Purse[MarketPlans.CoinIndex(c)] > 0 && c > buy.Price);
        var tooMuch = big > 0 ? new[] { big } : new[] { 1, 10 };
        foreach (int c in tooMuch)
            game.PutMarketCoin(c);
        Check(DishOpen() && Now().Dish.Count > 0 && Now().Dish.Sum() > buy.Price, "too much stays on the dish");
        foreach (int c in tooMuch.Reverse())
            game.TakeMarketCoin(c);
        Check(Now().Dish.Count == 0, "the coins tapped on the dish go back");
        game.CloseMarketPanel();
        Check(game.State == GameState.Exploring && Now().Phase == MarketPhase.Drive, "the dish put away waits");
        Visit(new MarketSpot(MarketSpotKind.Stall, buy.Stall));
        PayExactly();
        Check(lesson.Done == 1 && lesson.Cargo.Count == 1, "paid exactly, the item is on the trailer");
        Solve(lesson);
        Stamped(4, "paying exactly");

        // ---- 6. The shopping list ----
        lesson = Begin(5);
        Stand(.5f);
        Check(game.MarketHudWanted == Ui.MarketPictureKind.List, "the corner shows the shopping list");
        {
            // A dish of the list put away: the last item goes back to the stall, and the trailer shows what is left.
            var first = Now().Task!;
            Visit(new(MarketSpotKind.Stall, first.Stall), MarketPlans.LoadEvery * first.Count + 1);
            Check(DishOpen() && Now().Cargo.Count == first.Count, "the list's items are loaded, the dish waits");
            game.CloseMarketPanel();
            Stand(.2f);
            Check(Now().Cargo.Count == first.Count - 1, "a dish of the list put away takes the last item back");
            Check(
                (game.Trailer.Cargo?.GetChildCount() ?? 0) == Now().Cargo.Count,
                $"and the trailer shows the load that is left ({Now().Cargo.Count} of {first.Count})"
            );
            Go(MarketPlans.StallPad(first.Stall) + new Vector2(8, 0));
        }
        Solve(lesson);
        Stamped(5, "the shopping list");

        // ---- 7. Change ----
        lesson = Begin(6);
        Solve(lesson);
        Stamped(6, "change");

        // ---- 8. The child's own stall ----
        lesson = Begin(7);
        Stand(.5f);
        Check(yard.OwnOpen && yard.CustomerShown != null, "the child's stall is open and a customer waits");
        coins = game.Coins;
        Solve(lesson);
        Stamped(7, "the child's own stall");
        Check(pup!.IsOwned && yard.FlagShown, "the full book brings the pup and the flag");
        int wallet = Coins.Total(game.MarketWallet);
        Check(wallet > 0, $"the koruny of the stall are in the wallet ({wallet} Kč)");
        RoundTrip("a full book with a wallet");

        // ---- The free garden ----
        {
            var data = game.CaptureProgress();
            data.Market.Beds[0] = MarketPlans.BedRipe;
            game.RestoreProgress(data);
        }
        Open();
        Check(Has("MarketFree") && Has("MarketWallet") && Has("MarketDecor0"), "a full book offers the free garden");
        lesson = Begin(8);
        Visit(new MarketSpot(MarketSpotKind.Bed, 0));
        Check(
            lesson.Cargo.Count == MarketPlans.HarvestCount && game.MarketBeds[0] == MarketPlans.BedEmpty,
            "the ripe bed is harvested"
        );
        Visit(new MarketSpot(MarketSpotKind.Bed, 1));
        Check(game.MarketBeds[1] == MarketPlans.BedDry, "a bed is sown");
        Visit(new MarketSpot(MarketSpotKind.Own));
        if (DishOpen())
            PayExactly();
        Check(
            Coins.Total(game.MarketWallet) > wallet && lesson.Cargo.Count == 0,
            "the harvest sold at the own stall puts koruny into the wallet"
        );
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.MarketLessonNow == null, "driving away ends the free garden");
        wallet = Coins.Total(game.MarketWallet);
        Open();
        game.BuyMarketDecor(0);
        Check(
            game.MarketDecor[0] == wallet >= MarketPlans.DecorPrices[0],
            "the bunting is bought only with enough koruny"
        );
        Check(
            Coins.Total(game.MarketWallet) == wallet - (game.MarketDecor[0] ? MarketPlans.DecorPrices[0] : 0),
            "and it costs its price"
        );
        game.CloseMarketPanel();
        RoundTrip("a full book with beds and a decoration");
        Check(game.MarketBeds[1] == MarketPlans.BedDry, "the sown bed is saved");

        // ---- A lesson left ----
        lesson = Begin(0);
        Pose(new(0, -30), new(0, -1));
        Stand(2);
        Check(game.MarketLessonNow == null, "a car that drives away from the yard ends the lesson");
        Check(game.MarketHudNote == MarketTexts.Abandoned, "and the corner panel says so");
        Check(game.Trailer.Cargo == null, "and the trailer carries nothing of the market");

        // ---- Saves ----
        Rejected(data => data.Market = null!, "no section of the market");
        Rejected(data => data.Market.Wallet = null!, "no wallet");
        Rejected(data => data.Market.Stamps = new bool[7], "stamps of seven lessons");
        Rejected(
            data => data.Market.Stamps = new[] { true, false, true, false, false, false, false, false },
            "a stamp before the stamps of the lessons before it"
        );
        Rejected(
            data =>
            {
                data.Market.Stamps = new[] { true, true, false, false, false, false, false, false };
                data.Market.Wallet = new[] { 1, 0, 0, 0, 0 };
                data.Market.Earned = new bool[MarketPlans.Lessons];
            },
            "koruny without a full book"
        );
        Rejected(data => data.Market.Wallet = new[] { 0, 0, 0, 0, 100 }, "a hundred coins of twenty");
        Rejected(data => data.Market.Beds = new[] { 0, 0, 0, 0, 0, 5 }, "a bed of an unknown stage");
        Rejected(data => data.Market.Decor = new bool[4], "four decorations");
        Rejected(
            data =>
            {
                data.State = GameState.MarketStatus;
                data.Nearby = World.ShepherdId;
            },
            "the book at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.GrocerId;
            },
            "the captain's panel at the hamster"
        );
        // A save from before the market: the section is not in the file, and the book is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Market");
            string file = DiagnosticArtifacts.PathFor("market-checks/before-the-market.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(
                read is { Market.Stamps.Length: MarketPlans.Lessons, Market.Wallet.Length: 5 }
                    && read.Market.Stamps.All(stamp => !stamp)
                    && read.Market.Wallet.All(n => n == 0),
                "a save from before the market loads"
            );
            game.RestoreProgress(read!);
            Check(
                game.MarketStamps.All(stamp => !stamp) && !yard.FlagShown && Coins.Total(game.MarketWallet) == 0,
                "and the book is empty, with no flag and an empty wallet"
            );
        }

        // One sorting task of the koruny, driven right.
        void Solve1(MarketLesson now)
        {
            var task = now.Task!;
            Visit(
                now.Step == 0
                    ? new MarketSpot(MarketSpotKind.Counter)
                    : new(MarketSpotKind.Box, MarketPlans.CoinIndex(task.Coin))
            );
        }
    }

    /// <summary>The pad of one of the places 0–7 where the harvest grows: a bed or a tree.</summary>
    private static MarketSpot Place(int place) =>
        place >= MarketPlans.Beds
            ? new MarketSpot(MarketSpotKind.Tree, place - MarketPlans.Beds)
            : new MarketSpot(MarketSpotKind.Bed, place);

    /// <summary>
    /// Whether a tree that is built stands at a point of the yard's frame. The trees planned where the yard now stands
    /// stay in the plan (so nothing else of the valley moves) but are left out when the yard is built.
    /// </summary>
    private bool Trunk(MarketSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
