using Godot;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Tasks;

/// <summary>
/// The way of the ice-cream cart (<c>docs/ICECREAM_PLAN.md</c>): the road arrows from the car to the customer chosen
/// now, or back to the parlour when the cart is empty. The target changes as customers are served or the talk key picks
/// another one; the route is planned again only then.
/// </summary>
internal sealed partial class IceCreamTrip : Node3D
{
    private readonly RouteGuide guide;
    private Vector3 target;
    private bool shown = true;

    internal IceCreamTrip(World world, Vehicle car, Vector3 to)
    {
        Name = "IceCreamTrip";
        target = to;
        guide = new RouteGuide(world, car, this, () => target);
        guide.Retarget();
    }

    public override void _Ready() => guide.CreateArrows();

    /// <summary>Where the arrows lead.</summary>
    internal Vector3 Target => target;

    /// <summary>The arrows lead somewhere else from now on.</summary>
    internal void Lead(Vector3 to)
    {
        if (to.IsEqualApprox(target))
            return;
        target = to;
        guide.Retarget();
    }

    /// <summary>The arrows lead the other car of the game for two from now on, which took the lead.</summary>
    internal void Follow(Vehicle car) => guide.Follow(car);

    /// <summary>Moves the arrows on; with <paramref name="visible"/> false they are hidden.</summary>
    internal void Tick(double delta, bool visible)
    {
        if (!visible)
        {
            if (shown)
                guide.HideAll();
            shown = false;
            return;
        }
        shown = true;
        guide.Tick(delta);
    }
}
