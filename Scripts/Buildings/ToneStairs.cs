using System;
using System.Collections.Generic;
using Godot;

namespace MathRacer.Buildings;

/// <summary>
/// The tone stairs of the music glade (<c>docs/MUSIC_PLAN.md</c>): a broad ramp of eight bars of a xylophone, the deep c
/// at its foot and the high c at its top, with a platform before and after it and banks of earth round it. The higher a
/// tone, the higher the car stands and the shorter the bar, as on a real xylophone. The stairs are a deck over the
/// ground, as the football pitch is (<see cref="LevelDeck"/>): the ground under them stays as it was, the deck has
/// collision, and the cars are told its top (<c>Vehicle.Deck</c>). The foot lies a little over the ground under the low
/// platform; where the ground is higher than the ramp would be, the deck follows the ground. Everything is in the frame
/// of the glade (X across, Z along), as heights above the glade's node.
/// </summary>
internal sealed class ToneStairs
{
    /// <summary>How far over the ground under the low platform the foot lies, and the deck over the ground at least.</summary>
    private const float Clearance = .3f;

    /// <summary>How far before the low platform a short apron rises to it from the ground.</summary>
    private const float Apron = 1.2f;

    /// <summary>The colours of the bars, from the deep c to the high one: the colours of a child's xylophone.</summary>
    internal static readonly string[] BarColors =
    {
        "e2463b",
        "f08a24",
        "f5cf2e",
        "62b545",
        "3fb6c9",
        "3c6fd1",
        "8a4fc8",
        "e65aa0",
    };

    private readonly Func<float, float, float> ground;

    /// <summary>The height of the foot of the stairs over the node.</summary>
    internal float Foot { get; }

    /// <param name="ground">The height of the ground at a point of the frame, above the glade's node.</param>
    internal ToneStairs(Func<float, float, float> ground)
    {
        this.ground = ground;
        var low = MusicPlans.LowPad;
        Foot = ground(low.X, low.Y) + Clearance;
    }

    /// <summary>The planned top of the deck over a point of its level part (not the banks), or null off it.</summary>
    private float? DeckAt(float x, float z)
    {
        if (z < MusicPlans.FootStart || z > MusicPlans.TopEnd || Mathf.Abs(x) > MusicPlans.DeckHalf(z))
            return null;
        return Mathf.Max(ground(x, z) + Clearance, Foot + MusicPlans.RampRise(z));
    }

    /// <summary>
    /// The top of the stairs at a point of the frame, the banks and the apron too, or null off them: what the car drives
    /// on.
    /// </summary>
    internal float? Top(float x, float z)
    {
        if (DeckAt(x, z) is { } deck)
            return deck;
        // The nearest point of the deck, and how far the point is from it.
        float along = Mathf.Clamp(z, MusicPlans.FootStart, MusicPlans.TopEnd);
        float half = MusicPlans.DeckHalf(along);
        float across = Mathf.Clamp(x, -half, half);
        if (DeckAt(across, along) is not { } edge)
            return null;
        float under = ground(x, z);
        float height = edge - ground(across, along);
        float distance = new Vector2(x - across, z - along).Length();
        // Before the low platform an apron rises from the ground; elsewhere a bank of earth falls.
        float run =
            z < MusicPlans.FootStart && Mathf.Abs(x) <= half ? Apron : Mathf.Max(.3f, height * MusicPlans.BankRun);
        if (distance > run)
            return null;
        float top = Mathf.Lerp(edge, under, distance / run);
        return top > under + .02f ? top : null;
    }

    /// <summary>Whether a point of the frame lies on the bar <paramref name="bar"/> itself, not on its wooden frame.</summary>
    private static bool OnBarPaint(int bar, float x, float z)
    {
        float middle = MusicPlans.BarMiddle(bar);
        return Mathf.Abs(x) <= MusicPlans.BarHalf(bar) && Mathf.Abs(z - middle) <= MusicPlans.BarLength / 2 - .25f;
    }

    /// <summary>The colour of a cell of the deck.</summary>
    private static Color ColorAt(float x, float z, bool bank)
    {
        if (bank)
            return new Color("7c9c4a");
        if (z >= MusicPlans.BarsStart && z < MusicPlans.BarsEnd && Mathf.Abs(x) <= MusicPlans.RampHalf)
        {
            int bar = Mathf.Clamp(Mathf.FloorToInt((z - MusicPlans.BarsStart) / MusicPlans.BarLength), 0, 7);
            return OnBarPaint(bar, x, z) ? new Color(BarColors[bar]) : new Color("8a5a32");
        }
        // The platforms: pale planks.
        return new Color("d9b98a");
    }

    /// <summary>
    /// Draws the stairs under <paramref name="parent"/> in cells of the frame, each coloured as its middle, and gives
    /// them their collision.
    /// </summary>
    internal void Build(Node3D parent)
    {
        const float cell = .5f;
        float reach = MusicPlans.TopHalf + MusicPlans.Rise * MusicPlans.BankRun + 2;
        float from = MusicPlans.FootStart - Apron - .5f,
            to = MusicPlans.TopEnd + MusicPlans.BackBank + 2;
        var faces = new List<Vector3>();
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (float z = from; z < to; z += cell)
        for (float x = -reach; x < reach; x += cell)
        {
            float? a = Top(x, z),
                b = Top(x + cell, z),
                c = Top(x + cell, z + cell),
                d = Top(x, z + cell);
            if (a == null || b == null || c == null || d == null)
                continue;
            float mx = x + cell / 2,
                mz = z + cell / 2;
            var color = ColorAt(mx, mz, DeckAt(mx, mz) == null).SrgbToLinear();
            surface.SetColor(color);
            var corners = new[]
            {
                new Vector3(x, a.Value, z),
                new Vector3(x + cell, b.Value, z),
                new Vector3(x + cell, c.Value, z + cell),
                new Vector3(x, d.Value, z + cell),
            };
            foreach (int i in new[] { 0, 2, 1, 0, 3, 2 })
            {
                surface.SetColor(color);
                surface.AddVertex(corners[i]);
                faces.Add(corners[i]);
            }
        }
        surface.GenerateNormals();
        parent.AddChild(
            new MeshInstance3D
            {
                Name = "ToneStairs",
                Mesh = surface.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = .8f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
            }
        );
        var body = new StaticBody3D { Name = "StairsDeck" };
        body.AddChild(
            new CollisionShape3D
            {
                Shape = new ConcavePolygonShape3D { Data = faces.ToArray(), BackfaceCollision = true },
            }
        );
        parent.AddChild(body);
    }

    /// <summary>The middle of a bar on its top, for its light and its note sign.</summary>
    internal Vector3 BarTop(int bar)
    {
        float z = MusicPlans.BarMiddle(bar);
        return new Vector3(0, Top(0, z) ?? Foot, z);
    }

    /// <summary>A flat quad over a bar, a little above it, for the light of a bar that sounds.</summary>
    internal MeshInstance3D BarLight(int bar, Material material)
    {
        float z0 = MusicPlans.BarsStart + bar * MusicPlans.BarLength + .2f,
            z1 = z0 + MusicPlans.BarLength - .4f,
            half = MusicPlans.BarHalf(bar) + .1f;
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const int steps = 4;
        for (int i = 0; i < steps; i++)
        {
            float za = Mathf.Lerp(z0, z1, i / (float)steps),
                zb = Mathf.Lerp(z0, z1, (i + 1) / (float)steps);
            var a = new Vector3(-half, (Top(-half, za) ?? Foot) + .05f, za);
            var b = new Vector3(half, (Top(half, za) ?? Foot) + .05f, za);
            var c = new Vector3(half, (Top(half, zb) ?? Foot) + .05f, zb);
            var d = new Vector3(-half, (Top(-half, zb) ?? Foot) + .05f, zb);
            foreach (var p in new[] { a, c, b, a, d, c })
                surface.AddVertex(p);
        }
        return new MeshInstance3D
        {
            Name = $"BarLight{bar}",
            Mesh = surface.Commit(),
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
    }
}
