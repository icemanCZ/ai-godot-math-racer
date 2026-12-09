using System.Collections.Generic;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

public enum MazeEventKind
{
    /// <summary>A car came to its closed gate, the one that opens next.</summary>
    Waiting,

    /// <summary>The other car stood on a plate that makes another number: the gate stays closed.</summary>
    Wrong,

    /// <summary>The other car stood on the right plate: the gate opens.</summary>
    Opened,

    /// <summary>A car came into the courtyard with the chest.</summary>
    Courtyard,

    /// <summary>Every gate is open and both cars are in the courtyard: the chest opens.</summary>
    Finished,
}

/// <summary>What happened in a step of a garden: to which gate and plate, and which car did it (the first or the second).</summary>
internal readonly record struct MazeEvent(MazeEventKind Kind, int Gate, int Plate, bool First);

/// <summary>
/// A garden of the maze for two under way (<c>docs/MAZE_PLAN.md</c>), without a scene: the gates that close it and
/// their tasks (<see cref="MazeRules"/>), which of them are open, and where both cars are. A gate opens only when the
/// other car stands still on its right plate for a moment, and only once the gates before it are open; a gate a garden
/// does not use stands open. The game tells it where the cars are each frame and turns its events into words, coins and
/// the gates of the garden.
/// </summary>
internal sealed class MazeRun
{
    private readonly Vector2?[] last = new Vector2?[2];
    private readonly float[] still = new float[2];
    private readonly int[] standingOn = { -1, -1 };
    private readonly bool[] judged = new bool[2];
    private readonly bool[] inCourtyard = new bool[2];
    private readonly bool[] announced = new bool[2];
    private readonly int[] waited = { -1, -1 };

    public MazeGardenKind Kind { get; }

    public MazeTask[] Tasks { get; }

    /// <summary>How many gates the garden closes; the others stand open.</summary>
    public int Count => Tasks.Length;

    /// <summary>How many of its gates are open, in their order.</summary>
    public int Opened { get; private set; }

    /// <summary>The gate that opens next, or -1 once all are open.</summary>
    public int Current => Opened < Count ? Opened : -1;

    /// <summary>Whether the garden is done: the chest is open.</summary>
    public bool Over { get; private set; }

    /// <summary>The plate that was tried last and how long it still shows red or green.</summary>
    public (int Gate, int Plate, bool Right, float Time) Flash { get; private set; } = (-1, -1, false, 0);

    public MazeRun(MazeGardenKind kind, MazeTask[] tasks)
    {
        Kind = kind;
        Tasks = tasks;
    }

    /// <summary>Whether a gate is open: one before the gate that opens next, or one the garden does not use.</summary>
    public bool IsOpen(int gate) => gate >= Count || gate < Opened;

    /// <summary>Whether a car is in the courtyard now, for the checks and the words.</summary>
    public bool Arrived(bool first) => inCourtyard[first ? 0 : 1];

    /// <summary>The cars were set somewhere new: how fast they move starts again from there.</summary>
    public void Teleported()
    {
        last[0] = last[1] = null;
        still[0] = still[1] = 0;
    }

    /// <summary>A step of the garden with both cars where they are now, as points of the frame.</summary>
    public List<MazeEvent> Tick(Vector2 first, Vector2 second, float dt)
    {
        var events = new List<MazeEvent>();
        if (Over || dt <= 0)
            return events;
        if (Flash.Time > 0)
            Flash = Flash with { Time = Mathf.Max(0, Flash.Time - dt) };
        Step(0, first, dt, events);
        Step(1, second, dt, events);
        if (Opened == Count && inCourtyard[0] && inCourtyard[1])
        {
            Over = true;
            events.Add(new MazeEvent(MazeEventKind.Finished, -1, -1, true));
        }
        return events;
    }

    private void Step(int car, Vector2 at, float dt, List<MazeEvent> events)
    {
        bool first = car == 0;
        float speed = last[car] is { } before ? before.DistanceTo(at) / dt : 0;
        last[car] = at;
        still[car] = speed < MazePlans.StandSpeed ? still[car] + dt : 0;
        // The chest wants both cars in the courtyard at once; each is said once, the first time it comes in.
        inCourtyard[car] = MazePlans.InCourtyard(at);
        if (inCourtyard[car] && !announced[car])
        {
            announced[car] = true;
            events.Add(new MazeEvent(MazeEventKind.Courtyard, -1, -1, first));
        }
        int gate = Current;
        if (gate < 0)
            return;
        var plan = MazePlans.Gates[gate];
        if (plan.First == first)
        {
            // The car of the closed gate waits before it.
            if (
                waited[car] != gate
                && at.DistanceTo(plan.Middle) < MazePlans.WaitReach
                && at.Y < plan.Z
                && Mathf.Sign(at.X) == plan.Side
            )
            {
                waited[car] = gate;
                events.Add(new MazeEvent(MazeEventKind.Waiting, gate, -1, first));
            }
            return;
        }
        int plate = -1;
        for (int i = 0; i < plan.Plates.Length; i++)
            if (MazePlans.OnPlate(at, plan.Plates[i]))
                plate = i;
        if (plate != standingOn[car])
        {
            standingOn[car] = plate;
            judged[car] = false;
        }
        if (plate < 0 || judged[car] || still[car] < MazePlans.StandTime)
            return;
        judged[car] = true;
        if (plate == Tasks[gate].Right)
        {
            Opened++;
            Flash = (gate, plate, true, 1.5f);
            // A car that stands on the plate of a gate opened now must step off before it tries the next one.
            standingOn[0] = standingOn[1] = -2;
            events.Add(new MazeEvent(MazeEventKind.Opened, gate, plate, first));
        }
        else
        {
            Flash = (gate, plate, false, 1.5f);
            events.Add(new MazeEvent(MazeEventKind.Wrong, gate, plate, first));
        }
    }
}
