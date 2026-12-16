using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>) beside a road of the land beyond the old
/// valley, on the side of the sea. Its frame is the frame of <see cref="MusicSite"/>: +Z (<see cref="Inward"/>, "along")
/// points from the road into the yard and +X (<see cref="Across"/>, "across") is <c>Up × Inward</c>; the plan of the
/// parlour in that frame is <see cref="IceCreamPlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the apron.</param>
/// <param name="Inward">From the road into the yard, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
internal sealed record IceCreamSite(Vector3 Road, Vector3 Inward, float Yaw)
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

    /// <summary>The middle of the apron, for the views.</summary>
    public Vector3 Middle => Local(0, (IceCreamPlans.ApronNear + IceCreamPlans.KioskFar) / 2);

    /// <summary>Where the penguin stands.</summary>
    public Vector3 Talk => Local(IceCreamPlans.PenguinSpot);
}

/// <summary>
/// A place by a road of the land beyond the old valley where a customer of the parlour may wait: on the verge, facing the
/// road, and the border it lies towards.
/// </summary>
/// <param name="At">Where the customer stands, on the ground.</param>
/// <param name="Face">From the customer to the road, on the flat.</param>
/// <param name="Side">The border of the valley the place lies towards.</param>
internal readonly record struct IceCreamSpot(Vector3 At, Vector3 Face, Border Side);
