using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The dance meadow of the centipede dancer (<c>docs/DANCE_PLAN.md</c>) beside a road of the land beyond the old
/// valley. Its frame is the frame of <see cref="MarketSite"/>: +Z (<see cref="Inward"/>, "along") points from the road into
/// the meadow and +X (<see cref="Across"/>, "across") is <c>Up × Inward</c>, which is on the left seen from the gate; the
/// plan of the meadow in that frame is <see cref="DancePlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the gate.</param>
/// <param name="Inward">From the road into the meadow, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
internal sealed record DanceSite(Vector3 Road, Vector3 Inward, float Yaw)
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

    /// <summary>The middle of the meadow, for the celebrations and the views.</summary>
    public Vector3 Middle => Local(0, (DancePlans.FenceNear + DancePlans.FenceFar) / 2);

    /// <summary>Where the dancer stands, by the gate.</summary>
    public Vector3 Talk => Local(DancePlans.DancerSpot);
}
