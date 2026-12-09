using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What a step of a lesson for two did.</summary>
internal enum DuoEventKind
{
    /// <summary>One car stopped on a number first; the ants say what the other one needs.</summary>
    Chose,

    /// <summary>Both cars stand on numbers that answer the round.</summary>
    Right,

    /// <summary>Both cars stand on numbers that do not.</summary>
    Wrong,

    /// <summary>The free play: both cars stand on a new pair of numbers.</summary>
    Sum,

    /// <summary>Both cars stood by the log, which now lies across them.</summary>
    Loaded,

    /// <summary>Both cars stand by the log, but too near each other or too far apart to take it.</summary>
    Spacing,

    /// <summary>The cars came too near each other or went too far apart, and the log slid down.</summary>
    Dropped,

    /// <summary>The log was laid down at the store.</summary>
    Delivered,

    /// <summary>Every round of the lesson is done.</summary>
    Finished,
}

/// <summary>
/// A step of a lesson: the numbers Tik and Tak stand on (-1 for none), whether a right answer came at the first try,
/// which car chose first (<see cref="DuoEventKind.Chose"/>) and, for a drop, whether the cars came too near.
/// </summary>
internal readonly record struct DuoEvent(
    DuoEventKind Kind,
    int Tik = -1,
    int Tak = -1,
    bool FirstTry = false,
    bool TikChose = false,
    bool TooNear = false
);

/// <summary>Where the log of the last lesson is.</summary>
internal enum DuoLogState
{
    /// <summary>On the pile by the anthill, waiting to be loaded.</summary>
    Pile,

    /// <summary>Across the two cars.</summary>
    Carried,

    /// <summary>On the ground where it slid down.</summary>
    Fallen,
}

/// <summary>
/// A lesson of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>) without nodes of the scene: told every frame where the
/// two cars are (in the meadow's frame and on the flat of the world), it finds which leaf each stands on, judges a
/// round when both stand, says when one chose first, and in the last lesson carries the log between the cars, lets it
/// slide down when they come too near or go too far apart, and lays it down at the store. The game turns its events
/// into the ants' words, the leaves, the board, the coins and the stamp.
/// </summary>
internal sealed class DuoLesson
{
    private readonly IReadOnlyList<DuoTask> tasks;
    private readonly Vector2 pile;
    private readonly Vector2 store;
    private Vector2? lastTik,
        lastTak;
    private float tikStill,
        takStill;
    private (int Tik, int Tak)? judged;
    private (bool Tik, int Number)? chosen;
    private bool spacingSaid;
    private DuoTask? answered;

    internal DuoLessonKind Kind { get; }

    /// <summary>The rounds done, or the logs laid down at the store.</summary>
    internal int Done { get; private set; }

    internal int Goal => DuoPlans.Goal(Kind);

    /// <summary>Wrong answers in the round under way, and in the whole lesson.</summary>
    internal int Mistakes { get; private set; }

    internal int AllMistakes { get; private set; }

    internal bool Over => Kind != DuoLessonKind.Free && Done >= Goal;

    internal DuoTask? Task => Kind is DuoLessonKind.Free or DuoLessonKind.Log || Over ? null : tasks[Done];

    /// <summary>
    /// The round the board shows: the one just answered while both cars still stand on its pair, so that the board
    /// never puts the next target beside the numbers of the last one; otherwise the round under way.
    /// </summary>
    internal DuoTask? Shown => answered ?? Task;

    /// <summary>The number each car stands on now in its own grid (-1 for none), for the board and the corner panel.</summary>
    internal int TikOn { get; private set; } = -1;

    internal int TakOn { get; private set; } = -1;

    /// <summary>The car that chose first in the round under way and its number, for the board.</summary>
    internal (bool Tik, int Number)? Chosen => chosen;

    internal DuoLogState Log { get; private set; } = DuoLogState.Pile;

    /// <summary>Where the log lies on the flat of the world while it is not carried.</summary>
    internal Vector2 LogAt { get; private set; }

    /// <summary>How often the log slid down; after <see cref="DuoPlans.WideAfter"/> the cars may be farther apart.</summary>
    internal int Drops { get; private set; }

    internal bool Wide => Drops >= DuoPlans.WideAfter;

    internal DuoLesson(DuoLessonKind kind, IReadOnlyList<DuoTask> tasks, Vector2 pile, Vector2 store)
    {
        Kind = kind;
        this.tasks = tasks;
        this.pile = pile;
        this.store = store;
        LogAt = pile;
    }

    /// <summary>The cars were set somewhere else: their stops start anew.</summary>
    internal void Teleported()
    {
        lastTik = lastTak = null;
        tikStill = takStill = 0;
    }

    /// <summary>
    /// A step: where Tik and Tak are in the meadow's frame and on the flat of the world, after <paramref name="dt"/>
    /// seconds.
    /// </summary>
    internal List<DuoEvent> Tick(Vector2 tikLocal, Vector2 takLocal, Vector2 tikFlat, Vector2 takFlat, float dt)
    {
        var events = new List<DuoEvent>();
        tikStill = Still(ref lastTik, tikFlat, tikStill, dt);
        takStill = Still(ref lastTak, takFlat, takStill, dt);
        bool tikStands = tikStill >= DuoPlans.StandTime,
            takStands = takStill >= DuoPlans.StandTime;
        if (Kind == DuoLessonKind.Log)
        {
            TickLog(tikFlat, takFlat, tikStands, takStands, events);
            return events;
        }
        TikOn = tikStands ? DuoPlans.LeafAt(true, tikLocal) ?? -1 : -1;
        TakOn = takStands ? DuoPlans.LeafAt(false, takLocal) ?? -1 : -1;
        if (Over)
            return events;
        if (TikOn < 0 || TakOn < 0)
        {
            judged = null;
            answered = null;
            if (TikOn < 0 && TakOn < 0)
                chosen = null;
            else if (Kind is DuoLessonKind.Together or DuoLessonKind.Five or DuoLessonKind.Ten or DuoLessonKind.More)
            {
                var first = TikOn >= 0 ? (true, TikOn) : (false, TakOn);
                if (chosen != first)
                {
                    chosen = first;
                    events.Add(new DuoEvent(DuoEventKind.Chose, TikOn, TakOn, TikChose: first.Item1));
                }
            }
            return events;
        }
        if (judged == (TikOn, TakOn))
            return events;
        judged = (TikOn, TakOn);
        if (Kind == DuoLessonKind.Free)
        {
            events.Add(new DuoEvent(DuoEventKind.Sum, TikOn, TakOn));
            return events;
        }
        if (!DuoRules.Right(Kind, tasks[Done], TikOn, TakOn))
        {
            Mistakes++;
            AllMistakes++;
            events.Add(new DuoEvent(DuoEventKind.Wrong, TikOn, TakOn));
            return events;
        }
        events.Add(new DuoEvent(DuoEventKind.Right, TikOn, TakOn, FirstTry: Mistakes == 0));
        answered = tasks[Done];
        Done++;
        Mistakes = 0;
        chosen = null;
        if (Over)
            events.Add(new DuoEvent(DuoEventKind.Finished));
        return events;
    }

    private static float Still(ref Vector2? last, Vector2 now, float still, float dt)
    {
        float speed = last is { } before && dt > 0 ? before.DistanceTo(now) / dt : 0;
        last = now;
        return speed < DuoPlans.StillSpeed ? still + dt : 0;
    }

    private void TickLog(Vector2 tik, Vector2 tak, bool tikStands, bool takStands, List<DuoEvent> events)
    {
        float apart = tik.DistanceTo(tak);
        if (Log == DuoLogState.Carried)
        {
            var middle = (tik + tak) / 2;
            if (!DuoRules.Holds(apart, Wide))
            {
                Log = DuoLogState.Fallen;
                LogAt = middle;
                Drops++;
                events.Add(new DuoEvent(DuoEventKind.Dropped, TooNear: apart < DuoPlans.LogMin));
            }
            else if (middle.DistanceTo(store) <= DuoPlans.StoreReach)
            {
                Done++;
                Log = DuoLogState.Pile;
                LogAt = pile;
                events.Add(new DuoEvent(DuoEventKind.Delivered));
                if (Over)
                    events.Add(new DuoEvent(DuoEventKind.Finished));
            }
            return;
        }
        if (Over)
            return;
        bool near = tik.DistanceTo(LogAt) <= DuoPlans.LoadReach && tak.DistanceTo(LogAt) <= DuoPlans.LoadReach;
        if (!near || !tikStands || !takStands)
        {
            if (!near)
                spacingSaid = false;
            return;
        }
        if (!DuoRules.Holds(apart, Wide))
        {
            if (!spacingSaid)
                events.Add(new DuoEvent(DuoEventKind.Spacing, TooNear: apart < DuoPlans.LogMin));
            spacingSaid = true;
            return;
        }
        spacingSaid = false;
        Log = DuoLogState.Carried;
        events.Add(new DuoEvent(DuoEventKind.Loaded));
    }

    /// <summary>Where the arrows of the last lesson lead: to the log while it lies, to the store while it is carried.</summary>
    internal Vector2 Goes => Log == DuoLogState.Carried ? store : LogAt;
}
