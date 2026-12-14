using System.Collections.Generic;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// The ants' meadow for two (<c>docs/DUO_PLAN.md</c>): a meadow behind a fence of twigs with a wide gate under a red arch;
/// two grids of big round leaves numbered 0 to 10 with their dots, the left one rimmed blue for Tik (the first car) and
/// the right one orange for Tak (the second); a board between them that shows the numbers of the round; the anthill at
/// the far end with the ants before it; a pile of logs in the middle; and, beside the road some way off, the ants' store,
/// where the logs carried by the two cars lie. A leaf glows red when a lesson wants it. The node stands at
/// <see cref="DuoSite.Road"/>, turned by <see cref="DuoSite.Yaw"/>, so its frame is the meadow's (X across, Z along).
/// </summary>
public partial class DuoMeadow : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly MeshInstance3D[] tikGlows = new MeshInstance3D[DuoPlans.Numbers];
    private readonly MeshInstance3D[] takGlows = new MeshInstance3D[DuoPlans.Numbers];
    private readonly MeshInstance3D[] tikMarks = new MeshInstance3D[DuoPlans.Numbers];
    private readonly MeshInstance3D[] takMarks = new MeshInstance3D[DuoPlans.Numbers];
    private readonly Node3D pile = new() { Name = "LogPile" };
    private readonly Node3D log = new()
    {
        Name = "CarriedLog",
        TopLevel = true,
        Visible = false,
    };
    private readonly Node3D store = new() { Name = "AntStore", TopLevel = true };
    private readonly List<Node3D> stored = new();
    private readonly Node3D flag = new() { Name = "CardFlag", Visible = false };
    private Label3D board = null!;
    private HashSet<(bool Tik, int Number)> glowing = new();
    private float time;

    internal DuoSite Site { get; }

    /// <summary>The fence, the arch, the board, the anthill and the store, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The stamps of the card, for the little ant (<see cref="DuoPlans.Lessons"/> bring him).</summary>
    internal int Stamps { get; set; }

    /// <summary>The little ant Zrnko, who follows the second car once the card is full; the game moves him.</summary>
    internal Node3D SecondPet { get; } = new() { Name = "AntZrnko", TopLevel = true };

    internal bool FlagShown => flag.Visible;

    /// <summary>The leaves that glow red now, and what the board says, for the checks.</summary>
    internal IReadOnlyCollection<(bool Tik, int Number)> Glowing => glowing;

    internal string BoardText => board.Text;

    /// <summary>Whether the log lies across the two cars, and how many logs lie in the store, for the checks.</summary>
    internal bool LogCarried { get; private set; }

    internal int StoredLogs { get; private set; }

    internal DuoMeadow(DuoSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "DuoMeadow";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildFence();
        BuildLeaves();
        BuildBoard();
        BuildAnthill();
        BuildPile();
        BuildFlag();
        AddChild(log);
        Art.Log(log, Vector3.Zero, Vector3.Right, .32f, 1, "8a5a32");
        AddChild(store);
        BuildStore();
        AddChild(SecondPet);
        AntModel.Build(SecondPet, DuoPlans.TakColor);
        var seat = site.Local(DuoPlans.SecondPetSpot);
        SecondPet.Position = ground.At(seat.X, seat.Z);
        SecondPet.Rotation = new Vector3(0, site.Yaw + Mathf.Pi, 0);
    }

    /// <summary>Height above the node of the ground under a point of the meadow's frame.</summary>
    internal float Floor(float x, float z)
    {
        var p = Position + basis * new Vector3(x, 0, z);
        return ground.Height(p.X, p.Z) - Position.Y;
    }

    private Vector3 At(float x, float z, float lift = 0) => new(x, Floor(x, z) + lift, z);

    private Vector3 At(Vector2 p, float lift = 0) => At(p.X, p.Y, lift);

    /// <summary>A point of the meadow's frame in the world, on the ground.</summary>
    internal Vector3 WorldAt(Vector2 p, float lift = 0) => Position + basis * At(p.X, p.Y, lift);

    // ---- What the lessons show ----

    /// <summary>The leaves that glow red, and the leaves the two cars stand on now (-1 for none).</summary>
    internal void ShowLeaves(IEnumerable<(bool Tik, int Number)> lit, int tikOn, int takOn)
    {
        glowing = new HashSet<(bool, int)>(lit);
        for (int n = 0; n < DuoPlans.Numbers; n++)
        {
            tikGlows[n].Visible = glowing.Contains((true, n));
            takGlows[n].Visible = glowing.Contains((false, n));
            tikMarks[n].Visible = n == tikOn;
            takMarks[n].Visible = n == takOn;
        }
    }

    /// <summary>What the board between the grids says.</summary>
    internal void ShowBoard(string text)
    {
        if (board.Text != text)
            board.Text = text;
    }

    /// <summary>The log across the roofs of the two cars (<paramref name="tikRoof"/>, <paramref name="takRoof"/>).</summary>
    internal void CarryLog(Vector3 tikRoof, Vector3 takRoof)
    {
        log.Visible = true;
        LogCarried = true;
        var along = takRoof - tikRoof;
        float length = along.Length() + 1.6f;
        log.GlobalPosition = (tikRoof + takRoof) / 2;
        if (along.LengthSquared() > .01f)
            log.GlobalBasis =
                new Basis(new Quaternion(Vector3.Right, along.Normalized()))
                * Basis.FromScale(new Vector3(length, 1, 1));
    }

    /// <summary>The log lying on the ground where it slid down, or none (null).</summary>
    internal void LayLog(Vector3? at)
    {
        LogCarried = false;
        log.Visible = at != null;
        if (at is not { } p)
            return;
        log.GlobalPosition = ground.At(p.X, p.Z, .32f);
        log.GlobalBasis = new Basis(Vector3.Up, Site.Yaw + Mathf.Pi / 2) * Basis.FromScale(new Vector3(6, 1, 1));
    }

    /// <summary>The logs left on the pile before the anthill.</summary>
    internal void ShowPile(int left)
    {
        pile.Visible = left > 0;
        int i = 0;
        foreach (var child in pile.GetChildren())
            if (child is Node3D piece)
                piece.Visible = i++ < left;
    }

    /// <summary>How many logs lie in the store.</summary>
    internal void ShowStore(int logs)
    {
        StoredLogs = Mathf.Clamp(logs, 0, stored.Count);
        for (int i = 0; i < stored.Count; i++)
            stored[i].Visible = i < StoredLogs;
    }

    internal void SetComplete(bool complete) => flag.Visible = complete;

    internal void Tick(float delta)
    {
        time += delta;
        float pulse = .55f + .35f * Mathf.Sin(time * 5);
        foreach (var glow in tikGlows)
            if (glow.Visible)
                glow.Transparency = 1 - pulse;
        foreach (var glow in takGlows)
            if (glow.Visible)
                glow.Transparency = 1 - pulse;
    }

    // ---- Building ----

    private void BuildFence()
    {
        const float A = DuoPlans.FenceAcross;
        void Run(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 3));
            for (int i = 0; i <= count; i++)
            {
                var p = from.Lerp(to, i / (float)count);
                Art.Cylinder(Solid, At(p, .6f), .1f, .12f, 1.2f, "7a5434");
            }
            GroundRun.Boxes(
                Solid,
                At,
                from,
                to,
                count,
                new[] { .45f, .95f },
                new Vector2(.08f, .1f),
                "9b7046",
                new Vector2(.35f, 1.2f)
            );
        }
        Run(new(-A, DuoPlans.FenceNear), new(-DuoPlans.GateHalf, DuoPlans.FenceNear));
        Run(new(DuoPlans.GateHalf, DuoPlans.FenceNear), new(A, DuoPlans.FenceNear));
        Run(new(-A, DuoPlans.FenceNear), new(-A, DuoPlans.FenceFar));
        Run(new(A, DuoPlans.FenceNear), new(A, DuoPlans.FenceFar));
        Run(new(-A, DuoPlans.FenceFar), new(A, DuoPlans.FenceFar));
        // The red arch of the gate with two little cars on it, one blue and one orange.
        foreach (int side in new[] { -1, 1 })
            Art.Block(
                Solid,
                At(side * (DuoPlans.GateHalf + .3f), DuoPlans.FenceNear, 2.4f),
                new(.5f, 4.8f, .5f),
                DuoPlans.Red
            );
        var beam = At(0, DuoPlans.FenceNear, 4.9f);
        Art.Block(Solid, beam, new(DuoPlans.GateHalf * 2 + 1.2f, .5f, .5f), DuoPlans.Red);
        foreach (var (x, color) in new[] { (1.3f, DuoPlans.TikColor), (-1.3f, DuoPlans.TakColor) })
        {
            var car = beam + new Vector3(x, .55f, 0);
            Art.Block(Solid, car, new(1.6f, .5f, .7f), color);
            Art.Block(Solid, car + new Vector3(0, .38f, 0), new(.9f, .32f, .6f), color);
            foreach (float wheel in new[] { -.5f, .5f })
                Art.Cylinder(Solid, car + new Vector3(wheel, -.25f, -.36f), .18f, .18f, .1f, "2a2c30").RotationDegrees =
                    new(90, 0, 0);
        }
    }

    private void BuildLeaves()
    {
        var glowMaterial = new StandardMaterial3D
        {
            AlbedoColor = new Color(DuoPlans.Red).SrgbToLinear(),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        foreach (bool tik in new[] { true, false })
            for (int n = 0; n < DuoPlans.Numbers; n++)
            {
                var p = DuoPlans.Leaf(tik, n);
                string rim = tik ? DuoPlans.TikColor : DuoPlans.TakColor;
                // The leaf lies on the slope of the ground, not level, which would sink it on the uphill side.
                var pad = new Node3D
                {
                    Name = $"Leaf{(tik ? "Tik" : "Tak")}{n}",
                    Position = At(p),
                    Basis = GroundTilt.At(Floor, p, DuoPlans.LeafRadius * .8f),
                };
                AddChild(pad);
                var leaf = Art.Cylinder(pad, new(0, .1f, 0), DuoPlans.LeafRadius, DuoPlans.LeafRadius, .1f, "6fb84f");
                leaf.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                var edge = Art.Mesh(
                    pad,
                    new TorusMesh { InnerRadius = DuoPlans.LeafRadius - .2f, OuterRadius = DuoPlans.LeafRadius + .1f },
                    new(0, .14f, 0),
                    new Vector3(1, .3f, 1),
                    rim
                );
                edge.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                Art.Block(pad, new(0, .17f, 0), new Vector3(.12f, .02f, DuoPlans.LeafRadius * 1.6f), "4f8f38");
                var glow = Art.Cylinder(
                    pad,
                    new(0, .2f, 0),
                    DuoPlans.LeafRadius + .1f,
                    DuoPlans.LeafRadius + .1f,
                    .06f,
                    DuoPlans.Red
                );
                glow.MaterialOverride = glowMaterial;
                glow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                glow.Visible = false;
                var mark = Art.Mesh(
                    pad,
                    new TorusMesh
                    {
                        InnerRadius = DuoPlans.LeafRadius + .15f,
                        OuterRadius = DuoPlans.LeafRadius + .45f,
                    },
                    new(0, .2f, 0),
                    new Vector3(1, .4f, 1),
                    rim
                );
                mark.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                mark.Visible = false;
                (tik ? tikGlows : takGlows)[n] = glow;
                (tik ? tikMarks : takMarks)[n] = mark;
                var number = Art.Sign(this, At(p, 2.2f), n.ToString(), 90);
                number.Modulate = new Color(rim).Lightened(.35f);
                var dots = Art.Sign(this, At(p, 1.1f), DuoPlans.Dots(n), 30);
                dots.Modulate = new Color("fff5d9");
            }
    }

    private void BuildBoard()
    {
        var b = DuoPlans.BoardSpot;
        foreach (int side in new[] { -1, 1 })
            Art.Cylinder(Solid, At(b.X + side * 2.6f, b.Y, 1.6f), .14f, .14f, 3.2f, "7a5434");
        Art.Block(Solid, At(b, 2.6f), new Vector3(5.8f, 2.4f, .2f), "6b4a2e");
        Art.Block(Solid, At(b.X, b.Y - .12f, 2.6f), new Vector3(5.3f, 2f, .05f), "2f4a3a");
        Obstacles.Box(Solid, At(b, 1.5f), new Vector3(5.8f, 3, .4f));
        board = new Label3D
        {
            Name = "DuoBoard",
            Text = "",
            FontSize = 120,
            PixelSize = .012f,
            OutlineSize = 10,
            OutlineModulate = new Color("1a1410"),
            Modulate = new Color("fff5d9"),
            Position = At(b.X, b.Y - .2f, 2.6f),
            // The text faces the gate: the label's front is its +Z, turned to the gate's -Z.
            Rotation = new Vector3(0, Mathf.Pi, 0),
            Layers = Art.SignLayer,
        };
        AddChild(board);
    }

    private void BuildAnthill()
    {
        var a = DuoPlans.Anthill;
        float r = DuoPlans.AnthillRadius;
        Art.Cylinder(Solid, At(a, 2.6f), r, .8f, 5.4f, "8a5f38");
        Art.Ball(Solid, At(a, 5.2f), new Vector3(1.3f, .8f, 1.3f), "8a5f38");
        // Needles and twigs on it, and the dark doors of the ants.
        var random = new RandomNumberGenerator { Seed = 4417 };
        for (int i = 0; i < 26; i++)
        {
            float angle = random.Randf() * Mathf.Tau,
                h = random.RandfRange(.4f, 4.6f);
            float radius = Mathf.Lerp(r, .9f, h / 5.4f) + .05f;
            var twig = Art.Block(
                Solid,
                At(a.X + Mathf.Sin(angle) * radius, a.Y + Mathf.Cos(angle) * radius, h),
                new Vector3(.08f, .08f, .8f),
                i % 2 == 0 ? "6b4a2e" : "a77a50"
            );
            twig.Rotation = new Vector3(random.RandfRange(-.8f, .8f), angle, 0);
        }
        foreach (var (angle, h) in new[] { (Mathf.Pi, .5f), (Mathf.Pi - .6f, 2.2f), (Mathf.Pi + .7f, 1.4f) })
        {
            float radius = Mathf.Lerp(r, .9f, h / 5.4f) - .1f;
            Art.Ball(
                Solid,
                At(a.X + Mathf.Sin(angle) * radius, a.Y + Mathf.Cos(angle) * radius, h + .3f),
                new Vector3(.45f, .5f, .3f),
                "2a1c14"
            );
        }
        Obstacles.Box(Solid, At(a, 2.5f), new Vector3(r * 1.5f, 5, r * 1.5f));
    }

    private void BuildPile()
    {
        AddChild(pile);
        pile.Position = At(DuoPlans.LogPile);
        for (int i = 0; i < DuoPlans.Logs; i++)
        {
            // Two logs side by side and the third on them; the top one is taken first.
            float x = i == 2 ? 0 : (i - .5f) * .7f,
                y = i == 2 ? .85f : .32f;
            Art.Log(pile, new Vector3(x, y, 0), Vector3.Back, .32f, 6, "8a5a32");
        }
    }

    /// <summary>The store stands apart from the meadow and gets its outline once the meadow is in the tree.</summary>
    internal void OutlineStore() => Art.Outline(store, .025f, .3f);

    private void BuildStore()
    {
        var at = ground.At(Site.Store.X, Site.Store.Z);
        store.Position = at;
        store.Rotation = new Vector3(0, Site.Yaw, 0);
        // A roof of leaves on four sticks over a bed of needles, and a red flag.
        Art.Cylinder(store, new Vector3(0, .08f, 0), 3.4f, 3.6f, .16f, "a77a50");
        foreach (int sx in new[] { -1, 1 })
        foreach (int sz in new[] { -1, 1 })
            Art.Cylinder(store, new Vector3(sx * 2.4f, 1.5f, sz * 1.6f), .1f, .1f, 3, "7a5434");
        Art.Cylinder(store, new Vector3(0, 3.1f, 0), 3.4f, .5f, .9f, "4f8f38");
        Art.Cylinder(store, new Vector3(3.2f, 2.2f, 0), .06f, .06f, 4.4f, "d9d6cf");
        Art.Block(store, new Vector3(3.2f, 3.9f, .6f), new Vector3(.04f, .8f, 1.2f), DuoPlans.Red);
        for (int i = 0; i < DuoPlans.Logs; i++)
        {
            var piece = new Node3D { Name = $"StoredLog{i}", Visible = false };
            store.AddChild(piece);
            float x = i == 2 ? 0 : (i - .5f) * .7f;
            Art.Log(piece, new Vector3(x, i == 2 ? .85f : .32f, 0), Vector3.Right, .32f, 4, "8a5a32");
            stored.Add(piece);
        }
    }

    private void BuildFlag()
    {
        flag.Position = At(DuoPlans.GateHalf + 1.5f, DuoPlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, .3f, .95f), new Vector3(.04f, .6f, 1.9f), DuoPlans.TikColor);
        Art.Block(cloth, new Vector3(0, -.3f, .95f), new Vector3(.04f, .6f, 1.9f), DuoPlans.TakColor);
    }
}
