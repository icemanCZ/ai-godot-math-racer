using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The collection yard of the raccoon dustman (<c>docs/RECYCLING_PLAN.md</c>): a fence with a wide gate under an arch
/// that shows the seven colours, a gravel loop shaped like a U round a grass island, and seven containers with lids, each
/// with a pad of its colour in the lane in front of it (<see cref="RecyclingPlans"/>). The three containers of the second
/// row are under a tarp until the row opens. A golden arrow over a pad leads to the container of a thing carried for the
/// first time, the right container blinks after a mistake, a lid opens when a load is tipped in, and beside each container
/// stands what was made of its waste once two loads are in it (<see cref="RecyclingProducts"/>). The node stands at
/// <see cref="RecyclingSite.Road"/>, turned by <see cref="RecyclingSite.Yaw"/>, so its frame is the yard's.
/// </summary>
public partial class RecyclingYard : Node3D
{
    /// <summary>How long a lid stays open after a load went in (s).</summary>
    private const float LidSeconds = 1.8f;

    /// <summary>How long a thing of the mixed bag flies from the trailer into its container (s).</summary>
    private const float ThrowSeconds = .8f;

    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Node3D[] lids = new Node3D[RecyclingPlans.Slots];
    private readonly float[] lidOpen = new float[RecyclingPlans.Slots];
    private readonly MeshInstance3D[] glows = new MeshInstance3D[RecyclingPlans.Slots];
    private readonly Node3D[] tarps = new Node3D[RecyclingPlans.Slots];
    private readonly Node3D[] products = new Node3D[RecyclingPlans.Slots];
    private readonly Node3D arrow = new() { Name = "PadArrow", Visible = false };
    private readonly Node3D rowTwoPads = new() { Name = "RowTwoPads" };
    private readonly Node3D rowTwoClosed = new() { Name = "RowTwoClosed" };
    private readonly List<(Node3D Thing, Vector3 From, Vector3 To, float Time)> flying = new();
    private readonly AudioStreamPlayer clink;
    private readonly AudioStreamPlayer buzz;
    private float time;

    internal RecyclingSite Site { get; }

    /// <summary>The fence, the gate, the containers and the things made of waste, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The raccoon, who stands beside the gate.</summary>
    internal Character? Recycler { get; set; }

    /// <summary>The stamps of the eco card and the cup, for the raccoon cub (all fifteen bring it).</summary>
    internal int Stamps { get; set; }

    /// <summary>Whether the second row is open (its tarps are off).</summary>
    internal bool RowTwoOpen { get; private set; }

    /// <summary>The kind whose pad the golden arrow points at, or null.</summary>
    internal WasteKind? GuidedTo { get; private set; }

    /// <summary>The kind whose container blinks after a mistake, or null.</summary>
    internal WasteKind? Blinking { get; private set; }

    /// <summary>How many times a load went into its container, and how many times a lid stayed shut, for the checks.</summary>
    internal int Clinks { get; private set; }

    internal int Buzzes { get; private set; }

    internal RecyclingYard(RecyclingSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "RecyclingYard";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildFence();
        BuildGate();
        BuildPaint();
        for (int kind = 0; kind < RecyclingPlans.Slots; kind++)
            BuildContainer((WasteKind)kind, site.Slots[kind]);
        BuildArrow();
        clink = new AudioStreamPlayer
        {
            Name = "Clink",
            Stream = MakeTone(new[] { 880f, 1320f }, .5f, false),
            VolumeDb = -6,
        };
        AddChild(clink);
        buzz = new AudioStreamPlayer
        {
            Name = "Buzz",
            Stream = MakeTone(new[] { 150f }, .45f, true),
            VolumeDb = -10,
        };
        AddChild(buzz);
        SetRowTwoOpen(false);
    }

    /// <summary>Height above the node of the ground under a point of the yard's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the yard's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What happens in the yard ----

    /// <summary>Takes the tarps off the second row, or puts them back on (a load of an older save).</summary>
    internal void SetRowTwoOpen(bool open)
    {
        RowTwoOpen = open;
        for (int kind = RecyclingPlans.RowOneKinds; kind < RecyclingPlans.Slots; kind++)
            tarps[Site.Slots[kind]].Visible = !open;
        rowTwoPads.Visible = open;
        rowTwoClosed.Visible = !open;
    }

    /// <summary>Shows or hides what was made of a kind's waste beside its container.</summary>
    internal void ShowProduct(WasteKind kind, bool shown) => products[Site.Slots[(int)kind]].Visible = shown;

    internal bool ProductShown(WasteKind kind) => products[Site.Slots[(int)kind]].Visible;

    /// <summary>Puts the golden arrow over the pad of a kind's container, or takes it away with null.</summary>
    internal void GuideTo(WasteKind? kind)
    {
        GuidedTo = kind;
        arrow.Visible = kind != null;
        if (kind is { } shown)
            arrow.Position = At(RecyclingPlans.Pad(Site.Slots[(int)shown]), 2.2f);
    }

    /// <summary>Lets a kind's container blink after a mistake, or stops it with null.</summary>
    internal void Blink(WasteKind? kind)
    {
        Blinking = kind;
        foreach (var glow in glows)
            glow.Visible = false;
    }

    /// <summary>A load went in: the lid of the kind's container opens for a moment and the yard chimes.</summary>
    internal void Accept(WasteKind kind)
    {
        Clinks++;
        lidOpen[Site.Slots[(int)kind]] = LidSeconds;
        clink.Play();
        if (Blinking == kind)
            Blink(null);
    }

    /// <summary>A load stopped at a container where it does not belong: the lid stays shut and the yard buzzes.</summary>
    internal void Refuse()
    {
        Buzzes++;
        buzz.Play();
    }

    /// <summary>A thing of the mixed bag flies from the trailer into the container of its kind.</summary>
    internal void Throw(WasteKind kind, int item, Vector3 from)
    {
        var thing = WasteModels.Heap(kind, item);
        thing.Scale = Vector3.One * .45f;
        AddChild(thing);
        var local = basis.Inverse() * (from - Position);
        var to = At(RecyclingPlans.Container(Site.Slots[(int)kind]), RecyclingPlans.ContainerSize.Y + .3f);
        thing.Position = local;
        flying.Add((thing, local, to, 0));
        lidOpen[Site.Slots[(int)kind]] = LidSeconds;
    }

    /// <summary>The lids, the blinking container, the golden arrow and the things in the air move on.</summary>
    internal void Tick(float delta)
    {
        time += delta;
        for (int slot = 0; slot < RecyclingPlans.Slots; slot++)
        {
            float target = lidOpen[slot] > 0 ? 1.25f : 0;
            lidOpen[slot] = Mathf.Max(0, lidOpen[slot] - delta);
            var lid = lids[slot];
            float side = slot < RecyclingPlans.RowOneKinds ? 1 : -1;
            float angle = Mathf.Lerp(lid.Rotation.Z, side * target, Mathf.Min(1, delta * 6));
            lid.Rotation = new Vector3(0, 0, angle);
        }
        if (Blinking is { } blinking)
            glows[Site.Slots[(int)blinking]].Visible = Mathf.PosMod(time, .6f) < .36f;
        if (arrow.Visible)
        {
            var pad = RecyclingPlans.Pad(Site.Slots[(int)GuidedTo!.Value]);
            arrow.Position = At(pad, 2.2f + .35f * Mathf.Sin(time * 4));
            arrow.Rotation = new Vector3(0, time * 1.5f, 0);
        }
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            var (thing, from, to, t) = flying[i];
            t += delta / ThrowSeconds;
            if (t >= 1)
            {
                thing.QueueFree();
                flying.RemoveAt(i);
                continue;
            }
            thing.Position = from.Lerp(to, t) + Vector3.Up * Mathf.Sin(t * Mathf.Pi) * 2.5f;
            thing.Rotation = new Vector3(t * 6, t * 3, 0);
            flying[i] = (thing, from, to, t);
        }
    }

    // ---- The fence and the gate ----

    /// <summary>A green fence with two white rails round the yard, open at the gate; the car cannot drive through it.</summary>
    private void BuildFence()
    {
        float x = RecyclingPlans.FenceAcross,
            near = RecyclingPlans.FenceNear,
            far = RecyclingPlans.FenceFar,
            gate = RecyclingPlans.GateHalf;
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
                posts.Add(new Transform3D(Basis.FromScale(new(.14f, 1.5f, .14f)), At(p, .65f)));
            }
            for (int i = 0; i < pieces; i++)
            {
                var a = At(from.Lerp(to, i / (float)pieces));
                var b = At(from.Lerp(to, (i + 1) / (float)pieces));
                var along = b - a;
                var look = Basis.LookingAt(along.Normalized(), Vector3.Up);
                foreach (float y in new[] { .5f, 1.1f })
                    rails.Add(
                        new Transform3D(
                            look * Basis.FromScale(new(.08f, .12f, along.Length() + .05f)),
                            (a + b) / 2 + Vector3.Up * y
                        )
                    );
                Obstacles.Box(Solid, (a + b) / 2 + Vector3.Up * .75f, new(.3f, 1.5f, along.Length()), look);
            }
        }
        Solid.AddChild(Many("FencePosts", posts, "3f7a4a"));
        Solid.AddChild(Many("FenceRails", rails, "f4f1e6"));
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

    /// <summary>Two green pillars at the gate and an arch over it with the seven colours of the containers on it.</summary>
    private void BuildGate()
    {
        float z = RecyclingPlans.FenceNear,
            half = RecyclingPlans.GateHalf + .4f;
        foreach (int side in new[] { -1, 1 })
        {
            var foot = At(side * half, z);
            Art.Block(Solid, foot + Vector3.Up * 2.4f, new(.6f, 4.8f, .6f), "3f7a4a");
            Art.Ball(Solid, foot + Vector3.Up * 5, Vector3.One * .7f, "f2c230");
            Obstacles.Box(Solid, foot + Vector3.Up * 2.4f, new(.6f, 4.8f, .6f));
        }
        float top = Mathf.Max(Floor(-half, z), Floor(half, z)) + 4.6f;
        Art.Block(Solid, new(0, top, z), new(half * 2 + .6f, .5f, .4f), "3f7a4a");
        var board = new Node3D { Name = "GateColours", Position = new(0, top + .85f, z) };
        Solid.AddChild(board);
        Art.Block(board, Vector3.Zero, new(8.2f, 1.3f, .14f), "f4f1e6");
        for (int kind = 0; kind < RecyclingPlans.Slots; kind++)
        {
            float x = -3.3f + kind * 1.1f;
            foreach (int face in new[] { -1, 1 })
                Art.Block(board, new(x, 0, face * .08f), new(.85f, .85f, .04f), RecyclingPlans.Kinds[kind].Color);
        }
    }

    // ---- The gravel, the island and the pads ----

    /// <summary>The gravel of the loop, the grass island and the coloured pads with white borders, on the ground.</summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        float x = RecyclingPlans.FenceAcross,
            gate = RecyclingPlans.GateHalf;
        Rect(surface, -x, RecyclingPlans.FenceNear, x, RecyclingPlans.FenceFar, "b5ad9c", .05f);
        Rect(surface, -gate, RecyclingPlans.ZoneAlongMin + 1, gate, RecyclingPlans.FenceNear, "b5ad9c", .05f);
        var island = RecyclingPlans.Island;
        Rect(surface, island.Position.X, island.Position.Y, island.End.X, island.End.Y, "86b35f", .09f);
        // The lane lines: a white edge on the grass side of each lane, so the loop reads as a road.
        foreach (int side in new[] { -1, 1 })
        {
            float edge = side * (RecyclingPlans.Lane + RecyclingPlans.HalfLane);
            Rect(
                surface,
                edge - .1f,
                RecyclingPlans.FenceNear + 1,
                edge + .1f,
                RecyclingPlans.FenceFar - 6,
                "f4f2ec",
                .1f
            );
        }
        AddPaint(this, "Paint", surface);
        var one = new SurfaceTool();
        one.Begin(Mesh.PrimitiveType.Triangles);
        var two = new SurfaceTool();
        two.Begin(Mesh.PrimitiveType.Triangles);
        var closed = new SurfaceTool();
        closed.Begin(Mesh.PrimitiveType.Triangles);
        for (int kind = 0; kind < RecyclingPlans.Slots; kind++)
        {
            int slot = Site.Slots[kind];
            var pad = RecyclingPlans.Pad(slot);
            var half = RecyclingPlans.PadHalf;
            bool rowTwo = kind >= RecyclingPlans.RowOneKinds;
            var target = rowTwo ? two : one;
            Rect(target, pad.X - half.X, pad.Y - half.Y, pad.X + half.X, pad.Y + half.Y, "f4f2ec", .14f);
            Rect(
                target,
                pad.X - half.X + .2f,
                pad.Y - half.Y + .2f,
                pad.X + half.X - .2f,
                pad.Y + half.Y - .2f,
                RecyclingPlans.Kinds[kind].Color,
                .16f
            );
            if (rowTwo)
                Rect(closed, pad.X - half.X, pad.Y - half.Y, pad.X + half.X, pad.Y + half.Y, "8f8a80", .14f);
        }
        AddPaint(this, "Pads", one);
        AddChild(rowTwoPads);
        AddPaint(rowTwoPads, "PadsTwo", two);
        AddChild(rowTwoClosed);
        AddPaint(rowTwoClosed, "PadsClosed", closed);
    }

    private static void AddPaint(Node3D parent, string name, SurfaceTool surface) =>
        parent.AddChild(
            new MeshInstance3D
            {
                Name = name,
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

    // ---- The containers ----

    /// <summary>
    /// A container of a kind's colour on four small wheels, its lid hinged on the outer side so that it opens towards the
    /// lane, a glowing rim that blinks after a mistake, a tarp over it while its row is shut and, beside it, what is made of
    /// its waste.
    /// </summary>
    private void BuildContainer(WasteKind kind, int slot)
    {
        var spec = RecyclingPlans.Of(kind);
        var middle = RecyclingPlans.Container(slot);
        var size = RecyclingPlans.ContainerSize;
        float side = slot < RecyclingPlans.RowOneKinds ? 1 : -1;
        float floor = Mathf.Max(
            Mathf.Max(Floor(middle.X - 1, middle.Y - 1.3f), Floor(middle.X + 1, middle.Y + 1.3f)),
            Floor(middle.X, middle.Y)
        );
        var box = new Node3D { Name = $"Container{kind}", Position = new(middle.X, floor, middle.Y) };
        Solid.AddChild(box);
        string rim = kind == WasteKind.Clothes ? "9aa0a6" : "3a3d42";
        Art.Block(box, new(0, .25f + size.Y / 2, 0), size, spec.Color);
        Art.Block(box, new(0, .25f + size.Y * .78f, 0), new(size.X + .04f, .14f, size.Z + .04f), rim);
        foreach (float dx in new[] { -.7f, .7f })
        foreach (float dz in new[] { -1, 1 })
            Art.Cylinder(box, new(dx, .14f, dz), .14f, .14f, .12f, "2a2c30").RotationDegrees = new(0, 0, 90);
        Obstacles.Box(Solid, new(middle.X, floor + 1, middle.Y), new(size.X, 2, size.Z));
        // The lid, hinged along the outer top edge.
        var hinge = new Node3D { Name = "Lid", Position = new(-side * size.X / 2, .25f + size.Y + .02f, 0) };
        box.AddChild(hinge);
        Art.Block(hinge, new(side * size.X / 2, .05f, 0), new(size.X + .1f, .1f, size.Z + .1f), spec.Color);
        Art.Block(hinge, new(side * (size.X - .05f), .05f, 0), new(.12f, .14f, .8f), rim);
        lids[slot] = hinge;
        var glow = Art.Lamp(box, new(0, .25f + size.Y + .2f, 0), new(size.X + .3f, .12f, size.Z + .3f), "fff3a0");
        glow.Visible = false;
        glows[slot] = glow;
        // The tarp of a row that is still shut: a dark green sheet over the container, tied down at the corners.
        var tarp = new Node3D { Name = "Tarp", Position = box.Position };
        Solid.AddChild(tarp);
        Art.Block(tarp, new(0, .25f + size.Y / 2 + .1f, 0), size + new Vector3(.2f, .3f, .2f), "4d5e3a");
        Art.Ball(tarp, new(0, size.Y + .55f, 0), new(size.X + .2f, .5f, size.Z + .2f), "56683f");
        tarp.Visible = false;
        tarps[slot] = tarp;
        var spot = RecyclingPlans.Product(slot);
        var product = RecyclingProducts.Build(kind);
        product.Name = $"Product{kind}";
        product.Position = At(spot);
        product.Rotation = new Vector3(0, side > 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2, 0);
        product.Visible = false;
        Solid.AddChild(product);
        products[slot] = product;
    }

    /// <summary>The golden arrow that hovers over a pad and points down at it, turning slowly.</summary>
    private void BuildArrow()
    {
        AddChild(arrow);
        var gold = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f"),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var shaft = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new(.35f, 1.1f, .35f) },
            Position = new(0, .9f, 0),
            MaterialOverride = gold,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        var head = new MeshInstance3D
        {
            Mesh = new CylinderMesh
            {
                TopRadius = .75f,
                BottomRadius = 0,
                Height = .9f,
                RadialSegments = 12,
            },
            Position = new(0, 0, 0),
            MaterialOverride = gold,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        arrow.AddChild(shaft);
        arrow.AddChild(head);
    }

    // ---- Sounds ----

    /// <summary>
    /// A short sound made for this yard (never shared in a static field, <c>docs/LESSONS.md</c>): a bright chime of the
    /// given notes one after another, or a low buzz.
    /// </summary>
    private static AudioStreamWav MakeTone(float[] notes, float seconds, bool rough)
    {
        const int rate = 22050;
        int samples = (int)(rate * seconds);
        var data = new byte[samples * 2];
        float phase = 0;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            int note = Math.Min(notes.Length - 1, (int)(t / seconds * notes.Length));
            phase += MathF.Tau * notes[note] / rate;
            float local = t - note * seconds / notes.Length;
            float envelope = rough
                ? MathF.Min(1, t / .02f) * MathF.Min(1, (seconds - t) / .08f)
                : MathF.Min(1, local / .01f) * MathF.Exp(-local * 7);
            float wave = rough
                ? MathF.Sign(MathF.Sin(phase)) * .5f + MathF.Sin(phase * 2) * .2f
                : MathF.Sin(phase) * .7f + MathF.Sin(phase * 3) * .15f;
            short s = (short)(Math.Clamp(wave * envelope, -1, 1) * .45f * short.MaxValue);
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
