using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the traffic park.</summary>
internal enum TrafficEventKind
{
    /// <summary>A rule was kept: the car waited at red, let the animals cross, turned the right way…</summary>
    Kept,

    /// <summary>A rule was broken: the warden whistles and the car goes back before the place.</summary>
    Broken,

    /// <summary>The warden says which way to turn at the next crossroads.</summary>
    Instruction,

    /// <summary>The warden says it again, just before the crossroads.</summary>
    Reminder,

    /// <summary>The lesson's goal is reached (the final drive: its route is driven).</summary>
    Finished,

    /// <summary>The car drove out of the park.</summary>
    Abandoned,
}

/// <summary>Which rule was broken.</summary>
internal enum TrafficMistake
{
    RedLight,
    Crossing,
    WrongTurn,
    NoStop,
    TooFast,
}

/// <summary>What the traffic light shows to a car coming up from the near street.</summary>
internal enum TrafficSignal
{
    /// <summary>Amber blinks: the light is off, as outside a lesson that needs it.</summary>
    Blinking,
    Red,
    RedAmber,
    Green,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct TrafficEvent(
    TrafficEventKind Kind,
    TrafficRule Rule,
    TrafficMistake Mistake = default,
    TrafficMove Wanted = default,
    TrafficMove Made = default
);

/// <summary>
/// One lesson of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>), without scene nodes: it is told where the car is in
/// the park's frame and which way it faces, works out how fast it goes, and watches the places of the lesson's rule:
/// the traffic light (red until the car has stood at its line), the zebra crossing (the animals cross once the car
/// stands before it), the STOP sign (the car must stand before it goes on), the street of the nursery (slowly) and the
/// crossroads (the way the warden said). A broken rule gives the place where the car is put back
/// (<see cref="ResetPoint"/>); <see cref="Teleported"/> is called once it is there. A lesson under way is not saved.
/// </summary>
internal sealed class TrafficLesson
{
    private enum LightPhase
    {
        Red,
        Amber,
        Go,
        Free,
        Passed,
    }

    private enum WalkPhase
    {
        Waiting,
        Crossing,
        Crossed,
        Passed,
    }

    private enum StopPhase
    {
        Armed,
        Stood,
        Passed,
    }

    private readonly Random random;
    private readonly List<TrafficEvent> events = new();

    private Vector2 last;
    private bool fresh = true;
    private float outside;

    private LightPhase light;
    private float lightHold,
        amber;

    private WalkPhase walk;
    private float walkHold;

    private StopPhase stop;
    private float stopHold;

    private bool inSlow;
    private int slowEntry;
    private float slowFast;

    private int inside = -1,
        insideTravel;

    /// <summary>How far along <see cref="TrafficParkPlans.FinalRoute"/> the final drive is.</summary>
    private int routeIndex;

    internal TrafficRule Rule { get; }

    /// <summary>How many times the rule was kept (the final drive: crossroads passed the right way).</summary>
    internal int Kept { get; private set; }

    internal int Goal => TrafficParkPlans.Goal(Rule);

    /// <summary>How many times the warden whistled.</summary>
    internal int Mistakes { get; private set; }

    internal bool Done { get; private set; }

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>The crossroads the warden's last word is for, and which way to go there; -1 without one.</summary>
    internal int InstructionNode { get; private set; } = -1;

    internal TrafficMove Instruction { get; private set; }

    /// <summary>The way the car comes to <see cref="InstructionNode"/>.</summary>
    internal int InstructionTravel { get; private set; }

    private bool reminded;

    /// <summary>Where the car goes back to after the last broken rule, and the way it faces there.</summary>
    internal Vector2 ResetPoint { get; private set; }

    internal Vector2 ResetDirection { get; private set; }

    /// <summary>Whether the car is in the street of the nursery now.</summary>
    internal bool InSlowStreet => inSlow;

    internal bool UsesLight => Rule is TrafficRule.Light or TrafficRule.Final;

    internal bool UsesCrossing => Rule is TrafficRule.Crossing or TrafficRule.Final;

    internal bool UsesStop => Rule is TrafficRule.Stop or TrafficRule.Final;

    internal bool UsesSlow => Rule is TrafficRule.Slow or TrafficRule.Final;

    internal bool UsesTurns => Rule is TrafficRule.Turns or TrafficRule.Final;

    /// <summary>What the traffic light shows to the car coming from the near street.</summary>
    internal TrafficSignal Signal =>
        !UsesLight ? TrafficSignal.Blinking
        : light == LightPhase.Red ? TrafficSignal.Red
        : light == LightPhase.Amber ? TrafficSignal.RedAmber
        : TrafficSignal.Green;

    /// <summary>The animals wait at the zebra (or cross it) while the car may not drive over it.</summary>
    internal bool WalkersWaiting => UsesCrossing && walk == WalkPhase.Waiting;

    /// <summary>How far over the zebra the animals are, 0 to 1 while they cross; they wave once over.</summary>
    internal float WalkProgress { get; private set; }

    internal bool WalkersCrossing => UsesCrossing && walk == WalkPhase.Crossing;

    internal bool WalkersWaving => UsesCrossing && walk is WalkPhase.Crossed or WalkPhase.Passed;

    /// <summary>The side of the near street the animals start from: 0 the gate's, 1 the far one; it changes each crossing.</summary>
    internal int WalkSide { get; private set; }

    internal TrafficLesson(TrafficRule rule, int seed)
    {
        Rule = rule;
        random = new Random(seed);
        light =
            rule == TrafficRule.Final && random.NextDouble() >= TrafficParkPlans.FinalRedChance
                ? LightPhase.Free
                : LightPhase.Red;
        if (UsesTurns)
            Instruct(TrafficParkPlans.GateNode, 1);
    }

    /// <summary>
    /// A step: the car is at <paramref name="p"/> facing <paramref name="facing"/>, both in the park's frame. Returns what
    /// happened; after a broken rule the step stops, and the car must be put back at <see cref="ResetPoint"/>.
    /// </summary>
    internal IReadOnlyList<TrafficEvent> Tick(Vector2 p, Vector2 facing, float dt)
    {
        events.Clear();
        if (Done || dt <= 0)
            return events;
        float raw = fresh ? 0 : (p - last).Length() / dt;
        fresh = false;
        last = p;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        if (facing.LengthSquared() > .0001f)
            facing = facing.Normalized();
        if (!TrafficParkPlans.InPark(p, TrafficParkPlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Done = true;
                events.Add(new(TrafficEventKind.Abandoned, Rule));
            }
            return events;
        }
        outside = 0;
        var front = p + facing * 1.5f;
        if (UsesLight && TickLight(p, front, facing, dt))
            return events;
        if (UsesCrossing && TickCrossing(p, front, facing, dt))
            return events;
        if (UsesStop && TickStop(p, front, facing, dt))
            return events;
        if (UsesSlow && TickSlow(p, dt))
            return events;
        TickCrossroads(p);
        return events;
    }

    /// <summary>The car was put back after a broken rule: it stands, and the places of the rules start again.</summary>
    internal void Teleported(Vector2 p)
    {
        last = p;
        fresh = true;
        Speed = 0;
        light = LightPhase.Red;
        if (Rule == TrafficRule.Final && random.NextDouble() >= TrafficParkPlans.FinalRedChance)
            light = LightPhase.Free;
        lightHold = amber = 0;
        if (walk == WalkPhase.Crossing)
            WalkProgress = 0;
        walk = WalkPhase.Waiting;
        walkHold = 0;
        stop = StopPhase.Armed;
        stopHold = 0;
        inSlow = false;
        slowFast = 0;
        inside = TrafficParkPlans.NodeAt(p);
        reminded = false;
    }

    /// <summary>Whether the car is on a way up to a line and faces along it.</summary>
    private static bool OnApproach(TrafficApproach way, Vector2 p, Vector2 facing) =>
        way.Offset(p) < TrafficParkPlans.HalfStreet + 1
        && way.Progress(p) > -1.5f
        && way.Progress(p) < way.LineProgress + 4
        && facing.Dot(way.Direction) > .5f;

    /// <summary>Whether the car stands still close before a line.</summary>
    private bool WaitsAt(TrafficApproach way, Vector2 front) =>
        Speed < TrafficParkPlans.StopSpeed
        && way.Progress(front) >= way.LineProgress - TrafficParkPlans.WaitReach
        && way.Progress(front) <= way.LineProgress + .2f;

    private bool TickLight(Vector2 p, Vector2 front, Vector2 facing, float dt)
    {
        var way = TrafficParkPlans.Light;
        bool on = OnApproach(way, p, facing);
        bool over = on && way.Progress(front) > way.LineProgress + .2f;
        switch (light)
        {
            case LightPhase.Red:
            case LightPhase.Amber:
                if (over)
                    return Break(TrafficMistake.RedLight, way.Point(3.5f), way.Direction);
                if (light == LightPhase.Amber)
                {
                    amber += dt;
                    if (amber >= TrafficParkPlans.AmberSeconds)
                        light = LightPhase.Go;
                }
                else if (on && WaitsAt(way, front))
                {
                    lightHold += dt;
                    if (lightHold >= TrafficParkPlans.StopHold)
                    {
                        light = LightPhase.Amber;
                        amber = 0;
                    }
                }
                else
                    lightHold = 0;
                break;
            case LightPhase.Go:
            case LightPhase.Free:
                if (on && way.Progress(front) > way.LineProgress + 1)
                {
                    if (light == LightPhase.Go)
                        Keep(TrafficRule.Light);
                    light = LightPhase.Passed;
                }
                break;
            case LightPhase.Passed:
                if (way.Offset(p) > TrafficParkPlans.HalfStreet + 1 || way.Progress(p) < -2)
                {
                    light =
                        Rule == TrafficRule.Final && random.NextDouble() >= TrafficParkPlans.FinalRedChance
                            ? LightPhase.Free
                            : LightPhase.Red;
                    lightHold = 0;
                }
                break;
        }
        return Done;
    }

    private bool TickCrossing(Vector2 p, Vector2 front, Vector2 facing, float dt)
    {
        var way = TrafficParkPlans.Crossing;
        bool on = OnApproach(way, p, facing);
        bool over = on && way.Progress(front) > way.LineProgress + .2f;
        switch (walk)
        {
            case WalkPhase.Waiting:
            case WalkPhase.Crossing:
                if (over && !(walk == WalkPhase.Crossing && WalkProgress >= 1))
                {
                    if (walk == WalkPhase.Crossing)
                        WalkProgress = 0;
                    return Break(TrafficMistake.Crossing, way.Point(1.5f), way.Direction);
                }
                if (walk == WalkPhase.Crossing)
                {
                    WalkProgress = Mathf.Min(1, WalkProgress + dt / TrafficParkPlans.CrossSeconds);
                    if (WalkProgress >= 1)
                        walk = WalkPhase.Crossed;
                }
                else if (on && WaitsAt(way, front))
                {
                    walkHold += dt;
                    if (walkHold >= TrafficParkPlans.StopHold)
                    {
                        walk = WalkPhase.Crossing;
                        WalkProgress = 0;
                    }
                }
                else
                    walkHold = 0;
                break;
            case WalkPhase.Crossed:
                if (on && way.Progress(front) > way.LineProgress + 2 * TrafficParkPlans.ZebraHalfWidth + 1.5f)
                {
                    walk = WalkPhase.Passed;
                    Keep(TrafficRule.Crossing);
                }
                break;
            case WalkPhase.Passed:
                if (way.Offset(p) > TrafficParkPlans.HalfStreet + 1 || way.Progress(p) > way.LineProgress + 12)
                {
                    // The animals now wait on the side they crossed to, for the next car.
                    walk = WalkPhase.Waiting;
                    WalkSide = 1 - WalkSide;
                    WalkProgress = 0;
                    walkHold = 0;
                }
                break;
        }
        return Done;
    }

    private bool TickStop(Vector2 p, Vector2 front, Vector2 facing, float dt)
    {
        var way = TrafficParkPlans.StopSign;
        bool on = OnApproach(way, p, facing);
        switch (stop)
        {
            case StopPhase.Armed:
                if (on && way.Progress(front) > way.LineProgress + .2f)
                    return Break(TrafficMistake.NoStop, way.Point(5), way.Direction);
                if (on && WaitsAt(way, front))
                {
                    stopHold += dt;
                    if (stopHold >= TrafficParkPlans.StopHold)
                        stop = StopPhase.Stood;
                }
                else
                    stopHold = 0;
                break;
            case StopPhase.Stood:
                if (on && way.Progress(front) > way.LineProgress + 1)
                {
                    stop = StopPhase.Passed;
                    Keep(TrafficRule.Stop);
                }
                break;
            case StopPhase.Passed:
                if (!on)
                {
                    stop = StopPhase.Armed;
                    stopHold = 0;
                }
                break;
        }
        return Done;
    }

    private bool TickSlow(Vector2 p, float dt)
    {
        float from = TrafficParkPlans.SlowFrom,
            to = TrafficParkPlans.SlowTo;
        bool lane = Mathf.Abs(p.X - TrafficParkPlans.SlowLane) < TrafficParkPlans.HalfStreet + 1.5f;
        bool now = lane && p.Y > from && p.Y < to;
        if (now && !inSlow)
        {
            slowEntry = p.Y < (from + to) / 2 ? 0 : 1;
            slowFast = 0;
        }
        if (now)
        {
            slowFast = Speed > TrafficParkPlans.SlowLimit ? slowFast + dt : 0;
            if (slowFast > TrafficParkPlans.SlowGrace)
            {
                inSlow = false;
                return slowEntry == 0
                    ? Break(TrafficMistake.TooFast, new(TrafficParkPlans.SlowLane, from + .7f), new(0, 1))
                    : Break(TrafficMistake.TooFast, new(TrafficParkPlans.SlowLane, to - .7f), new(0, -1));
            }
        }
        else if (inSlow && lane && (slowEntry == 0 ? p.Y >= to : p.Y <= from))
            Keep(TrafficRule.Slow);
        inSlow = now;
        return Done;
    }

    /// <summary>The car comes into a crossroads and leaves it: the way it left is checked against the warden's word.</summary>
    private void TickCrossroads(Vector2 p)
    {
        int node = TrafficParkPlans.NodeAt(p);
        if (UsesTurns && !reminded && InstructionNode >= 0 && node < 0)
        {
            var to = TrafficParkPlans.Node(InstructionNode) - p;
            if (to.Length() < 11 && to.Dot(TrafficParkPlans.Direction(InstructionTravel)) > 0)
            {
                reminded = true;
                events.Add(new(TrafficEventKind.Reminder, TrafficRule.Turns, Wanted: Instruction));
            }
        }
        if (node == inside)
            return;
        if (inside >= 0)
        {
            int exit = TrafficParkPlans.DirectionOf(p - TrafficParkPlans.Node(inside));
            LeftCrossroads(inside, insideTravel, exit);
            if (Done)
                return;
        }
        inside = node;
        if (node >= 0)
        {
            insideTravel = (TrafficParkPlans.DirectionOf(p - TrafficParkPlans.Node(node)) + 2) & 3;
            if (Rule == TrafficRule.Final && node == TrafficParkPlans.FinalRoute[^1] && routeIndex >= Goal)
                Finish();
        }
    }

    /// <summary>The car left crossroads <paramref name="node"/>, having come in going <paramref name="travel"/>.</summary>
    private void LeftCrossroads(int node, int travel, int exit)
    {
        if (!UsesTurns || node != InstructionNode)
            return;
        var made = TrafficParkPlans.MoveOf(travel, exit);
        if (made != Instruction)
        {
            var back = TrafficParkPlans.Neighbour(node, (travel + 2) & 3);
            var direction = TrafficParkPlans.Direction(travel);
            var point =
                back == TrafficParkPlans.Gate ? TrafficParkPlans.Start : TrafficParkPlans.Node(node) - direction * 12;
            Mistakes++;
            ResetPoint = point;
            ResetDirection = direction;
            events.Add(new(TrafficEventKind.Broken, TrafficRule.Turns, TrafficMistake.WrongTurn, Instruction, made));
            inside = -1;
            return;
        }
        int next = TrafficParkPlans.Neighbour(node, exit);
        if (Rule == TrafficRule.Final)
        {
            routeIndex++;
            Kept++;
            if (routeIndex < Goal)
                Instruct(next, exit);
            else
                InstructionNode = -1;
            return;
        }
        Keep(TrafficRule.Turns);
        if (!Done && next >= 0)
            Instruct(next, exit);
    }

    /// <summary>The warden's word for the next crossroads, which the car comes to going <paramref name="travel"/>.</summary>
    private void Instruct(int node, int travel)
    {
        TrafficMove move;
        if (Rule == TrafficRule.Final)
        {
            int index = Array.IndexOf(TrafficParkPlans.FinalRoute, node, routeIndex);
            if (index < 0 || index + 1 >= TrafficParkPlans.FinalRoute.Length)
                return;
            move = TrafficParkPlans.MoveOf(
                travel,
                TrafficParkPlans.DirectionTo(node, TrafficParkPlans.FinalRoute[index + 1])
            );
        }
        else
        {
            var possible = new[] { TrafficMove.Right, TrafficMove.Left, TrafficMove.Straight }
                .Where(m => TrafficParkPlans.Neighbour(node, TrafficParkPlans.Turn(travel, m)) >= 0)
                .ToList();
            // Right and left are what the lesson is about; straight on only now and then.
            var turns = possible.Where(m => m != TrafficMove.Straight).ToList();
            if (turns.Count > 0 && (possible.Count == turns.Count || random.NextDouble() < .8))
                possible = turns;
            // The first two words are one right and one left, where they can be.
            if (Kept == 1 && possible.Count > 1 && possible.Contains(Opposite(firstTurn)))
                possible = new() { Opposite(firstTurn) };
            move = possible[random.Next(possible.Count)];
            if (Kept == 0)
                firstTurn = move;
        }
        InstructionNode = node;
        InstructionTravel = travel;
        Instruction = move;
        reminded = false;
        events.Add(new(TrafficEventKind.Instruction, TrafficRule.Turns, Wanted: move));
    }

    private TrafficMove firstTurn = TrafficMove.Straight;

    private static TrafficMove Opposite(TrafficMove move) =>
        move switch
        {
            TrafficMove.Right => TrafficMove.Left,
            TrafficMove.Left => TrafficMove.Right,
            _ => TrafficMove.Right,
        };

    private void Keep(TrafficRule place)
    {
        if (Rule != TrafficRule.Final)
            Kept++;
        events.Add(new(TrafficEventKind.Kept, place));
        if (Rule != TrafficRule.Final && Kept >= Goal)
            Finish();
    }

    private void Finish()
    {
        Done = true;
        InstructionNode = -1;
        events.Add(new(TrafficEventKind.Finished, Rule));
    }

    /// <summary>A rule is broken: the car goes back to <paramref name="point"/>, facing <paramref name="direction"/>.</summary>
    private bool Break(TrafficMistake mistake, Vector2 point, Vector2 direction)
    {
        Mistakes++;
        ResetPoint = point;
        ResetDirection = direction;
        events.Add(new(TrafficEventKind.Broken, PlaceOf(mistake), mistake, Instruction));
        return true;
    }

    private static TrafficRule PlaceOf(TrafficMistake mistake) =>
        mistake switch
        {
            TrafficMistake.RedLight => TrafficRule.Light,
            TrafficMistake.Crossing => TrafficRule.Crossing,
            TrafficMistake.NoStop => TrafficRule.Stop,
            TrafficMistake.TooFast => TrafficRule.Slow,
            _ => TrafficRule.Turns,
        };

    /// <summary>Whether the final drive went well enough for its stamp.</summary>
    internal bool Earned => Done && (Rule != TrafficRule.Final || Mistakes <= TrafficParkPlans.FinalMistakes);
}
