using System;
using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>Where a call of a lesson of the rescue station stands.</summary>
internal enum RescuePhase
{
    /// <summary>The garages lesson: the car visits the three garages.</summary>
    Garages,

    /// <summary>The phone rings: the number is dialled.</summary>
    Dial,

    /// <summary>The door of the service lights up: the car stops on its pad.</summary>
    Garage,

    /// <summary>The fire brigade's tank is filled at a hydrant.</summary>
    Water,

    /// <summary>Out to the place: the fire is put out, the little animal or the young one is taken on.</summary>
    Out,

    /// <summary>The little animal to the infirmary, or the young one home to its mother.</summary>
    Carry,

    /// <summary>Back to the station, where the phone rings again.</summary>
    Back,
}

/// <summary>What happened in a step of a lesson of the rescue station.</summary>
internal enum RescueEventKind
{
    /// <summary>The garages lesson: the car stopped in front of a garage it had not seen.</summary>
    Shown,

    /// <summary>The number dialled reaches the service wanted.</summary>
    DialRight,

    /// <summary>The number dialled is busy: another service, or none.</summary>
    DialWrong,

    /// <summary>The car stopped in front of the garage wanted: its door rolls up and the car is a rescue car.</summary>
    GarageRight,

    /// <summary>The car stopped in front of another garage: its door stays shut.</summary>
    GarageWrong,

    /// <summary>The tank is full.</summary>
    Filled,

    /// <summary>The tank is empty and the fire still burns: water from the hydrant by the road.</summary>
    WaterOut,

    /// <summary>The fire is out.</summary>
    FireOut,

    /// <summary>The little animal is on the stretcher.</summary>
    Loaded,

    /// <summary>A rough drive: the little animal cries out.</summary>
    Ouch,

    /// <summary>The little animal is at the infirmary and gets its bandage.</summary>
    Treated,

    /// <summary>The lost young one is found and sits in the little cage.</summary>
    Found,

    /// <summary>The young one is home with its mother.</summary>
    Home,

    /// <summary>The car is back at the station: the next call comes.</summary>
    Back,

    /// <summary>The lesson's goal is reached.</summary>
    Finished,

    /// <summary>The car drove away from the station in a lesson that stays in the yard.</summary>
    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct RescueEvent(
    RescueEventKind Kind,
    RescueService Service = RescueService.Fire,
    bool FirstTry = false,
    string Dialled = ""
);

/// <summary>
/// Where the things of one call are in the world, on the flat (X and Z): the place by the road or by a wonder, the
/// hydrant of that place (null by a wonder) and the home of a lost young one.
/// </summary>
internal readonly record struct RescueCallPoints(Vector2 Scene, Vector2? Hydrant, Vector2? Home);

/// <summary>
/// One lesson of the rescue station (<c>docs/RESCUE_PLAN.md</c>) without scene nodes: it is told where the car is, in the
/// yard's frame and in the world, and which way it heads; it works out how fast the car goes and how roughly it brakes and
/// turns, and leads each call of the lesson through its phases: the number dialled, the garage, the water, the place, the
/// infirmary or the home, and back to the station. The garages lesson only counts the garages seen. A lesson under way is
/// not saved.
/// </summary>
internal sealed class RescueLesson
{
    private readonly List<RescueEvent> events = new();
    private readonly RescueCall[] calls;
    private readonly RescueCallPoints[] points;

    private Vector2 last;
    private float lastHeading;
    private bool fresh = true;
    private float outside,
        hold,
        braking,
        turning,
        ouchRest;
    private bool armed = true;
    private bool missedDial,
        missedGarage;

    internal RescueLessonKind Kind { get; }

    internal IReadOnlyList<RescueCall> Calls => calls;

    /// <summary>The call under way (an index of <see cref="Calls"/>).</summary>
    internal int Index { get; private set; }

    internal RescueCall? Call => Index < calls.Length ? calls[Index] : null;

    internal RescueCallPoints? Points => Index < points.Length ? points[Index] : null;

    internal RescuePhase Phase { get; private set; }

    /// <summary>How long the call has been in its phase (s).</summary>
    internal float PhaseTime { get; private set; }

    /// <summary>The calls helped (the garages lesson: the garages seen).</summary>
    internal int Done { get; private set; }

    internal int Goal => RescuePlans.Goal(Kind);

    /// <summary>Wrong numbers and wrong garages.</summary>
    internal int Mistakes { get; private set; }

    /// <summary>The garages seen in the garages lesson, a bit for each service.</summary>
    internal int Seen { get; private set; }

    /// <summary>The water in the tank, 0 to 1.</summary>
    internal float Water { get; private set; }

    /// <summary>What is left of the fire of the call, in tanks of water.</summary>
    internal float FireLeft { get; private set; }

    /// <summary>Whether the hose sprays now.</summary>
    internal bool Spraying { get; private set; }

    /// <summary>Whether the tank fills at a hydrant now.</summary>
    internal bool Filling { get; private set; }

    /// <summary>The tank is filled at the hydrant of the place by the road, not at the station.</summary>
    internal bool WaterFromRoad { get; private set; }

    /// <summary>The cries of pain of the call's little animal.</summary>
    internal int Ouches { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The big alarm gives its stamp only with at most <see cref="RescuePlans.BigAlarmMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != RescueLessonKind.BigAlarm || Mistakes <= RescuePlans.BigAlarmMistakes;

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>Whether the phone lights the keys of the number of this call.</summary>
    internal bool LitKeys => Phase == RescuePhase.Dial && RescuePlans.LitKeys(Kind, Index);

    /// <summary>Whether the call's number was dialled wrong before it was right.</summary>
    internal bool MissedDial => missedDial;

    /// <summary>Whether the golden arrows show now: in the lessons of finding they wait a while.</summary>
    internal bool ArrowsShown =>
        Phase switch
        {
            RescuePhase.Garages or RescuePhase.Dial or RescuePhase.Garage => false,
            RescuePhase.Out when Call is { Service: RescueService.Police } => PhaseTime
                >= RescuePlans.ArrowsAfterCrying,
            RescuePhase.Out when Kind is RescueLessonKind.Where or RescueLessonKind.BigAlarm => PhaseTime
                >= RescuePlans.ArrowsAfter,
            _ => true,
        };

    /// <param name="kind">The lesson.</param>
    /// <param name="calls">Its calls (<see cref="RescuePlans.Calls"/>).</param>
    /// <param name="points">Where the things of each call are in the world.</param>
    internal RescueLesson(RescueLessonKind kind, RescueCall[] calls, RescueCallPoints[] points)
    {
        Kind = kind;
        this.calls = calls;
        this.points = points;
        Phase = kind == RescueLessonKind.Garages ? RescuePhase.Garages : RescuePhase.Dial;
    }

    /// <summary>A number dialled on the phone and the green handset pressed.</summary>
    internal IReadOnlyList<RescueEvent> Dial(string number)
    {
        events.Clear();
        if (Over || Phase != RescuePhase.Dial || Call is not { } call)
            return events;
        if (!RescuePlans.Reaches(number, call.Service, call.Only112))
        {
            Mistakes++;
            missedDial = true;
            events.Add(new(RescueEventKind.DialWrong, call.Service, Dialled: number));
            return events;
        }
        events.Add(new(RescueEventKind.DialRight, call.Service, !missedDial, number));
        Enter(RescuePhase.Garage);
        return events;
    }

    /// <summary>
    /// A step: the car is at <paramref name="local"/> in the yard's frame and at <paramref name="world"/> on the flat,
    /// heading <paramref name="heading"/> (radians about Y). Returns what happened.
    /// </summary>
    internal IReadOnlyList<RescueEvent> Tick(Vector2 local, Vector2 world, float heading, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        // A jump no car can drive is the game putting the car somewhere: it is not a drive, and no reason to cry out.
        if (!fresh && (world - last).Length() / dt > RescuePlans.Jump)
            Teleported(world, heading);
        float raw = fresh ? 0 : (world - last).Length() / dt;
        float turn = fresh ? 0 : Mathf.AngleDifference(lastHeading, heading) / dt;
        float before = Speed;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        if (!fresh)
        {
            braking += (Mathf.Max(0, (before - Speed) / dt) - braking) * (1 - Mathf.Exp(-dt / .25f));
            turning += (Mathf.Abs(turn) * Speed - turning) * (1 - Mathf.Exp(-dt / .3f));
        }
        fresh = false;
        last = world;
        lastHeading = heading;
        PhaseTime += dt;
        ouchRest = Mathf.Max(0, ouchRest - dt);
        bool inYard = RescuePlans.InYard(local, 1);
        if (!RescuePlans.GoesOut(Kind))
        {
            if (!RescuePlans.InYard(local, RescuePlans.LeaveMargin))
            {
                outside += dt;
                if (outside > 1)
                {
                    Over = true;
                    events.Add(new(RescueEventKind.Abandoned));
                }
                return events;
            }
            outside = 0;
        }
        if (Speed > 1.5f)
            armed = true;
        bool standing = Speed < RescuePlans.StopSpeed;
        Spraying = false;
        Filling = false;
        switch (Phase)
        {
            case RescuePhase.Garages:
                if (StoppedOnGarage(local, standing, dt) is { } shown && (Seen & (1 << (int)shown)) == 0)
                {
                    Seen |= 1 << (int)shown;
                    Done++;
                    events.Add(new(RescueEventKind.Shown, shown));
                    if (Done >= Goal)
                        Finish();
                }
                break;
            case RescuePhase.Garage:
                if (StoppedOnGarage(local, standing, dt) is { } garage && Call is { } call)
                {
                    if (garage != call.Service)
                    {
                        Mistakes++;
                        missedGarage = true;
                        events.Add(new(RescueEventKind.GarageWrong, garage));
                        break;
                    }
                    events.Add(new(RescueEventKind.GarageRight, garage, !missedGarage));
                    if (Kind == RescueLessonKind.Phone)
                        CallDone();
                    else if (call.Service == RescueService.Fire)
                    {
                        FireLeft = call.Strength;
                        WaterFromRoad = false;
                        Enter(RescuePhase.Water);
                    }
                    else
                        Enter(RescuePhase.Out);
                }
                break;
            case RescuePhase.Water:
                TickWater(local, world, standing, dt);
                break;
            case RescuePhase.Out:
                TickOut(world, standing, dt);
                break;
            case RescuePhase.Carry:
                TickCarry(local, world, standing, dt);
                break;
            case RescuePhase.Back:
                if (inYard)
                {
                    events.Add(new(RescueEventKind.Back));
                    Enter(RescuePhase.Dial);
                }
                break;
        }
        return events;
    }

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 world, float heading)
    {
        last = world;
        lastHeading = heading;
        fresh = true;
        Speed = 0;
        hold = 0;
        braking = 0;
        turning = 0;
        armed = false;
    }

    /// <summary>The garage whose pad the car has stood on long enough after driving, or null.</summary>
    private RescueService? StoppedOnGarage(Vector2 local, bool standing, float dt)
    {
        RescueService? on = null;
        for (int i = 0; i < 3; i++)
            if (RescuePlans.OnPad(RescuePlans.GaragePad((RescueService)i), local))
                on = (RescueService)i;
        if (on == null || !standing || !armed)
        {
            hold = 0;
            return null;
        }
        hold += dt;
        if (hold < RescuePlans.StopHold)
            return null;
        hold = 0;
        armed = false;
        return on;
    }

    /// <summary>Whether the car has stood within <paramref name="reach"/> of a point long enough.</summary>
    private bool StoodBy(Vector2 world, Vector2 point, float reach, bool standing, float dt)
    {
        if (world.DistanceTo(point) > reach || !standing)
        {
            hold = 0;
            return false;
        }
        hold += dt;
        if (hold < RescuePlans.StopHold)
            return false;
        hold = 0;
        return true;
    }

    private void TickWater(Vector2 local, Vector2 world, bool standing, float dt)
    {
        bool atStation = RescuePlans.OnPad(RescuePlans.HydrantPad, local);
        bool atRoad = Points is { Hydrant: { } hydrant } && world.DistanceTo(hydrant) <= RescuePlans.HydrantReach;
        if (!standing || !(atStation || atRoad))
            return;
        Filling = true;
        Water = Mathf.Min(1, Water + RescuePlans.FillRate * dt);
        if (Water < 1)
            return;
        events.Add(new(RescueEventKind.Filled));
        Enter(RescuePhase.Out);
    }

    private void TickOut(Vector2 world, bool standing, float dt)
    {
        if (Call is not { } call || Points is not { } at)
            return;
        switch (call.Service)
        {
            case RescueService.Fire:
                if (!standing || world.DistanceTo(at.Scene) > RescuePlans.Reach)
                    return;
                Spraying = true;
                float sprayed = Mathf.Min(RescuePlans.SprayRate * dt, Mathf.Min(Water, FireLeft));
                Water -= sprayed;
                FireLeft -= sprayed;
                if (FireLeft <= .001f)
                {
                    FireLeft = 0;
                    Spraying = false;
                    events.Add(new(RescueEventKind.FireOut));
                    CallDone();
                }
                else if (Water <= .001f)
                {
                    Water = 0;
                    Spraying = false;
                    WaterFromRoad = true;
                    events.Add(new(RescueEventKind.WaterOut));
                    Enter(RescuePhase.Water);
                }
                break;
            case RescueService.Ambulance:
                if (StoodBy(world, at.Scene, RescuePlans.Reach, standing, dt))
                {
                    Ouches = 0;
                    braking = 0;
                    turning = 0;
                    ouchRest = RescuePlans.OuchRest;
                    events.Add(new(RescueEventKind.Loaded, call.Service));
                    Enter(RescuePhase.Carry);
                }
                break;
            default:
                if (StoodBy(world, at.Scene, RescuePlans.Reach, standing, dt))
                {
                    events.Add(new(RescueEventKind.Found, call.Service));
                    Enter(RescuePhase.Carry);
                }
                break;
        }
    }

    private void TickCarry(Vector2 local, Vector2 world, bool standing, float dt)
    {
        if (Call is not { } call)
            return;
        if (call.Service == RescueService.Ambulance)
        {
            if (
                ouchRest <= 0
                && Speed > 2
                && (braking > RescuePlans.RoughBraking || turning > RescuePlans.RoughTurning)
            )
            {
                Ouches++;
                ouchRest = RescuePlans.OuchRest;
                events.Add(new(RescueEventKind.Ouch));
            }
            if (RescuePlans.OnPad(RescuePlans.InfirmaryPad, local) && standing)
            {
                hold += dt;
                if (hold >= RescuePlans.StopHold)
                {
                    hold = 0;
                    events.Add(new(RescueEventKind.Treated));
                    CallDone();
                }
            }
            else
                hold = 0;
            return;
        }
        if (Points is { Home: { } home } && StoodBy(world, home, RescuePlans.Reach, standing, dt))
        {
            events.Add(new(RescueEventKind.Home));
            CallDone();
        }
    }

    /// <summary>A call is helped: the next one comes once the car is back at the station (or at once in the yard).</summary>
    private void CallDone()
    {
        Done++;
        missedDial = false;
        missedGarage = false;
        Water = 0;
        FireLeft = 0;
        if (Done >= calls.Length)
        {
            Finish();
            return;
        }
        Index++;
        Enter(RescuePhase.Back);
    }

    private void Enter(RescuePhase phase)
    {
        Phase = phase;
        PhaseTime = 0;
        hold = 0;
    }

    private void Finish()
    {
        Over = true;
        events.Add(new(RescueEventKind.Finished));
    }
}
