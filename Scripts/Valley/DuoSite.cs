using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>) beside a road of the land beyond the old valley, and the ants'
/// store further along the road. Its frame is the frame of <see cref="ShapeYardSite"/>: +Z (<see cref="Inward"/>) points
/// from the road into the meadow and +X (<see cref="Across"/>) is <c>Up × Inward</c>, on the left seen from the gate; the
/// plan of the meadow in that frame is <see cref="DuoPlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the gate.</param>
/// <param name="Inward">From the road into the meadow, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
/// <param name="Store">Where the ants' store stands, beside the road some way off.</param>
internal sealed record DuoSite(Vector3 Road, Vector3 Inward, float Yaw, Vector3 Store)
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
    public Vector3 Middle => Local(0, (DuoPlans.FenceNear + DuoPlans.FenceFar) / 2);

    /// <summary>Where the ants stand, before the anthill.</summary>
    public Vector3 Talk => Local(DuoPlans.AntsSpot);

    /// <summary>Where the logs lie before the anthill.</summary>
    public Vector3 Pile => Local(DuoPlans.LogPile);
}
