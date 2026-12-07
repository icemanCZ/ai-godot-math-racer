using System;
using System.Collections.Generic;
using Godot;
using MathRacer.App;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The traffic park of the stork warden (<c>docs/TRAFFIC_PARK_PLAN.md</c>): a fenced little town of three streets each
/// way with white lines, pavements and lawns, a gate from the road with an arch, a fruit shop, a fire station, a nursery
/// with a slide and a park with a fountain; the traffic light at the middle crossroads (<see cref="TrafficLight"/>), the
/// zebra crossing with its family of ducks, the STOP sign and the children's triangle (<see cref="TrafficSigns"/>); the
/// golden arrows of a lesson's route and the flag of a full licence. The ground is not levelled: the streets lie on it as
/// it is. The node stands at <see cref="TrafficParkSite.Road"/>, turned by <see cref="TrafficParkSite.Yaw"/>, so its
/// frame is the park's (X across, Z along).
/// </summary>
public partial class TrafficPark : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly MultiMeshInstance3D arrows;
    private readonly Node3D flag = new() { Name = "LicenceFlag", Visible = false };
    private readonly TrafficWalkers walkers;
    private readonly List<(Node3D Kid, float Phase)> kids = new();
    private readonly AudioStreamPlayer whistle;
    private float time,
        hush;

    internal TrafficParkSite Site { get; }

    /// <summary>The buildings, the fence and the signs, which get the drawn outline; the paint on the ground does not.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    internal TrafficLight Light { get; }

    /// <summary>The warden, who stands beside the gate.</summary>
    internal Character? Warden { get; set; }

    /// <summary>The stamps of the licence, for the snail (<see cref="TrafficParkPlans.Lessons"/> bring it).</summary>
    internal int Stamps { get; set; }

    /// <summary>The lesson whose golden arrows lie on the streets, or null.</summary>
    internal TrafficRule? ArrowsFor { get; private set; }

    /// <summary>How many golden arrows show, for the checks.</summary>
    internal int ArrowCount => arrows.Visible ? arrows.Multimesh.VisibleInstanceCount : 0;

    internal bool FlagShown => flag.Visible;

    internal TrafficWalkers Walkers => walkers;

    /// <summary>How many times the whistle blew, for the checks.</summary>
    internal int Whistles { get; private set; }

    internal TrafficPark(TrafficParkSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "TrafficPark";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildFence();
        BuildGate();
        BuildShop(TrafficParkPlans.Block(0, 0));
        BuildFireStation(TrafficParkPlans.Block(1, 0));
        BuildFountain(TrafficParkPlans.Block(0, 1));
        BuildNursery(TrafficParkPlans.NurseryBlock);
        BuildSigns();
        Light = new TrafficLight(TrafficParkPlans.Node(4), Floor);
        Solid.AddChild(Light);
        BuildPaint();
        arrows = BuildArrows();
        walkers = new TrafficWalkers(Floor);
        AddChild(walkers);
        BuildFlag();
        whistle = new AudioStreamPlayer
        {
            Name = "Whistle",
            Stream = MakeWhistle(),
            VolumeDb = -4,
        };
        AddChild(whistle);
    }

    /// <summary>Height above the node of the ground under a point of the park's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    /// <summary>A point of the park on the ground, lifted by <paramref name="lift"/>.</summary>
    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    /// <summary>A point of the park's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => ToGlobalSafe(At(p.X, p.Y, lift));

    private Vector3 ToGlobalSafe(Vector3 local) => Position + basis * local;

    // ---- The lesson on the streets ----

    /// <summary>The light, the ducks and the children follow the lesson under way (or none) and the time.</summary>
    internal void Tick(float delta, TrafficLesson? lesson)
    {
        time += delta;
        Light.Show(lesson?.Signal ?? TrafficSignal.Blinking);
        Light.Tick(delta);
        walkers.Tick(delta, lesson);
        hush = Mathf.Max(0, hush - delta);
        foreach (var (kid, phase) in kids)
        {
            float bob = hush > 0 ? 0 : Mathf.Abs(Mathf.Sin(time * 3.2f + phase)) * .25f;
            kid.Position = kid.Position with { Y = kid.GetMeta("floor").AsSingle() + bob };
        }
        if (flag.Visible)
            flag.GetChild<Node3D>(1).Rotation = new Vector3(0, .25f * Mathf.Sin(time * 2.4f), 0);
    }

    /// <summary>The warden blows his whistle; the children on the slide stop and look.</summary>
    internal void Whistle()
    {
        Whistles++;
        hush = 2.5f;
        whistle.Play();
        Warden?.Celebrate();
    }

    /// <summary>Lays the golden arrows of a lesson's route on the streets, or takes them away.</summary>
    internal void ShowArrows(TrafficRule? rule)
    {
        ArrowsFor = rule;
        var points = new List<(Vector2 From, Vector2 To)>();
        if (rule is { } shown)
        {
            var lead = TrafficParkPlans.Lead(shown);
            var loop = TrafficParkPlans.Loop(shown);
            var path = new List<Vector2> { TrafficParkPlans.Start };
            foreach (int node in lead)
                path.Add(TrafficParkPlans.Node(node));
            foreach (int node in loop)
                path.Add(TrafficParkPlans.Node(node));
            if (loop.Length > 0)
                path.Add(TrafficParkPlans.Node(loop[0]));
            for (int i = 0; i + 1 < path.Count; i++)
                points.Add((path[i], path[i + 1]));
        }
        var multimesh = arrows.Multimesh;
        int count = 0;
        foreach (var (from, to) in points)
        {
            var d = to - from;
            float length = d.Length();
            var direction = d / length;
            float yaw = Mathf.Atan2(direction.X, direction.Y);
            for (float t = 4.8f; t <= length - 4.4f && count < multimesh.InstanceCount; t += 4.2f)
            {
                var p = from + direction * t;
                multimesh.SetInstanceTransform(
                    count++,
                    new Transform3D(new Basis(Vector3.Up, yaw), At(p.X, p.Y, Lines + .04f))
                );
            }
        }
        multimesh.VisibleInstanceCount = count;
        arrows.Visible = count > 0;
    }

    /// <summary>The flag of a full licence flies over the gate.</summary>
    internal void SetComplete(bool complete) => flag.Visible = complete;

    // ---- The paint on the ground ----

    /// <summary>
    /// The lawns, the pavements, the asphalt of the streets and the gate, and the white lines, the zebra, the thick line
    /// of STOP and the bump by the nursery: one mesh with a colour per vertex, each layer a little above the one under it.
    /// </summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        float h = TrafficParkPlans.HalfStreet;
        var cols = TrafficParkPlans.Columns;
        var rows = TrafficParkPlans.Rows;
        // The lawn inside the fence, the pavement round the outer streets, the pavement round each block and its lawn.
        Rect(
            surface,
            -TrafficParkPlans.FenceAcross,
            TrafficParkPlans.FenceNear,
            TrafficParkPlans.FenceAcross,
            TrafficParkPlans.FenceFar,
            "86b35f",
            .03f
        );
        float outer = h + TrafficParkPlans.Pavement;
        Rect(surface, cols[0] - outer, rows[0] - outer, cols[2] + outer, rows[2] + outer, "c9c3b6", .05f);
        Rect(surface, cols[0] - h, rows[0] - h, cols[2] + h, rows[2] + h, "86b35f", .06f);
        for (int c = 0; c < 2; c++)
        for (int r = 0; r < 2; r++)
        {
            var block = TrafficParkPlans.Block(c, r);
            Rect(surface, block.Position.X, block.Position.Y, block.End.X, block.End.Y, "c9c3b6", .07f);
            float p = TrafficParkPlans.Pavement;
            Rect(surface, block.Position.X + p, block.Position.Y + p, block.End.X - p, block.End.Y - p, "8fbd66", .08f);
        }
        // The streets and the way in from the road.
        const string asphalt = "5d6066";
        foreach (float x in cols)
            Rect(surface, x - h, rows[0] - h, x + h, rows[2] + h, asphalt, .1f);
        foreach (float z in rows)
            Rect(surface, cols[0] - h, z - h, cols[2] + h, z + h, asphalt, .1f);
        Rect(surface, cols[1] - h, TrafficParkPlans.ZoneAlongMin + 1.5f, cols[1] + h, rows[0] - h, asphalt, .1f);
        // The dashed middle lines between the crossroads.
        const string white = "f4f2ec";
        foreach (float x in cols)
            for (int r = 0; r < 2; r++)
            for (float z = rows[r] + h + 1.2f; z + 1.5f < rows[r + 1] - h; z += 3)
                Rect(surface, x - .08f, z, x + .08f, z + 1.5f, white, Lines);
        foreach (float z in rows)
            for (int c = 0; c < 2; c++)
            for (float x = cols[c] + h + 1.2f; x + 1.5f < cols[c + 1] - h; x += 3)
                if (z != rows[0] || x + 1.5f < TrafficParkPlans.ZebraMiddle - 3 || x > TrafficParkPlans.ZebraMiddle + 3)
                    Rect(surface, x, z - .08f, x + 1.5f, z + .08f, white, Lines);
        // The white line of the traffic light, across the lane coming up from the near street.
        var light = TrafficParkPlans.Light;
        Rect(surface, light.Lane - h + .2f, light.Line - .2f, light.Lane + h - .2f, light.Line + .2f, white, Lines);
        // The zebra: white stripes across the near street.
        float zebra0 = TrafficParkPlans.ZebraMiddle - TrafficParkPlans.ZebraHalfWidth,
            zebra1 = TrafficParkPlans.ZebraMiddle + TrafficParkPlans.ZebraHalfWidth;
        for (float z = rows[0] - h + .25f; z + .5f <= rows[0] + h; z += 1)
            Rect(surface, zebra0, z, zebra1, z + .5f, white, Lines);
        // The thick line of STOP across the left street.
        var stop = TrafficParkPlans.StopSign;
        Rect(surface, stop.Lane - h + .2f, stop.Line - .3f, stop.Lane + h - .2f, stop.Line + .3f, white, Lines);
        // The bump in the street of the nursery, in yellow and black.
        float bump = (TrafficParkPlans.SlowFrom + TrafficParkPlans.SlowTo) / 2,
            lane = TrafficParkPlans.SlowLane;
        for (int i = 0; i < 7; i++)
            Rect(
                surface,
                lane - h + i,
                bump - .5f,
                lane - h + i + 1,
                bump + .5f,
                i % 2 == 0 ? "f2c230" : "2a2a2a",
                Lines + .02f
            );
        AddChild(
            new MeshInstance3D
            {
                Name = "Paint",
                Mesh = surface.Commit(),
                MaterialOverride = new StandardMaterial3D
                {
                    VertexColorUseAsAlbedo = true,
                    Roughness = .95f,
                    CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                },
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            }
        );
    }

    /// <summary>
    /// How high the white lines lie over the ground: well over the asphalt (.1), whose pieces of two metres rise and fall
    /// with the ground differently from the narrow pieces of a line and would cut through a line lying closer.
    /// </summary>
    private const float Lines = .2f;

    /// <summary>A rectangle of the frame lying on the ground, cut into pieces of at most two metres so it follows it.</summary>
    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift)
    {
        var color = new Color(hex).SrgbToLinear();
        int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 2)),
            nz = Mathf.Max(1, Mathf.CeilToInt((z1 - z0) / 2));
        for (int i = 0; i < nx; i++)
        for (int j = 0; j < nz; j++)
        {
            float ax = Mathf.Lerp(x0, x1, i / (float)nx),
                bx = Mathf.Lerp(x0, x1, (i + 1) / (float)nx),
                az = Mathf.Lerp(z0, z1, j / (float)nz),
                bz = Mathf.Lerp(z0, z1, (j + 1) / (float)nz);
            foreach (
                var v in new[]
                {
                    At(ax, az, lift),
                    At(bx, az, lift),
                    At(bx, bz, lift),
                    At(ax, az, lift),
                    At(bx, bz, lift),
                    At(ax, bz, lift),
                }
            )
            {
                surface.SetColor(color);
                surface.SetNormal(Vector3.Up);
                surface.AddVertex(v);
            }
        }
    }

    // ---- The arrows and the flag ----

    private MultiMeshInstance3D BuildArrows()
    {
        // A chevron pointing along +Z, flat on the street.
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach (int side in new[] { -1, 1 })
        {
            var a = new Vector3(side * 1.1f, 0, -.7f);
            var b = new Vector3(0, 0, .6f);
            var normal = (b - a).Normalized().Cross(Vector3.Up) * .28f;
            foreach (var v in new[] { a - normal, a + normal, b + normal, a - normal, b + normal, b - normal })
            {
                surface.SetNormal(Vector3.Up);
                surface.AddVertex(v);
            }
        }
        var mesh = surface.Commit();
        var instance = new MultiMeshInstance3D
        {
            Name = "LessonArrows",
            Multimesh = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                Mesh = mesh,
                InstanceCount = 64,
                VisibleInstanceCount = 0,
            },
            MaterialOverride = new StandardMaterial3D
            {
                AlbedoColor = new Color("ffd23f"),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        AddChild(instance);
        return instance;
    }

    /// <summary>A tall pole by the gate with a green flag on which a white car drives: the full licence.</summary>
    private void BuildFlag()
    {
        flag.Position = At(7.5f, TrafficParkPlans.FenceNear - 1.5f);
        AddChild(flag);
        Art.Cylinder(flag, new(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new(.95f, 0, 0), new(1.9f, 1.2f, .04f), "3f9a52");
        Art.Block(cloth, new(.95f, -.05f, .03f), new(1.1f, .35f, .03f), "f6f4ee");
        Art.Block(cloth, new(.95f, .18f, .03f), new(.6f, .25f, .03f), "f6f4ee");
        foreach (float x in new[] { .55f, 1.35f })
            Art.Ball(cloth, new(x, -.25f, .05f), new(.13f, .13f, .03f), "26282c");
    }

    // ---- The fence and the gate ----

    /// <summary>A white fence with two red rails round the park, open at the gate; the car cannot drive through it.</summary>
    private void BuildFence()
    {
        float x = TrafficParkPlans.FenceAcross,
            near = TrafficParkPlans.FenceNear,
            far = TrafficParkPlans.FenceFar;
        const float gate = 4.6f;
        var sides = new (Vector2 From, Vector2 To)[]
        {
            (new(-x, near), new(-gate, near)),
            (new(gate, near), new(x, near)),
            (new(x, near), new(x, far)),
            (new(x, far), new(-x, far)),
            (new(-x, far), new(-x, near)),
        };
        var posts = new List<Transform3D>();
        var rails = new List<Transform3D>();
        foreach (var (from, to) in sides)
        {
            float length = from.DistanceTo(to);
            int pieces = Mathf.Max(1, Mathf.CeilToInt(length / 2.5f));
            for (int i = 0; i <= pieces; i++)
            {
                var p = from.Lerp(to, i / (float)pieces);
                posts.Add(new Transform3D(Basis.FromScale(new(.14f, 1.3f, .14f)), At(p.X, p.Y, .55f)));
            }
            for (int i = 0; i < pieces; i++)
            {
                var a = At(from.Lerp(to, i / (float)pieces).X, from.Lerp(to, i / (float)pieces).Y);
                var b = At(from.Lerp(to, (i + 1) / (float)pieces).X, from.Lerp(to, (i + 1) / (float)pieces).Y);
                var along = b - a;
                var look = Basis.LookingAt(along.Normalized(), Vector3.Up);
                foreach (float y in new[] { .45f, .95f })
                    rails.Add(
                        new Transform3D(
                            look * Basis.FromScale(new(.08f, .1f, along.Length() + .05f)),
                            (a + b) / 2 + Vector3.Up * y
                        )
                    );
                Obstacles.Box(Solid, (a + b) / 2 + Vector3.Up * .7f, new(.3f, 1.4f, along.Length()), look);
            }
        }
        Solid.AddChild(Many("FencePosts", posts, "f4f1e6"));
        Solid.AddChild(Many("FenceRails", rails, "d84a3a"));
    }

    private static MultiMeshInstance3D Many(string name, List<Transform3D> transforms, string color)
    {
        var multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh(),
            InstanceCount = transforms.Count,
        };
        for (int i = 0; i < transforms.Count; i++)
            multimesh.SetInstanceTransform(i, transforms[i]);
        return new MultiMeshInstance3D
        {
            Name = name,
            Multimesh = multimesh,
            MaterialOverride = Art.Mat(color),
        };
    }

    /// <summary>Two striped pillars at the gate with an arch and the park's name over the way in.</summary>
    private void BuildGate()
    {
        float z = TrafficParkPlans.FenceNear;
        foreach (int side in new[] { -1, 1 })
        {
            var foot = At(side * 4.8f, z);
            for (int i = 0; i < 6; i++)
                Art.Block(
                    Solid,
                    foot + Vector3.Up * (.4f + i * .8f),
                    new(.5f, .8f, .5f),
                    i % 2 == 0 ? "d84a3a" : "f4f1e6"
                );
            Obstacles.Box(Solid, foot + Vector3.Up * 2.4f, new(.55f, 4.8f, .55f));
        }
        float top = Mathf.Max(Floor(-4.8f, z), Floor(4.8f, z)) + 4.9f;
        Art.Block(Solid, new(0, top, z), new(10.2f, .5f, .4f), "2f6fc4");
        var sign = Art.Sign(Solid, new(0, top + .9f, z), OutlandTexts.SignTrafficPark, 64);
        sign.Modulate = new Color("fff5d9");
    }

    // ---- The houses ----

    /// <summary>A plain house with a pitched roof standing on the ground, and a box the car cannot drive through.</summary>
    private Node3D House(Vector2 c, Vector2 size, float height, string wall, string roof, float yaw = 0)
    {
        var house = new Node3D { Position = At(c.X, c.Y), Rotation = new Vector3(0, yaw, 0) };
        Solid.AddChild(house);
        float low = float.MaxValue,
            high = float.MinValue;
        foreach (float dx in new[] { -.5f, 0, .5f })
        foreach (float dz in new[] { -.5f, 0, .5f })
        {
            float floor = Floor(c.X + dx * size.X, c.Y + dz * size.Y);
            low = Mathf.Min(low, floor);
            high = Mathf.Max(high, floor);
        }
        float bottom = low - house.Position.Y - .3f,
            y = high - house.Position.Y + .15f;
        Art.Block(house, new(0, (y + bottom) / 2, 0), new(size.X + .3f, y - bottom, size.Y + .3f), "9d968c");
        Art.Block(house, new(0, y + height / 2, 0), new(size.X, height, size.Y), wall);
        foreach (int side in new[] { -1, 1 })
        {
            var half = Art.Block(
                house,
                new(side * size.X / 4, y + height + .7f, 0),
                new(size.X * .58f, .22f, size.Y + .5f),
                roof
            );
            half.RotationDegrees = new Vector3(0, 0, -side * 28);
        }
        Art.Block(house, new(0, y + height + .55f, 0), new(size.X * .9f, 1.1f, size.Y - .1f), wall);
        Obstacles.Box(
            Solid,
            At(c.X, c.Y) + Vector3.Up * (height / 2 + y),
            new(size.X + .4f, height + 2, size.Y + .4f),
            new Basis(Vector3.Up, yaw)
        );
        house.SetMeta("floor", y);
        return house;
    }

    /// <summary>The fruit shop: a white house with a striped awning over crates of apples, pears and plums.</summary>
    private void BuildShop(Rect2 block)
    {
        var c = block.GetCenter() + new Vector2(0, 2.5f);
        var house = House(c, new(6, 5), 2.8f, "f1ece0", "c0504d");
        float y = house.GetMeta("floor").AsSingle();
        Art.Window(house, new(0, y + 1.5f, -2.53f), new(2.6f, 1.1f, .06f), "f4f1e6");
        for (int i = 0; i < 6; i++)
        {
            var stripe = Art.Block(
                house,
                new(-1.5f + i * .6f, y + 2.35f, -2.9f),
                new(.6f, .05f, .9f),
                i % 2 == 0 ? "e2483d" : "f4f1e6"
            );
            stripe.RotationDegrees = new Vector3(-20, 0, 0);
        }
        string[] fruit = { "e2483d", "a8c94a", "7b4a9a" };
        for (int i = 0; i < 3; i++)
        {
            var crate = Art.Block(house, new(-1.4f + i * 1.4f, y + .3f, -3.3f), new(1.1f, .5f, .7f), "b88a55");
            for (int k = 0; k < 4; k++)
                Art.Ball(crate, new(-.25f + (k % 2) * .5f, .55f, -.15f + (k / 2) * .3f), new(.2f, .4f, .3f), fruit[i]);
        }
        TrafficSigns.Board(Solid, At(c.X + 4.2f, c.Y - 3.5f), 0, "f4f1e6", fruit);
    }

    /// <summary>The fire station: a red house with a wide door and a bell.</summary>
    private void BuildFireStation(Rect2 block)
    {
        var c = block.GetCenter() + new Vector2(0, 1.5f);
        var house = House(c, new(7, 6), 3.4f, "c8382e", "6b6f75");
        float y = house.GetMeta("floor").AsSingle();
        Art.Block(house, new(0, y + 1.3f, -3.03f), new(3.6f, 2.6f, .06f), "e8e2d4");
        for (int i = 0; i < 4; i++)
            Art.Block(house, new(0, y + .4f + i * .65f, -3.07f), new(3.5f, .05f, .03f), "b9b2a2");
        Art.Window(house, new(-2.6f, y + 2.2f, -3.03f), new(.9f, .8f, .06f), "f4f1e6");
        Art.Window(house, new(2.6f, y + 2.2f, -3.03f), new(.9f, .8f, .06f), "f4f1e6");
        Art.Cylinder(house, new(0, y + 4.6f, 0), .32f, .2f, .45f, "e6b43c");
    }

    /// <summary>The park: a round fountain with a jet, benches and two round trees; the ducks rest here between lessons.</summary>
    private void BuildFountain(Rect2 block)
    {
        var c = block.GetCenter();
        var foot = At(c.X, c.Y);
        Art.Cylinder(Solid, foot + Vector3.Up * .25f, 2.2f, 2.2f, .5f, "b9b2a2");
        var water = Art.Cylinder(Solid, foot + Vector3.Up * .46f, 1.95f, 1.95f, .1f, "6fb6e0");
        water.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        Art.Cylinder(Solid, foot + Vector3.Up * 1.1f, .18f, .12f, 1.3f, "b9b2a2");
        Art.Ball(Solid, foot + Vector3.Up * 1.95f, new(.35f, .5f, .35f), "a9dcf2");
        Obstacles.Add(Solid, foot + Vector3.Up * .6f, new CylinderShape3D { Radius = 2.3f, Height = 1.2f });
        foreach (int side in new[] { -1, 1 })
        {
            var tree = At(c.X + side * 4.5f, c.Y + side * 3.5f);
            Art.Cylinder(Solid, tree + Vector3.Up * 1.1f, .2f, .16f, 2.2f, "7a5536");
            Art.Ball(Solid, tree + Vector3.Up * 3, new(1.6f, 1.5f, 1.6f), "5d9a48");
            Obstacles.Trunk(Solid, tree, .3f, 2.5f);
            var bench = At(c.X - side * 4, c.Y + side * 4.2f);
            Art.Block(Solid, bench + Vector3.Up * .45f, new(1.8f, .1f, .5f), "a0703f");
            Art.Block(Solid, bench + new Vector3(0, .75f, side * .25f), new(1.8f, .4f, .08f), "a0703f");
        }
    }

    /// <summary>The nursery: a yellow house with a low fence, a slide and two children who play on it.</summary>
    private void BuildNursery(Rect2 block)
    {
        var c = block.GetCenter() + new Vector2(-2, 2.5f);
        var house = House(c, new(6.5f, 5), 2.8f, "f2cf5c", "e2733f", -Mathf.Pi / 2);
        float y = house.GetMeta("floor").AsSingle();
        // The windows face the street of the nursery: the house is turned so that its front looks towards +X.
        foreach (float x in new[] { -1.8f, 0, 1.8f })
            Art.Window(house, new(x, y + 1.6f, -2.53f), new(1.1f, .9f, .06f), "f4f1e6");
        // The slide, towards the street of the nursery.
        var slide = At(c.X + 5.2f, c.Y - 5.5f);
        var frame = new Node3D { Position = slide };
        Solid.AddChild(frame);
        Art.Block(frame, new(0, .9f, -.9f), new(1.1f, .08f, 1.1f), "3f7fc8");
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
            Art.Cylinder(frame, new(sx * .5f, .45f, -.9f + sz * .5f), .05f, .05f, .9f, "d84a3a");
        var chute = Art.Block(frame, new(0, .5f, .55f), new(.8f, .06f, 2.2f), "f2c230");
        chute.RotationDegrees = new Vector3(24, 0, 0);
        Obstacles.Box(Solid, slide + Vector3.Up * .6f, new(1.4f, 1.2f, 3.2f));
        string[] fur = { "e9a16a", "f3e8d5" };
        for (int i = 0; i < 2; i++)
        {
            var spot = At(c.X + 3.4f + i * 1.4f, c.Y - 7.5f + i * .6f);
            var kid = new Node3D { Name = $"Kid{i}", Position = spot };
            kid.SetMeta("floor", spot.Y);
            Solid.AddChild(kid);
            Art.Ball(kid, new(0, .35f, 0), new(.28f, .35f, .25f), fur[i]);
            Art.Ball(kid, new(0, .82f, 0), new(.3f, .28f, .28f), fur[i]);
            foreach (int side in new[] { -1, 1 })
            {
                Art.Ball(kid, new(side * .13f, 1.12f, 0), new(.08f, .2f, .06f), fur[i]);
                Art.Ball(kid, new(side * .1f, .86f, .24f), new(.05f, .06f, .03f), "2a2522");
            }
            kids.Add((kid, i * 1.7f));
        }
        // A low fence round the garden of the nursery, on the side of its street.
        for (float z = block.Position.Y + 2.4f; z <= block.End.Y - 2.4f; z += 1.2f)
            Art.Block(Solid, At(block.End.X - 2.3f, z, .4f), new(.1f, .8f, .1f), "f4f1e6");
    }

    // ---- The signs ----

    /// <summary>
    /// The Czech signs of the lessons, each on the right of the way it faces: STOP, the zebra crossing, the triangle of
    /// the lights, the children's triangles and the signs of the bump.
    /// </summary>
    private void BuildSigns()
    {
        float h = TrafficParkPlans.HalfStreet + .9f;
        var stop = TrafficParkPlans.StopSign;
        // Coming down the left street (towards -Z), the right hand is towards +X.
        TrafficSigns.Stop(Solid, At(stop.Lane + h, stop.Line + .6f), new(0, 1));
        var crossing = TrafficParkPlans.Crossing;
        // Coming along the near street (towards +X), the right hand is towards -Z, the side of the gate.
        TrafficSigns.Crossing(Solid, At(TrafficParkPlans.ZebraMiddle - 2.2f, crossing.Lane - h), new(-1, 0));
        TrafficSigns.Crossing(Solid, At(TrafficParkPlans.ZebraMiddle + 2.2f, crossing.Lane + h), new(1, 0));
        float lane = TrafficParkPlans.SlowLane;
        TrafficSigns.Children(Solid, At(lane - h, TrafficParkPlans.SlowFrom + .8f), new(0, -1));
        TrafficSigns.Children(Solid, At(lane + h, TrafficParkPlans.SlowTo - .8f), new(0, 1));
        // The blue sign of the bump stands by the bump itself, on the right of each way over it.
        float bump = (TrafficParkPlans.SlowFrom + TrafficParkPlans.SlowTo) / 2;
        TrafficSigns.Bump(Solid, At(lane - h, bump - .4f), new(0, -1));
        TrafficSigns.Bump(Solid, At(lane + h, bump + .4f), new(0, 1));
        // The triangle with the three lamps on the way up to the traffic light, on its right (towards -X).
        var light = TrafficParkPlans.Light;
        TrafficSigns.Lights(Solid, At(light.Lane - h, light.From + 2.5f), new(0, -1));
    }

    // ---- The whistle ----

    /// <summary>The warden's whistle: a shrill trill that warbles fast, made for this park (never shared).</summary>
    private static AudioStreamWav MakeWhistle()
    {
        const int rate = 22050;
        const float seconds = .9f;
        int samples = (int)(rate * seconds);
        var data = new byte[samples * 2];
        float phase = 0;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float pitch = 2700 + 220 * MathF.Sin(MathF.Tau * 28 * t);
            phase += MathF.Tau * pitch / rate;
            float envelope = MathF.Min(1, t / .03f) * MathF.Min(1, (seconds - t) / .12f);
            float value = (MathF.Sin(phase) * .7f + MathF.Sin(2 * phase) * .15f) * envelope;
            short s = (short)(Math.Clamp(value, -1, 1) * .45f * short.MaxValue);
            data[i * 2] = (byte)(s & 0xFF);
            data[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
        }
        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = false,
            Data = data,
        };
    }
}
