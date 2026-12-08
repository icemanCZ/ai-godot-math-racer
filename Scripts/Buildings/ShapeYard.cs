using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Graphics;
using MathRacer.Valley;

namespace MathRacer.Buildings;

/// <summary>
/// A sound of the shape yard. None is a recorded or generated sound: the game's voice says each one, as a child would
/// say it (a knock "ťuk ťuk", skittles falling "bum").
/// </summary>
internal enum ShapeSound
{
    Knock,
    Roll,
    Crash,
    Drop,
    Through,
}

/// <summary>
/// The shape yard of the giraffe crane driver (<c>docs/SHAPES_PLAN.md</c>): a paved yard behind a fence with a wide gate;
/// along the left fence the store, six shelves under little roofs with a solid on each and four crates of little cubes;
/// in the middle the board of nine cells with the giraffe behind it; along the right fence the ramp with its skittles
/// (<see cref="ShapeRamp"/>), the paint pad with its prints and the wall with the holes (<see cref="ShapeWall"/>); along
/// the far fence nine posts; in front of the board three golden circles for the turns; outside, by the road, the
/// hedgehogs' plot, where their house stands once it is built. Every place the car stops at is a pad that can glow gold.
/// The ground is not levelled. The node stands at <see cref="ShapeYardSite.Road"/>, turned by
/// <see cref="ShapeYardSite.Yaw"/>, so its frame is the yard's (X across, Z along).
/// </summary>
public partial class ShapeYard : Node3D
{
    private readonly Terrain ground;
    private readonly Basis basis;
    private readonly Dictionary<ShapeSpot, MeshInstance3D> glows = new();
    private readonly MeshInstance3D[] circleGlows = new MeshInstance3D[3];
    private readonly Node3D[] cells = new Node3D[ShapePlans.Cells];
    private readonly string[] cellKeys = new string[ShapePlans.Cells];
    private readonly float[] cellDrop = new float[ShapePlans.Cells];
    private readonly Node3D[] posts = new Node3D[ShapePlans.Posts];
    private readonly string[] postKeys = new string[ShapePlans.Posts];
    private readonly Node3D prints = new() { Name = "Prints" };
    private readonly Node3D flag = new() { Name = "CardFlag", Visible = false };
    private readonly Node3D house = new() { Name = "HedgehogHouse", Visible = false };
    private readonly Node3D hedgehogsWaiting = new() { Name = "HedgehogsWaiting" };
    private readonly Node3D hedgehogsHome = new() { Name = "HedgehogsHome", Visible = false };
    private string printKey = "";
    private float time;
    private float blink;
    private ShapeSpot? blinkSpot;
    private HashSet<ShapeSpot> glowing = new();
    private int? glowingCircle;

    internal ShapeYardSite Site { get; }

    internal ShapeRamp Ramp { get; }

    internal ShapeWall Wall { get; }

    /// <summary>Says a sound of the yard aloud; the game sets it.</summary>
    internal Action<ShapeSound>? Sounded { get; set; }

    /// <summary>The fence, the shelves, the ramp, the wall and the posts, which get the drawn outline.</summary>
    internal Node3D Solid { get; } = new() { Name = "Solid" };

    /// <summary>The giraffe, who stands behind the board.</summary>
    internal Character? Crane { get; set; }

    /// <summary>The stamps of the card, for the calf (<see cref="ShapePlans.Lessons"/> bring her).</summary>
    internal int Stamps { get; set; }

    internal bool FlagShown => flag.Visible;

    /// <summary>Whether the hedgehogs' house stands.</summary>
    internal bool HouseBuilt => house.Visible;

    /// <summary>The spots that glow gold now, for the checks.</summary>
    internal IReadOnlyCollection<ShapeSpot> Glowing => glowing;

    internal int? GlowingCircle => glowingCircle;

    /// <summary>How many pieces were set down on the board, for the checks.</summary>
    internal int Drops { get; private set; }

    internal ShapeYard(ShapeYardSite site, Terrain ground)
    {
        Site = site;
        this.ground = ground;
        Name = "ShapeYard";
        Position = ground.At(site.Road.X, site.Road.Z);
        Rotation = new Vector3(0, site.Yaw, 0);
        basis = new Basis(Vector3.Up, site.Yaw);
        AddChild(Solid);
        BuildPaint();
        BuildGlows();
        BuildFence();
        BuildStore();
        BuildBoard();
        Ramp = new ShapeRamp(Floor, Solid);
        AddChild(Ramp);
        Ramp.Sounded = sound => Sounded?.Invoke(sound);
        Wall = new ShapeWall(Floor, Solid);
        AddChild(Wall);
        AddChild(prints);
        BuildPosts();
        BuildPlot();
        BuildFlag();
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

    // ---- What the lessons show ----

    /// <summary>The pads that glow gold, and the golden circle of a turn, or none.</summary>
    internal void Glow(IEnumerable<ShapeSpot> spots, int? circle)
    {
        glowing = spots.ToHashSet();
        glowingCircle = circle;
    }

    /// <summary>A pad blinks gold for a moment: the one wanted, after a stop at another.</summary>
    internal void Blink(ShapeSpot spot)
    {
        blinkSpot = spot;
        blink = 2.4f;
    }

    /// <summary>A knock: a piece that does not go where the car stopped.</summary>
    internal void Knock() => Sounded?.Invoke(ShapeSound.Knock);

    internal void SetComplete(bool complete) => flag.Visible = complete;

    /// <summary>The hedgehogs' house stands and they live in it, or they still wait under their leaves.</summary>
    internal void SetHouse(bool built)
    {
        house.Visible = built;
        hedgehogsHome.Visible = built;
        hedgehogsWaiting.Visible = !built;
    }

    /// <summary>
    /// Shows the stacks of the board's cells (an empty board when null), each from the bottom up; a piece just added
    /// drops in from above.
    /// </summary>
    internal void ShowBoard(IReadOnlyList<ShapePiece>[]? board)
    {
        for (int i = 0; i < ShapePlans.Cells; i++)
        {
            string key = board == null ? "" : string.Join(",", board[i].Select(piece => piece.Code));
            if (key == cellKeys[i])
                continue;
            bool grew = cellKeys[i] != null && key.Length > cellKeys[i].Length && key.StartsWith(cellKeys[i]);
            cellKeys[i] = key;
            foreach (var child in cells[i].GetChildren())
            {
                cells[i].RemoveChild(child);
                child.QueueFree();
            }
            if (board == null || board[i].Count == 0)
                continue;
            var stack = ShapeSolids.Stack(board[i]);
            cells[i].AddChild(stack);
            Art.Outline(stack, .02f);
            if (grew)
            {
                cellDrop[i] = 1;
                Drops++;
                Sounded?.Invoke(ShapeSound.Drop);
            }
        }
    }

    /// <summary>Shows the pieces on the posts.</summary>
    internal void ShowPosts(ShapePiece?[] pieces)
    {
        for (int i = 0; i < ShapePlans.Posts; i++)
        {
            var piece = i < pieces.Length ? pieces[i] : null;
            string key = piece?.Code.ToString() ?? "";
            if (key == postKeys[i])
                continue;
            postKeys[i] = key;
            foreach (var child in posts[i].GetChildren())
            {
                posts[i].RemoveChild(child);
                child.QueueFree();
            }
            if (piece is not { } shown)
                continue;
            var model = ShapeSolids.Piece(shown, .7f);
            posts[i].AddChild(model);
            Art.Outline(model, .02f);
        }
    }

    /// <summary>Shows the prints on the ground beside the paint pad, the last four.</summary>
    internal void ShowPrints(IReadOnlyList<ShapeSolid> solids)
    {
        string key = string.Join(",", solids);
        if (key == printKey)
            return;
        printKey = key;
        foreach (var child in prints.GetChildren())
        {
            prints.RemoveChild(child);
            child.QueueFree();
        }
        for (int i = 0; i < solids.Count && i < 4; i++)
        {
            var spot = ShapePlans.PrintSpot(i);
            var print = ShapeSolids.Print(
                ShapePlans.Print(solids[i]),
                ShapePlans.Hex(ShapePlans.ShelfColor(solids[i])),
                1.3f
            );
            print.Position = At(spot, .1f);
            prints.AddChild(print);
        }
    }

    internal void Tick(float delta)
    {
        time += delta;
        Ramp.Tick(delta);
        Wall.Tick(delta);
        if (blink > 0)
            blink = Mathf.Max(0, blink - delta);
        foreach (var (spot, glow) in glows)
        {
            bool blinking = blink > 0 && blinkSpot == spot && Mathf.PosMod(blink * 3, 1) < .5f;
            glow.Visible = glowing.Contains(spot) || blinking;
        }
        for (int i = 0; i < circleGlows.Length; i++)
            circleGlows[i].Visible = glowingCircle == i && Mathf.PosMod(time * 1.5f, 1) < .75f;
        for (int i = 0; i < ShapePlans.Cells; i++)
        {
            if (cellDrop[i] <= 0)
                continue;
            cellDrop[i] = Mathf.Max(0, cellDrop[i] - delta * 2.5f);
            // The top piece comes down from the giraffe's mouth: only it moves, the stack under it stands.
            if (cells[i].GetChildCount() > 0 && cells[i].GetChild(0) is Node3D stack && stack.GetChildCount() > 0)
                if (stack.GetChild(stack.GetChildCount() - 1) is Node3D top)
                    top.Position = new Vector3(
                        0,
                        ShapeSolids.StackHeight(TopLess(i)) + cellDrop[i] * cellDrop[i] * 4,
                        0
                    );
        }
    }

    /// <summary>The pieces of a cell but its top, as they stand drawn.</summary>
    private List<ShapePiece> TopLess(int cell)
    {
        var codes = cellKeys[cell].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
        if (codes.Count > 0)
            codes.RemoveAt(codes.Count - 1);
        return codes.Select(code => ShapePiece.FromCode(code)!.Value).ToList();
    }

    // ---- The paint on the ground ----

    /// <summary>
    /// The paving of the yard and of the way in, a pad of the colour of its solid in front of each shelf, the board's
    /// cells in two shades, the pads of the ramp, the paint, the holes and the posts, and the white rings of the circles:
    /// one mesh with a colour per vertex, each layer a little above the one under it.
    /// </summary>
    private void BuildPaint()
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        const float A = ShapePlans.FenceAcross;
        Rect(surface, -A, ShapePlans.FenceNear, A, ShapePlans.FenceFar, "cfc8b8", .03f);
        Rect(surface, -ShapePlans.GateHalf, 2.5f, ShapePlans.GateHalf, ShapePlans.FenceNear, "cfc8b8", .03f);
        for (int i = 0; i < ShapePlans.Shelves; i++)
        {
            var color =
                i < ShapePlans.FirstBin
                    ? ShapePlans.Hex(ShapePlans.ShelfColor(ShapePlans.Solids[i]))
                    : ShapePlans.Hex(ShapePlans.BinColors[i - ShapePlans.FirstBin]);
            Pad(
                surface,
                ShapePlans.ShelfPad(i),
                ShapePlans.PadHalf,
                new Color(color).Lerp(new Color("cfc8b8"), .45f).ToHtml(false)
            );
        }
        // The board: a frame of boards and its cells in two shades, like a chessboard.
        var b = ShapePlans.Board;
        float half = ShapePlans.CellStep * 1.5f + .3f;
        Rect(surface, b.X - half, b.Y - half, b.X + half, b.Y + half, "8a5a32", .05f);
        for (int i = 0; i < ShapePlans.Cells; i++)
        {
            var c = ShapePlans.CellPad(i);
            float h = ShapePlans.CellStep / 2 - .1f;
            Rect(surface, c.X - h, c.Y - h, c.X + h, c.Y + h, i % 2 == 0 ? "f2e6c9" : "e2cfa4", .07f);
        }
        Pad(surface, ShapePlans.RampPad, ShapePlans.PadHalf, "e2a35e");
        Pad(surface, ShapePlans.PrintPad, ShapePlans.PadHalf, "fbfbf7");
        Rect(surface, -16.2f, 20.6f, -14.2f, 28.2f, "f4f0e6", .05f);
        foreach (var hole in Enum.GetValues<ShapeHole>())
            Pad(surface, ShapePlans.HolePad(hole), ShapePlans.PadHalf, "d9c7a6");
        for (int i = 0; i < ShapePlans.Posts; i++)
            Pad(surface, ShapePlans.PostPad(i), ShapePlans.PostPadHalf, "c9d6e2");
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
        foreach (var circle in ShapePlans.Circles)
        {
            var ring = Art.Mesh(
                this,
                new TorusMesh { InnerRadius = ShapePlans.CircleRadius - .25f, OuterRadius = ShapePlans.CircleRadius },
                At(circle, .06f),
                new Vector3(1, .15f, 1),
                "fbfbf7"
            );
            ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    private void Pad(SurfaceTool surface, Vector2 pad, Vector2 h, string color)
    {
        Rect(surface, pad.X - h.X, pad.Y - h.Y, pad.X + h.X, pad.Y + h.Y, "f4f2ec", .06f);
        Rect(surface, pad.X - h.X + .2f, pad.Y - h.Y + .2f, pad.X + h.X - .2f, pad.Y + h.Y - .2f, color, .08f);
    }

    /// <summary>A rectangle of the frame lying on the ground, cut into pieces of at most two metres.</summary>
    private void Rect(SurfaceTool surface, float x0, float z0, float x1, float z1, string hex, float lift)
    {
        var color = new Color(hex).SrgbToLinear();
        // The layers stand well apart and above the ground, which bulges between the corners of the pieces on a slope
        // and would show through the paint, as close layers fight each other from far away.
        lift = .06f + lift * 3;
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

    /// <summary>A gold patch over each pad and each circle, shown for those a lesson wants.</summary>
    private void BuildGlows()
    {
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color("ffd23f").SrgbToLinear() with { A = .75f },
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        void Patch(ShapeSpot spot, Vector2 at, Vector2 half)
        {
            var glow = new MeshInstance3D
            {
                Name = $"Glow{spot.Kind}{spot.Index}",
                Mesh = new BoxMesh { Size = new Vector3(half.X * 2, .05f, half.Y * 2) },
                Position = At(at, .16f),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(glow);
            glows[spot] = glow;
        }
        for (int i = 0; i < ShapePlans.Shelves; i++)
            Patch(new(ShapeSpotKind.Shelf, i), ShapePlans.ShelfPad(i), ShapePlans.PadHalf);
        for (int i = 0; i < ShapePlans.Cells; i++)
            Patch(new(ShapeSpotKind.Cell, i), ShapePlans.CellPad(i), ShapePlans.CellHalf);
        Patch(new(ShapeSpotKind.Ramp), ShapePlans.RampPad, ShapePlans.PadHalf);
        Patch(new(ShapeSpotKind.Print), ShapePlans.PrintPad, ShapePlans.PadHalf);
        foreach (var hole in Enum.GetValues<ShapeHole>())
            Patch(new(ShapeSpotKind.Hole, (int)hole), ShapePlans.HolePad(hole), ShapePlans.PadHalf);
        for (int i = 0; i < ShapePlans.Posts; i++)
            Patch(new(ShapeSpotKind.Post, i), ShapePlans.PostPad(i), ShapePlans.PostPadHalf);
        for (int i = 0; i < circleGlows.Length; i++)
        {
            var glow = new MeshInstance3D
            {
                Name = $"GlowCircle{i}",
                Mesh = new TorusMesh
                {
                    InnerRadius = ShapePlans.CircleRadius - .6f,
                    OuterRadius = ShapePlans.CircleRadius + .2f,
                },
                Position = At(ShapePlans.Circles[i], .12f),
                Scale = new Vector3(1, .2f, 1),
                MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Visible = false,
            };
            AddChild(glow);
            circleGlows[i] = glow;
        }
    }

    // ---- The fence, the store, the board, the posts, the plot and the flag ----

    /// <summary>A white fence with blue rails round the yard, open at the gate; the car cannot drive through it.</summary>
    private void BuildFence()
    {
        const float A = ShapePlans.FenceAcross;
        void Run(Vector2 from, Vector2 to)
        {
            float length = from.DistanceTo(to);
            int count = Mathf.Max(1, Mathf.CeilToInt(length / 3));
            for (int i = 0; i <= count; i++)
            {
                var p = from.Lerp(to, i / (float)count);
                Art.Block(Solid, At(p, .7f), new Vector3(.18f, 1.4f, .18f), "f4f2ec");
            }
            var d = to - from;
            float yaw = Mathf.Atan2(d.X, d.Y);
            var middle = (from + to) / 2;
            foreach (float h in new[] { .55f, 1.15f })
            {
                var rail = Art.Block(Solid, At(middle, h), new Vector3(.08f, .14f, length), "3a74d8");
                rail.Rotation = new Vector3(0, yaw, 0);
            }
            Obstacles.Box(Solid, At(middle, .7f), new Vector3(.4f, 1.4f, length), new Basis(Vector3.Up, yaw));
        }
        Run(new(-A, ShapePlans.FenceNear), new(-ShapePlans.GateHalf, ShapePlans.FenceNear));
        Run(new(ShapePlans.GateHalf, ShapePlans.FenceNear), new(A, ShapePlans.FenceNear));
        Run(new(-A, ShapePlans.FenceNear), new(-A, ShapePlans.FenceFar));
        Run(new(A, ShapePlans.FenceNear), new(A, ShapePlans.FenceFar));
        Run(new(-A, ShapePlans.FenceFar), new(A, ShapePlans.FenceFar));
        // The gate's two posts with a crane's hook hanging from a beam between them.
        foreach (int side in new[] { -1, 1 })
            Art.Block(
                Solid,
                At(side * (ShapePlans.GateHalf + .3f), ShapePlans.FenceNear, 2.5f),
                new(.5f, 5, .5f),
                "f2c933"
            );
        var beamAt = At(0, ShapePlans.FenceNear, 5);
        Art.Block(Solid, beamAt, new(ShapePlans.GateHalf * 2 + 1.2f, .45f, .45f), "f2c933");
        for (int i = 0; i < 7; i++)
            Art.Block(
                Solid,
                beamAt + new Vector3(-ShapePlans.GateHalf + i * ShapePlans.GateHalf / 3, 0, -.24f),
                new(.9f, .4f, .02f),
                i % 2 == 0 ? "2a2c30" : "f2c933"
            );
    }

    /// <summary>
    /// The store along the left fence: a shelf under a little roof for each solid, its solid standing on it, and a crate
    /// for the little cubes of each of four colours, heaped with them.
    /// </summary>
    private void BuildStore()
    {
        for (int i = 0; i < ShapePlans.Shelves; i++)
        {
            var at = ShapePlans.Shelf(i);
            var stand = new Node3D { Name = $"Shelf{i}", Position = At(at) };
            Solid.AddChild(stand);
            if (i < ShapePlans.FirstBin)
            {
                Art.Block(stand, new(0, .5f, 0), new(2.6f, 1, 3.4f), "c98a4b");
                foreach (int side in new[] { -1, 1 })
                    Art.Block(stand, new(.9f, 2.2f, side * 1.5f), new(.16f, 4.4f, .16f), "8a5a32");
                var roof = Art.Block(stand, new(.6f, 4.45f, 0), new(2.4f, .16f, 3.8f), "d8352a");
                roof.Rotation = new Vector3(0, 0, -.18f);
                var piece = ShapeSolids.Piece(ShapePlans.ShelfPiece(ShapePlans.Solids[i]));
                piece.Position = new Vector3(-.2f, 1, 0);
                stand.AddChild(piece);
            }
            else
            {
                var color = ShapePlans.BinColors[i - ShapePlans.FirstBin];
                Art.Block(stand, new(0, .55f, 0), new(2.6f, 1.1f, 3.4f), "8a5a32");
                Art.Block(stand, new(0, 1.12f, 0), new(2.3f, .06f, 3.1f), "5e3d22");
                for (int k = 0; k < 9; k++)
                {
                    var cube = ShapeSolids.Piece(new ShapePiece(ShapeSolid.Cube, color), .4f);
                    cube.Position = new Vector3(-.7f + (k % 3) * .7f, 1.15f + (k % 2) * .3f, -1 + (k / 3) * 1);
                    cube.RotationDegrees = new Vector3(0, k * 23, 0);
                    stand.AddChild(cube);
                }
            }
            Obstacles.Box(Solid, At(at, 1), new Vector3(2.6f, 2, 3.4f));
        }
    }

    /// <summary>The nodes that hold the stacks of the board's cells.</summary>
    private void BuildBoard()
    {
        for (int i = 0; i < ShapePlans.Cells; i++)
        {
            cells[i] = new Node3D { Name = $"Cell{i}", Position = At(ShapePlans.CellPad(i), .1f) };
            AddChild(cells[i]);
        }
    }

    /// <summary>Nine posts along the far fence with a plate on each, where the pieces of a row stand.</summary>
    private void BuildPosts()
    {
        for (int i = 0; i < ShapePlans.Posts; i++)
        {
            var at = ShapePlans.PostAt(i);
            Art.Cylinder(Solid, At(at, .6f), .18f, .18f, 1.2f, "8a5a32");
            Art.Cylinder(Solid, At(at, 1.25f), .95f, .95f, .1f, "f2e6c9");
            posts[i] = new Node3D { Name = $"Post{i}", Position = At(at, 1.3f) };
            AddChild(posts[i]);
            Obstacles.Box(Solid, At(at, .6f), new Vector3(.4f, 1.2f, .4f));
        }
    }

    /// <summary>
    /// The hedgehogs' plot by the road: a little fence round a bare patch, where the family waits under a heap of leaves
    /// until their house stands (the shapes of the last lesson, small), and then sits in front of it.
    /// </summary>
    private void BuildPlot()
    {
        var plot = new Node3D { Name = "HedgehogPlot", Position = At(ShapePlans.HousePlot) };
        AddChild(plot);
        foreach (var (x, z) in new[] { (-2.4f, -1.6f), (2.4f, -1.6f), (-2.4f, 1.6f), (2.4f, 1.6f) })
            Art.Block(plot, new(x, .35f, z), new(.12f, .7f, .12f), "f4f2ec");
        foreach (int side in new[] { -1, 1 })
        {
            Art.Block(plot, new(0, .45f, side * 1.6f), new(4.8f, .08f, .06f), "f4f2ec");
            Art.Block(plot, new(side * 2.4f, .45f, 0), new(.06f, .08f, 3.2f), "f4f2ec");
        }
        Art.Block(plot, new(0, .03f, 0), new(4.6f, .06f, 3), "8a6a45");
        plot.AddChild(hedgehogsWaiting);
        for (int i = 0; i < 5; i++)
            Art.Ball(
                hedgehogsWaiting,
                new(-.6f + i * .3f, .25f, .3f + (i % 2) * .2f),
                new(.6f, .4f, .5f),
                i % 2 == 0 ? "c98a4b" : "d9a44a"
            );
        plot.AddChild(house);
        var target = ShapePlans.HouseTarget();
        for (int i = 0; i < 3; i++)
        {
            var stack = ShapeSolids.Stack(target[ShapePlans.CellAt(1, i)], .6f);
            stack.Position = new Vector3((1 - i) * 1.05f, .05f, .2f);
            house.AddChild(stack);
        }
        // A door and a round window on the house, and the family in front of it, facing the road.
        Art.Block(house, new(0, .4f, -.3f), new(.4f, .7f, .04f), "6b3f1f");
        Art.Cylinder(house, new(1.05f, .55f, -.3f), .18f, .18f, .04f, "bfe3f5").RotationDegrees = new(90, 0, 0);
        plot.AddChild(hedgehogsHome);
        float[] sizes = { .55f, .5f, .32f, .3f };
        for (int i = 0; i < sizes.Length; i++)
        {
            var animal = RescueModels.Animal(hedgehogsHome, RescueAnimal.Hedgehog, sizes[i]);
            animal.Position = new Vector3(-1.3f + i * .85f, 0, -1);
            animal.Rotation = new Vector3(0, Mathf.Pi, 0);
        }
        // Under the leaves, the family's noses show.
        for (int i = 0; i < 2; i++)
        {
            var animal = RescueModels.Animal(hedgehogsWaiting, RescueAnimal.Hedgehog, .35f);
            animal.Position = new Vector3(-.4f + i * .8f, 0, -.4f);
            animal.Rotation = new Vector3(0, Mathf.Pi, 0);
        }
    }

    /// <summary>A pole at the gate with a yellow flag and a cube on it: the full card.</summary>
    private void BuildFlag()
    {
        flag.Position = At(ShapePlans.GateHalf + 1.5f, ShapePlans.FenceNear + 1);
        AddChild(flag);
        Art.Cylinder(flag, new Vector3(0, 3.5f, 0), .07f, .05f, 7, "d9d6cf");
        var cloth = new Node3D { Position = new Vector3(0, 6.3f, 0) };
        flag.AddChild(cloth);
        Art.Block(cloth, new Vector3(0, 0, .95f), new Vector3(.04f, 1.2f, 1.9f), "f2c933");
        Art.Block(cloth, new Vector3(.03f, 0, .95f), new Vector3(.03f, .6f, .6f), "e0433a");
    }
}
