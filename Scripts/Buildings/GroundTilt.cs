using System;
using Godot;

namespace MathRacer.Buildings;

/// <summary>
/// Lays something wide and flat (a pad, a disc, an arrow) on the slope of a yard's ground. Laid level at the height of
/// the ground under its middle, it sank into the ground on the uphill side and stood over it on the other.
/// </summary>
internal static class GroundTilt
{
    /// <summary>
    /// The turn that brings up to the normal of the ground round <paramref name="p"/> of a yard's frame, whose ground
    /// is <paramref name="floor"/>, measured <paramref name="reach"/> metres to each side.
    /// </summary>
    internal static Basis At(Func<float, float, float> floor, Vector2 p, float reach)
    {
        float dx = (floor(p.X + reach, p.Y) - floor(p.X - reach, p.Y)) / (2 * reach),
            dz = (floor(p.X, p.Y + reach) - floor(p.X, p.Y - reach)) / (2 * reach);
        var normal = new Vector3(-dx, 1, -dz).Normalized();
        return new Basis(new Quaternion(Vector3.Up, normal));
    }
}
