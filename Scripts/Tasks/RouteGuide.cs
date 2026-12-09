using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Tasks;

/// <summary>
/// Road navigation toward one target: a graph of connected road samples (including the bridges) of both road networks,
/// the old valley's <see cref="World.Routes"/> and the roads beyond it (<see cref="World.OutlandRoutes"/>), which meet
/// where a join leaves an old road; arrows anchored on the road ahead of the car and a final arrow toward an off-road
/// target.
/// The arrows are added to the owner node so activities keep them with their other scenery.
/// </summary>
internal sealed class RouteGuide
{
    private readonly World world;
    private Vehicle car;
    private readonly Node3D owner;
    private readonly Func<Vector3> destination;
    private readonly List<int>[] edges;

    /// <summary>The samples of both networks: those of <see cref="World.Routes"/> first, then the outland's.</summary>
    private readonly List<Vector3> samples;

    /// <summary>The navigation anchor of each of <see cref="samples"/>, indexing <see cref="anchors"/>.</summary>
    private readonly int[] sampleAnchors;

    /// <summary>The navigation anchors of both networks, in the order of <see cref="samples"/>.</summary>
    private readonly List<(Vector3 Position, Vector3 Forward)> anchors;

    /// <summary>How many of <see cref="samples"/> belong to the old valley's roads.</summary>
    private readonly int coreSamples;
    private readonly int[] next;
    private readonly Dictionary<(int Anchor, bool Reverse), MeshInstance3D> routeArrows = new();
    private readonly List<MeshInstance3D> guidanceArrows = new();
    private Mesh arrowMesh = null!;
    private ShaderMaterial arrowMaterial = null!;
    private MeshInstance3D destinationArrow = null!;
    private float arrowPhase;
    private float refresh;
    private float destinationRoadDistance;
    private Vector3 roadExit;
    private Vector3 roadWaypoint;
    private bool offRoad;
    private bool showRoadExit;
    private bool created;

    public Vector3 Destination => destination();

    /// <summary>A point a little ahead along the road route (the target itself off the road); the HUD arrow does not use it.</summary>
    public Vector3 Waypoint => offRoad ? Destination : roadWaypoint;
    public int RouteLength { get; private set; }

    /// <summary>The road samples from the car to the end of the road route, then the target itself.</summary>
    internal IReadOnlyList<Vector3> RoutePoints { get; private set; } = Array.Empty<Vector3>();

    /// <summary>The arrows lead <paramref name="car"/> from now on (the other car of the game for two).</summary>
    internal void Follow(Vehicle car) => this.car = car;

    /// <summary>The colour of the arrows instead of the usual green, set before they are made (red for two).</summary>
    internal Color? Tint { get; init; }

    public RouteGuide(World world, Vehicle car, Node3D owner, Func<Vector3> destination)
    {
        this.world = world;
        this.car = car;
        this.owner = owner;
        this.destination = destination;
        var core = world.Routes;
        var outland = world.OutlandRoutes;
        coreSamples = core.Samples.Count;
        samples = new List<Vector3>(core.Samples.Count + outland.Samples.Count);
        samples.AddRange(core.Samples);
        samples.AddRange(outland.Samples);
        anchors = new List<(Vector3 Position, Vector3 Forward)>(core.NavigationAnchors);
        anchors.AddRange(outland.NavigationAnchors);
        sampleAnchors = new int[samples.Count];
        for (int i = 0; i < coreSamples; i++)
            sampleAnchors[i] = core.SampleAnchors[i];
        for (int i = coreSamples; i < samples.Count; i++)
            sampleAnchors[i] = core.NavigationAnchors.Count + outland.SampleAnchors[i - coreSamples];
        edges = new List<int>[samples.Count];
        for (int i = 0; i < edges.Length; i++)
            edges[i] = new List<int>();
        next = new int[samples.Count];
        Array.Fill(next, -1);
        var buckets = new Dictionary<Vector2I, List<int>>();
        for (int i = 0; i < samples.Count; i++)
        {
            var p = samples[i];
            var key = new Vector2I(Mathf.FloorToInt(p.X / 4), Mathf.FloorToInt(p.Z / 4));
            for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                if (buckets.TryGetValue(key + new Vector2I(x, z), out var neighbors))
                    foreach (int j in neighbors)
                        if (Connected(p, samples[j], (i < coreSamples) == (j < coreSamples)))
                        {
                            edges[i].Add(j);
                            edges[j].Add(i);
                        }
            if (!buckets.TryGetValue(key, out var bucket))
                buckets[key] = bucket = new();
            bucket.Add(i);
        }
    }

    /// <summary>
    /// Whether two road samples are joined: within 3.2 m of each other, measured in 3D within one network as it always
    /// was, and on the ground across the two, where a join starts on a point of an old road whatever its height.
    /// </summary>
    private static bool Connected(Vector3 a, Vector3 b, bool sameNetwork) =>
        sameNetwork ? a.DistanceSquaredTo(b) < 10.24f : (a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z) < 10.24f;

    /// <summary>The road samples of both networks that the route can follow, the old valley's first.</summary>
    internal IReadOnlyList<Vector3> Samples => samples;

    /// <summary>Whether every road sample of both networks can be reached from every other.</summary>
    internal bool IsConnected()
    {
        if (samples.Count == 0)
            return true;
        var seen = new bool[samples.Count];
        var stack = new Stack<int>();
        stack.Push(0);
        seen[0] = true;
        int count = 1;
        while (stack.TryPop(out int i))
            foreach (int j in edges[i])
                if (!seen[j])
                {
                    seen[j] = true;
                    count++;
                    stack.Push(j);
                }
        return count == samples.Count;
    }

    /// <summary>
    /// Plans the road part of the route. <paramref name="roadApproach"/> is the road end of a cleared
    /// off-road approach; without it the route ends at the road sample closest to the destination.
    /// </summary>
    public void Retarget(Vector3? roadApproach = null)
    {
        var target = Destination;
        destinationRoadDistance = Mathf.Min(world.Routes.Distance(target), world.OutlandRoutes.Distance(target));
        Array.Fill(next, -1);
        int routeTarget = Nearest(roadApproach ?? target);
        roadExit = samples[routeTarget];
        roadExit.Y = ArrowRoadHeight(roadExit);
        var costs = new float[samples.Count];
        Array.Fill(costs, float.PositiveInfinity);
        var queue = new PriorityQueue<int, float>();
        costs[routeTarget] = 0;
        queue.Enqueue(routeTarget, 0);
        while (queue.TryDequeue(out int i, out float cost))
        {
            if (cost > costs[i])
                continue;
            foreach (int j in edges[i])
            {
                float candidate = cost + samples[i].DistanceTo(samples[j]);
                if (candidate >= costs[j])
                    continue;
                costs[j] = candidate;
                next[j] = i;
                queue.Enqueue(j, candidate);
            }
        }
        foreach (float cost in costs)
            if (float.IsPositiveInfinity(cost))
                throw new InvalidOperationException("Delivery road navigation is disconnected.");
        refresh = 0;
    }

    /// <summary>Creates the arrow meshes. Call once the owner is in the scene tree.</summary>
    public void CreateArrows()
    {
        if (created)
            return;
        created = true;
        var arrowBuilder = new SurfaceTool();
        arrowBuilder.Begin(Mesh.PrimitiveType.Triangles);
        // A solid arrow points along local -Z, with lit sides that make its depth visible.
        var outline = new Vector3[]
        {
            new(0, 0, -1.2f),
            new(.72f, 0, -.35f),
            new(.28f, 0, -.35f),
            new(.28f, 0, .85f),
            new(-.28f, 0, .85f),
            new(-.28f, 0, -.35f),
            new(-.72f, 0, -.35f),
        };
        const float halfThickness = .18f;
        var cap = new[] { 0, 1, 2, 0, 2, 5, 0, 5, 6, 2, 3, 4, 2, 4, 5 };
        arrowBuilder.SetNormal(Vector3.Up);
        foreach (int vertex in cap)
            arrowBuilder.AddVertex(outline[vertex] + Vector3.Up * halfThickness);
        arrowBuilder.SetNormal(Vector3.Down);
        for (int i = cap.Length - 1; i >= 0; i--)
            arrowBuilder.AddVertex(outline[cap[i]] + Vector3.Down * halfThickness);
        for (int i = 0; i < outline.Length; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Length];
            var edge = b - a;
            arrowBuilder.SetNormal(new Vector3(edge.Z, 0, -edge.X).Normalized());
            var topA = a + Vector3.Up * halfThickness;
            var bottomA = a + Vector3.Down * halfThickness;
            var topB = b + Vector3.Up * halfThickness;
            var bottomB = b + Vector3.Down * halfThickness;
            foreach (var vertex in new[] { topA, bottomA, bottomB, topA, bottomB, topB })
                arrowBuilder.AddVertex(vertex);
        }
        arrowMesh = arrowBuilder.Commit();
        arrowMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/RouteArrow.gdshader") };
        if (Tint is { } tint)
            arrowMaterial.SetShaderParameter("arrow_color", tint);
        destinationArrow = new MeshInstance3D
        {
            Name = "DestinationArrow",
            Mesh = arrowMesh,
            MaterialOverride = arrowMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        owner.AddChild(destinationArrow);
        UpdateGuidance();
        UpdateArrowVisibility();
    }

    public void Tick(double delta)
    {
        // Move the rendered mesh while keeping the road anchors fixed; pause freezes the phase.
        arrowPhase = (arrowPhase + (float)delta * 2.1f) % Mathf.Tau;
        arrowMaterial.SetShaderParameter("bob_phase", arrowPhase);
        refresh -= (float)delta;
        if (refresh <= 0)
        {
            refresh = .25f;
            UpdateGuidance();
        }
        UpdateArrowVisibility();
    }

    public void HideAll()
    {
        foreach (var arrow in guidanceArrows)
            arrow.Hide();
        if (created)
            destinationArrow.Hide();
    }

    /// <summary>Index of the sample of either network closest to <paramref name="p"/>.</summary>
    private int Nearest(Vector3 p)
    {
        int best = 0;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < samples.Count; i++)
        {
            float d = samples[i].DistanceSquaredTo(p);
            if (d < distance)
            {
                best = i;
                distance = d;
            }
        }
        return best;
    }

    /// <summary>Index of the road sample of the old valley closest to <paramref name="p"/>.</summary>
    internal static int NearestSample(World world, Vector3 p)
    {
        int best = 0;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < world.Routes.Samples.Count; i++)
        {
            float d = world.Routes.Samples[i].DistanceSquaredTo(p);
            if (d < distance)
            {
                best = i;
                distance = d;
            }
        }
        return best;
    }

    private void UpdateArrowVisibility()
    {
        offRoad = !OnRoad(car.Position);
        var anchor = offRoad ? car.Position : roadExit;
        var direction = Destination - anchor;
        direction.Y = 0;
        destinationArrow.Visible =
            direction.LengthSquared() > .5f && (offRoad ? direction.Length() <= destinationRoadDistance : showRoadExit);
        // Off the road, road arrows keep guiding back to the route until the direct target arrow takes over.
        bool directToTarget = offRoad && destinationArrow.Visible;
        var forward = -car.Transform.Basis.Z;
        foreach (var arrow in guidanceArrows)
        {
            var offset = arrow.Position - car.Position;
            offset.Y = 0;
            arrow.Visible = !directToTarget && offset.Dot(forward) > 0 && offset.LengthSquared() >= 16f;
        }
        if (!destinationArrow.Visible)
            return;
        destinationArrow.Position = anchor + Vector3.Up * (offRoad ? 4.2f : 1.25f);
        destinationArrow.Rotation = new Vector3(0, Mathf.Atan2(-direction.X, -direction.Z), 0);
    }

    private bool OnRoad(Vector3 point) =>
        world.Routes.Contains(point)
        || River.OnBridge(point.X, point.Z)
        || world.OutlandRoutes.Contains(point)
        || WorldLayout.Plan.Outland.BridgeAt(point.X, point.Z) != null;

    private float ArrowRoadHeight(Vector3 point)
    {
        float ground = world.Ground.Height(point.X, point.Z);
        if (WorldLayout.Plan.Outland.BridgeAt(point.X, point.Z) is { } bridge)
            return Mathf.Max(world.OutlandRoutes.SurfaceHeight(point, ground), bridge.Top);
        if (!world.Routes.Contains(point) && world.OutlandRoutes.Contains(point))
            return world.OutlandRoutes.SurfaceHeight(point, ground);
        float surface = world.Routes.SurfaceHeight(point, ground);
        return River.OnBridge(point.X, point.Z) ? Mathf.Max(surface, River.BridgeSurfaceHeight(point.X)) : surface;
    }

    private void UpdateGuidance()
    {
        var points = new List<Vector3>();
        var nodes = new List<int>();
        int node = Nearest(car.Position);
        RouteLength = 0;
        while (node >= 0 && RouteLength++ < next.Length)
        {
            nodes.Add(node);
            points.Add(samples[node]);
            node = next[node];
        }
        var target = Destination;
        points.Add(target);
        RoutePoints = points;
        // Aim ahead along the road instead of across the river or through trees.
        roadWaypoint = points[Math.Min(8, points.Count - 1)];
        showRoadExit = nodes.Count <= 8 && !OnRoad(target);
        foreach (var arrow in guidanceArrows)
            arrow.Hide();
        guidanceArrows.Clear();
        var shownAnchors = new HashSet<int>();
        for (int sample = 0; sample < Math.Min(54, nodes.Count - 1); sample++)
        {
            int anchorIndex = sampleAnchors[nodes[sample]];
            if (!shownAnchors.Add(anchorIndex))
                continue;
            var anchor = anchors[anchorIndex];
            // A sample belongs to its nearest anchor, which can stand past the end of the route or past a turn,
            // and the route may step over the anchor's own sample. The anchor is shown only where the route
            // passes it and goes on, and its arrow follows the route from there.
            int passing = -1;
            float closest = 10.24f;
            for (int k = Math.Max(0, sample - 12); k < Math.Min(nodes.Count, sample + 13); k++)
            {
                float d = points[k].DistanceSquaredTo(anchor.Position);
                if (d < closest)
                {
                    closest = d;
                    passing = k;
                }
            }
            if (passing < 0 || passing == nodes.Count - 1)
                continue;
            bool reverse = anchor.Forward.Dot(points[passing + 1] - points[passing]) < 0;
            var key = (anchorIndex, reverse);
            if (!routeArrows.TryGetValue(key, out var arrow))
            {
                var p = anchor.Position;
                var forward = reverse ? -anchor.Forward : anchor.Forward;
                if (forward.LengthSquared() < .001f)
                    continue;
                arrow = new MeshInstance3D
                {
                    Name = "RouteArrow" + routeArrows.Count,
                    Mesh = arrowMesh,
                    MaterialOverride = arrowMaterial,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                    Position = new Vector3(p.X, ArrowRoadHeight(p) + 1.25f, p.Z),
                    Rotation = new Vector3(0, Mathf.Atan2(-forward.X, -forward.Z), 0),
                };
                routeArrows.Add(key, arrow);
                owner.AddChild(arrow);
            }
            guidanceArrows.Add(arrow);
        }
    }
}
