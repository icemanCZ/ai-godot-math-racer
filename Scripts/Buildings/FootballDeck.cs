using System;
using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>
/// The level deck the football pitch lies on (<c>docs/FOOTBALL_PLAN.md</c>), so that the pitch has no hills while the
/// ground under it stays as it was (the world fingerprints hash the ground of the land beyond the old valley, and a pitch
/// that dug into it would change them). The deck is as high as the highest ground under the pitch; on the road side an
/// apron slopes from it down to the ground, where the cars come in, and on the other sides a bank of earth goes down to
/// the ground. It has collision, and the cars are told its top (<c>Vehicle.Deck</c>), as they are told a bridge's.
/// Everything is in the frame of the pitch (X across, Z along), as heights above the pitch's node.
/// </summary>
internal sealed class FootballDeck
{
    /// <summary>How much higher than the highest ground under the pitch the deck lies (m), so the ground never shows.</summary>
    private const float Clearance = .2f;

    private const float Half = FootballPlans.DeckHalf,
        Near = FootballPlans.DeckNear,
        Far = FootballPlans.DeckFar,
        Apron = FootballPlans.ApronStart;

    private readonly Func<float, float, float> ground;

    /// <summary>The height of the deck above the pitch's node.</summary>
    internal float Level { get; }

    /// <param name="ground">The height of the ground at a point of the frame, above the pitch's node.</param>
    internal FootballDeck(Func<float, float, float> ground)
    {
        this.ground = ground;
        Level = LevelOver(ground);
    }

    /// <summary>
    /// How high a deck over <paramref name="ground"/> lies: a little above the highest ground under its level top, so
    /// that the ground never shows through it. The search for the pitch's place asks it too.
    /// </summary>
    internal static float LevelOver(Func<float, float, float> ground)
    {
        float high = float.MinValue;
        for (float z = Near; z <= Far + .01f; z += 1)
        for (float x = -Half; x <= Half + .01f; x += 1)
            high = Mathf.Max(high, ground(x, z));
        return high + Clearance;
    }

    /// <summary>The top of the deck at a point of the frame, or null off it.</summary>
    internal float? Top(float x, float z)
    {
        if (Mathf.Abs(x) > Half || z < Apron || z > Far)
            return null;
        if (z >= Near)
            return Level;
        float under = ground(x, z);
        // An even ramp: its steepest part is half as steep as a smooth one's.
        return Mathf.Max(under, Mathf.Lerp(under, Level, (z - Apron) / (Near - Apron)));
    }

    /// <summary>
    /// Draws the apron and the banks under <paramref name="parent"/> (the pitch draws its own grass on the level top)
    /// and gives the top, the apron and the banks their collision.
    /// </summary>
    internal void Build(Node3D parent)
    {
        var faces = new List<Vector3>();
        var apron = new SurfaceTool();
        apron.Begin(Mesh.PrimitiveType.Triangles);
        var bank = new SurfaceTool();
        bank.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 On(float x, float z, float lift = 0) => new(x, (Top(x, z) ?? ground(x, z)) + lift, z);
        // The level top, for the collision only: two triangles.
        Quad(
            null,
            faces,
            new(-Half, Level, Near),
            new(Half, Level, Near),
            new(Half, Level, Far),
            new(-Half, Level, Far)
        );
        // The apron, in steps along the road side.
        const float cell = 2,
            row = 1;
        for (float z = Apron; z < Near - .01f; z += row)
        for (float x = -Half; x < Half - .01f; x += cell)
        {
            float x1 = Mathf.Min(x + cell, Half),
                z1 = Mathf.Min(z + row, Near);
            Quad(apron, faces, On(x, z, .08f), On(x1, z, .08f), On(x1, z1, .08f), On(x, z1, .08f));
        }
        // The banks of earth on the far side and at both ends, from the edge of the top down into the ground.
        void Bank(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int steps = Mathf.CeilToInt(length / cell);
            for (int i = 0; i < steps; i++)
            {
                var a = from.Lerp(to, i / (float)steps);
                var b = from.Lerp(to, (i + 1) / (float)steps);
                Quad(
                    bank,
                    faces,
                    new(a.X, ground(a.X, a.Y) - .3f, a.Y),
                    new(b.X, ground(b.X, b.Y) - .3f, b.Y),
                    On(b.X, b.Y),
                    On(a.X, a.Y)
                );
            }
        }
        Bank(new(-Half, Far), new(Half, Far));
        Bank(new(Half, Apron), new(Half, Far));
        Bank(new(-Half, Apron), new(-Half, Far));
        parent.AddChild(Draw(apron, "DeckApron", "5fae43"));
        parent.AddChild(Draw(bank, "DeckBanks", "6f9a43"));
        var body = new StaticBody3D { Name = "Deck" };
        body.AddChild(
            new CollisionShape3D
            {
                Shape = new ConcavePolygonShape3D { Data = faces.ToArray(), BackfaceCollision = true },
            }
        );
        parent.AddChild(body);
    }

    private static MeshInstance3D Draw(SurfaceTool tool, string name, string color)
    {
        tool.GenerateNormals();
        return new MeshInstance3D
        {
            Name = name,
            Mesh = tool.Commit(),
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color(color),
                Roughness = 1,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
        };
    }

    /// <summary>A quad as two triangles, drawn with <paramref name="tool"/> (if any) and added to the collision.</summary>
    private static void Quad(SurfaceTool? tool, List<Vector3> faces, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        foreach (var p in new[] { a, c, b, a, d, c })
        {
            tool?.AddVertex(p);
            faces.Add(p);
        }
    }
}
