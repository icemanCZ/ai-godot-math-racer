using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the garden and market (<c>docs/MARKET_PLAN.md</c>), staged through a save like a loaded game:
/// "market" the yard from high over the road with an empty book, "market-full" the same with a full book (the flag, the
/// child's stall open and decorated, the beds of the free garden at every stage), "market-close" the hamster and her pup
/// behind her counter, "market-panel" her book with three stamps, "market-wallet" the book full with the wallet and the
/// decorations, and lessons under way: "market-seed" a seed growing in its bed, "market-bee" the flowers with a fruit,
/// "market-harvest" the crates, "market-dish" the dish of a payment, "market-change" the dish of change with its frame
/// of dots, "market-list" the shopping list in the corner and "market-stall" a customer at the child's stall.
/// </summary>
internal static class MarketCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.MarketYard is not { } yard || world.Grocer is not { } hamster)
            return;
        var site = yard.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "market" => 0,
            "market-full" or "market-close" or "market-wallet" => MarketPlans.Lessons,
            "market-panel" => 3,
            _ => MarketPlans.Lessons - 1,
        };
        data.Market.Stamps = Enumerable.Range(0, MarketPlans.Lessons).Select(i => i < stamps).ToArray();
        if (stamps == MarketPlans.Lessons)
        {
            data.Market.Wallet = new[] { 3, 2, 1, 1, 1 };
            data.Market.Beds = new[] { 4, 3, 2, 1, 0, 4 };
            data.Market.Decor = new[] { true, true, view != "market-wallet" };
        }
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        // Drives in a line to a point of the yard and stands there long enough for the hamster.
        void Go(Vector2 to, int stand = 12)
        {
            var from = site.ToLocal(car.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + .5f);
                Pose(from + direction * t, direction);
                game._Process(.1);
            }
            Frames(stand);
        }
        void Visit(MarketSpot spot, int stand = 12)
        {
            var pad = MarketPlans.PadOf(spot);
            Go(pad + new Vector2(0, pad.Y > 30 ? -7 : 7), 0);
            Go(pad, stand);
        }
        void Near()
        {
            var by = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
            Frames(1);
        }
        MarketLesson? Begin(MarketLessonKind lesson)
        {
            Near();
            game.OpenGrocer(hamster);
            game.BeginMarketLesson((int)lesson);
            Frames(2);
            return game.MarketLessonNow;
        }
        Pose(MarketPlans.Start, MarketPlans.StartDirection);
        switch (view)
        {
            case "market-panel" or "market-wallet":
                Near();
                game.OpenGrocer(hamster);
                break;
            case "market-seed" when Begin(MarketLessonKind.Seed) is { Task: { } task } lesson:
                Visit(new MarketSpot(MarketSpotKind.Bed, task.Bed));
                Visit(new MarketSpot(MarketSpotKind.Well));
                Visit(new MarketSpot(MarketSpotKind.Bed, task.Bed), 50);
                Go(MarketPlans.BedPad(task.Bed) + new Vector2(-9, -6), 0);
                break;
            case "market-bee" when Begin(MarketLessonKind.Bee) is { } lesson:
                for (int i = 0; i < 3 && lesson.Task is { } flower; i++)
                    Visit(new MarketSpot(MarketSpotKind.Flower, flower.Flower));
                Go(MarketPlans.FlowerPad(1) + new Vector2(0, -8), 0);
                break;
            case "market-harvest" when Begin(MarketLessonKind.Harvest) is { } lesson:
                for (int i = 0; i < 4 && lesson.Task is { } crop; i++)
                {
                    int place = MarketLesson.PlaceOf(crop.Item);
                    Visit(
                        place >= MarketPlans.Beds
                            ? new MarketSpot(MarketSpotKind.Tree, place - MarketPlans.Beds)
                            : new MarketSpot(MarketSpotKind.Bed, place)
                    );
                    Visit(new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(crop.Item, crop.TwoCrates)));
                }
                Go(MarketPlans.CratePad(1) + new Vector2(0, -8), 0);
                break;
            case "market-dish" when Begin(MarketLessonKind.Pay) is { Task: { } task }:
                Visit(new MarketSpot(MarketSpotKind.Stall, task.Stall));
                if (game.MarketLessonNow is { Phase: MarketPhase.Pay } paying && paying.Purse[0] > 0 && task.Price > 1)
                    game.PutMarketCoin(1);
                break;
            case "market-change" when Begin(MarketLessonKind.Change) is { Task: { } task }:
                Visit(new MarketSpot(MarketSpotKind.Stall, task.Stall));
                Visit(new MarketSpot(MarketSpotKind.Counter));
                game.PutMarketCoin(1);
                break;
            case "market-list" when Begin(MarketLessonKind.List) is { Task: { } task }:
                Visit(new MarketSpot(MarketSpotKind.Stall, task.Stall), 14);
                game.CloseMarketPanel();
                Go(MarketPlans.StallPad(task.Stall) + new Vector2(8, 0), 4);
                break;
            case "market-stall" when Begin(MarketLessonKind.Stall) is { Task: { } task }:
                Visit(new MarketSpot(MarketSpotKind.Crate, MarketPlans.CrateFor(task.Item, false)), 12 * task.Count);
                Go(MarketPlans.OwnPad + new Vector2(6, -6), 4);
                break;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the garden and market, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("market") || world.MarketYard is not { } yard)
            return false;
        switch (view)
        {
            case "market-panel" or "market-wallet" or "market-dish" or "market-change" or "market-list":
                return true;
            case "market-close" when world.Grocer is { } hamster:
                // Before the counter: the hamster with her cheeks and apron, the pup by her.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(MarketPlans.GrocerSpot + new Vector2(-4, -7), 3.2f);
                camera.LookAt(hamster.GlobalPosition + Vector3.Up * 1.4f);
                return true;
            case "market-seed" or "market-harvest":
                // Over the beds from the middle of the yard.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(4, 20), 9);
                camera.LookAt(yard.WorldAt(new Vector2(17, 38), 1));
                return true;
            case "market-bee":
                // Before the box of flowers.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(17, 33), 4);
                camera.LookAt(yard.WorldAt(MarketPlans.FlowerAt(1) + new Vector2(3, 0), 1.2f));
                return true;
            case "market-stall":
                // Before the child's stall and the customer waiting at it.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(MarketPlans.OwnPad + new Vector2(-5, -9), 5);
                camera.LookAt(yard.WorldAt(MarketPlans.OwnStall, 1.5f));
                return true;
            default:
                // From high over the road before the gate: the garden on the left, the market on the right.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(0, -22), 40);
                camera.LookAt(yard.WorldAt(new Vector2(0, 34)));
                return true;
        }
    }
}
