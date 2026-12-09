using Godot;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Tasks;

/// <summary>
/// The road arrows of the raccoon's run (<c>docs/RECYCLING_PLAN.md</c>): to the nearest pile by the roads while the
/// trailer is empty, to the gate of the yard while it carries waste. It is a scene node only while a run is under way;
/// its arrows are hidden while a delivery, a trailer trip or a letter shows its own.
/// </summary>
internal sealed partial class RecyclingTrip : Node3D
{
    private readonly RouteGuide guide;
    private Vector3 target;
    private bool shown = true;

    internal RecyclingTrip(World world, Vehicle car, Vector3 target, Color? tint = null)
    {
        Name = "RecyclingTrip";
        this.target = target;
        guide = new RouteGuide(world, car, this, () => this.target) { Tint = tint };
        guide.Retarget();
    }

    /// <summary>Where the arrows lead.</summary>
    internal Vector3 Target => target;

    public override void _Ready() => guide.CreateArrows();

    /// <summary>The arrows lead the other car of the game for two from now on, which took the lead.</summary>
    internal void Follow(Vehicle car) => guide.Follow(car);

    /// <summary>Leads the arrows somewhere else.</summary>
    internal void Lead(Vector3 to)
    {
        if (new Vector2(to.X - target.X, to.Z - target.Z).Length() < 1)
            return;
        target = to;
        guide.Retarget();
    }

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
