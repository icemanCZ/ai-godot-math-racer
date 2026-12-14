using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Foundation;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// Paint laid on the ground of a yard (a floor, a road, a pad, a ring) so that it lies exactly on the terrain. The
/// ground is drawn as triangles on a grid of <see cref="Settings.TerrainStep"/> metres. Paint cut into pieces of its
/// own and lifted at their corners left the corners of the ground's triangles sticking up through it where the ground
/// bulges (green patches through the floors of the rescue station, the collection yard, the traffic park and the clock
/// plaza). Each piece is cut here along the ground's own triangles, so that every part of it is flat on the one flat
/// triangle under it and the same height above it everywhere.
/// </summary>
internal static class GroundCover
{
    /// <summary>
    /// Adds the convex polygon <paramref name="corners"/> of a yard's frame (X across, Y along) to
    /// <paramref name="surface"/>, <paramref name="lift"/> metres above the ground, in the coordinates of the yard's
    /// node, whose place and turn in the world are <paramref name="frame"/>.
    /// </summary>
    internal static void Polygon(
        SurfaceTool surface,
        Terrain ground,
        Transform3D frame,
        IReadOnlyList<Vector2> corners,
        Color color,
        float lift
    )
    {
        var outline = new List<Vector2>(corners.Count);
        float minX = float.MaxValue,
            minZ = float.MaxValue,
            maxX = float.MinValue,
            maxZ = float.MinValue;
        foreach (var corner in corners)
        {
            var world = frame * new Vector3(corner.X, 0, corner.Y);
            outline.Add(new Vector2(world.X, world.Z));
            minX = Mathf.Min(minX, world.X);
            minZ = Mathf.Min(minZ, world.Z);
            maxX = Mathf.Max(maxX, world.X);
            maxZ = Mathf.Max(maxZ, world.Z);
        }
        var toLocal = frame.AffineInverse();
        const float step = Settings.TerrainStep;
        int x0 = Mathf.FloorToInt((minX + WorldTuning.CoreRadius) / step),
            x1 = Mathf.FloorToInt((maxX + WorldTuning.CoreRadius) / step),
            z0 = Mathf.FloorToInt((minZ + WorldTuning.CoreRadius) / step),
            z1 = Mathf.FloorToInt((maxZ + WorldTuning.CoreRadius) / step);
        for (int ix = x0; ix <= x1; ix++)
        for (int iz = z0; iz <= z1; iz++)
        {
            // The two triangles of a cell, as Terrain.Height splits it: u + v <= 1 and the rest.
            var a = Corner(ix, iz);
            var b = Corner(ix + 1, iz);
            var c = Corner(ix, iz + 1);
            var d = Corner(ix + 1, iz + 1);
            Add(surface, ground, toLocal, Clip(outline, a, b, c), color, lift);
            Add(surface, ground, toLocal, Clip(outline, d, c, b), color, lift);
        }
    }

    /// <summary>The rectangle of a frame from (<paramref name="x0"/>, <paramref name="z0"/>) to (x1, z1).</summary>
    internal static void Rect(
        SurfaceTool surface,
        Terrain ground,
        Transform3D frame,
        float x0,
        float z0,
        float x1,
        float z1,
        Color color,
        float lift
    ) =>
        Polygon(
            surface,
            ground,
            frame,
            new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) },
            color,
            lift
        );

    private static Vector2 Corner(int ix, int iz) =>
        new(ix * Settings.TerrainStep - WorldTuning.CoreRadius, iz * Settings.TerrainStep - WorldTuning.CoreRadius);

    /// <summary>The part of the convex <paramref name="polygon"/> inside the triangle a, b, c.</summary>
    private static List<Vector2> Clip(List<Vector2> polygon, Vector2 a, Vector2 b, Vector2 c)
    {
        var result = polygon;
        foreach (var (from, to, other) in new[] { (a, b, c), (b, c, a), (c, a, b) })
        {
            if (result.Count < 3)
                break;
            result = ClipByEdge(result, from, to, other);
        }
        return result;
    }

    /// <summary>
    /// The part of <paramref name="polygon"/> on the side of the line through two points where
    /// <paramref name="inside"/> is (Sutherland and Hodgman).
    /// </summary>
    private static List<Vector2> ClipByEdge(List<Vector2> polygon, Vector2 from, Vector2 to, Vector2 inside)
    {
        var edge = to - from;
        float sign = Math.Sign(edge.Cross(inside - from));
        float Side(Vector2 p) => edge.Cross(p - from) * sign;
        var result = new List<Vector2>(polygon.Count + 2);
        for (int i = 0; i < polygon.Count; i++)
        {
            var p = polygon[i];
            var q = polygon[(i + 1) % polygon.Count];
            float sp = Side(p),
                sq = Side(q);
            if (sp >= 0)
                result.Add(p);
            if (sp >= 0 != sq >= 0)
                result.Add(p + (q - p) * (sp / (sp - sq)));
        }
        return result;
    }

    /// <summary>A fan of triangles over the clipped polygon, each corner on the ground and lifted.</summary>
    private static void Add(
        SurfaceTool surface,
        Terrain ground,
        Transform3D toLocal,
        List<Vector2> polygon,
        Color color,
        float lift
    )
    {
        if (polygon.Count < 3)
            return;
        Vector3 Point(Vector2 p) => toLocal * new Vector3(p.X, ground.Height(p.X, p.Y) + lift, p.Y);
        var first = Point(polygon[0]);
        for (int i = 1; i + 1 < polygon.Count; i++)
        {
            var second = Point(polygon[i]);
            var third = Point(polygon[i + 1]);
            // Too small to see: a sliver where the polygon only touches the triangle.
            if ((second - first).Cross(third - first).LengthSquared() < 1e-10f)
                continue;
            foreach (var v in new[] { first, second, third })
            {
                surface.SetColor(color);
                surface.SetNormal(Vector3.Up);
                surface.AddVertex(v);
            }
        }
    }
}
