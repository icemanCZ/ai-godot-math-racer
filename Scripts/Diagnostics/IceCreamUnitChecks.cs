using System;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The rules of the ice-cream parlour without a valley (<c>docs/ICECREAM_PLAN.md</c>): the stamps that follow from the
/// tally, where the next customer waits, which guest comes and when the dragon does, a shift's cones, scoops and coins,
/// a rush's clock, and the rule of its save section.
/// </summary>
internal static class IceCreamUnitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Stamps(check);
        Places(check);
        Guests(check);
        Shift(check);
        Rush(check);
        Saves(check);
    }

    private static void Stamps(Action<bool, string> check)
    {
        var none = IceCreamRules.Stamps(default, IceCreamRules.AllGuestBits);
        check(
            none.Length == IceCreamPlans.Stamps && none.All(stamp => !stamp),
            "an empty tally has no ice-cream stamp"
        );
        var full = new IceCreamTally(
            IceCreamPlans.ManyServed,
            1,
            IceCreamRules.AllGuestBits,
            true,
            IceCreamPlans.FeverStamp,
            1
        );
        check(
            IceCreamRules.Count(IceCreamRules.Stamps(full, IceCreamRules.AllGuestBits)) == 8,
            "a full tally, 8 stamps"
        );
        var oneGuest = full with { Guests = 1 };
        check(
            !IceCreamRules.Stamps(oneGuest, IceCreamRules.AllGuestBits)[(int)IceCreamStamp.AllGuests]
                && IceCreamRules.Stamps(oneGuest, 1)[(int)IceCreamStamp.AllGuests],
            "the stamp of all guests wants every guest the valley has, and only those"
        );
        check(
            !IceCreamRules.Stamps(full, 0)[(int)IceCreamStamp.AllGuests],
            "a valley without guests gives no stamp of all guests"
        );
        check(
            !IceCreamRules.Stamps(full with { BestFever = IceCreamPlans.FeverStamp - 1 }, 1)[(int)IceCreamStamp.Fever],
            $"the rush's stamp wants {IceCreamPlans.FeverStamp} customers"
        );
        check(IceCreamRules.AllSides(15) && !IceCreamRules.AllSides(7), "all four borders are four bits");
    }

    private static void Places(Action<bool, string> check)
    {
        // Places on a line along x, a border each by its quarter.
        var spots = Enumerable
            .Range(0, 40)
            .Select(i => new IceCreamSpot(new Vector3(i * 50, 0, 0), Vector3.Forward, (Border)(i % 4)))
            .ToArray();
        var car = Vector3.Zero;
        for (int seed = 0; seed < 20; seed++)
        {
            int index = IceCreamRules.NextSpot(spots, car, Array.Empty<Vector3>(), 0, new Random(seed));
            float d = spots[index].At.DistanceTo(car);
            check(
                d >= IceCreamPlans.CustomerNear && d <= IceCreamPlans.CustomerFar,
                $"a customer waits between {IceCreamPlans.CustomerNear} and {IceCreamPlans.CustomerFar} m ({d})"
            );
        }
        int taken = IceCreamRules.NextSpot(spots, car, new[] { new Vector3(300, 0, 0) }, 0, new Random(1));
        check(
            spots[taken].At.DistanceTo(new Vector3(300, 0, 0)) >= IceCreamPlans.CustomerNear,
            "a customer waits far from the others"
        );
        int sides = 1 << (int)Border.Mountains | 1 << (int)Border.Sea | 1 << (int)Border.River;
        for (int seed = 0; seed < 10; seed++)
        {
            int index = IceCreamRules.NextSpot(spots, car, Array.Empty<Vector3>(), sides, new Random(seed));
            check(spots[index].Side == Border.Forest, "a customer waits by a border the shift has not been to");
        }
        var near = new[] { new IceCreamSpot(new Vector3(10, 0, 0), Vector3.Forward, Border.Sea) };
        check(
            IceCreamRules.NextSpot(near, car, Array.Empty<Vector3>(), 0, new Random(3)) == 0,
            "where no place fits the rules, the customer waits at one anyway"
        );
        check(
            IceCreamRules.NextSpot(Array.Empty<IceCreamSpot>(), car, Array.Empty<Vector3>(), 0, new Random(3)) == -1,
            "without places no customer comes"
        );
        var a = IceCreamRules.Draw(7421, 2, 3);
        var b = IceCreamRules.Draw(7421, 2, 3);
        check(a.Next() == b.Next() && a.Next() == b.Next(), "the same customer comes on the same seed");
    }

    private static void Guests(Action<bool, string> check)
    {
        for (int seed = 0; seed < 10; seed++)
            check(
                IceCreamRules.NextGuest(IceCreamRules.AllGuestBits, 0b111110, new Random(seed))
                    == IceCreamGuest.Shepherd,
                "a guest never served comes first"
            );
        check(
            IceCreamRules.NextGuest(0b10, IceCreamRules.AllGuestBits, new Random(1)) == IceCreamGuest.Ferrywoman,
            "else any guest at home"
        );
        check(IceCreamRules.NextGuest(0, 0, new Random(1)) == null, "no guest comes when none is at home");
        check(
            IceCreamPlans.GuestTurn(1)
                && IceCreamPlans.GuestTurn(5)
                && !IceCreamPlans.GuestTurn(0)
                && !IceCreamPlans.GuestTurn(4),
            "a guest comes as the second customer and every fourth after"
        );
        check(
            IceCreamRules.DragonTurn(false, 1, 4)
                && IceCreamRules.DragonTurn(false, 4, 4)
                && !IceCreamRules.DragonTurn(false, 0, 4)
                && !IceCreamRules.DragonTurn(false, 2, 4)
                && !IceCreamRules.DragonTurn(false, 1, 3)
                && !IceCreamRules.DragonTurn(true, 1, 4),
            "the dragon comes fifth in the second shift and every third after, never in a rush"
        );
    }

    private static IceCreamCustomer Customer(int number, CustomerKind kind = CustomerKind.Animal) =>
        new()
        {
            Number = number,
            Kind = kind,
            Side = (Border)(number % 4),
            Distance = 400,
        };

    private static void Shift(Action<bool, string> check)
    {
        var shift = new IceCreamShift(false);
        check(
            shift.ConesLeft == IceCreamPlans.Cones && shift.WantsMore && !shift.Over,
            "a shift starts with full cones"
        );
        for (int i = 0; i < IceCreamPlans.Waiting; i++)
            shift.Add(Customer(i));
        check(!shift.WantsMore, $"at most {IceCreamPlans.Waiting} customers wait");
        var first = shift.Waiting[0];
        int coins = shift.Scoop(first);
        check(
            coins == IceCreamPlans.Coins(CustomerKind.Animal, 400) && coins >= IceCreamPlans.CustomerCoins,
            "a customer pays for its ice cream"
        );
        check(
            IceCreamPlans.Coins(CustomerKind.Animal, 900) > IceCreamPlans.Coins(CustomerKind.Animal, 100),
            "a customer far from the parlour tips more"
        );
        check(shift.Scoop(first) == 0 && shift.Served == 1, "a customer served goes and is not served again");
        check(shift.ConesLeft == IceCreamPlans.Cones - 1 && shift.WantsMore, "the cart has a cone less");
        var dragon = Customer(3, CustomerKind.Dragon);
        shift.Add(dragon);
        for (int scoop = 1; scoop < IceCreamPlans.DragonScoops; scoop++)
            check(
                shift.Scoop(dragon) == 0 && dragon.Done == scoop,
                $"the dragon has {scoop} scoops and pays nothing yet"
            );
        check(
            shift.Scoop(dragon) == IceCreamPlans.Coins(CustomerKind.Dragon, 400)
                && shift.ConesLeft == IceCreamPlans.Cones - 2,
            "the fifth scoop: the dragon pays for his giant cone, one cone of the cart"
        );
        check(
            Customer(0, CustomerKind.Guest).Reach > Customer(0).Reach
                && Customer(0, CustomerKind.Dragon).Reach > Customer(0, CustomerKind.Guest).Reach,
            "a guest is served a little farther away, the dragon farther still"
        );
        int number = 4;
        while (!shift.Over)
        {
            while (shift.WantsMore)
                shift.Add(Customer(number++));
            shift.Scoop(shift.Waiting[0]);
        }
        check(
            shift.Served == IceCreamPlans.Cones && shift.ConesLeft == 0 && shift.Waiting.Count == 0,
            "no more customers come than the cart has cones, and the cart empties"
        );
        check(IceCreamRules.AllSides(shift.Sides), "the shift's customers stood by every border");
    }

    private static void Rush(Action<bool, string> check)
    {
        var rush = new IceCreamShift(true);
        check(rush.TimeLeft == IceCreamPlans.FeverSeconds && rush.ConesShown == 3, "a rush starts with its clock");
        for (int i = 0; i < 20; i++)
        {
            rush.Add(Customer(i));
            rush.Scoop(rush.Waiting[0]);
        }
        check(rush.Served == 20 && !rush.Over && rush.WantsMore, "a rush has no limit of cones");
        rush.Add(Customer(20));
        rush.Tick(IceCreamPlans.FeverSeconds);
        check(
            rush.Over && rush.Waiting.Count == 0 && !rush.WantsMore,
            "when its clock runs out, the customers go home"
        );
        check(new IceCreamShift(false).TimeLeft == 0, "a shift has no clock");
    }

    private static void Saves(Action<bool, string> check)
    {
        check(!OutlandRules.HasInvalidIceCream(new SaveData()), "a new save has a valid ice-cream section");
        static bool Invalid(Action<IceCreamSave> damage)
        {
            var data = new SaveData();
            data.IceCream.Served = 10;
            damage(data.IceCream);
            return OutlandRules.HasInvalidIceCream(data);
        }
        check(Invalid(ice => ice.Served = -1), "a negative count of customers is turned down");
        check(Invalid(ice => ice.Dragons = 11), "more dragons than customers are turned down");
        check(Invalid(ice => ice.BestFever = 11), "a rush longer than all customers is turned down");
        check(Invalid(ice => ice.Guests = 1 << 6), "a guest that does not exist is turned down");
        check(
            Invalid(ice =>
            {
                ice.Served = 3;
                ice.AllBorders = true;
            }),
            "four borders with three customers are turned down"
        );
        check(
            !Invalid(ice =>
            {
                ice.Guests = IceCreamRules.AllGuestBits;
                ice.AllBorders = true;
                ice.BestFever = 8;
                ice.Dragons = 1;
                ice.Shifts = 2;
            }),
            "a full card is accepted"
        );
        var question = new SaveData { State = GameState.Challenge };
        question.Quiz.Departure = (int)Game.Departure.IceCream;
        check(OutlandRules.HasInvalidIceCream(question), "a save never holds a customer's question");
        var panel = new SaveData { State = GameState.IceCreamStatus, Nearby = World.ShepherdId };
        check(OutlandRules.HasInvalidIceCream(panel), "the card of ice cream is Kornel's only");
    }
}
