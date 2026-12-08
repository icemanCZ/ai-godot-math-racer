using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the clock plaza.</summary>
internal enum ClockEventKind
{
    /// <summary>The round: the car passed the next number, which lights up and is counted aloud.</summary>
    Counted,

    /// <summary>The car stopped at the hour that was wanted: the cuckoo calls it.</summary>
    Right,

    /// <summary>The car stopped at another hour: the doors stay shut.</summary>
    Wrong,

    /// <summary>The car drives round the ring the wrong way.</summary>
    WrongWay,

    /// <summary>The lesson of listening: the cuckoo calls the hour again, as nothing happened for a while.</summary>
    CallAgain,

    /// <summary>A stopped clock by a road went onto the trailer.</summary>
    Loaded,

    /// <summary>A stopped clock was set to its hour and goes again.</summary>
    Fixed,

    /// <summary>After the full card: the car stopped at the hour the valley's day is set to.</summary>
    TimeSet,

    /// <summary>The lesson's goal is reached.</summary>
    Finished,

    /// <summary>The car drove away from the plaza.</summary>
    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct ClockEvent(
    ClockEventKind Kind,
    int Hour = 0,
    int Wanted = 0,
    bool FirstTry = false,
    int Clock = -1
);

/// <summary>
/// One lesson of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>), or the setting of the valley's time after a full card,
/// without scene nodes: it is told where the car is in the plaza's frame and which way it faces, works out how fast it
/// goes, which hour of the ring it is at and whether it stands on that hour's pad, and decides what a stop means: the
/// hour that was wanted, another one, a clock set going again. The round lesson counts the numbers passed clockwise; the
/// lesson of the stopped clocks takes a clock when the car stands by its post. A lesson under way is not saved.
/// </summary>
internal sealed class ClockLesson
{
    private readonly List<ClockEvent> events = new();
    private readonly int[] targets;
    private readonly bool[] fixedClocks;
    private readonly Vector2[] clockPoints;
    private readonly int[] clockHours;

    private Vector2 last;
    private bool fresh = true;
    private float outside,
        hold,
        wrongWay,
        wrongWayRest,
        idle;
    private bool armed;
    private bool missedThis;
    private int nextRound;

    /// <summary>The lesson, or null while the valley's time is set after a full card.</summary>
    internal ClockLessonKind? Kind { get; }

    /// <summary>The valley's time is set to the night half of the day (the moon) rather than the day (the sun).</summary>
    internal bool Night { get; }

    internal bool SettingTime => Kind == null;

    /// <summary>How many hours were set (the round: numbers passed; the stopped clocks: clocks set going).</summary>
    internal int Done { get; private set; }

    internal int Goal => Kind is { } kind ? ClockPlans.Goal(kind) : 1;

    /// <summary>How many stops were at the wrong hour.</summary>
    internal int Mistakes { get; private set; }

    /// <summary>How many hours were set at the first try.</summary>
    internal int FirstTries { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The big day gives its stamp only with at most <see cref="ClockPlans.BigDayMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != ClockLessonKind.BigDay || Mistakes <= ClockPlans.BigDayMistakes;

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>The angle of the car round the middle of the plaza, clockwise from twelve.</summary>
    internal float Angle { get; private set; }

    internal bool OnRing { get; private set; }

    /// <summary>The numbers lit in the round, a bit for each hour (bit 0 is the twelve).</summary>
    internal int Lit { get; private set; }

    /// <summary>Which of the hours of the lesson is wanted now (an index of <see cref="Targets"/>).</summary>
    internal int Index { get; private set; }

    internal IReadOnlyList<int> Targets => targets;

    /// <summary>The hour wanted now: the lesson's, or that of the clock on the trailer; 0 when none is.</summary>
    internal int Target =>
        Kind == ClockLessonKind.Stopped ? (Carrying >= 0 ? clockHours[Carrying] : 0)
        : Index < targets.Length ? targets[Index]
        : 0;

    /// <summary>The scene of the day wanted now, in the lessons of the day.</summary>
    internal DayScene? Scene =>
        Kind is ClockLessonKind.Day or ClockLessonKind.BigDay && Index < ClockPlans.Day.Length
            ? ClockPlans.Day[Index]
            : null;

    /// <summary>The stopped clock on the trailer, or -1.</summary>
    internal int Carrying { get; private set; } = -1;

    /// <summary>Which stopped clocks go again.</summary>
    internal bool[] FixedClocks => (bool[])fixedClocks.Clone();

    /// <summary>Whether the pad of the hour wanted now glows gold.</summary>
    internal bool GoldPad => Kind is { } kind && Target > 0 && ClockPlans.GoldPad(kind, Index);

    /// <summary>A lesson that sets hours (the round and the setting of the time have none to set).</summary>
    /// <param name="kind">The lesson, or null to set the valley's time.</param>
    /// <param name="seed">Draws the hours of the lesson.</param>
    /// <param name="night">Setting the time: the moon's half of the day.</param>
    /// <param name="fixedClocks">The stopped clocks: which ones go already.</param>
    /// <param name="clockPoints">The stopped clocks: where they stand, in the plaza's frame.</param>
    /// <param name="clockHours">The stopped clocks: the hour each shows.</param>
    internal ClockLesson(
        ClockLessonKind? kind,
        int seed,
        bool night = false,
        bool[]? fixedClocks = null,
        Vector2[]? clockPoints = null,
        int[]? clockHours = null
    )
    {
        Kind = kind;
        Night = night;
        targets = kind is { } k ? ClockPlans.Targets(k, seed) : Array.Empty<int>();
        this.fixedClocks = (bool[])(fixedClocks ?? new bool[ClockPlans.Clocks]).Clone();
        this.clockPoints = clockPoints ?? Array.Empty<Vector2>();
        this.clockHours = clockHours ?? Array.Empty<int>();
        if (kind == ClockLessonKind.Stopped)
            Done = this.fixedClocks.Count(going => going);
    }

    /// <summary>
    /// A step: the car is at <paramref name="p"/> facing <paramref name="facing"/>, both in the plaza's frame. Returns
    /// what happened.
    /// </summary>
    internal IReadOnlyList<ClockEvent> Tick(Vector2 p, Vector2 facing, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        float raw = fresh ? 0 : (p - last).Length() / dt;
        fresh = false;
        last = p;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        if (facing.LengthSquared() > .0001f)
            facing = facing.Normalized();
        if (Kind != ClockLessonKind.Stopped)
        {
            if (!ClockPlans.InPlaza(p, ClockPlans.LeaveMargin))
            {
                outside += dt;
                if (outside > 1)
                {
                    Over = true;
                    events.Add(new(ClockEventKind.Abandoned));
                }
                return events;
            }
            outside = 0;
        }
        Angle = ClockPlans.AngleOf(p);
        OnRing = ClockPlans.OnRing(p);
        float along = facing.Dot(ClockPlans.Clockwise(Angle));
        TickWrongWay(along, dt);
        if (Speed > ClockPlans.DriveSpeed)
            armed = true;
        if (Kind == ClockLessonKind.Round)
        {
            TickRound(along);
            return events;
        }
        if (Kind == ClockLessonKind.Stopped && Carrying < 0)
        {
            TickFetch(p, dt);
            return events;
        }
        if (Kind == ClockLessonKind.Listen)
        {
            idle += dt;
            if (idle > ClockPlans.CallAgain)
            {
                idle = 0;
                events.Add(new(ClockEventKind.CallAgain, Wanted: Target));
            }
        }
        if (OnRing && armed && Speed < ClockPlans.StopSpeed)
        {
            hold += dt;
            if (hold >= ClockPlans.StopHold)
            {
                hold = 0;
                armed = false;
                int hour = ClockPlans.HourAt(Angle);
                if (ClockPlans.FromHour(Angle, hour) <= ClockPlans.PadHalfAngle)
                    Decide(hour);
                else
                    armed = true;
            }
        }
        else
            hold = 0;
        return events;
    }

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 p)
    {
        last = p;
        fresh = true;
        Speed = 0;
        hold = 0;
        armed = false;
    }

    /// <summary>Driving round the ring against the hands, for a while: said once, then not again for some time.</summary>
    private void TickWrongWay(float along, float dt)
    {
        wrongWayRest = Mathf.Max(0, wrongWayRest - dt);
        if (OnRing && Speed > ClockPlans.DriveSpeed && along < -.5f)
        {
            wrongWay += dt;
            if (wrongWay > .8f && wrongWayRest <= 0)
            {
                wrongWayRest = 10;
                events.Add(new(ClockEventKind.WrongWay));
            }
        }
        else
            wrongWay = 0;
    }

    /// <summary>The round: each number passed clockwise in turn lights up; twelve of them end the lesson.</summary>
    private void TickRound(float along)
    {
        if (!OnRing || along < .3f || Speed < .8f)
            return;
        int hour = ClockPlans.HourAt(Angle);
        int bit = 1 << (hour % 12);
        if ((Lit & bit) != 0 || ClockPlans.FromHour(Angle, hour) > 8 * Mathf.Pi / 180)
            return;
        if (Lit != 0 && hour != nextRound)
            return;
        Lit |= bit;
        nextRound = hour % 12 + 1;
        Done++;
        events.Add(new(ClockEventKind.Counted, hour));
        if (Done >= 12)
            Finish();
    }

    /// <summary>The lesson of the stopped clocks, with an empty trailer: a clock is taken when the car stands by it.</summary>
    private void TickFetch(Vector2 p, float dt)
    {
        int near = -1;
        float best = ClockPlans.ClockReach;
        for (int i = 0; i < clockPoints.Length && i < fixedClocks.Length; i++)
        {
            float d = (clockPoints[i] - p).Length();
            if (!fixedClocks[i] && d < best)
            {
                best = d;
                near = i;
            }
        }
        if (near < 0 || Speed >= ClockPlans.StopSpeed)
        {
            hold = 0;
            return;
        }
        hold += dt;
        if (hold < ClockPlans.StopHold)
            return;
        hold = 0;
        armed = false;
        missedThis = false;
        Carrying = near;
        events.Add(new(ClockEventKind.Loaded, clockHours[near], Clock: near));
    }

    /// <summary>The car stood on the pad of <paramref name="hour"/>.</summary>
    private void Decide(int hour)
    {
        if (SettingTime)
        {
            events.Add(new(ClockEventKind.TimeSet, hour));
            Finish();
            return;
        }
        int wanted = Target;
        if (wanted == 0)
            return;
        if (hour != wanted)
        {
            Mistakes++;
            missedThis = true;
            idle = 0;
            events.Add(new(ClockEventKind.Wrong, hour, wanted));
            return;
        }
        bool first = !missedThis;
        missedThis = false;
        idle = 0;
        if (first)
            FirstTries++;
        Done++;
        if (Kind == ClockLessonKind.Stopped)
        {
            int clock = Carrying;
            fixedClocks[clock] = true;
            Carrying = -1;
            events.Add(new(ClockEventKind.Fixed, hour, wanted, first, clock));
            if (fixedClocks.All(going => going))
                Finish();
            return;
        }
        Index++;
        events.Add(new(ClockEventKind.Right, hour, wanted, first));
        if (Index >= targets.Length)
            Finish();
    }

    private void Finish()
    {
        Over = true;
        events.Add(new(ClockEventKind.Finished));
    }
}
