using System.Collections.Generic;
using Godot;
using MathRacer.Foundation;

namespace MathRacer.Valley;

/// <summary>
/// Heaps of fallen leaves under the broadleaf trees in the autumn, yellow, orange and red
/// (<c>Shaders/LeafHeap.gdshader</c>). A car that drives through a heap scatters it in a burst of leaves and leaves it
/// flat, and a while later, when no car is near, the leaves heap up again. They are made the first autumn, from a
/// random generator of their own (the valley's seed plus <see cref="SeedOffset"/>), so nothing else moves and no world
/// fingerprint changes; they are scenery with no solid parts, a <see cref="MultiMesh"/> per block of the valley drawn
/// only near the camera.
/// </summary>
internal sealed partial class LeafHeaps : Node3D
{
    private const int SeedOffset = 9907;
    private const float Block = 64;
    private const float Cell = 8;
    private const float DrawDistance = 120;

    /// <summary>At most this many heaps in the whole valley.</summary>
    private const int Most = 2400;

    /// <summary>How fast a car must go to scatter a heap.</summary>
    private const float ScatterSpeed = 2;

    /// <summary>How long a scattered heap lies flat, and how far the cars must be before it heaps up again.</summary>
    internal const float Regrow = 45;
    private const float RegrowClear = 15;

    private sealed class Heap(Vector3 foot, Vector3 local, float size, float yaw, MultiMesh batch, int index)
    {
        /// <summary>Where it lies in the valley, and in its block.</summary>
        internal readonly Vector3 Foot = foot;
        internal readonly Vector3 Local = local;
        internal readonly float Size = size;
        internal readonly float Yaw = yaw;
        internal readonly MultiMesh Batch = batch;
        internal readonly int Index = index;

        /// <summary>0 for a whole heap, 1 for one scattered flat.</summary>
        internal float Flat;

        /// <summary>Seconds since it was scattered.</summary>
        internal float Since;
    }

    private readonly List<Heap> heaps = new();
    private readonly Dictionary<Vector2I, List<Heap>> cells = new();
    private readonly List<Heap> scattered = new();
    private readonly CpuParticles3D[] bursts = new CpuParticles3D[4];
    private int nextBurst;

    internal int Count => heaps.Count;

    /// <summary>How many heaps lie scattered now.</summary>
    internal int Scattered => scattered.Count;

    /// <summary>Where every heap lies, for the checks and the screenshots.</summary>
    internal IEnumerable<Vector3> Places
    {
        get
        {
            foreach (var heap in heaps)
                yield return heap.Foot;
        }
    }

    internal void Generate(World world)
    {
        var random = new RandomNumberGenerator { Seed = (ulong)(Settings.Seed + SeedOffset) };
        var placed = new Dictionary<Vector2I, List<(Vector3 Foot, float Size, float Yaw)>>();
        int count = 0;
        // Spread over all the trees of the valley, the old and the land round it, rather than the first ones only.
        float chance = Mathf.Min(.4f, Most * 1.5f / Mathf.Max(1, world.Plants.Broadleaves.Count));
        foreach (var (tree, size) in world.Plants.Broadleaves)
        {
            if (count >= Most || random.Randf() > chance)
                continue;
            float turn = random.RandfRange(0, Mathf.Tau);
            float away = random.RandfRange(1.3f, 2.4f) * size;
            var p = world.Ground.At(tree.X + Mathf.Cos(turn) * away, tree.Z + Mathf.Sin(turn) * away, -.05f);
            // A tree that a site cleared away is no longer near its own foot.
            if (
                !world.Plants.NearTrunk(tree, .1f)
                || !world.Grass.CanGrow(p)
                || world.Routes.EdgeDistance(p) < 1.5f
                || world.OutlandRoutes.EdgeDistance(p) < 1.5f
                || world.InPavedYard(p)
                || world.Plants.NearTrunk(p, 1)
            )
                continue;
            float heapSize = random.RandfRange(.7f, 1.15f) * Mathf.Clamp(size, .8f, 1.3f);
            var key = new Vector2I(Mathf.FloorToInt(p.X / Block), Mathf.FloorToInt(p.Z / Block));
            if (!placed.TryGetValue(key, out var list))
                placed[key] = list = new();
            list.Add((p, heapSize, random.RandfRange(0, Mathf.Tau)));
            count++;
        }
        var mound = new SphereMesh
        {
            Radius = 1,
            Height = 1,
            IsHemisphere = true,
            RadialSegments = 14,
            Rings = 5,
        };
        foreach (var (block, list) in placed)
        {
            var origin = new Vector3((block.X + .5f) * Block, 0, (block.Y + .5f) * Block);
            var multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mound,
                InstanceCount = list.Count,
            };
            var instance = new MultiMeshInstance3D
            {
                Name = $"Leaves{block.X}_{block.Y}",
                Multimesh = multimesh,
                Position = origin,
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                VisibilityRangeEnd = DrawDistance,
                VisibilityRangeEndMargin = 10,
            };
            AddChild(instance);
            for (int i = 0; i < list.Count; i++)
            {
                var (foot, size, yaw) = list[i];
                var heap = new Heap(foot, foot - origin, size, yaw, multimesh, i);
                heaps.Add(heap);
                var cell = new Vector2I(Mathf.FloorToInt(foot.X / Cell), Mathf.FloorToInt(foot.Z / Cell));
                if (!cells.TryGetValue(cell, out var inCell))
                    cells[cell] = inCell = new();
                inCell.Add(heap);
                Draw(heap);
            }
        }
        for (int i = 0; i < bursts.Length; i++)
            AddChild(bursts[i] = Burst(i));
        Visible = false;
    }

    /// <summary>
    /// The heaps are as big as <paramref name="amount"/> says, each growing in its own time as the leaves fall (the
    /// shader's <c>grown</c>); the snow lies on them as on the ground, and after the thaw they sink away.
    /// </summary>
    internal void Show(float amount)
    {
        Visible = amount > .01f;
        if (Mathf.Abs(amount - grown) > .002f)
            material.SetShaderParameter("grown", grown = amount);
    }

    /// <summary>How big the heaps are, 0 to 1, as the shader last got it.</summary>
    private float grown = -1;

    private readonly ShaderMaterial material = new() { Shader = GD.Load<Shader>("res://Shaders/LeafHeap.gdshader") };

    /// <summary>
    /// A car at <paramref name="position"/> going <paramref name="speed"/> scatters the heaps it drives through; a
    /// scattered heap gathers again a while later when no car is near. Returns how many were scattered now.
    /// </summary>
    internal int Tick(float dt, IReadOnlyList<(Vector3 Position, float Speed)> cars)
    {
        if (!Visible)
            return 0;
        int now = 0;
        foreach (var (position, speed) in cars)
        {
            if (Mathf.Abs(speed) < ScatterSpeed)
                continue;
            var cell = new Vector2I(Mathf.FloorToInt(position.X / Cell), Mathf.FloorToInt(position.Z / Cell));
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                if (!cells.TryGetValue(cell + new Vector2I(x, z), out var near))
                    continue;
                foreach (var heap in near)
                {
                    var foot = heap.Foot;
                    if (
                        heap.Flat > .5f
                        || new Vector2(position.X - foot.X, position.Z - foot.Z).Length() > heap.Size + 1
                        || Mathf.Abs(position.Y - foot.Y) > 2
                    )
                        continue;
                    if (heap.Flat <= 0)
                        scattered.Add(heap);
                    heap.Flat = 1;
                    heap.Since = 0;
                    Draw(heap);
                    var burst = bursts[nextBurst++ % bursts.Length];
                    burst.Position = foot + Vector3.Up * .3f;
                    burst.Restart();
                    now++;
                }
            }
        }
        for (int i = scattered.Count - 1; i >= 0; i--)
        {
            var heap = scattered[i];
            heap.Since += dt;
            if (heap.Since < Regrow)
                continue;
            var foot = heap.Foot;
            bool clear = true;
            foreach (var (position, _) in cars)
                clear &= position.DistanceTo(foot) > RegrowClear;
            if (!clear)
                continue;
            heap.Flat = Mathf.MoveToward(heap.Flat, 0, dt / 4);
            Draw(heap);
            if (heap.Flat <= 0)
                scattered.RemoveAt(i);
        }
        return now;
    }

    /// <summary>Lets every scattered heap gather again at once, as a new autumn does.</summary>
    internal void Gather()
    {
        foreach (var heap in scattered)
        {
            heap.Flat = 0;
            Draw(heap);
        }
        scattered.Clear();
    }

    /// <summary>A heap is a low round mound; a scattered one lies wide and flat.</summary>
    private static void Draw(Heap heap)
    {
        float height = Mathf.Lerp(.7f, .08f, heap.Flat) * heap.Size,
            width = Mathf.Lerp(1.3f, 2, heap.Flat) * heap.Size;
        var basis = new Basis(Vector3.Up, heap.Yaw).Scaled(new Vector3(width, height, width * .85f));
        heap.Batch.SetInstanceTransform(heap.Index, new Transform3D(basis, heap.Local));
    }

    /// <summary>A burst of leaves that fly up out of a heap and flutter down.</summary>
    private static CpuParticles3D Burst(int index)
    {
        var colors = new Gradient();
        colors.SetColor(0, new Color("f0a024"));
        colors.SetColor(1, new Color("c8401e"));
        colors.AddPoint(.4f, new Color("f5cf3a"));
        colors.AddPoint(.7f, new Color("e56a1f"));
        return new CpuParticles3D
        {
            Name = $"Burst{index}",
            Emitting = false,
            OneShot = true,
            Amount = 36,
            Lifetime = 2.4f,
            Explosiveness = .9f,
            Mesh = new BoxMesh { Size = new Vector3(.2f, .015f, .14f) },
            MaterialOverride = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = .9f },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = .7f,
            Direction = Vector3.Up,
            Spread = 55,
            InitialVelocityMin = 2.5f,
            InitialVelocityMax = 5.5f,
            Gravity = new Vector3(.3f, -2.2f, 0),
            DampingMin = 1.2f,
            DampingMax = 2.4f,
            AngleMin = 0,
            AngleMax = 360,
            AngularVelocityMin = -260,
            AngularVelocityMax = 260,
            ParticleFlagRotateY = true,
            ColorInitialRamp = colors,
            LocalCoords = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }
}
