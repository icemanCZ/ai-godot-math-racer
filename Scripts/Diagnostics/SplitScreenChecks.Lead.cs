using System.Linq;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The leading car of the game for two: the second car takes the lead at a character while the first is at none,
/// talks with its own key and answers the panel with its own controls, which the first player's keys cannot press;
/// it starts a delivery and keeps the lead while it is under way, the first car at another character cannot take it
/// over, the save keeps the first car where it stands, and when the screen is made whole the delivery goes on with the
/// first car, which stays where it was, and its cargo moves over to it.
/// </summary>
public partial class SplitScreenChecks
{
    private async Task LeadChecks()
    {
        var second = game.SecondCar!;
        Check(!game.SecondLeads && game.LeadCar == car, "the first car leads when the screen is divided");
        Check(
            (car.Device, second.Device) == (DriveDevice.Arrows, DriveDevice.Wasd),
            "the cars of the lead checks drive with the arrows and W A S D"
        );
        PlaceAlone(car);
        var animal = world.Animals[0];
        PlaceAt(second, animal);
        await Frames(3);
        Check(
            game.SecondLeads && game.LeadCar == second && game.NearbyActor == animal,
            "the second car takes the lead at a character while the first car is at none"
        );

        await Tap(Godot.Key.E);
        Check(
            game.State == GameState.Challenge && !car.Active && !second.Active,
            $"the second car's talk key opens the character's question and both cars wait ({game.State})"
        );
        var question = game.CurrentChallenge;
        await Tap(Godot.Key.Enter);
        Check(
            game.State == GameState.Challenge && game.CurrentChallenge == question,
            "the first player's Enter does not answer the second player's question"
        );
        ChallengeChecks.Solve(game);
        Check(game.State == GameState.ExpeditionChoice, "the answer of the second player opens the choice of a task");
        game.SelectExpedition(false);
        await Frames(3);
        Check(
            game.Delivery != null && game.State == GameState.Exploring && second.Active && car.Active,
            "the second car sets out with a delivery and both cars drive again"
        );
        Check(HasCargo(second) && !HasCargo(car), "the cargo rides on the second car");
        Check(game.Delivery!.Helper == car, "the first car helps to pick up what the second car's task collects");

        PlaceAt(car, world.Animals[1]);
        await Frames(3);
        Check(game.SecondLeads, "the second car keeps the lead while its delivery is under way");
        await Tap(Godot.Key.Enter);
        Check(
            game.State == GameState.Exploring && game.SecondLeads,
            "the first car's talk key does not take the delivery over"
        );

        var saved = game.CaptureProgress();
        Check(
            new Vector3(saved.Vehicle.Position[0], saved.Vehicle.Position[1], saved.Vehicle.Position[2]).DistanceTo(
                car.Position
            ) < .01f,
            "while the second car leads, the save keeps the first car where it stands"
        );
        Check(
            new Vector3(
                saved.SecondCar.Position[0],
                saved.SecondCar.Position[1],
                saved.SecondCar.Position[2]
            ).DistanceTo(second.Position) < .01f,
            "while the second car leads, the save keeps the second car where it stands"
        );
        Check(
            saved.Vehicle.Look == car.Appearance.CurrentLookId
                && saved.SecondCar.Look == second.Appearance.CurrentLookId
                && saved.SecondCar.Model == second.Appearance.CurrentModelId
                && saved.SecondCar.Trail == second.Appearance.CurrentTrailId,
            "the save keeps the look of each car"
        );

        var firstAt = car.Position;
        await Click("SplitButton");
        Check(!game.SplitActive && !game.SecondLeads && game.LeadCar == car, "the first car leads the game for one");
        Check(game.Delivery != null, "the delivery of the second car goes on when the screen is made whole");
        Check(HasCargo(car), "the cargo moves over to the first car");
        Check(Flat(car.Position - firstAt) < .3f, "the first car stays where it was");
        Check(car.Device == DriveDevice.Any, "the first car answers every device again");
    }

    private static bool HasCargo(Vehicle target) =>
        target.GetChildren().Any(node => node.Name == "DeliveryCargo" && !node.IsQueuedForDeletion());

    /// <summary>Puts a car beside a character, within reach to talk.</summary>
    private void PlaceAt(Vehicle target, Character actor)
    {
        var at = actor.Position + Vector3.Right * 3;
        target.SetPose(world.Ground.At(at.X, at.Z, .15f), 0);
    }

    /// <summary>Puts a car on a road far from every character and from the bandits.</summary>
    private void PlaceAlone(Vehicle target)
    {
        var actors = world.InteractionActors.Select(actor => actor.Position).ToArray();
        var at = world
            .Routes.Samples.Where(sample =>
                actors.All(actor => Flat(actor - sample) > 40)
                && Enumerable
                    .Range(0, game.BanditSiteCount)
                    .All(site => Flat(game.BanditApproach(site).Road - sample) > 80)
            )
            .First();
        target.SetPose(world.Ground.At(at.X, at.Z, .15f), 0);
    }
}
