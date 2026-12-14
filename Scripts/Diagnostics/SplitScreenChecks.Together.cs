using System.Linq;
using System.Threading.Tasks;
using Godot;
using MathRacer.Foundation;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The second car is a car as the first is: the grass bends under it, the wild animals notice it, it has headlights of
/// its own and the far eye of its half is known to what is drawn by distance; and it helps with the tasks of the first:
/// it finds a hidden friend with its own talk key without taking the lead, and a lost sheep it comes near is found and
/// waits for the leading car.
/// </summary>
public partial class SplitScreenChecks
{
    private async Task TogetherChecks()
    {
        var second = game.SecondCar!;
        Check(world.Grass.SecondCar == second, "the grass bends under the second car too");
        Check(world.Wildlife.SecondCar == second, "the wild animals notice the second car too");
        var (lit, likeFirst) = game.Weather.SecondLights;
        Check(lit == second && likeFirst, "the second car has headlights of its own, lit as the first car's");
        Check(Viewpoints.Other != null, "what is drawn by distance knows the eye of the second half");

        // A hidden friend far from the first car and from every character, found by the second car's own key.
        PlaceAlone(car);
        var actors = world.InteractionActors.Select(actor => actor.GlobalPosition).ToArray();
        var friend = world.Hidden.Friends.First(f =>
            !f.Found
            && Flat(f.GlobalPosition - car.Position) > 60
            && actors.All(actor => Flat(actor - f.GlobalPosition) > 30)
        );
        var at = friend.GlobalPosition + Vector3.Right * 1.5f;
        second.SetPose(world.Ground.At(at.X, at.Z, .15f), 0);
        await Frames(4);
        Check(
            world.Grass.SecondPressAt.DistanceTo(second.GlobalPosition) < 1,
            "the grass shader is told where the second car is"
        );
        int found = world.Hidden.FoundOf(friend.Kind);
        await Tap(Godot.Key.E);
        Check(
            friend.Found && world.Hidden.FoundOf(friend.Kind) == found + 1,
            "the second car finds the hidden friend beside it with its own key"
        );
        Check(
            !game.SecondLeads && game.State == GameState.Exploring,
            "finding a friend does not give the second car the lead"
        );

        // A sheep the helping car comes near is found and waits where it grazes until the leading car comes.
        var herd = new SheepHerd(new[] { new Vector3(0, 0, 0), new Vector3(200, 0, 0) });
        herd.Start();
        var spotted = herd.Spot(new Vector3(200, 0, 2));
        Check(
            spotted.SequenceEqual(new[] { 1 }) && herd.StatusOf(1) == SheepStatus.Waiting && herd.Found.Contains(1),
            "a lost sheep the second car comes near is found and waits"
        );
        Check(herd.StatusOf(0) == SheepStatus.Lost, "a sheep far from the second car stays lost");
        herd.Tick(new Vector3(200, 0, 1), Vector3.Back, .1f);
        Check(herd.StatusOf(1) == SheepStatus.Following, "the waiting sheep joins the leading car when it comes");
    }
}
