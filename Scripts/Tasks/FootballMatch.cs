using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What a step of the football pitch did, for the referee's words and the game.</summary>
internal enum FootballEventKind
{
    /// <summary>The kick-off: the ball is free to play.</summary>
    Whistle,

    /// <summary>The ball went into the goal at <see cref="FootballEvent.End"/>.</summary>
    Goal,

    /// <summary>The ball lay stuck too long and the referee threw it back onto the centre spot.</summary>
    ThrownIn,
}

internal readonly record struct FootballEvent(FootballEventKind Kind, int End = 0);

/// <summary>
/// The ball of the football pitch and the match on it (<c>docs/FOOTBALL_PLAN.md</c>), without the scene: the ball rolls
/// among the cars whenever a car is near; while a match is on, it waits on the centre spot at a kick-off, a goal waits
/// for the scorer's question (<see cref="Count"/>) and the score is kept. The cars' speed is read from how far they
/// moved, so that a car set somewhere (<see cref="Teleported"/>) does not kick. Nothing of it is saved.
/// </summary>
internal sealed class FootballMatch
{
    private readonly Vector2?[] last = new Vector2?[2];
    private readonly List<FootballCar> cars = new();
    private Vector2 stuckAt = FootballPlans.Centre;
    private float stuckTime;
    private float returnIn;

    public FootballBall Ball { get; } = new();

    /// <summary>Whether a match is on; otherwise the ball only rolls where the cars push it.</summary>
    public bool Playing { get; private set; }

    /// <summary>The valid goals of the first car and of the second in the match under way.</summary>
    public int First { get; private set; }

    public int Second { get; private set; }

    /// <summary>How long the ball still waits on the centre spot at a kick-off (s).</summary>
    public float Hold { get; private set; }

    /// <summary>The end of the goal that waits for the scorer's question, or 0.</summary>
    public int Waiting { get; private set; }

    /// <summary>How many goals were scored in the match, valid or not, which draws nothing but is shown in the checks.</summary>
    public int Shots { get; private set; }

    /// <summary>A match begins: no goals, and a kick-off.</summary>
    public void Begin()
    {
        Playing = true;
        First = 0;
        Second = 0;
        Shots = 0;
        Kickoff();
    }

    /// <summary>The match is over (or stopped): the ball rolls free again, from the centre spot.</summary>
    public void Stop()
    {
        Playing = false;
        Waiting = 0;
        Hold = 0;
        Ball.Place(FootballPlans.Centre);
        ResetStuck();
    }

    /// <summary>The ball goes onto the centre spot and waits there for the whistle.</summary>
    public void Kickoff()
    {
        Ball.Place(FootballPlans.Centre);
        Waiting = 0;
        Hold = FootballPlans.KickoffHold;
        ResetStuck();
    }

    /// <summary>The cars were set somewhere: their next step is not a push.</summary>
    public void Teleported()
    {
        last[0] = null;
        last[1] = null;
    }

    /// <summary>
    /// The question of the goal that waits was answered: right (<paramref name="valid"/>) gives its car the point.
    /// Returns whether the match is won with it. A kick-off follows unless it is.
    /// </summary>
    public bool Count(bool valid)
    {
        if (Waiting == 0)
            return false;
        bool first = FootballRules.FirstScores(Waiting);
        if (valid && first)
            First++;
        else if (valid)
            Second++;
        bool won = FootballRules.Winner(First, Second) != null;
        if (!won)
            Kickoff();
        else
            Waiting = 0;
        return won;
    }

    /// <summary>
    /// Moves the ball on among the cars (the second is null in the game for one): each car is its middle and the way
    /// it faces on the pitch. Returns what happened.
    /// </summary>
    public List<FootballEvent> Tick(
        Vector2 first,
        Vector2 firstForward,
        Vector2? second,
        Vector2 secondForward,
        float dt
    )
    {
        var events = new List<FootballEvent>();
        cars.Clear();
        AddCar(0, first, firstForward, dt);
        if (second is { } other)
            AddCar(1, other, secondForward, dt);
        else
            last[1] = null;
        if (Waiting != 0 || dt <= 0)
            return events;
        if (Hold > 0)
        {
            Hold -= dt;
            Ball.Place(FootballPlans.Centre);
            if (Hold <= 0)
            {
                Hold = 0;
                events.Add(new FootballEvent(FootballEventKind.Whistle));
            }
            return events;
        }
        // Outside a match a ball in the net rolls back onto the centre spot after a moment.
        if (Ball.InGoal != 0)
        {
            returnIn -= dt;
            if (returnIn <= 0)
                Ball.Place(FootballPlans.Centre);
            return events;
        }
        float halfPlus = FootballRules.GoalHalf(1, First, Second),
            halfMinus = FootballRules.GoalHalf(-1, First, Second);
        int end = Ball.Step(dt, cars, halfPlus, halfMinus);
        if (end != 0)
        {
            Shots++;
            events.Add(new FootballEvent(FootballEventKind.Goal, end));
            if (Playing)
                Waiting = end;
            else
                returnIn = 1.5f;
            return events;
        }
        if (Stuck(dt))
        {
            Ball.Place(FootballPlans.Centre);
            ResetStuck();
            events.Add(new FootballEvent(FootballEventKind.ThrownIn));
        }
        return events;
    }

    private void AddCar(int index, Vector2 at, Vector2 forward, float dt)
    {
        var velocity = Vector2.Zero;
        if (last[index] is { } before && dt > 0)
            velocity = ((at - before) / dt).LimitLength(30);
        last[index] = at;
        cars.Add(new FootballCar(at, forward, velocity));
    }

    /// <summary>The ball has hardly moved for a long while in a corner, by a board or by a car.</summary>
    private bool Stuck(float dt)
    {
        var p = Ball.Position;
        if (p.DistanceTo(stuckAt) > FootballPlans.StuckMove)
        {
            stuckAt = p;
            stuckTime = 0;
            return false;
        }
        stuckTime += dt;
        if (stuckTime < FootballPlans.StuckTime)
            return false;
        bool byBoard =
            FootballPlans.HalfLength - Mathf.Abs(p.X) < 2.5f
            || p.Y - FootballPlans.Near < 2.5f
            || FootballPlans.Far - p.Y < 2.5f;
        bool byCar = false;
        foreach (var car in cars)
            byCar |= car.Center.DistanceTo(p) < 3.2f;
        if (byBoard || byCar)
            return true;
        stuckTime = 0;
        return false;
    }

    private void ResetStuck()
    {
        stuckAt = Ball.Position;
        stuckTime = 0;
    }
}
