using System;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// The yards lie on the ground they stand on: every corner of the paint of a yard (the traffic park, the collection
/// yard, the clock plaza, the rescue station, the shape yard and the market) is a little over the ground, never under
/// it, because the paint is cut along the triangles of the ground (<c>GroundCover</c>); and a pet stands on the deck of
/// the football pitch and the garden maze and over the paint of a yard, not in it (<c>World.StandOn</c>).
/// </summary>
internal static class YardGroundChecks
{
    /// <summary>How far over the ground the paint of a yard may lie at most (m), its highest layer included.</summary>
    private const float Highest = .45f;

    internal static void Run(World world, Action<bool, string> check)
    {
        var paints = world
            .FindChildren("Paint", nameof(MeshInstance3D), true, false)
            .OfType<MeshInstance3D>()
            .Where(paint => paint.Mesh != null)
            .ToArray();
        check(paints.Length >= 6, $"the paint of every yard is found ({paints.Length})");
        foreach (var paint in paints)
        {
            float low = float.MaxValue,
                high = float.MinValue;
            for (int s = 0; s < paint.Mesh.GetSurfaceCount(); s++)
                foreach (var local in paint.Mesh.SurfaceGetArrays(s)[(int)Mesh.ArrayType.Vertex].AsVector3Array())
                {
                    var p = paint.GlobalTransform * local;
                    float over = p.Y - world.Ground.Height(p.X, p.Z);
                    low = Mathf.Min(low, over);
                    high = Mathf.Max(high, over);
                }
            string yard = paint.GetParent().Name;
            check(
                low > .005f && high < Highest,
                $"the paint of {yard} lies on the ground ({low:F3} to {high:F3} m over it)"
            );
        }
        if (world.FootballPlace is { } pitch)
        {
            var middle = pitch.Local(FootballPlans.Centre.X, FootballPlans.Centre.Y);
            float top = world.DeckTop(middle.X, middle.Z) ?? float.NaN;
            float stand = world.StandOn(middle.X, middle.Z, world.Ground.Height(middle.X, middle.Z));
            check(stand >= top - .001f, $"a pet on the football pitch stands on its deck ({stand:F2}, {top:F2})");
        }
        if (world.RescuePlace is { } rescue)
        {
            var inside = rescue.Road + rescue.Inward * 20;
            float ground = world.Ground.Height(inside.X, inside.Z);
            check(world.StandOn(inside.X, inside.Z, ground) > ground, "a pet in a yard stands over its paint");
        }
    }
}
