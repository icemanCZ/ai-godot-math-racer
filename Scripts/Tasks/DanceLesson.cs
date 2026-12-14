using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the dance meadow.</summary>
internal enum DanceEventKind
{
    /// <summary>A task begins (<see cref="DanceEvent.Number"/> is its index).</summary>
    Asked,

    /// <summary>The car must be put where the task starts (<see cref="DanceLesson.Pose"/>).</summary>
    Reset,

    /// <summary>A balloon was passed on the side wanted.</summary>
    BalloonRight,

    /// <summary>A balloon was passed on the other side (<see cref="DanceEvent.Side"/> is the side it was on).</summary>
    BalloonWrong,

    /// <summary>A shoe, a glove, a sock or a cap was loaded at the counter.</summary>
    Loaded,

    /// <summary>The trailer has something already.</summary>
    Full,

    /// <summary>A thing went onto the rack of its side.</summary>
    RackRight,

    /// <summary>A thing does not go onto that rack (<see cref="DanceEvent.Index"/>).</summary>
    RackWrong,

    /// <summary>A picture of the story was read.</summary>
    StoryRead,

    /// <summary>A picture was read out of its order (<see cref="DanceEvent.Index"/> is the one stopped at).</summary>
    StoryWrong,

    /// <summary>A number went onto its board.</summary>
    Placed,

    /// <summary>A number does not belong on that board (<see cref="DanceEvent.Index"/>).</summary>
    PlaceWrong,

    /// <summary>The ribbon went to the guest wanted.</summary>
    Ribbon,

    /// <summary>The ribbon was taken to another guest (<see cref="DanceEvent.Index"/>).</summary>
    SeatWrong,

    /// <summary>The car stands at a board or a seat without looking at it.</summary>
    TurnToFace,

    /// <summary>The car drove through the mirror: what it carries is turned.</summary>
    MirrorPassed,

    /// <summary>The other shoe or wing was brought.</summary>
    Delivered,

    /// <summary>What was brought is not turned as it should be.</summary>
    NotMirrored,

    /// <summary>A card of the strip was danced (<see cref="DanceEvent.Number"/> is how many are done).</summary>
    StepRight,

    /// <summary>The car danced another way than the card (<see cref="DanceEvent.Card"/> is what it did).</summary>
    StepWrong,

    /// <summary>The shoe went to the dancer's hand wanted, or the car stepped to its side.</summary>
    HandRight,

    /// <summary>The car went to the other hand or side (<see cref="DanceEvent.Side"/> is the one it went to).</summary>
    HandWrong,

    /// <summary>The dancer turned her back to the car, so that her sides are the car's.</summary>
    TurnedBack,

    /// <summary>The panel of the strip of cards opens.</summary>
    ProgramOpen,

    /// <summary>A card was tapped into the strip, or taken back.</summary>
    Card,

    /// <summary>The pup walks the strip.</summary>
    WalkStart,

    /// <summary>The pup reached its flower.</summary>
    Walked,

    /// <summary>The pup bumped into a pot, came to the edge, or stopped elsewhere (<see cref="DanceEvent.Walk"/>).</summary>
    Bumped,

    /// <summary>The pup of the free dances walked its strip to the end.</summary>
    Danced,

    /// <summary>The car stopped where it must bring something first.</summary>
    NoCargo,

    TaskDone,

    Finished,

    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct DanceEvent(
    DanceEventKind Kind,
    int Number = 0,
    int Index = -1,
    DanceSide Side = DanceSide.None,
    DanceThing Thing = DanceThing.ShoeLeft,
    DanceCard Card = DanceCard.Forward,
    DanceWalkEnd Walk = DanceWalkEnd.Walked,
    bool FirstTry = false
);

/// <summary>What the trailer carries: a thing, and for a number or a wing whether it is turned back to front.</summary>
internal readonly record struct DanceLoad(DanceThing Thing, int Number = 0, bool Mirrored = false);

/// <summary>Whether the car drives, the panel of the strip of cards is open, or the pup walks.</summary>
internal enum DancePhase
{
    Drive,
    Program,
    Walking,
}

/// <summary>
/// One lesson of the dance meadow (<c>docs/DANCE_PLAN.md</c>), or the free dances, without scene nodes: it is told where
/// the car is in the yard's frame, where it looks and how far it moved, and leads the lesson's tasks
/// (<see cref="DanceRules.Tasks"/>): the balloons passed, the things loaded and sorted, the boards and seats of the row,
/// the mirror, the strips of dance steps, the dancer's hands and the walks of the pup, whose strip the game fills card by
/// card from the panel (<see cref="AddCard"/>). Left and right are judged by <see cref="Sides"/>. A lesson under way is
/// not saved.
/// </summary>
internal sealed class DanceLesson
{
    private readonly List<DanceEvent> events = new();
    private readonly DanceTask[] tasks;
    private readonly List<DanceCard> strip = new();
    private readonly bool[] released = new bool[DancePlans.Cones];
    private readonly int[] racks = new int[DancePlans.Racks];
    private readonly bool[] ribbons = new bool[DancePlans.Seats];
    private readonly bool[] read = new bool[DancePlans.Boards];

    private Vector2 last;
    private bool fresh = true;
    private float outside,
        hold;
    private bool armed = true;
    private bool acted;
    private DanceSpot standingAt;
    private int standingTile = -1;
    private bool missed;
    private int taskMistakes;
    private bool helped;

    // The strip of dance steps: the tile and facing danced to, how many cards are done, where the car began the step.
    private int stepTile,
        stepFacing,
        stepsDone;
    private Vector2 stepFrom;

    // The walk of the pup.
    private DanceWalk? walk;
    private float walkTime;

    internal DanceLessonKind Kind { get; }

    internal IReadOnlyList<DanceTask> Tasks => tasks;

    internal int Index { get; private set; }

    internal DanceTask? Task => Index < tasks.Length ? tasks[Index] : null;

    internal int Done { get; private set; }

    internal int Goal => tasks.Length;

    internal int Mistakes { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The ball gives its stamp only with at most <see cref="DancePlans.BallMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != DanceLessonKind.Ball || Mistakes <= DancePlans.BallMistakes;

    internal DancePhase Phase { get; private set; }

    /// <summary>What the trailer carries, or null.</summary>
    internal DanceLoad? Cargo { get; private set; }

    /// <summary>Where the car must be put, and facing which way, when a task resets it.</summary>
    internal (Vector2 Point, Vector2 Direction) Pose { get; private set; } =
        (DancePlans.Start, DancePlans.StartDirection);

    /// <summary>The strip of cards tapped in for the pup.</summary>
    internal IReadOnlyList<DanceCard> Strip => strip;

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>The cards of the dance strip danced already.</summary>
    internal int StepsDone => stepsDone;

    /// <summary>The tile the car dances on now, and the one it must dance to next (−1 at the end).</summary>
    internal int StepTile => stepTile;

    internal int NextStepTile =>
        Task is { Kind: DanceTaskKind.Steps } task && stepsDone < task.Cards.Length
            ? DancePlans.Next(stepTile, Sides.Turn(stepFacing, task.Cards[stepsDone]))
            : -1;

    /// <summary>The direction the car dances in now, as a facing.</summary>
    internal int StepFacing => stepFacing;

    /// <param name="kind">The lesson.</param>
    /// <param name="tasks">Its tasks (<see cref="DanceRules.Tasks"/>); none for the free dances.</param>
    /// <param name="strip">The strip of the free dances kept from before.</param>
    internal DanceLesson(DanceLessonKind kind, DanceTask[] tasks, IEnumerable<DanceCard>? strip = null)
    {
        Kind = kind;
        this.tasks = tasks;
        if (strip != null)
            this.strip.AddRange(strip.Take(DancePlans.FreeCards));
    }

    /// <summary>The first task begins: what it asks, and where the car or the panel must be.</summary>
    internal IReadOnlyList<DanceEvent> Begin()
    {
        events.Clear();
        if (Kind == DanceLessonKind.Free)
        {
            Phase = DancePhase.Program;
            Pose = (DancePlans.Watch, DancePlans.StartDirection);
            events.Add(new(DanceEventKind.Reset));
            events.Add(new(DanceEventKind.ProgramOpen));
            return events;
        }
        StartTask();
        return events;
    }

    // ---- What the yard shows ----

    internal bool Released(int cone) => cone >= 0 && cone < released.Length && released[cone];

    /// <summary>How many things lie on each rack.</summary>
    internal IReadOnlyList<int> Racks => racks;

    internal bool HasRibbon(int seat) => seat >= 0 && seat < ribbons.Length && ribbons[seat];

    /// <summary>Whether a picture of the story was read.</summary>
    internal bool Read(int board) => board >= 0 && board < read.Length && read[board];

    /// <summary>What the six boards show: the numbers (−1 a gap), or null for the pictures of the story or none.</summary>
    internal int[]? BoardNumbers =>
        Task is { Kind: DanceTaskKind.Number or DanceTaskKind.MirrorNumber } task ? task.Numbers : null;

    /// <summary>The story of the boards while it is read, or −1.</summary>
    internal int Story => Task is { Kind: DanceTaskKind.Story } task ? task.Story : -1;

    /// <summary>The butterfly on the stage has both wings.</summary>
    internal bool Butterfly { get; private set; }

    /// <summary>Whether the mirror gate turns what is driven through it in this lesson.</summary>
    internal bool MirrorOn => Kind is DanceLessonKind.Mirror or DanceLessonKind.Ball;

    /// <summary>
    /// Where the dancer stands on the floor (a tile), which way she looks (a facing) and whether she is there at all: in
    /// the tasks face to face she stands in the middle, looking at the car or with her back to it, and steps aside.
    /// </summary>
    internal (int Tile, int Facing)? Dancer
    {
        get
        {
            if (Task is not { Kind: DanceTaskKind.Hand or DanceTaskKind.Step } task)
                return null;
            int facing = DancerFacing(task);
            if (task.Kind == DanceTaskKind.Step)
                return (Sides.Beside(DancePlans.FaceTile, facing, task.Side), facing);
            return (DancePlans.FaceTile, facing);
        }
    }

    /// <summary>The way the dancer looks in a task face to face: toward the car (2), or away once she turned her back (0).</summary>
    private int DancerFacing(DanceTask task) => task.Facing && !helped ? 2 : 0;

    /// <summary>Whether the dancer looks at the car now.</summary>
    internal bool DancerFacesCar => Task is { } task && DancerFacing(task) == 2;

    /// <summary>Where the pup stands on the floor (a point of the frame) and the way it looks, while a strip is walked or waits.</summary>
    internal (Vector2 Point, Vector2 Direction)? Pup
    {
        get
        {
            if (Phase == DancePhase.Walking && walk != null)
            {
                float at = walkTime / DancePlans.PupStep;
                int k = Mathf.Clamp(Mathf.FloorToInt(at), 0, walk.Path.Count - 1);
                var (tile, facing) = walk.Path[k];
                var from = DancePlans.TileAt(tile);
                if (k + 1 < walk.Path.Count)
                {
                    var (to, toFacing) = walk.Path[k + 1];
                    float f = Mathf.Clamp(at - k, 0, 1);
                    // It turns first, then walks.
                    var direction =
                        f < .35f
                            ? DancePlans
                                .DirectionOf(facing)
                                .Lerp(DancePlans.DirectionOf(toFacing), f / .35f)
                                .Normalized()
                            : DancePlans.DirectionOf(toFacing);
                    float walked = Mathf.Clamp((f - .35f) / .65f, 0, 1);
                    return (from.Lerp(DancePlans.TileAt(to), walked), direction);
                }
                if (walk.End != DanceWalkEnd.Walked && at - k < 1)
                {
                    // It bumps: a little way toward the pot or the edge and back.
                    var direction = DancePlans.DirectionOf(facing);
                    float nudge = Mathf.Sin(Mathf.Clamp(at - k, 0, 1) * Mathf.Pi) * .9f;
                    return (from + direction * nudge, direction);
                }
                return (from, DancePlans.DirectionOf(facing));
            }
            if (Task is { Kind: DanceTaskKind.Program } task)
                return (DancePlans.TileAt(task.StartTile), DancePlans.DirectionOf(task.StartFacing));
            if (Kind == DanceLessonKind.Free)
                return (DancePlans.TileAt(FreeStart), DancePlans.DirectionOf(0));
            return null;
        }
    }

    /// <summary>The free dances start in the middle of the row by the gate, facing away from it.</summary>
    internal static int FreeStart => DancePlans.TileOf(2, 0);

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 local)
    {
        last = local;
        fresh = true;
        Speed = 0;
        hold = 0;
        armed = false;
        acted = false;
        standingTile = -1;
        stepFrom = local;
    }

    /// <summary>
    /// A step: the car is at <paramref name="local"/> in the yard's frame and looks along <paramref name="forward"/>.
    /// Returns what happened.
    /// </summary>
    internal IReadOnlyList<DanceEvent> Tick(Vector2 local, Vector2 forward, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        var before = last;
        if (!fresh && (local - last).Length() / dt > DancePlans.Jump)
            Teleported(local);
        float raw = fresh ? 0 : (local - last).Length() / dt;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        bool moved = !fresh;
        fresh = false;
        last = local;
        if (Phase == DancePhase.Walking)
            TickWalk(dt);
        if (Over)
            return events;
        if (!DancePlans.InYard(local, DancePlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Over = true;
                events.Add(new(DanceEventKind.Abandoned));
            }
            return events;
        }
        outside = 0;
        if (Phase != DancePhase.Drive || Task is not { } task)
            return events;
        if (moved)
        {
            if (MirrorOn)
                TickMirror(before, local);
            if (task.Kind == DanceTaskKind.Balloon)
                TickBalloon(task, before, local, forward);
            else if (task.Kind == DanceTaskKind.Steps)
                TickSteps(task, local);
        }
        if (Speed > 1.5f)
            armed = true;
        bool standing = Speed < DancePlans.StopSpeed;
        if (task.Kind is DanceTaskKind.Hand or DanceTaskKind.Step)
        {
            TickFace(task, local, standing, dt);
            return events;
        }
        var spot = SpotAt(local);
        if (!standing || spot.Kind == DanceSpotKind.None || spot != standingAt)
        {
            standingAt = standing ? spot : default;
            hold = 0;
            acted = false;
            return events;
        }
        hold += dt;
        if (acted || hold < DancePlans.StopHold || !armed)
            return events;
        acted = true;
        armed = false;
        if (DancePlans.Faces(spot) && forward.Dot(DancePlans.StartDirection) < DancePlans.FacingDot)
        {
            // Not a mistake: the car is asked to look at the row first.
            events.Add(new(DanceEventKind.TurnToFace, Index: spot.Index));
            armed = true;
            return events;
        }
        Act(task, spot);
        return events;
    }

    /// <summary>Where the car stands, if on a pad of the yard.</summary>
    internal static DanceSpot SpotAt(Vector2 local)
    {
        foreach (var spot in DancePlans.AllSpots())
            if (DancePlans.OnPad(DancePlans.PadOf(spot), local, DancePlans.HalfOf(spot)))
                return spot;
        return default;
    }

    // ---- The tasks ----

    private void StartTask()
    {
        taskMistakes = 0;
        helped = false;
        missed = false;
        if (Task is not { } task)
            return;
        events.Add(new(DanceEventKind.Asked, Index));
        switch (task.Kind)
        {
            case DanceTaskKind.Balloon when Index == 0:
                SetPose(DancePlans.ConeAt(task.Cone) + new Vector2(0, -6), DancePlans.StartDirection);
                break;
            case DanceTaskKind.Number:
            case DanceTaskKind.MirrorNumber:
                Cargo = new DanceLoad(DanceThing.Number, task.Number, task.Mirrored);
                break;
            case DanceTaskKind.Seat:
                Cargo = new DanceLoad(DanceThing.Ribbon);
                break;
            case DanceTaskKind.MirrorShoe:
                Cargo = new DanceLoad(task.Thing);
                break;
            case DanceTaskKind.MirrorWing:
                Cargo = new DanceLoad(DanceThing.Wing);
                Butterfly = false;
                break;
            case DanceTaskKind.Hand:
                Cargo = new DanceLoad(DanceThing.ShoeLeft);
                SetPose(DancePlans.TileAt(DancePlans.FaceStart), DancePlans.StartDirection);
                break;
            case DanceTaskKind.Step:
                Cargo = null;
                SetPose(DancePlans.TileAt(DancePlans.FaceStart), DancePlans.StartDirection);
                break;
            case DanceTaskKind.Steps:
                Cargo = null;
                stepTile = task.StartTile;
                stepFacing = task.StartFacing;
                stepsDone = 0;
                SetPose(DancePlans.TileAt(task.StartTile), DancePlans.DirectionOf(task.StartFacing));
                break;
            case DanceTaskKind.Program:
                Cargo = null;
                strip.Clear();
                Phase = DancePhase.Program;
                SetPose(DancePlans.Watch, DancePlans.StartDirection);
                events.Add(new(DanceEventKind.ProgramOpen));
                break;
        }
    }

    private void SetPose(Vector2 point, Vector2 direction)
    {
        Pose = (point, direction);
        events.Add(new(DanceEventKind.Reset));
    }

    private void Mistake()
    {
        Mistakes++;
        missed = true;
        taskMistakes++;
    }

    private void TaskDone()
    {
        events.Add(new(DanceEventKind.TaskDone, Index, FirstTry: !missed));
        Done++;
        Index++;
        if (Index >= tasks.Length)
        {
            Over = true;
            events.Add(new(DanceEventKind.Finished));
            return;
        }
        StartTask();
    }

    /// <summary>A stop at a pad: what it does for the task under way. A pad that has nothing to do with it is passed by.</summary>
    private void Act(DanceTask task, DanceSpot spot)
    {
        switch (task.Kind)
        {
            case DanceTaskKind.Sort:
                if (spot.Kind == DanceSpotKind.Counter)
                {
                    if (Cargo != null)
                    {
                        events.Add(new(DanceEventKind.Full));
                        return;
                    }
                    Cargo = new DanceLoad(task.Thing);
                    events.Add(new(DanceEventKind.Loaded, Thing: task.Thing));
                    return;
                }
                if (spot.Kind != DanceSpotKind.Rack)
                    return;
                if (Cargo is not { } load)
                {
                    events.Add(new(DanceEventKind.NoCargo));
                    return;
                }
                if (spot.Index != DancePlans.RackFor(load.Thing))
                {
                    Mistake();
                    events.Add(new(DanceEventKind.RackWrong, Index: spot.Index, Thing: load.Thing));
                    return;
                }
                racks[spot.Index]++;
                Cargo = null;
                events.Add(new(DanceEventKind.RackRight, Index: spot.Index, Thing: load.Thing));
                TaskDone();
                return;
            case DanceTaskKind.Story:
                if (spot.Kind != DanceSpotKind.Board)
                    return;
                if (spot.Index != task.Board)
                {
                    if (read[spot.Index])
                        return;
                    Mistake();
                    events.Add(new(DanceEventKind.StoryWrong, Index: spot.Index));
                    return;
                }
                read[spot.Index] = true;
                events.Add(new(DanceEventKind.StoryRead, Index: spot.Index));
                TaskDone();
                return;
            case DanceTaskKind.Number:
            case DanceTaskKind.MirrorNumber:
                if (spot.Kind != DanceSpotKind.Board || Cargo is not { } number)
                    return;
                if (spot.Index != task.Board)
                {
                    Mistake();
                    events.Add(new(DanceEventKind.PlaceWrong, number.Number, spot.Index));
                    return;
                }
                if (number.Mirrored)
                {
                    Mistake();
                    events.Add(new(DanceEventKind.NotMirrored, number.Number, spot.Index, Thing: DanceThing.Number));
                    return;
                }
                Cargo = null;
                events.Add(new(DanceEventKind.Placed, number.Number, spot.Index));
                TaskDone();
                return;
            case DanceTaskKind.Seat:
                if (spot.Kind != DanceSpotKind.Seat)
                    return;
                if (spot.Index != task.Seat)
                {
                    Mistake();
                    events.Add(new(DanceEventKind.SeatWrong, Index: spot.Index));
                    return;
                }
                ribbons[spot.Index] = true;
                Cargo = null;
                events.Add(new(DanceEventKind.Ribbon, Index: spot.Index));
                TaskDone();
                return;
            case DanceTaskKind.MirrorShoe:
            case DanceTaskKind.MirrorWing:
            {
                var wanted = task.Kind == DanceTaskKind.MirrorShoe ? DanceSpotKind.Talk : DanceSpotKind.Stage;
                if (spot.Kind != wanted || Cargo is not { } brought)
                    return;
                bool right =
                    task.Kind == DanceTaskKind.MirrorShoe
                        ? brought.Thing == DancePlans.Mirrored(task.Thing)
                        : brought.Mirrored;
                if (!right)
                {
                    Mistake();
                    events.Add(new(DanceEventKind.NotMirrored, Thing: brought.Thing));
                    return;
                }
                Cargo = null;
                if (task.Kind == DanceTaskKind.MirrorWing)
                    Butterfly = true;
                events.Add(new(DanceEventKind.Delivered, Thing: brought.Thing));
                TaskDone();
                return;
            }
        }
    }

    /// <summary>Through the mirror, away from the gate: a shoe or a glove becomes the other one, a number or a wing turns.</summary>
    private void TickMirror(Vector2 before, Vector2 local)
    {
        if (Cargo is not { } load || before.Y >= DancePlans.MirrorAlong || local.Y < DancePlans.MirrorAlong)
            return;
        float t = (DancePlans.MirrorAlong - before.Y) / (local.Y - before.Y);
        float x = Mathf.Lerp(before.X, local.X, t);
        if (x < DancePlans.MirrorFrom || x > DancePlans.MirrorTo)
            return;
        Cargo = load.Thing is DanceThing.Number or DanceThing.Wing
            ? load with
            {
                Mirrored = !load.Mirrored,
            }
            : load with
            {
                Thing = DancePlans.Mirrored(load.Thing),
            };
        events.Add(new(DanceEventKind.MirrorPassed, Cargo.Value.Number, Thing: Cargo.Value.Thing));
    }

    /// <summary>The balloon of the task: the car crosses the line across the lane by it, and the side it keeps it on.</summary>
    private void TickBalloon(DanceTask task, Vector2 before, Vector2 local, Vector2 forward)
    {
        var cone = DancePlans.ConeAt(task.Cone);
        if ((before.Y - cone.Y) * (local.Y - cone.Y) > 0 || before.Y == local.Y)
            return;
        float t = (cone.Y - before.Y) / (local.Y - before.Y);
        var at = before.Lerp(local, t);
        if (Mathf.Abs(at.X - cone.X) > DancePlans.ConeReach)
            return;
        var look = forward.LengthSquared() > 1e-4f ? forward : local - before;
        var side = Sides.SideOf(look, cone - at);
        if (side == DanceSide.None)
            side = DanceRules.Other(task.Side);
        if (side != task.Side)
        {
            Mistake();
            events.Add(new(DanceEventKind.BalloonWrong, Index: task.Cone, Side: side));
            SetPose(cone + new Vector2(0, -6), DancePlans.StartDirection);
            return;
        }
        released[task.Cone] = true;
        events.Add(new(DanceEventKind.BalloonRight, Index: task.Cone, Side: side));
        TaskDone();
    }

    /// <summary>
    /// The strip of dance steps: once the car has driven a step's length since the last card, the way it went is compared
    /// with the way it danced in before (<see cref="Sides.CardOf"/>).
    /// </summary>
    private void TickSteps(DanceTask task, Vector2 local)
    {
        var way = local - stepFrom;
        if (way.Length() < DancePlans.StepLength)
            return;
        var card = Sides.CardOf(DancePlans.DirectionOf(stepFacing), way);
        var wanted = task.Cards[stepsDone];
        if (card != wanted)
        {
            Mistake();
            events.Add(new(DanceEventKind.StepWrong, stepsDone, Card: card ?? DanceCard.Forward));
            SetPose(DancePlans.TileAt(stepTile), DancePlans.DirectionOf(stepFacing));
            stepFrom = DancePlans.TileAt(stepTile);
            return;
        }
        stepFacing = Sides.Turn(stepFacing, wanted);
        stepTile = DancePlans.Next(stepTile, stepFacing);
        stepsDone++;
        stepFrom = local;
        events.Add(new(DanceEventKind.StepRight, stepsDone, Card: wanted));
        if (stepsDone >= task.Cards.Length)
            TaskDone();
    }

    /// <summary>The tile of the task face to face that is right, and the one on the other side.</summary>
    internal (int Right, int Wrong) FaceTiles(DanceTask task)
    {
        if (task.Kind == DanceTaskKind.Step)
        {
            int Ahead(DanceSide side) => DancePlans.Next(Sides.Beside(DancePlans.FaceStart, 0, side), 0);
            return (Ahead(task.Side), Ahead(DanceRules.Other(task.Side)));
        }
        int facing = DancerFacing(task);
        return (
            Sides.Beside(DancePlans.FaceTile, facing, task.Side),
            Sides.Beside(DancePlans.FaceTile, facing, DanceRules.Other(task.Side))
        );
    }

    /// <summary>Face to face: the car stands on the tile by the dancer's hand, or on the tile of its own side.</summary>
    private void TickFace(DanceTask task, Vector2 local, bool standing, float dt)
    {
        int tile = DancePlans.TileUnder(local);
        var (right, wrong) = FaceTiles(task);
        if (!standing || tile != standingTile || (tile != right && tile != wrong))
        {
            standingTile = standing ? tile : -1;
            hold = 0;
            acted = false;
            return;
        }
        hold += dt;
        if (acted || hold < DancePlans.StopHold || !armed)
            return;
        acted = true;
        armed = false;
        if (tile == right)
        {
            Cargo = null;
            events.Add(new(DanceEventKind.HandRight, Side: task.Side));
            TaskDone();
            return;
        }
        Mistake();
        events.Add(new(DanceEventKind.HandWrong, Side: DanceRules.Other(task.Side)));
        if (taskMistakes >= DancePlans.FaceHelp && DancerFacing(task) == 2)
        {
            helped = true;
            events.Add(new(DanceEventKind.TurnedBack));
        }
        SetPose(DancePlans.TileAt(DancePlans.FaceStart), DancePlans.StartDirection);
    }

    // ---- The strip of the pup ----

    /// <summary>A card tapped in.</summary>
    internal IReadOnlyList<DanceEvent> AddCard(DanceCard card)
    {
        events.Clear();
        int most = Kind == DanceLessonKind.Free ? DancePlans.FreeCards : DancePlans.LessonCards;
        if (Phase != DancePhase.Program || strip.Count >= most)
            return events;
        strip.Add(card);
        events.Add(new(DanceEventKind.Card, strip.Count, Card: card));
        return events;
    }

    /// <summary>The last card taken back.</summary>
    internal IReadOnlyList<DanceEvent> RemoveCard()
    {
        events.Clear();
        if (Phase != DancePhase.Program || strip.Count == 0)
            return events;
        strip.RemoveAt(strip.Count - 1);
        events.Add(new(DanceEventKind.Card, strip.Count));
        return events;
    }

    /// <summary>The green "go": the pup walks the strip.</summary>
    internal IReadOnlyList<DanceEvent> Go()
    {
        events.Clear();
        if (Phase != DancePhase.Program || strip.Count == 0)
            return events;
        int start = FreeStart,
            facing = 0;
        var pots = Array.Empty<int>();
        if (Task is { Kind: DanceTaskKind.Program } task)
            (start, facing, pots) = (task.StartTile, task.StartFacing, task.Pots);
        walk = Sides.Walk(start, facing, strip, pots);
        walkTime = 0;
        Phase = DancePhase.Walking;
        events.Add(new(DanceEventKind.WalkStart, strip.Count));
        return events;
    }

    /// <summary>The panel of the strip was shut while it waited: the car may drive, and the next tap of the dancer opens it.</summary>
    internal void PutStripAway()
    {
        if (Phase == DancePhase.Program)
            Phase = DancePhase.Drive;
    }

    /// <summary>The panel of the strip opens again (the dancer was talked to).</summary>
    internal bool OpenStrip()
    {
        if (Phase != DancePhase.Drive || (Kind != DanceLessonKind.Free && Task is not { Kind: DanceTaskKind.Program }))
            return false;
        Phase = DancePhase.Program;
        return true;
    }

    /// <summary>Whether the strip waits for the panel: the task is the pup's and it does not walk.</summary>
    internal bool StripWaits =>
        !Over
        && Phase != DancePhase.Walking
        && (Kind == DanceLessonKind.Free || Task is { Kind: DanceTaskKind.Program });

    private void TickWalk(float dt)
    {
        if (walk == null)
            return;
        walkTime += dt;
        float end = (walk.Path.Count - 1 + (walk.End == DanceWalkEnd.Walked ? .3f : 1.3f)) * DancePlans.PupStep;
        if (walkTime < end)
            return;
        var walked = walk;
        walk = null;
        Phase = DancePhase.Program;
        if (Kind == DanceLessonKind.Free)
        {
            events.Add(new(DanceEventKind.Danced, strip.Count));
            events.Add(new(DanceEventKind.ProgramOpen));
            return;
        }
        if (Task is not { Kind: DanceTaskKind.Program } task)
            return;
        if (walked.End == DanceWalkEnd.Walked && walked.Last == task.GoalTile)
        {
            Phase = DancePhase.Drive;
            events.Add(new(DanceEventKind.Walked, strip.Count));
            TaskDone();
            return;
        }
        missed = true;
        if (Kind == DanceLessonKind.Ball)
            Mistakes++;
        events.Add(new(DanceEventKind.Bumped, Walk: walked.End, Index: walked.Last));
        events.Add(new(DanceEventKind.ProgramOpen));
    }

    /// <summary>The panel of the strip is open for the dancer's pup now.</summary>
    internal bool StripOpen => Phase == DancePhase.Program;

    /// <summary>The ways of the lesson for the checks: what is right for the task under way.</summary>
    internal int RightRack => Task is { Kind: DanceTaskKind.Sort } task ? DancePlans.RackFor(task.Thing) : -1;
}
