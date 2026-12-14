using System.Collections.Generic;
using System.Diagnostics;
using Godot;
using MathRacer.Foundation;
using MathRacer.Vehicles;

namespace MathRacer.Valley;

/// <summary>Seeded, bounded meadow tiles; all blade animation runs on the GPU.</summary>
public partial class Grass : Node3D
{
    private const int TileSize = 16,
        TrailSize = 8;

    /// <summary>How long a frame may spend building new tiles.</summary>
    private const double TileMillisecondsPerFrame = 1.5;
    private readonly Dictionary<(Vector2I Key, int Lod), MultiMeshInstance3D> tiles = new();
    private readonly Queue<(Vector2I Key, int Lod)> pending = new();
    private readonly ShaderMaterial material = new() { Shader = GD.Load<Shader>("res://Shaders/Grass.gdshader") };
    private World world = null!;
    private Vehicle car = null!;
    private readonly Mesh[] tufts = new Mesh[3];
    private Vector3 lastFocus = new(float.PositiveInfinity, 0, 0);

    /// <summary>The camera of the second car in the game for two, round which the grass grows as well, or null.</summary>
    internal Vector3? SecondFocus { get; set; }

    /// <summary>The second car of the game for two, under which the grass bends as under the first, or null.</summary>
    internal Vehicle? SecondCar { get; set; }

    /// <summary>Where the shader bends the grass under the second car, for the checks.</summary>
    internal Vector3 SecondPressAt => (Vector3)material.GetShaderParameter("car2_position");

    private readonly Wake firstWake = new(),
        secondWake = new();
    private float refreshTimer;
    private float grassTime;
    internal int TileCount =>
        System.Linq.Enumerable.Count(
            System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(tiles.Keys, key => key.Key))
        );
    internal int TuftCount { get; private set; }

    internal int LodTileCount(int lod) => System.Linq.Enumerable.Count(tiles.Keys, key => key.Lod == lod);

    internal Dictionary<(Vector2I Key, int Lod), ulong> LayerIdentities()
    {
        var result = new Dictionary<(Vector2I, int), ulong>();
        foreach (var pair in tiles)
            result[pair.Key] = pair.Value.GetInstanceId();
        return result;
    }

    public void Setup(World world, Vehicle car)
    {
        this.world = world;
        this.car = car;
        for (int lod = 0; lod < 3; lod++)
            tufts[lod] = CreateTuft(lod);
        UpdateInteraction(0);
    }

    public override void _Process(double delta)
    {
        if (world == null)
            return;
        UpdateInteraction((float)delta);
        grassTime += (float)delta;
        material.SetShaderParameter("grass_time", grassTime);
        var focus = GetViewport().GetCamera3D()?.GlobalPosition ?? car.GlobalPosition;
        refreshTimer -= (float)delta;
        if (refreshTimer <= 0 || focus.DistanceSquaredTo(lastFocus) > 16)
        {
            RefreshTiles(focus);
            lastFocus = focus;
            refreshTimer = .3f;
        }
        // Tiles are built until a slice of the frame is used, at least one a frame, so that a ring of new tiles coming
        // in as the car drives on spreads over a few frames instead of holding one up. They are queued nearest first
        // and loaded outside the shader's fade band, so a few frames of delay never show.
        long started = Stopwatch.GetTimestamp();
        while (pending.TryDequeue(out var job))
        {
            AddTile(job.Key, job.Lod);
            if (Stopwatch.GetElapsedTime(started).TotalMilliseconds > TileMillisecondsPerFrame)
                break;
        }
    }

    /// <summary>Loads every queued tile now. Checks use it so results do not depend on the frame rate.</summary>
    internal void CompletePendingTiles()
    {
        while (pending.TryDequeue(out var job))
            AddTile(job.Key, job.Lod);
    }

    private void RefreshTiles(Vector3 focus)
    {
        var second = SecondFocus;
        var cell = new Vector2I(Mathf.FloorToInt(focus.X / TileSize), Mathf.FloorToInt(focus.Z / TileSize));
        var wanted = new List<Vector2I>();
        var wantedSet = new HashSet<Vector2I>();
        Want(cell);
        if (second is { } other)
            Want(new Vector2I(Mathf.FloorToInt(other.X / TileSize), Mathf.FloorToInt(other.Z / TileSize)));
        foreach (var job in new List<(Vector2I Key, int Lod)>(tiles.Keys))
            if (!wantedSet.Contains(job.Key) || Distance(job.Key) > LayerRadius(job.Lod) + 16)
            {
                TuftCount -= tiles[job].Multimesh.InstanceCount;
                tiles[job].QueueFree();
                tiles.Remove(job);
            }
        if (second == null)
            wanted.Sort((a, b) => (a - cell).LengthSquared().CompareTo((b - cell).LengthSquared()));
        else
            wanted.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
        pending.Clear();
        foreach (var key in wanted)
        {
            // Stable, disjoint density layers: no tile ever swaps its mesh or root positions.
            // Load outside the shader fade band so normal travel cannot expose a tile edge.
            for (int lod = 0; lod < 3; lod++)
                if (Distance(key) < LayerRadius(lod) && !tiles.ContainsKey((key, lod)))
                    pending.Enqueue((key, lod));
        }
        // The nearer of the two cameras in the game for two.
        float Distance(Vector2I key) =>
            second is { } near ? Mathf.Min(From(key, focus), From(key, near)) : From(key, focus);
        static float From(Vector2I key, Vector3 p) =>
            new Vector2(key.X * TileSize + 8 - p.X, key.Y * TileSize + 8 - p.Z).Length();
        void Want(Vector2I center)
        {
            for (int z = -18; z <= 18; z++)
            for (int x = -18; x <= 18; x++)
            {
                var key = center + new Vector2I(x, z);
                if (
                    Distance(key) < 282
                    && ValleyBounds.Contains(key.X * TileSize + 8, key.Y * TileSize + 8, -12)
                    && wantedSet.Add(key)
                )
                    wanted.Add(key);
            }
        }
    }

    private static float LayerRadius(int lod) =>
        lod == 0 ? 110
        : lod == 1 ? 190
        : 282;

    internal bool CanGrow(Vector3 p) => CanGrow(p, AnimalSpots());

    /// <summary>Where the roadside friends stand, read once for a whole tile: a position is a call into the engine.</summary>
    private Vector2[] AnimalSpots()
    {
        var spots = new Vector2[world.Animals.Length];
        for (int i = 0; i < spots.Length; i++)
        {
            var position = world.Animals[i].Position;
            spots[i] = new Vector2(position.X, position.Z);
        }
        return spots;
    }

    // Asked for every blade of a new tile, so the distances are worked out in floats (see FlatMath).
    private bool CanGrow(Vector3 p, Vector2[] animals)
    {
        foreach (var spot in world.SpecialPickupSpots)
        {
            float dx = p.X - spot.X,
                dz = p.Z - spot.Z;
            if (dx * dx + dz * dz < 4)
                return false;
        }
        if (
            !ValleyBounds.Contains(p.X, p.Z, 3)
            || WorldLayout.Plan.Borders.IsSand(p.X, p.Z)
            || River.Distance(p.X, p.Z) < River.HalfWidth(p.Z) + 3
            || River.OnBridge(p.X, p.Z)
            || WorldLayout.Plan.Outland.BridgeAt(p.X, p.Z, 1) != null
            || world.Village.IsReserved(p)
            || world.Routes.SurfaceHeight(p, p.Y) > p.Y + .05f
            || world.OutlandRoutes.SurfaceHeight(p, p.Y) > p.Y + .03f
            || world.Tracks?.Contains(p) == true
            || world.Ford?.Covers(p) == true
            || world.Plants.NearTrunk(p, .65f)
            || world.InBorderfolkZone(p)
            || world.InPostOfficeZone(p)
        )
            return false;
        foreach (var animal in animals)
        {
            float dx = p.X - animal.X,
                dz = p.Z - animal.Y;
            if (dx * dx + dz * dz < 5)
                return false;
        }
        return true;
    }

    /// <summary>
    /// How tall a blade grows beside a road, from 0 on the verge's packed gravel (<see cref="Verges"/>) to 1 a little
    /// beyond its rim. Only the look changes: <see cref="CanGrow"/>, which placement asks too, is left as it was.
    /// </summary>
    private float VergeGrowth(Vector3 p)
    {
        float distance = world.Routes.EdgeDistance(p);
        // Beyond the old valley only its own roads are near.
        if (Mathf.Max(Mathf.Abs(p.X), Mathf.Abs(p.Z)) > WorldTuning.CorePlayableRadius)
            distance = Mathf.Min(distance, world.OutlandRoutes.EdgeDistance(p));
        if (world.Tracks is { } tracks)
        {
            // The mouth of a field path opens out wider than the path, which the grass already keeps off.
            if (distance < 4.5f && tracks.MouthDistance(p, distance) < .1f)
                return 0;
            distance = Mathf.Min(distance, tracks.RoadDistance(p));
        }
        if (distance > Verges.Width + .4f)
            return 1;
        return distance < .35f ? 0 : Mathf.Lerp(.35f, 1, Mathf.SmoothStep(.35f, Verges.Width + .4f, distance));
    }

    private void AddTile(Vector2I key, int lod)
    {
        // Godot's generator for this seed, in plain C# (see FlatRandom): a tile draws some five thousand numbers.
        var rng = new FlatRandom(unchecked((ulong)(Settings.Seed + key.X * 73856093L + key.Y * 19349663L)));
        var transforms = new List<Transform3D>();
        var colors = new List<Color>();
        var animals = AnimalSpots();
        var origin = new Vector3(key.X * TileSize, 0, key.Y * TileSize);
        const int rows = 28;
        for (int z = 0; z < rows; z++)
        for (int x = 0; x < rows; x++)
        {
            float px = origin.X + (x + rng.Randf()) * TileSize / rows;
            float pz = origin.Z + (z + rng.Randf()) * TileSize / rows;
            float height = rng.RandfRange(.65f, 1.25f);
            float yaw = rng.RandfRange(0, Mathf.Tau),
                width = rng.RandfRange(.8f, 1.25f);
            var color = new Color(rng.Randf(), rng.Randf(), rng.Randf(), 1);
            // Persistent far roots, a middle-density layer, and extra near roots.
            // Each root belongs to exactly one layer and retains its shape at every distance.
            int layer =
                x % 4 == 0 && z % 4 == 0 ? 2
                : x % 2 == 0 && z % 2 == 0 ? 1
                : 0;
            if (layer != lod)
                continue;
            color.G = lod * .5f;
            color.B = grassTime;
            var p = world.Ground.At(px, pz, -.025f);
            if (!CanGrow(p, animals))
                continue;
            // The verge's packed gravel stays bare and the grass grows taller away from it.
            float verge = VergeGrowth(p);
            if (verge <= 0)
                continue;
            // The blades stand upright, but the roots of a tuft, spread up to half a metre round its middle, follow the
            // slope: on a level tuft the roots on the uphill side sank into a steep hill and those below hung over it,
            // so steep hills looked bare. The shader keeps the same plane when it lays the blades down.
            var slope = Slope(px, pz).LimitLength(3);
            var shear = new Basis(new Vector3(1, slope.X, 0), Vector3.Up, new Vector3(0, slope.Y, 1));
            transforms.Add(
                new Transform3D(
                    shear
                        * new Basis(Vector3.Up, yaw).ScaledLocal(
                            new Vector3(width * (1 + lod * .55f), height * verge, 1 + lod * .55f)
                        ),
                    p - origin
                )
            );
            colors.Add(color);
        }
        var mm = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = tufts[lod],
            InstanceCount = transforms.Count,
        };
        for (int i = 0; i < transforms.Count; i++)
        {
            mm.SetInstanceTransform(i, transforms[i]);
            mm.SetInstanceCustomData(i, colors[i]);
        }
        var node = new MultiMeshInstance3D
        {
            Position = origin,
            Multimesh = mm,
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 2,
        };
        AddChild(node);
        tiles[(key, lod)] = node;
        TuftCount += transforms.Count;
    }

    /// <summary>How much the ground rises per metre along X and along Z at the point, over half a metre each way.</summary>
    internal Vector2 Slope(float x, float z)
    {
        var ground = world.Ground;
        return new Vector2(
            ground.Height(x + .5f, z) - ground.Height(x - .5f, z),
            ground.Height(x, z + .5f) - ground.Height(x, z - .5f)
        );
    }

    internal void UpdateInteraction(float dt)
    {
        Press(car, firstWake, dt, "car_position", "car_forward", "car_speed", "trail");
        if (SecondCar is { } second)
            Press(second, secondWake, dt, "car2_position", "car2_forward", "car2_speed", "trail2");
        else if (secondWake.Shown)
        {
            // The second car went away: its body and its trail no longer press the grass.
            System.Array.Clear(secondWake.Trail);
            secondWake.Shown = false;
            material.SetShaderParameter("car2_position", new Vector3(1e6f, 0, 1e6f));
            material.SetShaderParameter("car2_speed", 0f);
            material.SetShaderParameter("trail2", secondWake.Trail);
        }
    }

    /// <summary>
    /// The grass under <paramref name="vehicle"/> is pressed down by its body and stays down a while behind it, along
    /// its trail; the shader reads both from the parameters named after it.
    /// </summary>
    private void Press(
        Vehicle vehicle,
        Wake wake,
        float dt,
        string position,
        string forward,
        string speed,
        string marks
    )
    {
        var at = vehicle.GlobalPosition;
        float distance = wake.Shown ? at.DistanceTo(wake.Previous) : float.PositiveInfinity;
        var trail = wake.Trail;
        if (distance > 8)
        {
            System.Array.Clear(trail);
            wake.Timer = 0;
        }
        for (int i = 0; i < TrailSize; i++)
            trail[i].Z = Mathf.Max(0, trail[i].Z - dt / 1.6f);
        wake.Timer += dt;
        if (vehicle.Active && distance > .01f && distance < 8 && wake.Timer >= .15f && vehicle.IsOnFloor())
        {
            trail[wake.Index] = new Vector4(at.X, at.Z, 1, at.Y);
            wake.Index = (wake.Index + 1) % TrailSize;
            wake.Timer = 0;
        }
        wake.Previous = at;
        wake.Shown = true;
        material.SetShaderParameter(position, at);
        material.SetShaderParameter(forward, -vehicle.GlobalBasis.Z);
        material.SetShaderParameter(speed, vehicle.Active ? Mathf.Abs(vehicle.Speed) : 0);
        material.SetShaderParameter(marks, trail);
    }

    /// <summary>The grass one car has pressed: the marks of its trail, where it was and when it left a mark.</summary>
    private sealed class Wake
    {
        internal readonly Vector4[] Trail = new Vector4[TrailSize];
        internal Vector3 Previous;
        internal int Index;
        internal float Timer;

        /// <summary>Whether the shader has been told of this car since it came (or since the game began).</summary>
        internal bool Shown;
    }

    private static Mesh CreateTuft(int lod)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (
            int blade = 0;
            blade
                < (
                    lod == 0 ? 5
                    : lod == 1 ? 3
                    : 2
                );
            blade++
        )
        {
            float a = blade * 2.39996f;
            var side = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var root = new Vector3(Mathf.Sin(a) * .19f, 0, Mathf.Cos(a) * .19f);
            float height = .43f + blade % 3 * .1f;
            var middle = root + Vector3.Up * height * .55f + side * .025f;
            var tip = root + Vector3.Up * height + side * .11f;
            void V(Vector3 p, float t)
            {
                st.SetUV(new Vector2(0, t));
                st.SetNormal(Vector3.Up);
                st.AddVertex(p);
            }
            if (lod > 0)
            {
                V(root - side * .055f, 0);
                V(tip, 1);
                V(root + side * .055f, 0);
                continue;
            }
            V(root - side * .045f, 0);
            V(middle - side * .028f, .55f);
            V(root + side * .045f, 0);
            V(root + side * .045f, 0);
            V(middle - side * .028f, .55f);
            V(middle + side * .028f, .55f);
            V(middle - side * .028f, .55f);
            V(tip, 1);
            V(middle + side * .028f, .55f);
        }
        return st.Commit();
    }
}
