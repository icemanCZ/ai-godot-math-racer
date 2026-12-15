using System.Collections.Generic;
using Godot;
using MathRacer.Foundation;

namespace MathRacer.Valley;

/// <summary>
/// The flowers of the spring in the meadows: clumps of tulips, daffodils, crocuses, daisies and forget-me-nots
/// (<c>Shaders/SpringFlower.gdshader</c>). They are sown a block of the valley at a time round the car while it is spring,
/// one block a frame, from a random generator of each block's own (the valley's seed plus <see cref="SeedOffset"/> and
/// the block), so a block always flowers alike and nothing else in the valley moves; blocks far behind are taken down.
/// A car that drives over them lays them flat, and they stand up again a while later. Scenery with no solid parts.
/// </summary>
internal sealed partial class SpringFlowers : Node3D
{
    private const int SeedOffset = 9973;
    private const float Block = 40;
    private const int Around = 2;
    private const int Forget = 4;
    private const float DrawDistance = 85;

    /// <summary>How long a flower lies flat after a car went over it.</summary>
    internal const float StandAgain = 20;

    private sealed class Patch(MultiMeshInstance3D drawn, Transform3D[] rest, Vector3 origin)
    {
        internal readonly MultiMeshInstance3D Drawn = drawn;
        internal readonly Transform3D[] Rest = rest;
        internal readonly Vector3 Origin = origin;
        internal readonly Dictionary<int, float> Pressed = new();
    }

    /// <summary>The colours of the petals of each kind: tulips, daffodils, crocuses, daisies, forget-me-nots.</summary>
    private static readonly Color[][] Petals =
    {
        new[] { new Color("e8322e"), new Color("f7c430"), new Color("f27aa6"), new Color("f5f0f2") },
        new[] { new Color("fbd640"), new Color("fff2b0") },
        new[] { new Color("9a6ae0"), new Color("f5f1fb"), new Color("f4c94a") },
        new[] { new Color("fbfbf6") },
        new[] { new Color("6fa8f0") },
    };

    /// <summary>How tall each kind is and how big its head.</summary>
    private static readonly (float Height, float Head)[] Shapes =
    {
        (.62f, 1.9f),
        (.56f, 2f),
        (.36f, 1.6f),
        (.42f, 1.35f),
        (.4f, 1.05f),
    };

    private readonly Dictionary<Vector2I, Patch?> patches = new();
    private readonly Mesh flower = FlowerMesh();
    private readonly ShaderMaterial material = new()
    {
        Shader = GD.Load<Shader>("res://Shaders/SpringFlower.gdshader"),
    };
    private World world = null!;

    /// <summary>How many flowers are sown now, for the checks.</summary>
    internal int Count { get; private set; }

    /// <summary>How many flowers lie flat now.</summary>
    internal int Flattened
    {
        get
        {
            int flat = 0;
            foreach (var patch in patches.Values)
                flat += patch?.Pressed.Count ?? 0;
            return flat;
        }
    }

    /// <summary>Where the flowers of the sown blocks stand, for the checks.</summary>
    internal IEnumerable<Vector3> Places
    {
        get
        {
            foreach (var patch in patches.Values)
                if (patch != null)
                    foreach (var rest in patch.Rest)
                        yield return patch.Origin + rest.Origin;
        }
    }

    internal void Setup(World valley) => world = valley;

    /// <summary>How far the flowers have come up, 0 to 1, as the shader last got it.</summary>
    private float grown = -1;

    /// <summary>
    /// The flowers come up as far as <paramref name="amount"/> says, each in its own time (the shader's
    /// <c>grown</c>), and the next block round <paramref name="focus"/> is sown; the cars lay flat the flowers they go
    /// over.
    /// </summary>
    internal void Tick(float dt, float amount, Vector3 focus, IReadOnlyList<(Vector3 Position, float Speed)> cars)
    {
        Visible = amount > .01f;
        if (Mathf.Abs(amount - grown) > .002f)
            material.SetShaderParameter("grown", grown = amount);
        if (!Visible)
            return;
        var here = new Vector2I(Mathf.FloorToInt(focus.X / Block), Mathf.FloorToInt(focus.Z / Block));
        Sow(here);
        foreach (var (position, speed) in cars)
            if (Mathf.Abs(speed) > 1)
                Press(position);
        foreach (var patch in patches.Values)
            if (patch is { Pressed.Count: > 0 })
                Recover(patch, dt);
    }

    /// <summary>Sows every block round <paramref name="here"/> at once, for the checks and the screenshots.</summary>
    internal void SowAll(Vector3 focus)
    {
        var here = new Vector2I(Mathf.FloorToInt(focus.X / Block), Mathf.FloorToInt(focus.Z / Block));
        while (Sow(here)) { }
    }

    /// <summary>Sows one missing block round <paramref name="here"/>, nearest first; false when none is missing.</summary>
    private bool Sow(Vector2I here)
    {
        foreach (var key in new List<Vector2I>(patches.Keys))
            if (Mathf.Abs(key.X - here.X) > Forget || Mathf.Abs(key.Y - here.Y) > Forget)
            {
                if (patches[key] is { } patch)
                {
                    Count -= patch.Rest.Length;
                    patch.Drawn.QueueFree();
                }
                patches.Remove(key);
            }
        for (int ring = 0; ring <= Around; ring++)
        for (int x = -ring; x <= ring; x++)
        for (int z = -ring; z <= ring; z++)
        {
            if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring)
                continue;
            var key = here + new Vector2I(x, z);
            if (patches.ContainsKey(key))
                continue;
            patches[key] = Grow(key);
            return true;
        }
        return false;
    }

    private Patch? Grow(Vector2I block)
    {
        var random = new RandomNumberGenerator
        {
            Seed = (ulong)(Settings.Seed + SeedOffset) * 92821UL + (ulong)(block.X * 7919 + block.Y * 104729),
        };
        var origin = new Vector3((block.X + .5f) * Block, 0, (block.Y + .5f) * Block);
        var rest = new List<Transform3D>();
        var colors = new List<Color>();
        for (int clump = 0; clump < 9; clump++)
        {
            var center = origin + new Vector3(random.RandfRange(-.5f, .5f), 0, random.RandfRange(-.5f, .5f)) * Block;
            center = world.Ground.At(center.X, center.Z);
            if (!Fits(center, 2.5f))
                continue;
            int kind = random.RandiRange(0, Petals.Length - 1);
            var color = Petals[kind][random.RandiRange(0, Petals[kind].Length - 1)];
            int flowers = random.RandiRange(7, 16);
            for (int i = 0; i < flowers; i++)
            {
                float turn = random.RandfRange(0, Mathf.Tau),
                    away = Mathf.Sqrt(random.Randf()) * 1.6f;
                var p = world.Ground.At(center.X + Mathf.Cos(turn) * away, center.Z + Mathf.Sin(turn) * away, -.02f);
                if (!Fits(p, .6f))
                    continue;
                var (height, head) = Shapes[kind];
                float size = random.RandfRange(.8f, 1.2f);
                var basis = new Basis(Vector3.Up, random.RandfRange(0, Mathf.Tau))
                    .Rotated(Vector3.Right, random.RandfRange(-.12f, .12f))
                    .Scaled(new Vector3(head * size, height * size / .3f, head * size));
                rest.Add(new Transform3D(basis, p - origin));
                // Each flower a shade paler or not, so a clump is not of one flat colour.
                colors.Add(color.Lerp(Colors.White, random.RandfRange(0, .15f)));
            }
        }
        if (rest.Count == 0)
            return null;
        var multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = flower,
            InstanceCount = rest.Count,
        };
        for (int i = 0; i < rest.Count; i++)
        {
            multimesh.SetInstanceTransform(i, rest[i]);
            multimesh.SetInstanceCustomData(i, colors[i]);
        }
        var drawn = new MultiMeshInstance3D
        {
            Name = $"Flowers{block.X}_{block.Y}",
            Multimesh = multimesh,
            Position = origin,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityRangeEnd = DrawDistance,
            VisibilityRangeEndMargin = 10,
        };
        AddChild(drawn);
        Count += rest.Count;
        return new Patch(drawn, rest.ToArray(), origin);
    }

    /// <summary>In the grass of a meadow, clear of the roads, the trees and the yards.</summary>
    private bool Fits(Vector3 p, float clearance) =>
        world.Grass.CanGrow(p)
        && world.Routes.EdgeDistance(p) > clearance
        && world.OutlandRoutes.EdgeDistance(p) > clearance
        && !world.InPavedYard(p)
        && !world.Plants.NearTrunk(p, clearance);

    /// <summary>The flowers under a car lie flat.</summary>
    private void Press(Vector3 position)
    {
        var key = new Vector2I(Mathf.FloorToInt(position.X / Block), Mathf.FloorToInt(position.Z / Block));
        for (int x = -1; x <= 1; x++)
        for (int z = -1; z <= 1; z++)
        {
            if (!patches.TryGetValue(key + new Vector2I(x, z), out var patch) || patch == null)
                continue;
            var local = position - patch.Origin;
            for (int i = 0; i < patch.Rest.Length; i++)
            {
                var foot = patch.Rest[i].Origin;
                if (new Vector2(foot.X - local.X, foot.Z - local.Z).LengthSquared() > 1.3f * 1.3f)
                    continue;
                if (Mathf.Abs(foot.Y - local.Y) > 2)
                    continue;
                if (!patch.Pressed.ContainsKey(i))
                {
                    var flat = patch.Rest[i];
                    flat.Basis = flat.Basis.Scaled(new Vector3(1.2f, .18f, 1.2f));
                    patch.Drawn.Multimesh.SetInstanceTransform(i, flat);
                }
                patch.Pressed[i] = 0;
            }
        }
    }

    /// <summary>A flower that was laid flat stands up again after a while.</summary>
    private static void Recover(Patch patch, float dt)
    {
        foreach (int i in new List<int>(patch.Pressed.Keys))
        {
            float since = patch.Pressed[i] + dt;
            if (since < StandAgain)
            {
                patch.Pressed[i] = since;
                continue;
            }
            patch.Pressed.Remove(i);
            patch.Drawn.Multimesh.SetInstanceTransform(i, patch.Rest[i]);
        }
    }

    /// <summary>
    /// One flower, 0.3 high: a stem with two leaves and a head of six petals round a heart. UV.x says the part, 0 the
    /// stem and the leaves, 1 the petals and 2 the heart, and UV.y the height; the shader paints the petals in the colour
    /// of the instance.
    /// </summary>
    private static Mesh FlowerMesh()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float stem = 0,
            petal = 1,
            heart = 2;
        void Triangle(float part, Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = (b - a).Cross(c - a).Normalized();
            if (normal.Y < 0)
                normal = -normal;
            foreach (var v in new[] { a, b, c })
            {
                surface.SetNormal(normal);
                surface.SetUV(new Vector2(part, v.Y / .3f));
                surface.AddVertex(v);
            }
        }
        // The stem: two crossed thin blades.
        foreach (var across in new[] { new Vector3(.012f, 0, 0), new Vector3(0, 0, .012f) })
        {
            Triangle(stem, -across, across, across + Vector3.Up * .28f);
            Triangle(stem, -across, across + Vector3.Up * .28f, -across + Vector3.Up * .28f);
        }
        // Two long leaves from the foot.
        foreach (float side in new[] { -1f, 1f })
            Triangle(stem, new Vector3(0, 0, -.015f), new Vector3(0, 0, .015f), new Vector3(side * .08f, .15f, 0));
        // Six petals cupped upward round the heart.
        var top = new Vector3(0, .28f, 0);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6,
                b = a + Mathf.Tau / 12,
                c = a - Mathf.Tau / 12;
            var tip = top + new Vector3(Mathf.Cos(a) * .07f, .045f, Mathf.Sin(a) * .07f);
            var left = top + new Vector3(Mathf.Cos(b) * .035f, .01f, Mathf.Sin(b) * .035f);
            var right = top + new Vector3(Mathf.Cos(c) * .035f, .01f, Mathf.Sin(c) * .035f);
            Triangle(petal, top, left, tip);
            Triangle(petal, top, tip, right);
        }
        for (int i = 0; i < 5; i++)
        {
            float a = i * Mathf.Tau / 5,
                b = (i + 1) * Mathf.Tau / 5;
            Triangle(
                heart,
                top + new Vector3(0, .02f, 0),
                top + new Vector3(Mathf.Cos(a) * .018f, .012f, Mathf.Sin(a) * .018f),
                top + new Vector3(Mathf.Cos(b) * .018f, .012f, Mathf.Sin(b) * .018f)
            );
        }
        return surface.Commit();
    }
}
