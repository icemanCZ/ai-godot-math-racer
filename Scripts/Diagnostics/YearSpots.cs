using System;
using Godot;
using MathRacer.Valley;

namespace MathRacer.Diagnostics;

/// <summary>
/// Places of the open ground near the road where the checks and the screenshots of the year drive the car: where a
/// field of <see cref="GroundDepth"/> is highest and lowest, the deepest drift and the thinnest snow, the deepest hole
/// of mud and the firmest ground.
/// </summary>
internal static class YearSpots
{
    /// <summary>The point of the road a third of the way along, and which way the road goes there.</summary>
    internal static (Vector3 Start, Vector3 Forward) Road(World world)
    {
        var (start, forward) = world.Routes.NavigationAnchors[world.Routes.NavigationAnchors.Count / 3];
        start.Y = world.Routes.SurfaceHeight(start, world.Ground.Height(start.X, start.Z));
        return (start, forward);
    }

    internal static (Vector3 High, Vector3 Low) Find(World world, Func<Vector3, float> field)
    {
        var (start, _) = Road(world);
        Vector3 high = start,
            low = start;
        float most = -1,
            least = 2;
        for (float x = -80; x <= 80; x += 2.5f)
        for (float z = -80; z <= 80; z += 2.5f)
        {
            var p = world.Ground.At(start.X + x, start.Z + z);
            if (
                world.Routes.EdgeDistance(p) < 3
                || world.OutlandRoutes.EdgeDistance(p) < 3
                || world.InPavedYard(p)
                || !world.Grass.CanGrow(p)
                || world.Plants.NearTrunk(p, 7)
            )
                continue;
            float value = field(p);
            if (value > most)
                (most, high) = (value, p);
            if (value < least)
                (least, low) = (value, p);
        }
        return (high, low);
    }

    /// <summary>The heading of a car at <paramref name="from"/> that looks at <paramref name="to"/>.</summary>
    internal static float Facing(Vector3 from, Vector3 to) => Mathf.Atan2(-(to.X - from.X), -(to.Z - from.Z));
}
