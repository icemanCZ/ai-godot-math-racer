using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The clock plaza of the cat clockmaker (<c>docs/CLOCK_TOWER_PLAN.md</c>) beside a road of the land beyond the old
/// valley, and the four stopped clocks by the roads. Its frame is the frame of <see cref="TrafficParkSite"/>: +Z
/// (<see cref="Inward"/>, "along") points from the road into the plaza and +X (<see cref="Across"/>, "across") is
/// <c>Up × Inward</c>; the plan of the plaza in that frame is <see cref="ClockPlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the way in.</param>
/// <param name="Inward">From the road into the plaza, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
/// <param name="Clocks">Where the stopped clocks stand by the roads.</param>
/// <param name="Faces">The way each stopped clock faces, towards its road.</param>
/// <param name="Hours">The hour each stopped clock shows (<see cref="ClockPlans.StoppedHours"/>).</param>
internal sealed record ClockSite(
    Vector3 Road,
    Vector3 Inward,
    float Yaw,
    Vector3[] Clocks,
    Vector3[] Faces,
    int[] Hours
)
{
    /// <summary>Local +X of the frame.</summary>
    public Vector3 Across => Vector3.Up.Cross(Inward);

    /// <summary>A point of the frame on the flat.</summary>
    public Vector3 Local(float across, float along) => Road + Across * across + Inward * along;

    public Vector3 Local(Vector2 p) => Local(p.X, p.Y);

    /// <summary>Where a point lies in the frame: X across, Y along.</summary>
    public Vector2 ToLocal(Vector3 p)
    {
        var d = p - Road;
        return new Vector2(d.X * Across.X + d.Z * Across.Z, d.X * Inward.X + d.Z * Inward.Z);
    }

    /// <summary>A direction of the world in the frame.</summary>
    public Vector2 ToLocalDirection(Vector3 d) => new(d.X * Across.X + d.Z * Across.Z, d.X * Inward.X + d.Z * Inward.Z);

    /// <summary>The heading of <see cref="Vehicles.Vehicle.SetPose"/> that drives along a direction of the frame.</summary>
    public float Heading(Vector2 d)
    {
        var w = (Across * d.X + Inward * d.Y).Normalized();
        return Mathf.Atan2(-w.X, -w.Z);
    }

    /// <summary>The middle of the plaza, at the foot of the tower.</summary>
    public Vector3 Middle => Local(ClockPlans.Middle);

    /// <summary>Where the cat stands, beside the way in.</summary>
    public Vector3 Talk => Local(ClockPlans.CatSpot);

    /// <summary>The middle of the pad before an hour's stone.</summary>
    public Vector3 PadOf(int hour) => Local(ClockPlans.Pad(hour));
}
