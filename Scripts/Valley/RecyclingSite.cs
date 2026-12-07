using Godot;
using MathRacer.Buildings;

namespace MathRacer.Valley;

/// <summary>
/// The collection yard of the raccoon dustman (<c>docs/RECYCLING_PLAN.md</c>) beside a road of the land beyond the old
/// valley, and the piles of waste by the roads. Its frame is the frame of <see cref="TrafficParkSite"/>: +Z
/// (<see cref="Inward"/>, "along") points from the road into the yard and +X (<see cref="Across"/>, "across") is
/// <c>Up × Inward</c>; the plan of the yard in that frame is <see cref="RecyclingPlans"/>.
/// </summary>
/// <param name="Road">The middle of the road in front of the gate.</param>
/// <param name="Inward">From the road into the yard, on the flat.</param>
/// <param name="Yaw">The rotation about Y that turns local +Z into <see cref="Inward"/>.</param>
/// <param name="Slots">The slot of each kind's container (<see cref="RecyclingPlans.SlotsOf"/>).</param>
/// <param name="Piles">Where the piles of waste lie by the roads, in the order of <see cref="RecyclingPlans.PileKind"/>.</param>
internal sealed record RecyclingSite(Vector3 Road, Vector3 Inward, float Yaw, int[] Slots, Vector3[] Piles)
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
    public Vector3 Middle => Local(0, (RecyclingPlans.FenceNear + RecyclingPlans.FenceFar) / 2);

    /// <summary>Where the raccoon stands, beside the gate between the road and the fence.</summary>
    public Vector3 Talk => Local(RecyclingPlans.RecyclerSpot);

    /// <summary>The middle of the pad in front of a kind's container.</summary>
    public Vector3 PadOf(WasteKind kind) => Local(RecyclingPlans.Pad(Slots[(int)kind]));
}
