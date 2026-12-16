using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;
using MathRacer.Valley;

namespace MathRacer.Tasks;

/// <summary>A customer who waits for the cart on a shift of the ice-cream parlour.</summary>
internal sealed class IceCreamCustomer
{
    /// <summary>The customer's number in the shift, from 0.</summary>
    internal int Number { get; init; }

    internal CustomerKind Kind { get; init; }

    /// <summary>Which guest it is, for <see cref="CustomerKind.Guest"/>.</summary>
    internal IceCreamGuest? Guest { get; init; }

    /// <summary>The place of <c>World.IceCreamSpots</c> it waits at, or -1 for a guest or the dragon.</summary>
    internal int Spot { get; init; } = -1;

    /// <summary>Where it waits.</summary>
    internal Vector3 At { get; init; }

    /// <summary>The border it waits by.</summary>
    internal Border Side { get; init; }

    internal Flavour Flavour { get; init; }

    /// <summary>It wants hot chocolate instead of ice cream: winter or rain when it came.</summary>
    internal bool Cocoa { get; init; }

    /// <summary>How far from the parlour it waits, which pays the tip.</summary>
    internal float Distance { get; init; }

    /// <summary>The scoops it wants: one, or five for the dragon, each a question.</summary>
    internal int Scoops => Kind == CustomerKind.Dragon ? IceCreamPlans.DragonScoops : 1;

    /// <summary>The scoops it has.</summary>
    internal int Done { get; set; }

    /// <summary>The car stops this near and it is served.</summary>
    internal float Reach =>
        Kind switch
        {
            CustomerKind.Dragon => IceCreamPlans.DragonReach,
            CustomerKind.Guest => IceCreamPlans.GuestReach,
            _ => IceCreamPlans.ServeReach,
        };
}

/// <summary>
/// A shift of the ice-cream cart (<c>docs/ICECREAM_PLAN.md</c>) without a scene: the cones left in the cart, the
/// customers who wait, those served and the borders they stood by, and in a rush the time left. A shift is never saved.
/// </summary>
internal sealed class IceCreamShift
{
    private readonly List<IceCreamCustomer> waiting = new();

    internal IceCreamShift(bool fever)
    {
        Fever = fever;
        ConesLeft = fever ? int.MaxValue : IceCreamPlans.Cones;
        TimeLeft = fever ? IceCreamPlans.FeverSeconds : 0;
    }

    /// <summary>A rush of ice cream: no limit of cones, but <see cref="IceCreamPlans.FeverSeconds"/>.</summary>
    internal bool Fever { get; }

    /// <summary>The cones in the cart that no customer has had yet.</summary>
    internal int ConesLeft { get; private set; }

    /// <summary>The seconds left of a rush.</summary>
    internal float TimeLeft { get; private set; }

    /// <summary>How many customers came in this shift, which numbers the next one.</summary>
    internal int Came { get; private set; }

    /// <summary>The customers served in this shift.</summary>
    internal int Served { get; private set; }

    /// <summary>The borders the shift's customers stood by, a bit for each <see cref="Border"/>.</summary>
    internal int Sides { get; private set; }

    /// <summary>The coins the shift paid, for the end of the shift.</summary>
    internal int Coins { get; private set; }

    internal IReadOnlyList<IceCreamCustomer> Waiting => waiting;

    /// <summary>Whether one more customer may come: the cart has a cone no one waits for, or the rush goes on.</summary>
    internal bool WantsMore =>
        !Over && waiting.Count < IceCreamPlans.Waiting && (Fever || ConesLeft - waiting.Count > 0);

    /// <summary>The cart is empty, or the rush is over: back to Kornel.</summary>
    internal bool Over => Fever ? TimeLeft <= 0 : ConesLeft <= 0;

    /// <summary>The cones shown in the cart: those left, or three in a rush.</summary>
    internal int ConesShown => Fever ? 3 : ConesLeft;

    /// <summary>A customer comes and waits.</summary>
    internal void Add(IceCreamCustomer customer)
    {
        waiting.Add(customer);
        Came++;
    }

    /// <summary>
    /// A right answer at a customer: one more scoop. Returns the coins paid, which is nothing until the customer has
    /// every scoop it wants, and then it goes.
    /// </summary>
    internal int Scoop(IceCreamCustomer customer)
    {
        if (!waiting.Contains(customer))
            return 0;
        customer.Done++;
        if (customer.Done < customer.Scoops)
            return 0;
        waiting.Remove(customer);
        Served++;
        Sides |= 1 << (int)customer.Side;
        if (!Fever)
            ConesLeft--;
        int coins = IceCreamPlans.Coins(customer.Kind, customer.Distance);
        Coins += coins;
        return coins;
    }

    /// <summary>The rush's clock runs; when it is over, the customers who wait go home.</summary>
    internal void Tick(float delta)
    {
        if (!Fever || TimeLeft <= 0)
            return;
        TimeLeft = Mathf.Max(0, TimeLeft - delta);
        if (TimeLeft <= 0)
            waiting.Clear();
    }

    /// <summary>Every customer goes home: the shift ends early.</summary>
    internal void Dismiss() => waiting.Clear();
}
