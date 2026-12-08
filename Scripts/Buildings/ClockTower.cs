using System.Collections.Generic;
using Godot;
using MathRacer.App;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The clock plaza of the cat clockmaker (<c>docs/CLOCK_TOWER_PLAN.md</c>): a round paved plaza with a hedge round it,
/// a one-way ring driven clockwise with a pad before each of twelve stones with the numbers and their dots, the arch of
/// the six over the way in, the lawn with the tower in the middle (four dials, a disc of the sun and the moon over each
/// and a cuckoo behind two doors under each), the golden hour hand on the ground that follows the car and the blue minute
/// hand that points to twelve, and the workshop where the clocks set going again hang. The ground is not levelled: the
/// plaza lies on it as it is. The node stands at <see cref="ClockSite.Road"/>, turned by <see cref="ClockSite.Yaw"/>, so
/// its frame is the plaza's (X across, Z along).
/// </summary>
public partial class ClockTower : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly List<(Node3D Hour, Node3D Minute)> dials = new();
    private readonly List<Node3D> skyDiscs = new();
    private readonly List<(Node3D Bird, Node3D DoorLeft, Node3D DoorRight)> cuckoos = new();
    private readonly Node3D[] lamps = new Node3D[12];
    private readonly MeshInstance3D[] goldPads = new MeshInstance3D[12];
    private readonly Node3D[] workshopClocks = new Node3D[ClockPlans.Clocks];
    private readonly Node3D carHand = new() { Name = "CarHand", Visible = false };
    private readonly Node3D minuteHand = new() { Name = "GroundMinuteHand" };
    private readonly Node3D flag = new() { Name = "CardFlag", Visible = false };
    private readonly AudioStreamPlayer cuckooSound,
        knockSound,
        tickSound;
    private float time,
        shownHour,
        shownMinutes,
        shownSky = 12;
    private float hourTarget,
        minuteTarget,
        skyTarget = 12;

    /// <summary>The calls the cuckoo has still to make, and the time to the next one.</summary>
    private int callsLeft;
    private float callTime,
        outFor;

    internal ClockSite Site { get; }

    /// <summary>The tower, the stones, the hedge and the workshop, which get the drawn outline; the paint does not.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The cat, who stands beside the way in.</summary>
    internal Character? Clockmaker { get; set; }

    /// <summary>The stamps of the card, for the cuckoo (<see cref="ClockPlans.Lessons"/> bring it).</summary>
    internal int Stamps { get; set; }

    /// <summary>How many times the cuckoo has called since the plaza was built, for the checks.</summary>
    internal int Calls { get; private set; }

    /// <summary>How many times the doors stayed shut with a knock, for the checks.</summary>
    internal int Knocks { get; private set; }

    /// <summary>Whether the cuckoo is out or still has calls to make.</summary>
    internal bool Calling => callsLeft > 0 || outFor > 0;

    /// <summary>The hour whose pad glows gold, or null.</summary>
    internal int? GoldHour { get; private set; }

    /// <summary>The hour the dials of the tower are turning to (0 to 12), for the checks.</summary>
    internal float DialHour => hourTarget;

    /// <summary>The hour of the whole day the disc of the sun and the moon is turning to, for the checks.</summary>
    internal float SkyHour => skyTarget;

    /// <summary>Whether the golden hand on the ground shows, and the angle it points at.</summary>
    internal bool CarHandShown => carHand.Visible;

    internal float CarHandAngle { get; private set; }

    /// <summary>The stones whose lamp is lit, a bit for each hour (bit 0 is the twelve).</summary>
    internal int LitStones { get; private set; }

    internal bool FlagShown => flag.Visible;

    internal ClockTower(ClockSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "ClockTower";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGoldPads();
        BuildHedge();
        BuildStones();
        BuildArch();
        BuildTower();
        BuildWorkshop();
        BuildGroundHands();
        BuildFlag();
        cuckooSound = Sound("Cuckoo", ClockModels.MakeCuckoo(), -2);
        knockSound = Sound("Knock", ClockModels.MakeKnock(), -3);
        tickSound = Sound("Tick", ClockModels.MakeTick(), -6);
    }

    private AudioStreamPlayer Sound(string name, AudioStream stream, float volume)
    {
        var player = new AudioStreamPlayer
        {
            Name = name,
            Stream = stream,
            VolumeDb = volume,
        };
        AddChild(player);
        return player;
    }

    /// <summary>Height above the node of the ground under a point of the plaza's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    /// <summary>A point of the plaza on the ground, lifted by <paramref name="lift"/>.</summary>
    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the plaza's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What the lessons show ----

    /// <summary>The golden hour hand on the ground points at <paramref name="angle"/>, or is hidden.</summary>
    internal void ShowCarHand(float? angle)
    {
        carHand.Visible = angle != null;
        if (angle is not { } a)
            return;
        CarHandAngle = a;
        PointHand(carHand, a);
    }

    /// <summary>The dials of the tower turn to an hour (0 to 12) and minutes, smoothly.</summary>
    internal void SetDials(float hour, float minutes)
    {
        hourTarget = Mathf.PosMod(hour, 12);
        minuteTarget = Mathf.PosMod(minutes, 60);
    }

    /// <summary>The disc over each dial turns to an hour of the whole day: the sun at noon on top, the moon at midnight.</summary>
    internal void SetSky(float hour24) => skyTarget = Mathf.PosMod(hour24, 24);

    /// <summary>The pad of an hour glows gold, or none does.</summary>
    internal void GoldPad(int? hour)
    {
        GoldHour = hour;
        for (int i = 0; i < 12; i++)
            goldPads[i].Visible = hour is { } h && h % 12 == i;
    }

    /// <summary>Lights the lamps of the stones whose bit is set (bit 0 the twelve, bit 1 the one…).</summary>
    internal void LightStones(int mask)
    {
        LitStones = mask;
        for (int i = 0; i < 12; i++)
            lamps[i].Visible = (mask & (1 << i)) != 0;
    }

    /// <summary>The doors open and the cuckoo calls <paramref name="times"/> times; a call under way is cut short.</summary>
    internal void Call(int times)
    {
        callsLeft = Mathf.Max(0, times);
        callTime = .5f;
        outFor = 0;
    }

    /// <summary>The doors stay shut: a knock of wood.</summary>
    internal void Knock()
    {
        Knocks++;
        knockSound.Play();
    }

    /// <summary>The clocks set going again hang on the workshop's wall and tick.</summary>
    internal void ShowFixed(bool[] fixedClocks, bool tick)
    {
        for (int i = 0; i < workshopClocks.Length; i++)
            workshopClocks[i].Visible = i < fixedClocks.Length && fixedClocks[i];
        if (tick)
            tickSound.Play();
    }

    internal bool WorkshopClockShown(int clock) => workshopClocks[clock].Visible;

    /// <summary>The flag of a full card flies over the workshop.</summary>
    internal void SetComplete(bool complete) => flag.Visible = complete;

    /// <summary>The hands of the dials and the disc of the sky move on, and the cuckoo comes out, calls and goes in.</summary>
    internal void Tick(float delta)
    {
        time += delta;
        float step = 1 - Mathf.Exp(-delta * 4);
        shownHour += Wrapped(hourTarget - shownHour, 12) * step;
        shownMinutes += Wrapped(minuteTarget - shownMinutes, 60) * step;
        shownSky += Wrapped(skyTarget - shownSky, 24) * step;
        foreach (var (hour, minute) in dials)
            ClockModels.SetHands(hour, minute, shownHour, shownMinutes);
        foreach (var disc in skyDiscs)
            disc.Rotation = new Vector3(0, 0, -(shownSky - 12) * Mathf.Tau / 24);
        TickCuckoo(delta);
        if (flag.Visible)
            flag.GetChild<Node3D>(1).Rotation = new Vector3(0, .25f * Mathf.Sin(time * 2.4f), 0);
    }

    private static float Wrapped(float d, float period) => Mathf.PosMod(d + period / 2, period) - period / 2;

    private void TickCuckoo(float delta)
    {
        float open;
        if (callsLeft > 0)
        {
            callTime -= delta;
            if (callTime <= 0)
            {
                callsLeft--;
                Calls++;
                cuckooSound.Play();
                callTime = .85f;
                outFor = callsLeft == 0 ? 1.2f : 0;
            }
            open = 1;
        }
        else if (outFor > 0)
        {
            outFor -= delta;
            open = 1;
        }
        else
            open = 0;
        foreach (var (bird, left, right) in cuckoos)
        {
            float shown = bird.GetMeta("open").AsSingle();
            shown += (open - shown) * (1 - Mathf.Exp(-delta * 10));
            bird.SetMeta("open", shown);
            // Each call the bird bows and flaps its wings.
            float bow = callsLeft > 0 || outFor > 0 ? Mathf.Max(0, Mathf.Sin((.85f - callTime) / .85f * Mathf.Pi)) : 0;
            bird.Position = new Vector3(0, 0, -.25f + shown * .6f);
            bird.Rotation = new Vector3(bow * .35f, 0, 0);
            left.Rotation = new Vector3(0, -shown * 1.9f, 0);
            right.Rotation = new Vector3(0, shown * 1.9f, 0);
        }
    }

    // ---- The paint on the ground ----

    /// <summary>
    /// The paving of the plaza and the way in, the darker ring with white edges, a lighter pad before each stone, the
    /// white arrows round the ring that show the way the hands go, the marks of the minutes between the stones and the
    /// lawn round the tower: one mesh with a colour per vertex, each layer a little above the one under it.
    /// </summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        float ringIn = ClockPlans.RingRadius - ClockPlans.RingHalf,
            ringOut = ClockPlans.RingRadius + ClockPlans.RingHalf;
        Sector(surface, 0, ClockPlans.PlazaRadius, 0, Mathf.Tau, "d9cdb4", .03f);
        Rect(surface, -ClockPlans.WayHalf, ClockPlans.WayFrom, ClockPlans.WayHalf, ClockPlans.WayTo, "d9cdb4", .03f);
        Sector(surface, ringIn, ringOut, 0, Mathf.Tau, "8b8072", .06f);
        Rect(
            surface,
            -ClockPlans.WayHalf + .3f,
            ClockPlans.WayFrom + 1,
            ClockPlans.WayHalf - .3f,
            ClockPlans.Center - ringOut + .5f,
            "8b8072",
            .06f
        );
        for (int hour = 1; hour <= 12; hour++)
        {
            // The six is the arch of the way in (BuildArch).
            if (hour == 6)
                continue;
            float a = ClockPlans.HourAngle(hour);
            Sector(surface, ringIn + .5f, ringOut - .5f, a - .17f, a + .17f, "bdb19a", .09f);
        }
        Sector(surface, ringIn - .25f, ringIn, 0, Mathf.Tau, "f4f2ec", .12f);
        Sector(surface, ringOut, ringOut + .25f, 0, Mathf.Tau, "f4f2ec", .12f);
        // An arrow between each two pads, pointing the way round (clockwise).
        for (int hour = 0; hour < 12; hour++)
        {
            float a = ClockPlans.HourAngle(hour) + Mathf.Tau / 24;
            var c = ClockPlans.OnCircle(ClockPlans.RingRadius, a);
            var along = ClockPlans.Clockwise(a);
            var side = new Vector2(along.Y, -along.X);
            Triangle(surface, c + along * 1.3f, c - along * .9f + side * 1.1f, c - along * .9f - side * 1.1f, "f4f2ec");
        }
        // The marks of the minutes, between the stones on the outside of the ring.
        for (int minute = 0; minute < 60; minute++)
        {
            if (minute % 5 == 0)
                continue;
            float a = minute * Mathf.Tau / 60;
            Sector(surface, ringOut + .7f, ringOut + 1.5f, a - .012f, a + .012f, "6b6358", .12f);
        }
        Sector(surface, 0, ClockPlans.LawnRadius, 0, Mathf.Tau, "86b35f", .1f);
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

    /// <summary>A gold patch over each pad, shown for the pad of the hour a lesson asks for.</summary>
    private void BuildGoldPads()
    {
        float ringIn = ClockPlans.RingRadius - ClockPlans.RingHalf,
            ringOut = ClockPlans.RingRadius + ClockPlans.RingHalf;
        var material = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        for (int i = 0; i < 12; i++)
        {
            var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            float a = ClockPlans.HourAngle(i);
            Sector(surface, ringIn + .4f, ringOut - .4f, a - .2f, a + .2f, "ffd23f", .16f);
            goldPads[i] = new MeshInstance3D
            {
                Name = $"GoldPad{(i == 0 ? 12 : i)}",
                Mesh = surface.Commit(),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(goldPads[i]);
        }
    }

    /// <summary>A part of a ring lying on the ground, cut into pieces of at most two metres so it follows it.</summary>
    private void Sector(SurfaceTool surface, float r0, float r1, float a0, float a1, string hex, float lift)
    {
        var color = new Color(hex).SrgbToLinear();
        int nr = Mathf.Max(1, Mathf.CeilToInt((r1 - r0) / 2));
        int na = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) * r1 / 2));
        for (int i = 0; i < nr; i++)
        for (int j = 0; j < na; j++)
        {
            float ra = Mathf.Lerp(r0, r1, i / (float)nr),
                rb = Mathf.Lerp(r0, r1, (i + 1) / (float)nr),
                aa = Mathf.Lerp(a0, a1, j / (float)na),
                ab = Mathf.Lerp(a0, a1, (j + 1) / (float)na);
            var p00 = At(ClockPlans.OnCircle(ra, aa), lift);
            var p01 = At(ClockPlans.OnCircle(ra, ab), lift);
            var p10 = At(ClockPlans.OnCircle(rb, aa), lift);
            var p11 = At(ClockPlans.OnCircle(rb, ab), lift);
            foreach (var v in new[] { p00, p10, p11, p00, p11, p01 })
            {
                surface.SetColor(color);
                surface.SetNormal(Vector3.Up);
                surface.AddVertex(v);
            }
        }
    }

    /// <summary>A rectangle of the frame lying on the ground, cut into pieces of at most two metres.</summary>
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

    private void Triangle(SurfaceTool surface, Vector2 a, Vector2 b, Vector2 c, string hex)
    {
        var color = new Color(hex).SrgbToLinear();
        foreach (var p in new[] { a, b, c })
        {
            surface.SetColor(color);
            surface.SetNormal(Vector3.Up);
            surface.AddVertex(At(p, .14f));
        }
    }

    // ---- The hedge, the stones and the arch ----

    /// <summary>A low round hedge round the plaza, open at the way in; the car cannot drive through it.</summary>
    private void BuildHedge()
    {
        float radius = ClockPlans.PlazaRadius + .9f;
        var bushes = new List<Transform3D>();
        int pieces = 72;
        for (int i = 0; i < pieces; i++)
        {
            float a = (i + .5f) * Mathf.Tau / pieces;
            var p = ClockPlans.OnCircle(radius, a);
            if (Mathf.Abs(p.X) < ClockPlans.WayHalf + .9f && p.Y < ClockPlans.Center)
                continue;
            float length = radius * Mathf.Tau / pieces + .15f;
            var foot = At(p);
            var look = new Basis(Vector3.Up, ClockPlans.Yaw(a) + Mathf.Pi / 2);
            bushes.Add(
                new Transform3D(look * Basis.FromScale(new Vector3(length, 1.1f, 1.1f)), foot + Vector3.Up * .5f)
            );
            Obstacles.Box(Solid, foot + Vector3.Up * .6f, new Vector3(length, 1.2f, 1.1f), look);
        }
        var multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = new BoxMesh(),
            InstanceCount = bushes.Count,
        };
        for (int i = 0; i < bushes.Count; i++)
            multimesh.SetInstanceTransform(i, bushes[i]);
        Solid.AddChild(
            new MultiMeshInstance3D
            {
                Name = "Hedge",
                Multimesh = multimesh,
                MaterialOverride = Art.Mat("4f8a3a"),
            }
        );
    }

    /// <summary>
    /// The stones of the numbers round the ring, each facing the ring with its number above it and as many dots on its
    /// face as the number means, and a lamp on top that lights in the first lesson; the six is the arch of the way in.
    /// </summary>
    private void BuildStones()
    {
        for (int hour = 1; hour <= 12; hour++)
        {
            // The six is the arch over the way in (BuildArch), not a stone in the way.
            if (hour == 6)
                continue;
            float a = ClockPlans.HourAngle(hour);
            var at = ClockPlans.OnCircle(ClockPlans.StoneRadius, a);
            var stone = new Node3D
            {
                Name = $"Stone{hour}",
                Position = At(at),
                Rotation = new Vector3(0, ClockPlans.Yaw(a) + Mathf.Pi, 0),
            };
            Solid.AddChild(stone);
            var lamp = new Node3D { Name = "Lamp", Visible = false };
            float lowest = Mathf.Min(Floor(at.X - 1, at.Y), Floor(at.X + 1, at.Y)) - stone.Position.Y;
            float height = 1.5f;
            Art.Block(
                stone,
                new Vector3(0, (height + lowest) / 2, 0),
                new Vector3(1.9f, height - lowest, .45f),
                "b9b0a2"
            );
            Art.Block(stone, new Vector3(0, height + .06f, 0), new Vector3(2.05f, .14f, .55f), "9d968c");
            Dots(stone, hour, new Vector3(0, .75f, .24f));
            Art.Sign(stone, new Vector3(0, height + 1.15f, 0), Number(hour), 120).Modulate = new Color("fff3c4");
            lamp.Position = new Vector3(0, height + .3f, 0);
            stone.AddChild(lamp);
            Art.Lamp(lamp, Vector3.Zero, new Vector3(.9f, .3f, .3f), "ffe37a");
            lamps[hour % 12] = lamp;
            Obstacles.Box(
                Solid,
                At(at) + Vector3.Up * .8f,
                new Vector3(2, 1.6f, .6f),
                new Basis(Vector3.Up, ClockPlans.Yaw(a))
            );
        }
    }

    /// <summary>The number of an hour as the stones show it.</summary>
    private static string Number(int hour) => hour.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>As many dots as the number means, in rows of up to four, on the face of a stone.</summary>
    private static void Dots(Node3D stone, int count, Vector3 middle)
    {
        int rows = (count + 3) / 4;
        for (int i = 0; i < count; i++)
        {
            int row = i / 4,
                inRow = Mathf.Min(4, count - row * 4);
            float x = (i % 4 - (inRow - 1) / 2f) * .38f;
            float y = ((rows - 1) / 2f - row) * .38f;
            Art.Ball(stone, middle + new Vector3(x, y, 0), new Vector3(.13f, .13f, .05f), "c0392b");
        }
    }

    /// <summary>The arch of the six over the way in: two pillars, a lintel with the plaza's name and the six on top.</summary>
    private void BuildArch()
    {
        float z = ClockPlans.Center - ClockPlans.StoneRadius;
        float half = ClockPlans.WayHalf + .5f;
        foreach (int side in new[] { -1, 1 })
        {
            var foot = At(side * half, z);
            Art.Block(Solid, foot + Vector3.Up * 1.9f, new Vector3(.7f, 4.4f, .7f), "b9b0a2");
            Art.Block(Solid, foot + Vector3.Up * 4.15f, new Vector3(.85f, .2f, .85f), "9d968c");
            Obstacles.Box(Solid, foot + Vector3.Up * 2, new Vector3(.75f, 4, .75f));
        }
        float top = Mathf.Max(Floor(-half, z), Floor(half, z)) + 4.6f;
        Art.Block(Solid, new Vector3(0, top, z), new Vector3(half * 2 + .9f, .6f, .6f), "9d968c");
        var name = Art.Sign(Solid, new Vector3(0, top + .05f, z - .35f), OutlandTexts.SignClockTower, 40);
        name.Billboard = BaseMaterial3D.BillboardModeEnum.Disabled;
        name.RotationDegrees = new Vector3(0, 180, 0);
        name.Modulate = new Color("fff5d9");
        Art.Sign(Solid, new Vector3(0, top + 1.5f, z), Number(6), 120).Modulate = new Color("fff3c4");
        // The six dots of the six on the inner face of the lintel, towards the ring.
        var lintel = new Node3D { Position = new Vector3(0, top, z) };
        Solid.AddChild(lintel);
        Dots(lintel, 6, new Vector3(0, 0, .31f));
        var lamp = new Node3D
        {
            Name = "Lamp",
            Position = new Vector3(0, .55f, 0),
            Visible = false,
        };
        lintel.AddChild(lamp);
        Art.Lamp(lamp, Vector3.Zero, new Vector3(1.4f, .25f, .25f), "ffe37a");
        lamps[6] = lamp;
    }

    // ---- The tower ----

    /// <summary>
    /// The tower in the middle of the lawn: a square body of light stone with corners of darker stone, a dial on each
    /// side, over each dial a window where a disc of the sun and the moon turns, under each dial the doors of the cuckoo,
    /// and a pointed roof with a golden ball; a box the car cannot drive through.
    /// </summary>
    private void BuildTower()
    {
        var foot = At(ClockPlans.Middle);
        var tower = new Node3D { Name = "Tower", Position = foot };
        Solid.AddChild(tower);
        float h = ClockPlans.TowerHalf;
        float low = float.MaxValue;
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
            low = Mathf.Min(low, Floor(sx * h, ClockPlans.Center + sz * h) - foot.Y);
        float bottom = low - .3f;
        const float top = 11.2f;
        Art.Block(tower, new Vector3(0, (top + bottom) / 2, 0), new Vector3(h * 2, top - bottom, h * 2), "eadfc6");
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
            Art.Block(
                tower,
                new Vector3(sx * (h - .15f), (top + bottom) / 2, sz * (h - .15f)),
                new Vector3(.42f, top - bottom, .42f),
                "b9a58a"
            );
        Art.Block(tower, new Vector3(0, top + .15f, 0), new Vector3(h * 2 + .5f, .3f, h * 2 + .5f), "9d968c");
        var roof = new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = 0,
                BottomRadius = h * 1.62f,
                Height = 3.6f,
                RadialSegments = 4,
                Rings = 1,
            },
            Position = new Vector3(0, top + 2.1f, 0),
            RotationDegrees = new Vector3(0, 45, 0),
            MaterialOverride = Art.Mat("a33a2e"),
        };
        tower.AddChild(roof);
        Art.Ball(tower, new Vector3(0, top + 4.05f, 0), Vector3.One * .28f, "e6b43c");
        for (int side = 0; side < 4; side++)
        {
            var face = new Node3D { Name = $"Face{side}", Rotation = new Vector3(0, side * Mathf.Pi / 2, 0) };
            tower.AddChild(face);
            dials.Add(ClockModels.Dial(face, new Vector3(0, 7.4f, h + .05f), 1.55f, "6b4424"));
            BuildSkyWindow(face, new Vector3(0, 9.7f, h));
            BuildCuckoo(face, new Vector3(0, 4.9f, h));
            // A door at the foot of the tower and two small windows.
            Art.Block(face, new Vector3(0, 1.1f, h + .03f), new Vector3(1.1f, 2.2f, .06f), "7a5536");
            foreach (int x in new[] { -1, 1 })
                Art.Window(face, new Vector3(x * 1.1f, 3.2f, h + .03f), new Vector3(.5f, .7f, .06f), "f4f1e6");
        }
        Obstacles.Box(Solid, foot + Vector3.Up * 3, new Vector3(h * 2 + .3f, 6, h * 2 + .3f));
    }

    /// <summary>
    /// A round window over a dial where a disc turns once a day: the sun on one side and the moon with stars on the other,
    /// so the half over the green hill shows the sun rising, high at noon, setting and the moon at night.
    /// </summary>
    private void BuildSkyWindow(Node3D face, Vector3 center)
    {
        var frame = Art.Cylinder(face, center + new Vector3(0, 0, .02f), 1.05f, 1.05f, .08f, "6b4424");
        frame.RotationDegrees = new Vector3(90, 0, 0);
        var sky = Art.Cylinder(face, center + new Vector3(0, 0, .06f), .95f, .95f, .04f, "8cc8ec");
        sky.RotationDegrees = new Vector3(90, 0, 0);
        var disc = new Node3D { Name = "SkyDisc", Position = center + new Vector3(0, 0, .1f) };
        face.AddChild(disc);
        // The sun is on top at noon; the disc turns the other way round the clock (sunrise on the left, as seen).
        Art.Ball(disc, new Vector3(0, .58f, 0), new Vector3(.26f, .26f, .05f), "ffc93a");
        for (int ray = 0; ray < 8; ray++)
        {
            float a = ray * Mathf.Tau / 8;
            var r = Art.Block(
                disc,
                new Vector3(Mathf.Sin(a) * .38f, .58f + Mathf.Cos(a) * .38f, 0),
                new Vector3(.05f, .12f, .03f),
                "ffb52e"
            );
            r.Rotation = new Vector3(0, 0, -a);
        }
        Art.Ball(disc, new Vector3(0, -.58f, 0), new Vector3(.22f, .22f, .05f), "f4efd6");
        Art.Ball(disc, new Vector3(.1f, -.52f, .02f), new Vector3(.18f, .18f, .05f), "2b3a66");
        foreach (var star in new[] { new Vector2(-.4f, -.3f), new Vector2(.42f, -.35f), new Vector2(-.15f, -.82f) })
            Art.Ball(disc, new Vector3(star.X, star.Y, 0), Vector3.One * .05f, "fff6b8");
        // The night half of the disc is dark blue behind the moon.
        Art.Ball(disc, new Vector3(0, -.45f, -.015f), new Vector3(.85f, .45f, .01f), "2b3a66");
        // The green hill covers the lower half: what is under it is below the horizon.
        Art.Block(face, center + new Vector3(0, -.52f, .2f), new Vector3(2.1f, 1.05f, .06f), "5d9a48");
        skyDiscs.Add(disc);
    }

    /// <summary>The little house of the cuckoo under a dial: a roof, a balcony, two doors and the bird behind them.</summary>
    private void BuildCuckoo(Node3D face, Vector3 center)
    {
        var house = new Node3D { Name = "CuckooHouse", Position = center };
        face.AddChild(house);
        Art.Block(house, new Vector3(0, 0, .05f), new Vector3(1.1f, 1, .1f), "4a2f1c");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(house, new Vector3(side * .36f, .62f, .25f), new Vector3(.85f, .08f, .5f), "a33a2e");
            roof.RotationDegrees = new Vector3(0, 0, -side * 30);
        }
        Art.Block(house, new Vector3(0, -.55f, .35f), new Vector3(1, .07f, .55f), "7a5536");
        var bird = ClockModels.CuckooBird(house);
        bird.SetMeta("open", 0f);
        bird.Position = new Vector3(0, 0, -.25f);
        var doors = new Node3D[2];
        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            var hinge = new Node3D
            {
                Name = side < 0 ? "DoorLeft" : "DoorRight",
                Position = new Vector3(side * .42f, 0, .13f),
            };
            house.AddChild(hinge);
            Art.Block(hinge, new Vector3(-side * .21f, 0, 0), new Vector3(.42f, .82f, .05f), "c08a4f");
            Art.Ball(hinge, new Vector3(-side * .36f, 0, .04f), Vector3.One * .04f, "e6b43c");
            doors[i] = hinge;
        }
        cuckoos.Add((bird, doors[0], doors[1]));
    }

    // ---- The workshop, the hands and the flag ----

    /// <summary>
    /// The clockmaker's workshop beside the way in: a little wooden house whose wall towards the way has four hooks, where
    /// the stopped clocks hang once they go again.
    /// </summary>
    private void BuildWorkshop()
    {
        var c = ClockPlans.Workshop;
        var foot = At(c);
        var house = new Node3D
        {
            Name = "Workshop",
            Position = foot,
            Rotation = new Vector3(0, -Mathf.Pi / 2, 0),
        };
        Solid.AddChild(house);
        float low = Mathf.Min(Floor(c.X - 2, c.Y - 2), Floor(c.X + 2, c.Y + 2)) - foot.Y;
        Art.Block(house, new Vector3(0, (2.6f + low) / 2, 0), new Vector3(4.6f, 2.6f - low, 3.2f), "c9955a");
        foreach (int side in new[] { -1, 1 })
        {
            var roof = Art.Block(house, new Vector3(side * 1.25f, 3.05f, 0), new Vector3(2.9f, .18f, 3.8f), "6b4424");
            roof.RotationDegrees = new Vector3(0, 0, -side * 25);
        }
        Art.Block(house, new Vector3(0, 2.95f, 0), new Vector3(3.9f, .8f, 3.1f), "c9955a");
        for (int i = 0; i < workshopClocks.Length; i++)
        {
            var hook = new Vector3(-1.65f + i * 1.1f, 1.6f, 1.62f);
            Art.Ball(house, hook + new Vector3(0, .62f, 0), Vector3.One * .05f, "2a2c30");
            workshopClocks[i] = ClockModels.WallClock(Site.Hours[i]);
            workshopClocks[i].Name = $"FixedClock{i}";
            workshopClocks[i].Position = hook;
            workshopClocks[i].Scale = Vector3.One * .8f;
            workshopClocks[i].Visible = false;
            house.AddChild(workshopClocks[i]);
        }
        Obstacles.Box(Solid, foot + Vector3.Up * 1.4f, new Vector3(3.3f, 2.8f, 4.7f));
    }

    /// <summary>
    /// The two hands on the lawn: the golden hour hand, short and broad, that follows the car round the ring, and the blue
    /// minute hand, long and thin, that always points to twelve, for a whole hour.
    /// </summary>
    private void BuildGroundHands()
    {
        float from = ClockPlans.TowerHalf + .4f;
        float hourTo = ClockPlans.LawnRadius - 1.2f,
            minuteTo = ClockPlans.LawnRadius - .2f;
        AddChild(carHand);
        carHand.AddChild(Arrow(from, hourTo, 1.1f, "ffc93a", true));
        AddChild(minuteHand);
        minuteHand.AddChild(Arrow(from, minuteTo, .55f, "2f6fc4", false));
        PointHand(minuteHand, 0);
    }

    /// <summary>A flat hand along local +Z from <paramref name="from"/> to <paramref name="to"/> with a pointed tip.</summary>
    private static MeshInstance3D Arrow(float from, float to, float width, string color, bool glow)
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        float tip = to - width * 1.4f;
        Vector3[] points =
        {
            new(-width / 2, 0, from),
            new(width / 2, 0, from),
            new(width / 2, 0, tip),
            new(-width / 2, 0, from),
            new(width / 2, 0, tip),
            new(-width / 2, 0, tip),
            new(-width * 1.05f, 0, tip),
            new(width * 1.05f, 0, tip),
            new(0, 0, to),
        };
        foreach (var p in points)
        {
            surface.SetNormal(Vector3.Up);
            surface.AddVertex(p);
        }
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color(color),
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        if (glow)
        {
            material.EmissionEnabled = true;
            material.Emission = new Color(color);
            material.EmissionEnergyMultiplier = .6f;
        }
        return new MeshInstance3D
        {
            Mesh = surface.Commit(),
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    /// <summary>Turns a hand on the lawn to an angle and tilts it so that both its ends lie just over the ground.</summary>
    private void PointHand(Node3D hand, float angle)
    {
        float from = ClockPlans.TowerHalf + .4f,
            to = ClockPlans.LawnRadius - .2f;
        var a = ClockPlans.OnCircle(from, angle);
        var b = ClockPlans.OnCircle(to, angle);
        float ha = Floor(a.X, a.Y),
            hb = Floor(b.X, b.Y);
        float pitch = Mathf.Atan2(hb - ha, to - from);
        var middle = ClockPlans.Middle;
        // The hand's own +Z runs from the middle; its foot is lifted so that the part at the tower lies at ha.
        float footY = ha - from * Mathf.Tan(pitch) + .3f;
        hand.Position = new Vector3(middle.X, footY, middle.Y);
        hand.Rotation = new Vector3(-pitch, ClockPlans.Yaw(angle), 0);
    }

    /// <summary>A pole on the workshop with a green flag and a golden clock: the full card.</summary>
    private void BuildFlag()
    {
        var c = ClockPlans.Workshop + new Vector2(2.7f, -1.8f);
        flag.Position = At(c);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(.95f, 0, 0), new Vector3(1.9f, 1.2f, .04f), "3f9a52");
        var face = Art.Cylinder(cloth, new Vector3(.95f, 0, .03f), .4f, .4f, .03f, "ffd23f");
        face.RotationDegrees = new Vector3(90, 0, 0);
        Art.Block(cloth, new Vector3(.95f, .14f, .06f), new Vector3(.05f, .3f, .02f), "2a2c30");
        Art.Block(cloth, new Vector3(1.05f, 0, .06f), new Vector3(.22f, .05f, .02f), "2a2c30");
    }
}
