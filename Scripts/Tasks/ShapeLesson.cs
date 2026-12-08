using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the shape yard.</summary>
internal enum ShapeEventKind
{
    /// <summary>The store: the car stopped at the shelf of the solid asked for.</summary>
    ShelfRight,

    /// <summary>The store: the car stopped at another shelf (or at a bin of little cubes).</summary>
    ShelfWrong,

    /// <summary>The giraffe put a piece on the trailer.</summary>
    Loaded,

    /// <summary>The trailer is full: five pieces.</summary>
    TrailerFull,

    /// <summary>A solid was let go on the ramp: it rolled straight, round or not at all, and knocked skittles down.</summary>
    Rolled,

    /// <summary>A solid left its print on the paint pad.</summary>
    Printed,

    /// <summary>A solid went through the hole.</summary>
    HoleRight,

    /// <summary>A solid did not go through the hole: a knock.</summary>
    HoleWrong,

    /// <summary>The car stopped at a hole where no little hedgehog waits.</summary>
    HoleElsewhere,

    /// <summary>A piece was put on a cell of the board or on a post.</summary>
    Placed,

    /// <summary>A cube too many on a tower: the giraffe took it back to the trailer.</summary>
    Removed,

    /// <summary>The free building: a piece taken from a cell back to the trailer.</summary>
    Taken,

    /// <summary>The car turned the way asked at a golden circle.</summary>
    Turned,

    /// <summary>The car turned the other way at a golden circle.</summary>
    TurnWrong,

    /// <summary>The car drove straight through a golden circle.</summary>
    Straight,

    /// <summary>The piece on the trailer is not the one wanted.</summary>
    WrongPiece,

    /// <summary>The piece is not wanted on that cell or post.</summary>
    WrongPlace,

    /// <summary>The car stopped to build with an empty trailer.</summary>
    NoCargo,

    /// <summary>The towers: no tower is to stand on that cell.</summary>
    NotHere,

    /// <summary>The cell has five pieces already.</summary>
    CellFull,

    /// <summary>A task of the lesson is done.</summary>
    TaskDone,

    /// <summary>The towers of a plan stand, and the board is cleared a little later.</summary>
    Cleared,

    /// <summary>The house stands: off to the hedgehogs.</summary>
    Built,

    /// <summary>The car reached the hedgehogs' plot.</summary>
    Visited,

    /// <summary>The lesson's tasks are done.</summary>
    Finished,

    /// <summary>The car drove away from the yard.</summary>
    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct ShapeEvent(
    ShapeEventKind Kind,
    ShapeSolid Solid = ShapeSolid.Cube,
    ShapePiece Piece = default,
    int Cell = -1,
    int Number = 0,
    bool Left = false,
    bool FirstTry = false,
    ShapeHole Hole = ShapeHole.Circle
);

/// <summary>
/// One lesson of the shape yard (<c>docs/SHAPES_PLAN.md</c>), or the free building, without scene nodes: it is told where
/// the car is in the yard's frame and in the world; it works out how fast the car goes, where it stands and what it drove
/// through, and leads the lesson's tasks (<see cref="ShapePlans.Tasks"/>): what the giraffe loads on the trailer
/// (<see cref="Cargo"/>), what is put on the board (<see cref="Board"/>), on the posts, on the ramp, the paint pad and in
/// the holes, the turns at the golden circles, the mistakes and the visit to the hedgehogs. A lesson under way is not
/// saved; the board of the free building is.
/// </summary>
internal sealed class ShapeLesson
{
    private readonly List<ShapeEvent> events = new();
    private readonly ShapeTask[] tasks;
    private readonly List<ShapePiece> cargo = new();
    private readonly List<ShapeSolid> prints = new();
    private readonly Vector2 house;
    private readonly int seed;

    private Vector2 last,
        lastLocal;
    private bool fresh = true;
    private float outside,
        hold,
        again,
        clearIn;
    private bool armed = true;
    private bool acted;
    private ShapeSpot standingAt;
    private bool missed;
    private Vector2? entered;
    private int rolls;

    internal ShapeLessonKind Kind { get; }

    internal IReadOnlyList<ShapeTask> Tasks => tasks;

    internal int Index { get; private set; }

    internal ShapeTask? Task => Index < tasks.Length ? tasks[Index] : null;

    internal int Done { get; private set; }

    internal int Goal => tasks.Length;

    internal int Mistakes { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The house is built: the car drives to the hedgehogs.</summary>
    internal bool Visiting { get; private set; }

    /// <summary>The house gives its stamp only with at most <see cref="ShapePlans.HouseMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != ShapeLessonKind.House || Mistakes <= ShapePlans.HouseMistakes;

    internal ShapeBoard Board { get; }

    /// <summary>The pieces on the trailer, the last one on top.</summary>
    internal IReadOnlyList<ShapePiece> Cargo => cargo;

    /// <summary>The solids printed on the paint pad, in their order.</summary>
    internal IReadOnlyList<ShapeSolid> Prints => prints;

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>Whether the task's shelf or cell glows: in the tasks with help.</summary>
    internal bool Gold => Task is { Gold: true };

    /// <param name="kind">The lesson.</param>
    /// <param name="tasks">Its tasks (<see cref="ShapePlans.Tasks"/>).</param>
    /// <param name="board">The board it builds on: a new one, or the free building's.</param>
    /// <param name="house">Where the hedgehogs' plot is in the world, on the flat.</param>
    /// <param name="seed">Draws how many skittles fall.</param>
    internal ShapeLesson(ShapeLessonKind kind, ShapeTask[] tasks, ShapeBoard board, Vector2 house, int seed)
    {
        Kind = kind;
        this.tasks = tasks;
        Board = board;
        this.house = house;
        this.seed = seed;
    }

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 world, Vector2 local)
    {
        last = world;
        lastLocal = local;
        fresh = true;
        Speed = 0;
        hold = 0;
        armed = false;
        acted = false;
        entered = null;
    }

    /// <summary>
    /// A step: the car is at <paramref name="local"/> in the yard's frame and at <paramref name="world"/> on the flat.
    /// Returns what happened.
    /// </summary>
    internal IReadOnlyList<ShapeEvent> Tick(Vector2 local, Vector2 world, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        if (!fresh && (world - last).Length() / dt > ShapePlans.Jump)
            Teleported(world, local);
        float raw = fresh ? 0 : (world - last).Length() / dt;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        var moved = local - lastLocal;
        fresh = false;
        last = world;
        var before = lastLocal;
        lastLocal = local;
        if (clearIn > 0)
        {
            clearIn -= dt;
            if (clearIn <= 0)
            {
                Board.Clear();
                events.Add(new(ShapeEventKind.Cleared));
            }
        }
        if (Visiting)
        {
            if (world.DistanceTo(house) <= ShapePlans.HouseReach)
            {
                events.Add(new(ShapeEventKind.Visited));
                Finish();
            }
            return events;
        }
        if (!ShapePlans.InYard(local, ShapePlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Over = true;
                events.Add(new(ShapeEventKind.Abandoned));
            }
            return events;
        }
        outside = 0;
        if (Speed > 1.5f)
            armed = true;
        if (Task is { Kind: ShapeTaskKind.Turn } turn)
            TickTurn(turn, before, local, moved);
        bool standing = Speed < ShapePlans.StopSpeed;
        var spot = SpotAt(local);
        if (!standing || spot.Kind == ShapeSpotKind.None || spot != standingAt)
        {
            standingAt = standing ? spot : default;
            hold = 0;
            acted = false;
            return events;
        }
        hold += dt;
        if (!acted)
        {
            if (hold < ShapePlans.StopHold || !armed)
                return events;
            acted = true;
            armed = false;
            again = ShapePlans.CubeEvery;
            Act(spot);
            return events;
        }
        // A bin goes on loading and a tower of the plan goes on growing while the car stands.
        if (!Continuous(spot))
            return events;
        again -= dt;
        if (again > 0)
            return events;
        again = ShapePlans.CubeEvery;
        Act(spot);
        return events;
    }

    /// <summary>Where the car stands, if on a pad of the yard.</summary>
    internal static ShapeSpot SpotAt(Vector2 local)
    {
        for (int i = 0; i < ShapePlans.Shelves; i++)
            if (ShapePlans.OnPad(ShapePlans.ShelfPad(i), local))
                return new(ShapeSpotKind.Shelf, i);
        if (ShapeBoard.CellAt(local) is { } cell)
            return new(ShapeSpotKind.Cell, cell);
        if (ShapePlans.OnPad(ShapePlans.RampPad, local))
            return new(ShapeSpotKind.Ramp);
        if (ShapePlans.OnPad(ShapePlans.PrintPad, local))
            return new(ShapeSpotKind.Print);
        foreach (var hole in Enum.GetValues<ShapeHole>())
            if (ShapePlans.OnPad(ShapePlans.HolePad(hole), local))
                return new(ShapeSpotKind.Hole, (int)hole);
        for (int i = 0; i < ShapePlans.Posts; i++)
            if (ShapePlans.OnPad(ShapePlans.PostPad(i), local, ShapePlans.PostPadHalf))
                return new(ShapeSpotKind.Post, i);
        return default;
    }

    private bool Continuous(ShapeSpot spot) =>
        spot.Kind == ShapeSpotKind.Shelf && spot.Index >= ShapePlans.FirstBin && Kind != ShapeLessonKind.Store
        || spot.Kind == ShapeSpotKind.Cell && Task is { Kind: ShapeTaskKind.Plan };

    private void Act(ShapeSpot spot)
    {
        switch (spot.Kind)
        {
            case ShapeSpotKind.Shelf:
                AtShelf(spot.Index);
                break;
            case ShapeSpotKind.Ramp:
                AtRamp();
                break;
            case ShapeSpotKind.Print:
                AtPrint();
                break;
            case ShapeSpotKind.Hole:
                AtHole((ShapeHole)spot.Index);
                break;
            case ShapeSpotKind.Cell:
                AtCell(spot.Index);
                break;
            case ShapeSpotKind.Post:
                AtPost(spot.Index);
                break;
        }
    }

    private ShapePiece? Top => cargo.Count > 0 ? cargo[^1] : null;

    private ShapePiece Pop()
    {
        var top = cargo[^1];
        cargo.RemoveAt(cargo.Count - 1);
        return top;
    }

    private void Mistake(ShapeEventKind kind, ShapeSolid solid = ShapeSolid.Cube, int cell = -1, bool counts = true)
    {
        if (counts)
        {
            Mistakes++;
            missed = true;
        }
        events.Add(new(kind, solid, Cell: cell));
    }

    private void AtShelf(int shelf)
    {
        bool bin = shelf >= ShapePlans.FirstBin;
        if (Kind == ShapeLessonKind.Store)
        {
            if (Task is not { Kind: ShapeTaskKind.Shelf } task)
                return;
            if (!bin && ShapePlans.Solids[shelf] == task.Solid)
            {
                events.Add(new(ShapeEventKind.ShelfRight, task.Solid));
                TaskDone();
            }
            else
            {
                Mistakes++;
                missed = true;
                events.Add(
                    new(ShapeEventKind.ShelfWrong, bin ? ShapeSolid.Cube : ShapePlans.Solids[shelf], Number: shelf)
                );
            }
            return;
        }
        if (!bin)
        {
            cargo.Clear();
            var piece = ShapePlans.ShelfPiece(ShapePlans.Solids[shelf]);
            cargo.Add(piece);
            events.Add(new(ShapeEventKind.Loaded, piece.Solid, piece, Number: cargo.Count));
            return;
        }
        // A bin of little cubes: one more on each stop, while the car stands; a solid on the trailer goes back first.
        if (cargo.Any(piece => piece.Solid != ShapeSolid.Cube))
            cargo.Clear();
        if (cargo.Count >= ShapePlans.MaxCargo)
        {
            events.Add(new(ShapeEventKind.TrailerFull, Number: cargo.Count));
            again = float.MaxValue;
            return;
        }
        var cube = new ShapePiece(ShapeSolid.Cube, ShapePlans.BinColors[shelf - ShapePlans.FirstBin]);
        cargo.Add(cube);
        events.Add(new(ShapeEventKind.Loaded, ShapeSolid.Cube, cube, Number: cargo.Count));
    }

    private void AtRamp()
    {
        if (Kind is not (ShapeLessonKind.Rolling or ShapeLessonKind.Free))
            return;
        if (Top is null)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        var piece = Pop();
        int knocked = ShapePlans.Knocked(piece.Solid, seed * 31 + ++rolls);
        events.Add(new(ShapeEventKind.Rolled, piece.Solid, piece, Number: knocked));
        if (Task is not { } task)
            return;
        if (task.Kind == ShapeTaskKind.Try)
        {
            if (piece.Solid == task.Solid)
                TaskDone();
            else
                Mistake(ShapeEventKind.WrongPiece, task.Solid, counts: false);
        }
        else if (task.Kind == ShapeTaskKind.Knock)
        {
            if (ShapePlans.RollsStraight(piece.Solid))
                TaskDone();
            else
                missed = true;
        }
    }

    private void AtPrint()
    {
        if (Kind is not (ShapeLessonKind.Holes or ShapeLessonKind.Free))
            return;
        if (Top is null)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        var piece = Pop();
        prints.Add(piece.Solid);
        if (prints.Count > 4)
            prints.RemoveAt(0);
        events.Add(new(ShapeEventKind.Printed, piece.Solid, piece, Hole: ShapePlans.Print(piece.Solid)));
        if (Task is { Kind: ShapeTaskKind.Print } task)
        {
            if (piece.Solid == task.Solid)
                TaskDone();
            else
                Mistake(ShapeEventKind.WrongPiece, task.Solid, counts: false);
        }
    }

    private void AtHole(ShapeHole hole)
    {
        if (Kind is not (ShapeLessonKind.Holes or ShapeLessonKind.Free))
            return;
        if (Kind == ShapeLessonKind.Holes && Task is not { Kind: ShapeTaskKind.Hole })
            return;
        if (Task is { Kind: ShapeTaskKind.Hole } waiting && waiting.Hole != hole)
        {
            events.Add(new(ShapeEventKind.HoleElsewhere, Hole: waiting.Hole));
            return;
        }
        if (Top is not { } top)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        if (!ShapePlans.Fits(top.Solid, hole))
        {
            Mistakes++;
            missed = true;
            events.Add(new(ShapeEventKind.HoleWrong, top.Solid, top, Hole: hole));
            return;
        }
        Pop();
        events.Add(new(ShapeEventKind.HoleRight, top.Solid, top, Hole: hole));
        if (Task is { Kind: ShapeTaskKind.Hole })
            TaskDone();
    }

    private void AtCell(int cell)
    {
        if (Kind == ShapeLessonKind.Free)
        {
            if (Top is { } piece)
            {
                if (!Board.Put(cell, piece))
                {
                    events.Add(new(ShapeEventKind.CellFull, Cell: cell));
                    return;
                }
                Pop();
                events.Add(new(ShapeEventKind.Placed, piece.Solid, piece, cell, Board.Height(cell)));
            }
            else if (cargo.Count < ShapePlans.MaxCargo && Board.Take(cell) is { } taken)
            {
                cargo.Add(taken);
                events.Add(new(ShapeEventKind.Taken, taken.Solid, taken, cell, Board.Height(cell)));
            }
            return;
        }
        if (Task is not { } task || clearIn > 0)
            return;
        switch (task.Kind)
        {
            case ShapeTaskKind.Place:
                PlaceAt(task, cell);
                break;
            case ShapeTaskKind.Plan:
                TowerAt(task, cell);
                break;
            case ShapeTaskKind.Build:
                BuildAt(cell);
                break;
        }
    }

    private void PlaceAt(ShapeTask task, int cell)
    {
        if (Top is not { } top)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        if (top.Solid != task.Solid)
        {
            Mistake(ShapeEventKind.WrongPiece, task.Solid, cell);
            return;
        }
        if (!ShapeBoard.Holds(task.Relation, cell))
        {
            Mistake(ShapeEventKind.WrongPlace, task.Solid, cell);
            return;
        }
        bool put = task.Relation == ShapeRelation.Under ? Board.PutUnder(cell, top) : Board.Put(cell, top);
        if (!put)
        {
            events.Add(new(ShapeEventKind.CellFull, Cell: cell));
            return;
        }
        Pop();
        events.Add(new(ShapeEventKind.Placed, top.Solid, top, cell, Board.Height(cell)));
        TaskDone();
    }

    private void TowerAt(ShapeTask task, int cell)
    {
        if (task.Heights[cell] == 0)
        {
            if (Board.Height(cell) == 0)
                Mistake(ShapeEventKind.NotHere, cell: cell, counts: false);
            again = float.MaxValue;
            return;
        }
        if (Top is not { } top)
        {
            if (Board.Height(cell) < task.Heights[cell])
                events.Add(new(ShapeEventKind.NoCargo));
            again = float.MaxValue;
            return;
        }
        if (top.Solid != ShapeSolid.Cube)
        {
            Mistake(ShapeEventKind.WrongPiece, ShapeSolid.Cube, cell, counts: false);
            again = float.MaxValue;
            return;
        }
        if (!Board.Put(cell, top))
        {
            events.Add(new(ShapeEventKind.CellFull, Cell: cell));
            again = float.MaxValue;
            return;
        }
        Pop();
        events.Add(new(ShapeEventKind.Placed, top.Solid, top, cell, Board.Height(cell)));
        if (Board.Height(cell) > task.Heights[cell])
        {
            // One too many: the giraffe takes it back, and the car must drive off and come again.
            Board.Take(cell);
            cargo.Add(top);
            missed = true;
            events.Add(new(ShapeEventKind.Removed, top.Solid, top, cell, Board.Height(cell)));
            again = float.MaxValue;
            return;
        }
        if (Board.Matches(task.Heights))
        {
            again = float.MaxValue;
            TaskDone();
            if (!Over)
                clearIn = 2.5f;
        }
    }

    private void BuildAt(int cell)
    {
        if (Top is not { } top)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        var target = ShapePlans.HouseTarget();
        if (!Board.NextOf(target, cell, top))
        {
            // Another piece is wanted there, or nothing more is.
            bool wantsMore = Board.Height(cell) < target[cell].Length;
            Mistake(wantsMore ? ShapeEventKind.WrongPiece : ShapeEventKind.WrongPlace, top.Solid, cell);
            return;
        }
        Board.Put(cell, top);
        Pop();
        events.Add(new(ShapeEventKind.Placed, top.Solid, top, cell, Board.Height(cell)));
        if (!Board.Is(target))
            return;
        Done = 1;
        events.Add(new(ShapeEventKind.Built, FirstTry: Mistakes == 0));
        if (Earned)
            Visiting = true;
        else
            Finish();
    }

    private void AtPost(int post)
    {
        if (Task is not { Kind: ShapeTaskKind.Pattern } task)
            return;
        if (Top is not { } top)
        {
            events.Add(new(ShapeEventKind.NoCargo));
            return;
        }
        if (post != task.Post)
        {
            Mistake(ShapeEventKind.WrongPlace, cell: post, counts: false);
            return;
        }
        var wanted = ShapePlans.Rows(seed)[task.Row][task.Post];
        bool right = task.ByColor
            ? top.Solid == ShapeSolid.Cube && top.Color == wanted.Color
            : top.Solid == wanted.Solid;
        if (!right)
        {
            Mistake(ShapeEventKind.WrongPiece, wanted.Solid, post);
            return;
        }
        Pop();
        events.Add(new(ShapeEventKind.Placed, top.Solid, top, post, Number: post));
        TaskDone();
    }

    /// <summary>The golden circle of a turn: the way the car comes in, and to which side it leaves.</summary>
    private void TickTurn(ShapeTask task, Vector2 before, Vector2 local, Vector2 moved)
    {
        var center = ShapePlans.Circles[task.Circle];
        float distance = local.DistanceTo(center);
        if (entered == null)
        {
            if (distance <= ShapePlans.CircleRadius && before.DistanceTo(center) > ShapePlans.CircleRadius * .5f)
                if (moved.LengthSquared() > .0001f && Speed > 1)
                    entered = moved.Normalized();
            return;
        }
        if (distance < ShapePlans.TurnDecided)
            return;
        var way = entered.Value;
        entered = null;
        var d = (local - center).Normalized();
        float cross = way.X * d.Y - way.Y * d.X;
        float angle = Mathf.Abs(way.AngleTo(d));
        if (angle < ShapePlans.TurnAngle || angle > Mathf.Pi - ShapePlans.TurnAngle)
        {
            events.Add(new(ShapeEventKind.Straight, Left: task.Left));
            return;
        }
        // The frame is mirrored seen from above: the left of a car is where the way it came in crosses negative.
        bool left = cross < 0;
        if (left != task.Left)
        {
            Mistakes++;
            missed = true;
            events.Add(new(ShapeEventKind.TurnWrong, Left: left));
            return;
        }
        events.Add(new(ShapeEventKind.Turned, Left: left));
        TaskDone();
    }

    private void TaskDone()
    {
        events.Add(new(ShapeEventKind.TaskDone, FirstTry: !missed, Number: Index));
        Done++;
        Index++;
        missed = false;
        entered = null;
        if (Index >= tasks.Length)
            Finish();
    }

    private void Finish()
    {
        Over = true;
        Visiting = false;
        events.Add(new(ShapeEventKind.Finished));
    }

    /// <summary>The pieces that stand on the posts now: the shown part of the task's row and those carried on.</summary>
    internal ShapePiece?[] Posts()
    {
        var posts = new ShapePiece?[ShapePlans.Posts];
        if (Kind != ShapeLessonKind.Patterns)
            return posts;
        var task = Task ?? tasks.LastOrDefault();
        if (task == null)
            return posts;
        var row = ShapePlans.Rows(seed)[task.Row];
        int standing = Task == null ? task.Post + 1 : task.Post;
        for (int i = 0; i < standing && i < posts.Length; i++)
            posts[i] = row[i];
        return posts;
    }

    /// <summary>The piece the post waiting wants, for the corner panel.</summary>
    internal ShapePiece? PostWanted =>
        Task is { Kind: ShapeTaskKind.Pattern } task ? ShapePlans.Rows(seed)[task.Row][task.Post] : null;

    /// <summary>The row of the posts as the corner panel draws it.</summary>
    internal ShapePiece[] Row =>
        Task is { Kind: ShapeTaskKind.Pattern } task ? ShapePlans.Rows(seed)[task.Row] : Array.Empty<ShapePiece>();
}
