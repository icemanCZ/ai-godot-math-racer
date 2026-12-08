using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The rescue station of the St. Bernard rescuer (<c>docs/RESCUE_PLAN.md</c>) beside a road of the land beyond the old
/// valley, and the places by the roads where something happens in its lessons, each with a hydrant along the road. Its
/// frame is the frame of <see cref="TrafficParkSite"/>: +Z (<see cref="Inward"/>, "along") points from the road into the
/// yard and +X (<see cref="Across"/>, "across") is <c>Up × Inward</c>; the plan of the yard in that frame is
/// <see cref="RescuePlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the gate.</param>
/// <param name="Inward">From the road into the yard, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
/// <param name="Spots">Where a haystack burns, a little animal waits or a young one is lost, on a verge.</param>
/// <param name="Faces">The way each place faces, towards its road.</param>
/// <param name="Hydrants">The hydrant of each place, a little along the road.</param>
internal sealed record RescueSite(
    Vector3 Road,
    Vector3 Inward,
    float Yaw,
    Vector3[] Spots,
    Vector3[] Faces,
    Vector3[] Hydrants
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

    /// <summary>The heading of <see cref="Vehicles.Vehicle.SetPose"/> that drives along a direction of the frame.</summary>
    public float Heading(Vector2 d)
    {
        var w = (Across * d.X + Inward * d.Y).Normalized();
        return Mathf.Atan2(-w.X, -w.Z);
    }

    /// <summary>The middle of the yard, for the celebrations and the views.</summary>
    public Vector3 Middle => Local(0, (RescuePlans.FenceNear + RescuePlans.FenceFar) / 2);

    /// <summary>Where the St. Bernard stands, beside the gate.</summary>
    public Vector3 Talk => Local(RescuePlans.RescuerSpot);

    /// <summary>The pad in front of a service's garage.</summary>
    public Vector3 PadOf(RescueService service) => Local(RescuePlans.GaragePad(service));
}
