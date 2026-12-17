using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the ice-cream parlour (<c>docs/ICECREAM_PLAN.md</c>), staged through a save like a loaded game:
/// "icecream" the parlour from high over the road, "icecream-close" Kornel at his counter with the chick,
/// "icecream-night" the parlour at night with its bulbs lit, "icecream-panel" his card with three stamps and
/// "icecream-panel-full" a full one, and a shift under way: "icecream-shift" the car with the cart and the corner panel
/// of three customers, "icecream-customer" a customer by the road with its wish over its head, "icecream-question" the
/// question it asks, "icecream-dragon" the dragon who wants five scoops, and "icecream-cocoa" a winter shift of hot
/// chocolate.
/// </summary>
internal static class IceCreamCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.IceCreamParlour is not { } parlour || world.IceCreamMan is not { } kornel)
            return;
        var site = parlour.Site;
        var data = game.CaptureProgress();
        bool full = view is "icecream-panel-full" or "icecream-close" or "icecream-night";
        data.IceCream.Served =
            full ? IceCreamPlans.ManyServed
            : view == "icecream-panel" ? 9
            : 0;
        data.IceCream.Shifts = full || view is "icecream-panel" or "icecream-dragon" ? 1 : 0;
        data.IceCream.Guests =
            full ? IceCreamRules.AllGuestBits
            : view == "icecream-panel" ? 1
            : 0;
        data.IceCream.AllBorders = full;
        data.IceCream.BestFever = full ? IceCreamPlans.FeverStamp : 0;
        data.IceCream.Dragons = full ? 1 : 0;
        if (view == "icecream-dragon")
            data.IceCream.Served = IceCreamPlans.Cones;
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Home()
        {
            car.SetPose(game.IceCreamHome, site.Heading(IceCreamPlans.CartDirection));
            Frames(1);
        }
        IceCreamShift? Begin()
        {
            Home();
            game.OpenIceCreamMan(kornel);
            game.BeginIceCreamShift(false);
            Frames(2);
            return game.IceCreamShiftNow;
        }
        // The car stands a little short of a customer, so that it does not ask yet.
        void Short(IceCreamCustomer customer, float away)
        {
            var at = game.IceCreamCustomerAt(customer);
            var face = customer.Kind == CustomerKind.Animal ? world.IceCreamSpots[customer.Spot].Face : Vector3.Forward;
            var along = face.Cross(Vector3.Up).Normalized();
            var from = at + face * 5 - along * away;
            car.SetPose(world.Ground.At(from.X, from.Z, .15f), Mathf.Atan2(along.X, along.Z));
            Frames(1);
        }
        Home();
        switch (view)
        {
            case "icecream-night":
                game.Weather.SetClock(ClockPlans.ValleyClock(22), true);
                break;
            case "icecream-panel" or "icecream-panel-full":
                game.OpenIceCreamMan(kornel);
                return;
            case "icecream-cocoa":
                game.Weather.SetSeason(ValleySeason.Winter, true);
                if (Begin() is { } cold)
                    Short(cold.Waiting.First(c => c.Kind == CustomerKind.Animal), 28);
                break;
            case "icecream-shift" when Begin() is { } shift:
                // A little way along the road from the parlour, the cart full and the corner panel with three wishes.
                var road = site.Road - site.Across * 20;
                car.SetPose(world.Ground.At(road.X, road.Z, .15f), site.Heading(new Vector2(-1, 0)));
                Frames(12);
                return;
            case "icecream-customer" or "icecream-question" when Begin() is { } shift:
                var customer = shift.Waiting.First(c => c.Kind == CustomerKind.Animal);
                Short(customer, view == "icecream-question" ? 0 : 26);
                Frames(view == "icecream-question" ? 4 : 12);
                if (view == "icecream-question")
                    return;
                break;
            case "icecream-dragon" when Begin() is { } shift:
                for (int guard = 0; guard < 12 && shift.Came < 5; guard++)
                {
                    var next = shift.Waiting[0];
                    var at = game.IceCreamCustomerAt(next);
                    car.SetPose(at + new Vector3(3, 0, 3), 0);
                    Frames(1);
                    ChallengeChecks.Solve(game);
                    while (game.IceCreamAsked)
                        ChallengeChecks.Solve(game);
                }
                car.SetPose(game.IceCreamHome, site.Heading(IceCreamPlans.CartDirection));
                break;
        }
        Frames(20);
    }

    /// <summary>The customer of the road nearest to the car.</summary>
    private static Node3D? Nearest(World world, Vehicle car) =>
        world
            .GetChildren()
            .OfType<Node3D>()
            .Where(node => node.Name.ToString().StartsWith("IceCreamCustomer") && !node.IsQueuedForDeletion())
            .OrderBy(node => node.GlobalPosition.DistanceTo(car.GlobalPosition))
            .FirstOrDefault();

    /// <summary>Frames a view of the ice-cream parlour, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, Vehicle car, string view)
    {
        if (!view.StartsWith("icecream") || world.IceCreamParlour is not { } parlour)
            return false;
        switch (view)
        {
            case "icecream-panel" or "icecream-panel-full" or "icecream-shift" or "icecream-question":
                // The panels, and the cart seen from behind the car as the child sees it.
                return true;
            case "icecream-close" when world.IceCreamMan is { } kornel:
                camera.SetProcess(false);
                camera.GlobalPosition = parlour.WorldAt(IceCreamPlans.PenguinSpot + new Vector2(5, -4), 2.2f);
                camera.LookAt(kornel.GlobalPosition + Vector3.Up * 1.1f);
                return true;
            case "icecream-customer" or "icecream-cocoa" when Nearest(world, car) is { } customer:
            {
                // Beside the road, the car coming and the customer with its wish.
                var at = customer.GlobalPosition;
                var face = world.IceCreamSpots.OrderBy(spot => spot.At.DistanceTo(at)).First().Face;
                camera.SetProcess(false);
                camera.GlobalPosition = at + face * 14 + face.Cross(Vector3.Up) * 9 + Vector3.Up * 5;
                camera.LookAt(at + Vector3.Up * 2.4f - face * 1);
                return true;
            }
            case "icecream-dragon" when world.Dragon is { } dragon:
                camera.SetProcess(false);
                camera.GlobalPosition = dragon.GlobalPosition + new Vector3(22, 12, 22);
                camera.LookAt(dragon.GlobalPosition + Vector3.Up * 7);
                return true;
            default:
                // From high over the road before the apron: the kiosk, its awning and Kornel.
                camera.SetProcess(false);
                camera.GlobalPosition = parlour.WorldAt(new Vector2(-14, -14), 16);
                camera.LookAt(parlour.WorldAt(new Vector2(0, 12), 1.5f));
                return true;
        }
    }
}
