using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The traffic park of the stork warden (<c>docs/TRAFFIC_PARK_PLAN.md</c>): a fenced little town of three streets each way
/// beside a road of the land beyond the old valley. Its frame is the frame of <see cref="BalloonSite"/>: +Z
/// (<see cref="Inward"/>, "along") points from the road into the park and +X (<see cref="Across"/>, "across") is
/// <c>Up × Inward</c>; the plan of the park in that frame is <see cref="TrafficParkPlans"/>. Every point is on the flat.
/// </summary>
/// <param name="Road">The middle of the road in front of the gate.</param>
/// <param name="Inward">From the road into the park, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
internal sealed record TrafficParkSite(Vector3 Road, Vector3 Inward, float Yaw)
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

    /// <summary>A direction of the frame turned into the world, on the flat.</summary>
    public Vector3 Direction(Vector2 d) => (Across * d.X + Inward * d.Y).Normalized();

    /// <summary>A direction of the world in the frame.</summary>
    public Vector2 ToLocalDirection(Vector3 d) => new(d.X * Across.X + d.Z * Across.Z, d.X * Inward.X + d.Z * Inward.Z);

    /// <summary>The heading of <see cref="Vehicles.Vehicle.SetPose"/> that drives along a direction of the frame.</summary>
    public float Heading(Vector2 d)
    {
        var w = Direction(d);
        return Mathf.Atan2(-w.X, -w.Z);
    }

    /// <summary>The middle of the park, for the celebrations and the views.</summary>
    public Vector3 Middle => Local(0, TrafficParkPlans.Rows[1]);

    /// <summary>Where the warden stands, beside the gate between the road and the fence.</summary>
    public Vector3 Talk => Local(TrafficParkPlans.WardenSpot);
}
