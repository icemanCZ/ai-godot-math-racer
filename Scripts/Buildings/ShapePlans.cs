using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The solids of the shape yard (saved by number in the free building, never renumbered).</summary>
internal enum ShapeSolid
{
    /// <summary>Krychle: all its sides the same, a die.</summary>
    Cube,

    /// <summary>Kvádr, standing up: a box.</summary>
    Block,

    /// <summary>Koule: no corner at all, a ball.</summary>
    Ball,

    /// <summary>Válec: round and flat at both ends, a tin.</summary>
    Cylinder,

    /// <summary>Kužel: round with a point, an ice-cream cone.</summary>
    Cone,

    /// <summary>Střecha, a triangular prism: a tent.</summary>
    Roof,
}

/// <summary>The colours of the pieces (saved by number in the free building, never renumbered).</summary>
internal enum ShapeColor
{
    Red,
    Blue,
    Yellow,
    Green,
    Orange,
    Purple,
}

/// <summary>A piece of the yard: a solid of a colour.</summary>
internal readonly record struct ShapePiece(ShapeSolid Solid, ShapeColor Color)
{
    /// <summary>The number a piece is saved as.</summary>
    public int Code => (int)Solid * 8 + (int)Color;

    public static ShapePiece? FromCode(int code)
    {
        int solid = code / 8,
            color = code % 8;
        if (code < 0 || solid > (int)ShapeSolid.Roof || color > (int)ShapeColor.Purple)
            return null;
        return new ShapePiece((ShapeSolid)solid, (ShapeColor)color);
    }
}

/// <summary>The eight lessons of the shape yard, in the order of the stamps of the builder's card (saved by number).</summary>
internal enum ShapeLessonKind
{
    /// <summary>The store: the names of the solids, a shelf at a time.</summary>
    Store,

    /// <summary>What rolls: the solids let go on the ramp, and the skittles.</summary>
    Rolling,

    /// <summary>Prints and holes: the face a solid leaves, and the wall with four holes.</summary>
    Holes,

    /// <summary>On, under, beside, in front of and behind: building as the giraffe says.</summary>
    Places,

    /// <summary>Left and right: turns at the golden circles, then left and right of a solid on the board.</summary>
    LeftRight,

    /// <summary>Patterns: the row on the posts carried on.</summary>
    Patterns,

    /// <summary>Towers by a plan: as many cubes as the plan says, then as many as a picture shows.</summary>
    Towers,

    /// <summary>The house for the hedgehogs: the big build without help.</summary>
    House,

    /// <summary>Free building on the board, once the card is full. It has no stamp.</summary>
    Free,
}

/// <summary>Where a piece goes against the solid in the middle of the board.</summary>
internal enum ShapeRelation
{
    On,
    Under,
    Beside,
    Front,
    Behind,
    Left,
    Right,
}

/// <summary>The four holes of the wall, in their order along it.</summary>
internal enum ShapeHole
{
    Circle,
    Square,
    Triangle,
    Rectangle,
}

/// <summary>A place of the yard where the car stops.</summary>
internal enum ShapeSpotKind
{
    None,
    Shelf,
    Cell,
    Ramp,
    Print,
    Hole,
    Post,
}

internal readonly record struct ShapeSpot(ShapeSpotKind Kind, int Index = 0);

/// <summary>What a task of a lesson asks.</summary>
internal enum ShapeTaskKind
{
    /// <summary>Stop at the shelf of <see cref="ShapeTask.Solid"/>.</summary>
    Shelf,

    /// <summary>Let <see cref="ShapeTask.Solid"/> go on the ramp.</summary>
    Try,

    /// <summary>Knock the skittles down with anything that rolls.</summary>
    Knock,

    /// <summary>Print <see cref="ShapeTask.Solid"/> on the paint pad.</summary>
    Print,

    /// <summary>Push a solid through <see cref="ShapeTask.Hole"/>.</summary>
    Hole,

    /// <summary>Put <see cref="ShapeTask.Solid"/> <see cref="ShapeTask.Relation"/> the solid in the middle of the board.</summary>
    Place,

    /// <summary>Drive through golden circle <see cref="ShapeTask.Circle"/> and turn to <see cref="ShapeTask.Left"/>.</summary>
    Turn,

    /// <summary>Carry the row of the posts on: <see cref="ShapeTask.Row"/> wants the next piece at <see cref="ShapeTask.Post"/>.</summary>
    Pattern,

    /// <summary>Build the towers of <see cref="ShapeTask.Heights"/>, from a plan with numbers or from a picture.</summary>
    Plan,

    /// <summary>Build the house of <see cref="ShapePlans.HouseTarget"/> and drive to see the hedgehogs move in.</summary>
    Build,
}

/// <summary>One task of a lesson; which fields count depends on <see cref="Kind"/>.</summary>
internal sealed record ShapeTask(ShapeTaskKind Kind)
{
    public ShapeSolid Solid { get; init; }

    public ShapeColor Color { get; init; }

    /// <summary>Whether the colour counts (the cubes of a row of colours), not only the solid.</summary>
    public bool ByColor { get; init; }

    public ShapeRelation Relation { get; init; }

    public ShapeHole Hole { get; init; }

    public int Circle { get; init; }

    /// <summary>A turn to the left, or to the right.</summary>
    public bool Left { get; init; }

    /// <summary>The row of the posts (<see cref="ShapePlans.Rows"/>) and the post that waits.</summary>
    public int Row { get; init; }

    public int Post { get; init; }

    /// <summary>The towers wanted, cubes on each of the nine cells.</summary>
    public int[] Heights { get; init; } = Array.Empty<int>();

    /// <summary>The towers are shown as a picture without numbers, not as a plan.</summary>
    public bool Model { get; init; }

    /// <summary>The shelf or the cell wanted glows gold.</summary>
    public bool Gold { get; init; }

    public ShapePiece Piece => new(Solid, Color);
}

/// <summary>
/// The plan of the shape yard of the giraffe crane driver (<c>docs/SHAPES_PLAN.md</c>) in its own frame, X across and Y
/// along from the road (<see cref="Valley.ShapeYardSite"/>); the frame is mirrored seen from above, so seen from the gate
/// +X is on the left. A fenced yard with a gate towards the road: the store of six solids and four bins of little cubes
/// along the left fence, the board of nine cells in the middle with the giraffe behind it, the ramp with its skittles
/// and the paint pad along the right fence, the wall with four holes behind them, the row of posts along the far fence,
/// three golden circles in front of the board and the hedgehogs' plot by the road outside. Also the lessons and their
/// tasks, the coins and what a solid does on the ramp.
/// </summary>
internal static class ShapePlans
{
    // ---- The solids ----

    public static readonly ShapeSolid[] Solids =
    {
        ShapeSolid.Cube,
        ShapeSolid.Block,
        ShapeSolid.Ball,
        ShapeSolid.Cylinder,
        ShapeSolid.Cone,
        ShapeSolid.Roof,
    };

    /// <summary>The colour of each solid on its shelf.</summary>
    public static ShapeColor ShelfColor(ShapeSolid solid) =>
        solid switch
        {
            ShapeSolid.Cube => ShapeColor.Red,
            ShapeSolid.Block => ShapeColor.Blue,
            ShapeSolid.Ball => ShapeColor.Yellow,
            ShapeSolid.Cylinder => ShapeColor.Green,
            ShapeSolid.Cone => ShapeColor.Orange,
            _ => ShapeColor.Purple,
        };

    public static ShapePiece ShelfPiece(ShapeSolid solid) => new(solid, ShelfColor(solid));

    /// <summary>The colours of the four bins of little cubes, after the six shelves.</summary>
    public static readonly ShapeColor[] BinColors =
    {
        ShapeColor.Red,
        ShapeColor.Blue,
        ShapeColor.Yellow,
        ShapeColor.Green,
    };

    public static readonly string[] ColorHex = { "e0433a", "3a74d8", "f2c933", "45a852", "f08a2c", "9156c8" };

    public static string Hex(ShapeColor color) => ColorHex[(int)color];

    /// <summary>The side of a piece (m).</summary>
    public const float Unit = 1.6f;

    /// <summary>How tall a solid stands (m).</summary>
    public static float Height(ShapeSolid solid) =>
        solid switch
        {
            ShapeSolid.Block => Unit * 1.5f,
            ShapeSolid.Cone => Unit * 1.25f,
            ShapeSolid.Roof => Unit * .8f,
            _ => Unit,
        };

    /// <summary>Whether a solid rolls down the ramp straight (a ball, a cylinder on its side).</summary>
    public static bool RollsStraight(ShapeSolid solid) => solid is ShapeSolid.Ball or ShapeSolid.Cylinder;

    /// <summary>The cone rolls too, but round in a circle, and knocks nothing down.</summary>
    public static bool Rolls(ShapeSolid solid) => RollsStraight(solid) || solid == ShapeSolid.Cone;

    /// <summary>The face a solid prints standing on the paint pad.</summary>
    public static ShapeHole Print(ShapeSolid solid) =>
        solid switch
        {
            ShapeSolid.Cube => ShapeHole.Square,
            ShapeSolid.Block => ShapeHole.Rectangle,
            ShapeSolid.Roof => ShapeHole.Triangle,
            _ => ShapeHole.Circle,
        };

    /// <summary>Whether a solid goes through a hole: a ball, a cylinder or a cone through the round one.</summary>
    public static bool Fits(ShapeSolid solid, ShapeHole hole) =>
        hole == ShapeHole.Circle
            ? solid is ShapeSolid.Ball or ShapeSolid.Cylinder or ShapeSolid.Cone
            : Print(solid) == hole;

    /// <summary>The solid that shows a hole in the prints of the holes lesson.</summary>
    public static ShapeSolid PrintedBy(ShapeHole hole) =>
        hole switch
        {
            ShapeHole.Square => ShapeSolid.Cube,
            ShapeHole.Rectangle => ShapeSolid.Block,
            ShapeHole.Triangle => ShapeSolid.Roof,
            _ => ShapeSolid.Cylinder,
        };

    /// <summary>
    /// How many of the ten skittles a solid let go on the ramp knocks down, drawn by <paramref name="seed"/>: a ball six
    /// to ten, a cylinder four to eight, any other none.
    /// </summary>
    public static int Knocked(ShapeSolid solid, int seed)
    {
        var random = new Random(seed);
        return solid switch
        {
            ShapeSolid.Ball => 6 + random.Next(5),
            ShapeSolid.Cylinder => 4 + random.Next(5),
            _ => 0,
        };
    }

    public const int Skittles = 10;

    // ---- The yard ----

    /// <summary>Half the width of the yard inside its fence, and its near (gate) and far sides.</summary>
    public const float FenceAcross = 28,
        FenceNear = 8,
        FenceFar = 64;

    /// <summary>Half the width of the gate.</summary>
    public const float GateHalf = 8;

    /// <summary>Half the size of a pad; a car is 1.85 × 3.1 m.</summary>
    public static readonly Vector2 PadHalf = new(2.2f, 2.2f);

    /// <summary>The six shelves of the solids and the four bins of little cubes, along the left fence.</summary>
    public const int Shelves = 10;

    public static Vector2 ShelfPad(int shelf) => new(20.5f, 14 + shelf * 5);

    /// <summary>Where the shelf itself stands, against the fence behind its pad.</summary>
    public static Vector2 Shelf(int shelf) => new(25.6f, 14 + shelf * 5);

    /// <summary>The shelf of a solid.</summary>
    public static int ShelfOf(ShapeSolid solid) => (int)solid;

    /// <summary>The first bin of little cubes.</summary>
    public const int FirstBin = 6;

    /// <summary>The nine cells of the board: 0 to 2 the front row (by the gate), from left to right seen from the gate.</summary>
    public const int Cells = 9;

    public const float CellStep = 5;

    /// <summary>The middle of the board.</summary>
    public static readonly Vector2 Board = new(0, 37);

    public static int Column(int cell) => cell % 3;

    public static int Row(int cell) => cell / 3;

    public static Vector2 CellPad(int cell) =>
        Board + new Vector2((1 - Column(cell)) * CellStep, (Row(cell) - 1) * CellStep);

    public static int CellAt(int row, int column) => row * 3 + column;

    /// <summary>The middle cell, where the solid of the places lessons stands.</summary>
    public const int Middle = 4;

    /// <summary>Half of a cell; a car stands in one when its middle does.</summary>
    public static readonly Vector2 CellHalf = new(2.3f, 2.3f);

    /// <summary>The highest tower a cell takes.</summary>
    public const int MaxStack = 5;

    /// <summary>The trailer takes this many pieces at most.</summary>
    public const int MaxCargo = 5;

    /// <summary>Where the giraffe stands, behind the board, facing the gate, and where her calf waits.</summary>
    public static readonly Vector2 CraneSpot = new(0, 49),
        CalfSpot = new(3.6f, 50);

    /// <summary>The pad at the top of the ramp, the ramp's lane and the skittles at its end, along the right fence.</summary>
    public static readonly Vector2 RampPad = new(-19, 14);

    public const float RampAcross = -24.5f,
        RampTop = 11,
        RampBottom = 19,
        LaneEnd = 31,
        RampHeight = 2.2f;

    public static readonly Vector2 SkittlesAt = new(RampAcross, 34);

    /// <summary>The paint pad, where the solids leave their prints.</summary>
    public static readonly Vector2 PrintPad = new(-19, 24);

    /// <summary>Where the four prints lie, beside the paint pad.</summary>
    public static Vector2 PrintSpot(int i) => new(-15.2f, 21.6f + i * 1.6f);

    /// <summary>The wall with the holes along the right fence, and the pad in front of each hole.</summary>
    public const float WallAcross = -26.4f;

    public static Vector2 HolePad(ShapeHole hole) => new(-21, 44 + (int)hole * 5);

    public static Vector2 HoleAt(ShapeHole hole) => new(WallAcross, 44 + (int)hole * 5);

    /// <summary>The nine posts along the far fence, from left to right seen from the gate, and their pads.</summary>
    public const int Posts = 9;

    public static Vector2 PostAt(int post) => new(16 - post * 4, 61);

    public static Vector2 PostPad(int post) => new(16 - post * 4, 57);

    public static readonly Vector2 PostPadHalf = new(1.8f, 2.2f);

    /// <summary>The three golden circles of the turns, in front of the board.</summary>
    public static readonly Vector2[] Circles = { new(-8, 20), new(8, 20), new(0, 25) };

    /// <summary>A car this near the middle of a circle drives through it; this far from it, it has turned.</summary>
    public const float CircleRadius = 2.4f,
        TurnDecided = 7;

    /// <summary>A turn counts when the car leaves the circle at least this much to a side of the way it came in (rad).</summary>
    public const float TurnAngle = .5f;

    /// <summary>Where a lesson puts the car: inside the gate, facing the board.</summary>
    public static readonly Vector2 Start = new(0, 13);

    public static readonly Vector2 StartDirection = new(0, 1);

    /// <summary>The hedgehogs' plot outside the fence by the road, on the right of the gate seen from it.</summary>
    public static readonly Vector2 HousePlot = new(-18.5f, 5);

    /// <summary>The car sees the hedgehogs this near their plot (m).</summary>
    public const float HouseReach = 9;

    /// <summary>The ground the yard, its gate and the hedgehogs' plot take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    /// <summary>Whether a point of the frame is inside the fence.</summary>
    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    public static bool OnPad(Vector2 pad, Vector2 p, Vector2 half)
    {
        var d = p - pad;
        return Mathf.Abs(d.X) <= half.X && Mathf.Abs(d.Y) <= half.Y;
    }

    public static bool OnPad(Vector2 pad, Vector2 p) => OnPad(pad, p, PadHalf);

    // ---- Driving ----

    /// <summary>Below this the car stands (m/s); it must stand for <see cref="StopHold"/> seconds.</summary>
    public const float StopSpeed = .6f,
        StopHold = .5f;

    /// <summary>While the car stands at a bin or on a cell of the towers, a cube moves every this many seconds.</summary>
    public const float CubeEvery = 1.1f;

    /// <summary>A car this far beyond the yard for a second has left it.</summary>
    public const float LeaveMargin = 6;

    /// <summary>A car that moved faster than this between two steps was put there by the game, not driven (m/s).</summary>
    public const float Jump = 40;

    // ---- The lessons ----

    /// <summary>The number of lessons and of stamps of the card (the free building has none).</summary>
    public const int Lessons = 8;

    /// <summary>The house gives its stamp with at most this many mistakes.</summary>
    public const int HouseMistakes = 2;

    /// <summary>The house of the last lesson: on the middle row, a cube with a roof, a block with a roof, and a tower.</summary>
    public static ShapePiece[][] HouseTarget()
    {
        var target = new ShapePiece[Cells][];
        for (int i = 0; i < Cells; i++)
            target[i] = Array.Empty<ShapePiece>();
        target[CellAt(1, 0)] = new[] { ShelfPiece(ShapeSolid.Cube), ShelfPiece(ShapeSolid.Roof) };
        target[CellAt(1, 1)] = new[] { ShelfPiece(ShapeSolid.Block), ShelfPiece(ShapeSolid.Roof) };
        target[CellAt(1, 2)] = new[] { ShelfPiece(ShapeSolid.Cylinder), ShelfPiece(ShapeSolid.Cone) };
        return target;
    }

    /// <summary>
    /// The rows of the posts: each a pattern of nine pieces, of which the first <see cref="RowShown"/> stand and the next
    /// two are carried on. Rows of colours are little cubes; rows of solids are the solids of the shelves.
    /// </summary>
    public static ShapePiece[][] Rows(int seed)
    {
        var random = new Random(seed);
        ShapeColor[] colors = BinColors.OrderBy(_ => random.Next()).ToArray();
        ShapeSolid[] solids = new[] { ShapeSolid.Ball, ShapeSolid.Cube, ShapeSolid.Cone, ShapeSolid.Cylinder }
            .OrderBy(_ => random.Next())
            .ToArray();
        ShapePiece Cube(int i) => new(ShapeSolid.Cube, colors[i]);
        ShapePiece Solid(int i) => ShelfPiece(solids[i]);
        ShapePiece[] Repeat(Func<int, ShapePiece> of, int[] unit) =>
            Enumerable.Range(0, Posts).Select(i => of(unit[i % unit.Length])).ToArray();
        return new[]
        {
            Repeat(Cube, new[] { 0, 1 }),
            Repeat(Solid, new[] { 0, 1 }),
            Repeat(Cube, new[] { 2, 2, 3 }),
            Repeat(Cube, new[] { 0, 2, 3 }),
            Repeat(Solid, new[] { 2, 2, 3 }),
        };
    }

    /// <summary>Whether a row is of colours (little cubes) rather than of solids.</summary>
    public static bool RowOfColors(int row) => row is 0 or 2 or 3;

    /// <summary>How many pieces of a row stand before the child carries it on.</summary>
    public static int RowShown(int row) => row < 2 ? 4 : 6;

    /// <summary>
    /// The tasks of a lesson, drawn by <paramref name="seed"/> where they may differ: the store asks each solid with its
    /// shelf glowing and then each again in another order without; the rolling lesson tries a ball, a cube, a cylinder
    /// and a cone and then knocks the skittles down three times; the holes lesson prints four solids and pushes one
    /// through each hole; the places lesson asks six places round the solid in the middle (the first two with the cell
    /// glowing); left and right six turns and two places; the patterns two pieces of each of five rows; the towers three
    /// plans and two pictures; the house one build.
    /// </summary>
    public static ShapeTask[] Tasks(ShapeLessonKind kind, int seed)
    {
        var random = new Random(seed);
        T[] Shuffled<T>(IEnumerable<T> items) => items.OrderBy(_ => random.Next()).ToArray();
        switch (kind)
        {
            case ShapeLessonKind.Store:
                return Solids
                    .Select(solid => new ShapeTask(ShapeTaskKind.Shelf) { Solid = solid, Gold = true })
                    .Concat(Shuffled(Solids).Select(solid => new ShapeTask(ShapeTaskKind.Shelf) { Solid = solid }))
                    .ToArray();
            case ShapeLessonKind.Rolling:
                return new[] { ShapeSolid.Ball, ShapeSolid.Cube, ShapeSolid.Cylinder, ShapeSolid.Cone }
                    .Select(solid => new ShapeTask(ShapeTaskKind.Try) { Solid = solid, Gold = true })
                    .Concat(Enumerable.Range(0, 3).Select(_ => new ShapeTask(ShapeTaskKind.Knock)))
                    .ToArray();
            case ShapeLessonKind.Holes:
                return new[] { ShapeSolid.Cube, ShapeSolid.Cylinder, ShapeSolid.Roof, ShapeSolid.Block }
                    .Select(solid => new ShapeTask(ShapeTaskKind.Print) { Solid = solid, Gold = true })
                    .Concat(
                        Shuffled(Enum.GetValues<ShapeHole>())
                            .Select(hole => new ShapeTask(ShapeTaskKind.Hole) { Hole = hole })
                    )
                    .ToArray();
            case ShapeLessonKind.Places:
            {
                var relations = new[] { ShapeRelation.On }
                    .Concat(
                        Shuffled(
                            new[]
                            {
                                ShapeRelation.Beside,
                                ShapeRelation.Front,
                                ShapeRelation.Behind,
                                ShapeRelation.Under,
                                ShapeRelation.Beside,
                            }
                        )
                    )
                    .ToArray();
                var solids = Shuffled(Solids.Where(s => s is not (ShapeSolid.Block or ShapeSolid.Cylinder))).ToArray();
                // What goes under the solid in the middle carries it: a cube, never a ball or the tip of a cone.
                ShapeSolid SolidOf(ShapeRelation relation, int i) =>
                    relation == ShapeRelation.Under ? ShapeSolid.Cube : solids[i % solids.Length];
                return relations
                    .Select(
                        (relation, i) =>
                            new ShapeTask(ShapeTaskKind.Place)
                            {
                                Solid = SolidOf(relation, i),
                                Color = ShelfColor(SolidOf(relation, i)),
                                Relation = relation,
                                Gold = i < 2,
                            }
                    )
                    .ToArray();
            }
            case ShapeLessonKind.LeftRight:
            {
                bool first = random.Next(2) == 0;
                var turns = Enumerable
                    .Range(0, 6)
                    .Select(i => new ShapeTask(ShapeTaskKind.Turn)
                    {
                        Circle = i % Circles.Length,
                        Left = (i % 2 == 0) == first,
                    });
                var sides = Shuffled(new[] { ShapeRelation.Left, ShapeRelation.Right });
                var solids = Shuffled(new[] { ShapeSolid.Cube, ShapeSolid.Ball, ShapeSolid.Cone });
                var places = sides.Select(
                    (side, i) =>
                        new ShapeTask(ShapeTaskKind.Place)
                        {
                            Solid = solids[i],
                            Color = ShelfColor(solids[i]),
                            Relation = side,
                        }
                );
                return turns.Concat(places).ToArray();
            }
            case ShapeLessonKind.Patterns:
            {
                var tasks = new List<ShapeTask>();
                for (int row = 0; row < 5; row++)
                for (int post = RowShown(row); post < RowShown(row) + 2; post++)
                    tasks.Add(
                        new ShapeTask(ShapeTaskKind.Pattern)
                        {
                            Row = row,
                            Post = post,
                            ByColor = RowOfColors(row),
                        }
                    );
                return tasks.ToArray();
            }
            case ShapeLessonKind.Towers:
            {
                int[] Heights(params (int Cell, int Height)[] towers)
                {
                    var heights = new int[Cells];
                    foreach (var (cell, height) in towers)
                        heights[cell] = height;
                    return heights;
                }
                int a = 2 + random.Next(2),
                    b = 1 + random.Next(2),
                    c = 3 + random.Next(3);
                return new[]
                {
                    new ShapeTask(ShapeTaskKind.Plan) { Heights = Heights((Middle, a)) },
                    new ShapeTask(ShapeTaskKind.Plan) { Heights = Heights((CellAt(1, 0), b), (CellAt(1, 2), c)) },
                    new ShapeTask(ShapeTaskKind.Plan)
                    {
                        Heights = Heights((CellAt(0, 1), 1), (Middle, b + 1), (CellAt(2, 1), Math.Min(MaxStack, c))),
                    },
                    new ShapeTask(ShapeTaskKind.Plan)
                    {
                        Heights = Heights((CellAt(1, 0), a), (CellAt(1, 1), b)),
                        Model = true,
                    },
                    new ShapeTask(ShapeTaskKind.Plan)
                    {
                        Heights = Heights((CellAt(0, 0), 1 + random.Next(4)), (CellAt(2, 2), 1 + random.Next(3))),
                        Model = true,
                    },
                };
            }
            case ShapeLessonKind.House:
                return new[] { new ShapeTask(ShapeTaskKind.Build) };
            default:
                return Array.Empty<ShapeTask>();
        }
    }

    /// <summary>The cells where a piece may go to stand <paramref name="relation"/> the solid in the middle.</summary>
    public static int[] CellsOf(ShapeRelation relation) =>
        relation switch
        {
            ShapeRelation.On or ShapeRelation.Under => new[] { Middle },
            ShapeRelation.Beside => new[] { CellAt(1, 0), CellAt(1, 2) },
            ShapeRelation.Front => new[] { CellAt(0, 1) },
            ShapeRelation.Behind => new[] { CellAt(2, 1) },
            ShapeRelation.Left => new[] { CellAt(1, 0) },
            _ => new[] { CellAt(1, 2) },
        };

    /// <summary>The solid in the middle of the board in the places lesson and the left and right one.</summary>
    public static ShapePiece Anchor(int seed) =>
        ShelfPiece(new Random(seed + 11).Next(2) == 0 ? ShapeSolid.Cylinder : ShapeSolid.Block);

    // ---- Coins ----

    /// <summary>A lesson's first stamp pays its coins, the house its most; a task done at the first try pays its own.</summary>
    public const int StampCoins = 10,
        HouseCoins = 15,
        TaskCoins = 2,
        ReplayCoins = 1;

    public static int CoinsOfStamp(ShapeLessonKind kind) => kind == ShapeLessonKind.House ? HouseCoins : StampCoins;
}
