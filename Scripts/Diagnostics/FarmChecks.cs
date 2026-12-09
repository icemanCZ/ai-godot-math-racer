using System;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Settlement;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

public partial class FarmChecks : Node
{
    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;

    public FarmChecks(Game game, World world, Vehicle car)
    {
        this.game = game;
        this.world = world;
        this.car = car;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string path = DiagnosticArtifacts.PathFor("farm-checks/progress.json");
            void RoundTrip()
            {
                var expected = game.CaptureProgress();
                Check(SaveStore.Write(expected, path), "farm progress saved");
                var loaded = SaveStore.Read(path);
                Check(loaded != null, "farm progress passes validation");
                game.RestoreProgress(loaded!);
                Check(
                    System.Text.Json.JsonSerializer.Serialize(expected)
                        == System.Text.Json.JsonSerializer.Serialize(game.CaptureProgress()),
                    "farm quiz, cargo and enclosure restore exactly"
                );
            }
            var village = world.Village;
            Check(
                village.Houses.Count == 4 && village.Residents.Count == 4 && village.Farmer.Role is FarmerRole,
                "farm adds a dedicated resident without replacing houses"
            );
            Check(
                world.Animals.All(a => !village.IsNearVillage(a.Position)),
                "task animals leave farm and village clear"
            );
            // Accepting the farmer's task switches off an active expedition; the quiz alone does not.
            game.OpenChallenge(world.Animals[0]);
            ChallengeChecks.Solve(game);
            game.SelectExpedition(false);
            var existing = game.Delivery;
            game.OpenChallenge(village.Farmer);
            Check(
                game.State == GameState.Challenge && game.Delivery == existing,
                "the farmer's quiz keeps the active expedition until the task is accepted"
            );
            ChallengeChecks.Solve(game);
            Check(
                game.State == GameState.Exploring && game.Delivery != existing && game.Delivery?.Farm == true,
                "accepting the farmer's task replaces the active expedition"
            );
            RoundTrip();
            game.OpenChallenge(world.Animals[0]);
            game.SelectExpedition(false);
            Check(
                game.Delivery?.Sender == world.Animals[0] && game.Delivery.Farm == false,
                "a roadside order replaces the farm task"
            );
            game.FinishInteraction();
            car.SetPose(game.Delivery!.Recipient.Position + Vector3.Right * 2, 0);
            game.BeginDeliveryQuestion();
            ChallengeChecks.Solve(game);
            game.FinishInteraction();
            int visits = game.RemainingAnimals,
                deliveries = game.RemainingDeliveries;
            for (int i = 0; i < Village.FarmKinds.Length; i++)
            {
                car.SetPose(village.Farmer.Position + Vector3.Right * 2, 0);
                game.OpenChallenge(village.Farmer);
                Check(
                    game.State == GameState.Challenge && game.CurrentChallenge != null,
                    "each departure requires a quiz"
                );
                game.SubmitAnswer(
                    game.CurrentChallenge!.Choices.First(choice => !game.CurrentChallenge.Accepts(choice))
                );
                Check(
                    game.Delivery == null && village.FarmCount == i,
                    "wrong answer cannot start a trip or award an animal"
                );
                RoundTrip();
                game.FinishInteraction();
                game.OpenChallenge(village.Farmer);
                Check(
                    game.Delivery == null && game.CurrentChallenge != null,
                    "postponing the quiz does not unlock departure"
                );
                ChallengeChecks.Solve(game);
                Check(
                    game.State == GameState.Exploring && game.Delivery is { Farm: true, Collected: 0, Amount: 1 },
                    "correct answer starts one animal expedition"
                );
                RoundTrip();
                game.OpenChallenge(village.Farmer);
                Check(
                    game.State == GameState.FarmStatus && village.FarmCount == i,
                    "empty return cannot add an animal"
                );
                game.FinishInteraction();
                var destination = game.Delivery!.PickupPositions[0];
                Check(
                    !world.Routes.Contains(destination) && world.Routes.Distance(destination) >= 7.5f,
                    "catchable animal waits off the road"
                );
                car.SetPose(world.Routes.Samples.OrderBy(p => p.DistanceSquaredTo(destination)).First(), 0);
                game.Delivery.Tick(.25);
                Check(game.Delivery.Collected == 0, "passing on the road does not catch the animal");
                car.SetPose(game.Delivery!.PickupPositions[0], 0);
                game.Delivery.Tick(.25);
                game.Delivery.Tick(.25);
                Check(
                    game.Delivery.Collected == 1 && game.Delivery.CanDeliver && game.Delivery.CargoVisible,
                    "animal caught once and visible on car"
                );
                RoundTrip();
                car.Reset();
                Check(game.Delivery!.Collected == 1, "reset preserves caught animal");
                car.SetPose(village.Farmer.Position + Vector3.Right * 2, 0);
                game.BeginDeliveryQuestion();
                Check(
                    game.State == GameState.FarmStatus && village.FarmCount == i + 1 && game.Delivery == null,
                    "returning adds exactly one animal to enclosure and removes cargo"
                );
                game.BeginDeliveryQuestion();
                Check(village.FarmCount == i + 1, "handover cannot duplicate animals");
                RoundTrip();
                game.FinishInteraction();
            }
            game.OpenChallenge(village.Farmer);
            Check(
                game.State == GameState.FarmStatus && game.CurrentChallenge == null && !village.Farmer.RewardAvailable,
                "full farm thanks player without extra trips"
            );
            Check(
                game.RemainingAnimals == visits && game.RemainingDeliveries == deliveries,
                "farm preserves original quest progress"
            );
            GD.Print("FARM_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
