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
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): the parlour stands beside a road with
/// its apron clear of trees and characters, and the places of its customers lie on the verges of the roads beyond the old
/// valley; a shift is driven as a child would drive it, through the game's own entry points: the cart is hitched and
/// three customers wait, the talk key leads to another one, a car that stops by a customer opens its question, a wrong
/// answer brings another question and a right one a scoop and coins, a guest from the map comes, the dragon wants five
/// scoops, an empty cart goes back to Kornel; a save never holds a customer's question; a rush counts what it served;
/// a shift stopped at Kornel ends; the full card brings the chick; a save from before the parlour loads with an empty
/// card; the damaged saves are turned down.
/// </summary>
public partial class IceCreamChecks : Node
{
    /// <summary>The checks step the game this often (s).</summary>
    private const float Step = .25f;

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public IceCreamChecks(Game game, World world, Vehicle car)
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
            GD.Print("ICECREAM_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();

    private void Run()
    {
        string path = DiagnosticArtifacts.PathFor("icecream-checks/progress.json");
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
                $"the card restores: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"icecream-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The parlour, its penguin, the chick and the places of the customers ----
        var parlour = world.IceCreamParlour;
        var site = world.IceCreamPlace;
        var kornel = world.IceCreamMan;
        Check(parlour != null && site != null && kornel != null, "the valley has the ice-cream parlour");
        Check(world.ActorId(kornel!) == World.IceCreamManId, $"the penguin has the ID {World.IceCreamManId}");
        Check(kornel!.Role is IceCreamRole, "the penguin has the ice-cream man's role");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the apron of the parlour opens on a road");
        Check(
            world.InteractionActors.All(actor => actor == kornel || !world.InIceCreamZone(actor.Position)),
            "no other character stands on the apron"
        );
        int trees = 0;
        for (float x = -IceCreamPlans.ApronAcross + 1; x < IceCreamPlans.ApronAcross; x += 2)
        for (float y = IceCreamPlans.ApronNear; y < IceCreamPlans.KioskFar; y += 2)
            trees += Trunk(site.Local(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands on the apron or in the kiosk");
        var blocking = parlour!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => p.DistanceTo(IceCreamPlans.CartSpot) < 4 || p.DistanceTo(IceCreamPlans.PenguinSpot) < 1.5f)
            .ToList();
        Check(
            blocking.Count == 0,
            $"nothing solid stands where the cart starts or where Kornel waits ({blocking.Count})"
        );
        var spots = world.IceCreamSpots;
        Check(spots.Length >= IceCreamPlans.MinSpots, $"the customers have {spots.Length} places by the roads");
        Check(
            spots.All(spot => world.OutlandRoutes.Distance(spot.At) < IceCreamPlans.SpotVerge + 2),
            "every place of a customer lies by a road beyond the old valley"
        );
        Check(
            spots.All(spot => !world.InBorderfolkZone(spot.At) && !Trunk(spot.At)),
            "no place of a customer is in a yard or at a tree"
        );
        var crowded = spots
            .SelectMany(spot =>
                world
                    .InteractionActors.Where(actor => Flat(actor.Position, spot.At) <= IceCreamPlans.SpotFromCharacters)
                    .Select(actor => $"{actor.DisplayName} {Flat(actor.Position, spot.At):0.0} m")
            )
            .ToList();
        Check(
            crowded.Count == 0,
            "no place of a customer is by a character, who would be talked to instead"
                + (crowded.Count == 0 ? "" : ": " + string.Join(", ", crowded))
        );
        int sideBits = spots.Aggregate(0, (bits, spot) => bits | 1 << (int)spot.Side);
        Check(
            System.Numerics.BitOperations.PopCount((uint)sideBits) >= 2,
            $"the places lie towards more borders than one ({sideBits})"
        );
        var chick = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.PenguinChick);
        Check(chick != null && !chick.IsOwned && chick.Collector == kornel, "the chick Kopeček waits by Kornel");
        Check(game.IceCreamStamps.All(stamp => !stamp), "the card has no stamp yet");

        // ---- How the checks drive ----
        void Stand(float seconds, float step = Step)
        {
            for (float t = 0; t < seconds; t += step)
                game._Process(step);
        }
        void AtKornel()
        {
            car.SetPose(game.IceCreamHome, site.Heading(IceCreamPlans.CartDirection));
            game._Process(.1f);
        }
        void Open()
        {
            AtKornel();
            game.OpenIceCreamMan(kornel);
            Check(game.State == GameState.IceCreamStatus && Has("IceCreamCard"), "Kornel shows the card of ice cream");
        }
        IceCreamShift Begin(bool fever)
        {
            Open();
            Check(Has(fever ? "IceCreamFever" : "IceCreamStart"), fever ? "a rush can begin" : "a shift can begin");
            game.BeginIceCreamShift(fever);
            var shift = game.IceCreamShiftNow;
            Check(shift != null && shift.Fever == fever, fever ? "the rush begins" : "the shift begins");
            Check(game.State == GameState.Exploring && game.Trailer.Attached, "with the trailer hitched");
            game._Process(Step);
            Check(game.Trailer.Cargo != null, "the trailer carries the cart");
            Check(shift!.Waiting.Count == IceCreamPlans.Waiting, $"{IceCreamPlans.Waiting} customers wait");
            return shift;
        }
        // The car stops by a customer and its question opens.
        void Stop(IceCreamCustomer customer)
        {
            var at = game.IceCreamCustomerAt(customer);
            var near = customer.Kind == CustomerKind.Animal ? spots[customer.Spot].Face * 5 : new Vector3(3, 0, 3);
            car.SetPose(at + near, 0);
            game._Process(Step);
            Check(game.IceCreamAsked, $"the customer {customer.Number + 1} ({customer.Kind}) asks a question");
        }
        int Serve(IceCreamCustomer customer)
        {
            int coins = game.Coins;
            Stop(customer);
            for (int scoop = 0; scoop < customer.Scoops; scoop++)
            {
                Check(game.IceCreamAsked, $"scoop {scoop + 1} of {customer.Scoops} is asked");
                ChallengeChecks.Solve(game);
            }
            Check(!game.IceCreamAsked && game.State == GameState.Exploring, "the customer has its ice cream");
            return game.Coins - coins;
        }

        // ---- A whole shift ----
        int startCoins = game.Coins;
        var first = Begin(false);
        Check(game.IceCreamHudShown && game.IceCreamHudRows == IceCreamPlans.Waiting, "the corner panel shows three");
        Check(game.IceCreamHudCount == $"× {IceCreamPlans.Cones}", "and the cones in the cart");
        var target = game.IceCreamTarget;
        Check(
            target != null && game.IceCreamArrowsTo is { } to && Flat(to, game.IceCreamCustomerAt(target)) < 1,
            "the arrows lead to a customer"
        );
        float Away(IceCreamCustomer c) => Flat(game.IceCreamCustomerAt(c), car.Position);
        Check(first.Waiting.All(c => Away(target!) <= Away(c) + .01f), "to the nearest one");
        // A place away from every character and every customer, where the car can wait.
        Vector3 Free(IceCreamShift shift) =>
            spots
                .Select(spot => spot.At)
                .First(p =>
                    shift.Waiting.All(c => Flat(p, game.IceCreamCustomerAt(c)) > 60)
                    && world.InteractionActors.All(actor => Flat(actor.Position, p) > 30)
                );
        // The talk key away from every character leads to another customer.
        {
            car.SetPose(Free(first), 0);
            game._Process(Step);
            Check(game.NearbyActor == null, "the car stands away from every character");
            var before = game.IceCreamTarget;
            game.Interact();
            Check(
                game.IceCreamTarget != null && game.IceCreamTarget != before,
                "the talk key leads to another customer"
            );
            Check(
                game.IceCreamArrowsTo is { } next && Flat(next, game.IceCreamCustomerAt(game.IceCreamTarget!)) < 1,
                "and so do the arrows"
            );
        }
        // A wrong answer brings another question, and the customer waits for its scoop.
        {
            var customer = first.Waiting[0];
            Stop(customer);
            var saved = game.CaptureProgress();
            Check(
                saved.State == GameState.Exploring
                    && saved.Quiz.Departure == 0
                    && saved.Quiz.Challenge == null
                    && saved.Nearby == -1,
                "a save in the middle of a customer's question holds driving, not the question"
            );
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), "and is accepted");
            var question = game.CurrentChallenge!;
            game.SubmitAnswer(question.Choices.First(choice => !question.Accepts(choice)));
            Check(game.IceCreamAsked && first.Served == 0, "a wrong answer brings another question and no scoop");
            ChallengeChecks.Solve(game);
            Check(
                !game.IceCreamAsked && first.Served == 1 && first.ConesLeft == IceCreamPlans.Cones - 1,
                "a right one a scoop"
            );
            Check(
                game.IceCreamTallyNow.Served == 1 && game.IceCreamStamps[(int)IceCreamStamp.FirstCustomer],
                "the first stamp"
            );
            Check(first.Waiting.Count == IceCreamPlans.Waiting, "and another customer comes");
            Check(parlour.Stamps == 1, "the parlour shows one stamp");
        }
        // A question closed without an answer is not asked again until the car has left.
        {
            var customer = first.Waiting[0];
            Stop(customer);
            game.CloseIceCreamPanel();
            game._Process(Step);
            Check(!game.IceCreamAsked, "a customer whose question was shut does not ask again at once");
            car.SetPose(game.IceCreamCustomerAt(customer) + new Vector3(30, 0, 0), 0);
            game._Process(Step);
            Stop(customer);
            ChallengeChecks.Solve(game);
            Check(first.Served == 2, "but once the car came back");
        }
        bool guestCame = false;
        while (!first.Over)
        {
            var customer = game.IceCreamTarget ?? first.Waiting[0];
            if (customer.Kind == CustomerKind.Guest)
            {
                guestCame = true;
                Check(customer.Number % 4 == 1, "a guest comes on its turn");
            }
            int paid = Serve(customer);
            Check(
                paid >= IceCreamPlans.Coins(customer.Kind, customer.Distance),
                $"customer {customer.Number + 1} pays"
            );
        }
        Check(guestCame && game.IceCreamTallyNow.Guests != 0, "a guest from the map had an ice cream");
        Check(first.Waiting.Count == 0 && first.Served == IceCreamPlans.Cones, "the cart is empty");
        game._Process(Step);
        Check(game.IceCreamArrowsTo is { } home && Flat(home, game.IceCreamHome) < 1, "the arrows lead back to Kornel");
        AtKornel();
        Stand(.5f);
        Check(
            game.IceCreamShiftNow == null && game.IceCreamTallyNow.Shifts == 1,
            "an empty cart back home ends the shift"
        );
        Check(game.Trailer.Cargo == null && !Has("IceCreamCustomer"), "the cart and the customers are gone");
        Check(
            game.IceCreamStamps[(int)IceCreamStamp.FullShift] && game.IceCreamStamps[(int)IceCreamStamp.Guest],
            "the stamps of a shift and a guest"
        );
        Check(
            game.Coins - startCoins
                >= IceCreamPlans.Cones * IceCreamPlans.CustomerCoins
                    + IceCreamPlans.ShiftCoins
                    + 3 * IceCreamPlans.StampCoins,
            "the shift paid"
        );
        RoundTrip("after the first shift");
        Check(
            game.IceCreamTallyNow.Shifts == 1 && game.IceCreamTallyNow.Served == IceCreamPlans.Cones,
            "the tally is saved"
        );

        // ---- The second shift: the dragon wants five scoops ----
        game.Weather.SetSeason(ValleySeason.Winter, true);
        var second = Begin(false);
        Check(second.Waiting.All(c => c.Cocoa), "in the winter the customers want hot chocolate");
        while (second.Came < 5)
            Serve(game.IceCreamTarget ?? second.Waiting[0]);
        var dragon = second.Waiting.SingleOrDefault(c => c.Kind == CustomerKind.Dragon);
        Check(
            dragon != null && dragon.Number == 4 && !dragon.Cocoa,
            "the dragon is the fifth customer of the second shift"
        );
        Check(
            world.Dragon != null && Flat(game.IceCreamCustomerAt(dragon!), world.Dragon.Position) < 1,
            "he waits at his lair"
        );
        Stop(dragon!);
        int coins = game.Coins;
        for (int scoop = 1; scoop < IceCreamPlans.DragonScoops; scoop++)
        {
            ChallengeChecks.Solve(game);
            Check(
                game.IceCreamAsked && dragon.Done == scoop && game.Coins == coins,
                $"the dragon has {scoop} scoops and wants more"
            );
        }
        ChallengeChecks.Solve(game);
        Check(!game.IceCreamAsked && game.IceCreamTallyNow.Dragons == 1, "five scoops for the dragon");
        Check(game.IceCreamStamps[(int)IceCreamStamp.Dragon], "the dragon's stamp");
        game.Weather.SetSeason(ValleySeason.Summer, true);

        // ---- A shift stopped at Kornel ----
        Open();
        Check(Has("IceCreamEnd"), "while a shift is on Kornel offers to end it");
        game.StopIceCreamShift();
        Check(game.IceCreamShiftNow == null && game.Trailer.Cargo == null, "the stopped shift ends");
        Check(game.IceCreamTallyNow.Shifts == 1, "and does not count as a whole shift");
        game.CloseIceCreamPanel();

        // ---- A rush ----
        var rush = Begin(true);
        Check(game.IceCreamHudCount.Contains(':'), "the corner panel of a rush shows the time");
        for (int i = 0; i < IceCreamPlans.FeverStamp; i++)
            Serve(game.IceCreamTarget ?? rush.Waiting[0]);
        Check(rush.Served == IceCreamPlans.FeverStamp && !rush.Over, "the rush has no limit of cones");
        car.SetPose(Free(rush), 0);
        Stand(IceCreamPlans.FeverSeconds + 2, 5);
        Check(rush.Over && rush.Waiting.Count == 0, "the rush runs out and its customers go home");
        Check(game.IceCreamTallyNow.BestFever == IceCreamPlans.FeverStamp, "its count is kept");
        Check(game.IceCreamStamps[(int)IceCreamStamp.Fever], "with the stamp of the rush");
        AtKornel();
        Stand(.5f);
        Check(
            game.IceCreamShiftNow == null && game.IceCreamTallyNow.Shifts == 1,
            "the rush ends at Kornel, not as a shift"
        );
        RoundTrip("after the rush");

        // ---- The game for two: the other car finds a customer ----
        {
            game.ToggleSplitScreen();
            Check(game.SplitActive && game.SecondCar != null, "the screen is divided");
            var helper = game.SecondCar!;
            var two = Begin(false);
            Check(game.LeadCar == car, "the car that began the shift leads it");
            var other = two.Waiting.First(c => c != game.IceCreamTarget);
            var at = game.IceCreamCustomerAt(other);
            helper.SetPose(at + new Vector3(4, 0, 0), 0);
            game._Process(Step);
            Check(game.IceCreamTarget == other, "a customer the other car drives up to is where the arrows lead");
            Check(!game.IceCreamAsked && two.Served == 0, "but only the cart serves it");
            Open();
            game.StopIceCreamShift();
            game.CloseIceCreamPanel();
            game.ToggleSplitScreen();
            Check(!game.SplitActive && game.IceCreamShiftNow == null, "one screen again, with no shift");
        }

        // ---- The full card ----
        {
            var data = game.CaptureProgress();
            data.IceCream.Served = IceCreamPlans.ManyServed;
            data.IceCream.Guests = IceCreamRules.AllGuestBits;
            data.IceCream.AllBorders = true;
            game.RestoreProgress(data);
            Check(game.IceCreamStamps.All(stamp => stamp), "the full card");
            Check(parlour.Stamps == IceCreamPlans.Stamps && chick!.IsOwned, "brings the chick Kopeček");
            RoundTrip("the full card");
        }

        // ---- Saves ----
        Rejected(data => data.IceCream = null!, "no section of the ice-cream parlour");
        Rejected(data => data.IceCream.Served = -1, "a negative count of customers");
        Rejected(data => data.IceCream.Guests = 1 << 10, "a guest that does not exist");
        Rejected(data => data.IceCream.Dragons = data.IceCream.Served + 1, "more dragons than customers");
        Rejected(
            data =>
            {
                data.State = GameState.IceCreamStatus;
                data.Nearby = World.ShepherdId;
            },
            "the card of ice cream at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.ShipStatus;
                data.Nearby = World.IceCreamManId;
            },
            "the captain's panel at the penguin"
        );
        Rejected(
            data =>
            {
                data.State = GameState.Challenge;
                data.Nearby = World.ShepherdId;
                data.Quiz.Challenge = new MathChallenge(2, 3, MathOperation.Addition, new[] { 4, 5, 6 });
                data.Quiz.Departure = (int)Game.Departure.IceCream;
                data.Quiz.DepartureState = GameState.Exploring;
            },
            "a customer's question"
        );
        // A save from before the parlour: the section is not in the file, and the card is empty.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("IceCream");
            string file = DiagnosticArtifacts.PathFor("icecream-checks/before-the-ice-cream.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(read is { IceCream.Served: 0, IceCream.Shifts: 0 }, "a save from before the ice-cream parlour loads");
            game.RestoreProgress(read!);
            Check(
                game.IceCreamStamps.All(stamp => !stamp) && parlour.Stamps == 0 && !chick!.IsOwned,
                "and the card is empty, with the chick at home"
            );
        }
    }

    /// <summary>
    /// Whether a tree that is built stands at a point. The trees planned where the parlour now stands stay in the plan (so
    /// nothing else of the valley moves) but are left out when the parlour is built.
    /// </summary>
    private bool Trunk(Vector3 q) =>
        world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
}
