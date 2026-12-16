using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the music glade.</summary>
internal enum MusicEventKind
{
    /// <summary>A task begins (<see cref="MusicEvent.Number"/> is its index).</summary>
    Asked,

    /// <summary>The car must be put where the task starts (<see cref="MusicLesson.Pose"/>).</summary>
    Reset,

    /// <summary>The task's sound plays (again): its tune, tone, drum, rhythm, band, instrument or the music box.</summary>
    Sound,

    /// <summary>The car stood on a bar of the stairs (<see cref="MusicEvent.Number"/>): it rings out and lights up.</summary>
    Bar,

    /// <summary>The bar wanted was found (<see cref="MusicEvent.Number"/>).</summary>
    ToneRight,

    /// <summary>Another bar than the one wanted (<see cref="MusicEvent.Number"/>; <see cref="MusicEvent.Wanted"/>).</summary>
    ToneWrong,

    /// <summary>Up to the bird or down to the bear, as the tone or the voice wanted.</summary>
    EndRight,

    /// <summary>To the other end (<see cref="MusicEvent.Flag"/>: the high one).</summary>
    EndWrong,

    /// <summary>Something was loaded (<see cref="MusicEvent.Load"/>).</summary>
    Loaded,

    /// <summary>An instrument on the trailer went back for another one (<see cref="MusicEvent.Load"/>, the old one).</summary>
    Swapped,

    /// <summary>The car stopped where it must bring something first.</summary>
    NoCargo,

    /// <summary>The tune went the way it went (<see cref="MusicEvent.Way"/>).</summary>
    WayRight,

    /// <summary>The car went another way (<see cref="MusicEvent.Way"/>, the way it went).</summary>
    WayWrong,

    /// <summary>The big drum or the nest, as the drum sounded.</summary>
    LoudRight,

    /// <summary>The other one (<see cref="MusicEvent.Flag"/>: the big drum).</summary>
    LoudWrong,

    /// <summary>The music box is not in this bush.</summary>
    BushEmpty,

    /// <summary>The music box is home in the nest: the chicks sleep.</summary>
    BoxHome,

    /// <summary>A tempo lap went well.</summary>
    TempoRight,

    /// <summary>A tempo lap was too fast (<see cref="MusicEvent.Flag"/>) or too slow.</summary>
    TempoWrong,

    /// <summary>The hare or the tortoise, as the band played.</summary>
    QuickRight,

    /// <summary>The other one (<see cref="MusicEvent.Flag"/>: the hare).</summary>
    QuickWrong,

    /// <summary>A tap of the rhythm (<see cref="MusicEvent.Number"/> taps so far).</summary>
    Tapped,

    /// <summary>The rhythm was tapped back.</summary>
    RhythmRight,

    /// <summary>The taps were not the rhythm (<see cref="MusicEvent.Number"/> taps).</summary>
    RhythmWrong,

    /// <summary>The card the woodpecker drummed.</summary>
    CardRight,

    /// <summary>Another card (<see cref="MusicEvent.Number"/>).</summary>
    CardWrong,

    /// <summary>The instrument came to its musician, who plays (<see cref="MusicEvent.Load"/>).</summary>
    InstrumentRight,

    /// <summary>Another instrument than the one that sounded (<see cref="MusicEvent.Load"/>).</summary>
    InstrumentWrong,

    /// <summary>The musician who plays deepest or highest.</summary>
    MusicianRight,

    /// <summary>Another musician (<see cref="MusicEvent.Number"/>).</summary>
    MusicianWrong,

    /// <summary>A tone of a tune played back (<see cref="MusicEvent.Number"/> tones so far).</summary>
    NoteRight,

    /// <summary>Another tone than the next of the tune (<see cref="MusicEvent.Number"/>; <see cref="MusicEvent.Wanted"/>).</summary>
    NoteWrong,

    /// <summary>A bar of the scale climbed (<see cref="MusicEvent.Number"/>).</summary>
    ScaleStep,

    TaskDone,

    Finished,

    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct MusicEvent(
    MusicEventKind Kind,
    int Number = 0,
    int Wanted = 0,
    MusicLoad Load = default,
    ToneWay Way = ToneWay.Same,
    bool Flag = false,
    bool FirstTry = false
);

/// <summary>
/// One lesson of the music glade (<c>docs/MUSIC_PLAN.md</c>) without scene nodes: it is told where the car is in the
/// glade's frame and leads the lesson's tasks (<see cref="MusicRules.Tasks"/>): the bars of the stairs and the pads stood
/// on, what is loaded and brought, the laps of the singing road and the speed of each of their notes, and the taps of
/// the talk key (<see cref="Tap"/>). It says when the task's sound must play (<see cref="MusicEventKind.Sound"/>); the
/// game plays it. A lesson under way is not saved.
/// </summary>
internal sealed class MusicLesson
{
    private readonly List<MusicEvent> events = new();
    private readonly MusicTask[] tasks;
    private readonly List<float> taps = new();
    private readonly bool[] held;

    private Vector2 last;
    private bool fresh = true;
    private float outside,
        hold;
    private bool armed = true;
    private bool acted;
    private (MusicSpot Spot, int Bar) standingAt = (default, -1);
    private bool missed;
    private float clock;
    private float sinceSound;
    private float stayed;
    private float listenFrom;
    private float roadS = -1;
    private float roadRun;
    private int notes,
        notesInBand,
        notesFast;
    private (float S, int Note)[] grooves = Array.Empty<(float, int)>();
    private int lastBar = -1;
    private bool onStump;

    internal MusicLessonKind Kind { get; }

    internal IReadOnlyList<MusicTask> Tasks => tasks;

    internal int Index { get; private set; }

    internal MusicTask? Task => Index < tasks.Length ? tasks[Index] : null;

    internal int Done { get; private set; }

    internal int Goal => tasks.Length;

    internal int Mistakes { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The great concert gives its note only with at most <see cref="MusicPlans.ConcertMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != MusicLessonKind.Concert || Mistakes <= MusicPlans.ConcertMistakes;

    /// <summary>What the trailer carries, or null.</summary>
    internal MusicLoad? Cargo { get; private set; }

    /// <summary>Where the car must be put, and facing which way, when a task resets it.</summary>
    internal (Vector2 Point, Vector2 Direction) Pose { get; private set; } =
        (MusicPlans.Start, MusicPlans.StartDirection);

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>The tones of the tune played back so far, or the bars of the scale climbed.</summary>
    internal int Progress { get; private set; }

    /// <summary>Whether the woodpecker has drummed and the taps of an echo count.</summary>
    internal bool Listening => clock >= listenFrom;

    /// <summary>The taps of the rhythm so far.</summary>
    internal int Taps => taps.Count;

    /// <summary>How far the lap of a tempo task went on the road (m).</summary>
    internal float RoadRun => roadRun;

    /// <summary>The band of the notes of the lap so far: how many sounded and how many in the band wanted.</summary>
    internal (int Notes, int InBand) Lap => (notes, notesInBand);

    /// <summary>Whether a musician holds his instrument in the lesson.</summary>
    internal bool Holds(Instrument instrument) => held[(int)instrument];

    /// <summary>Whether the music box is found already, on the trailer or home.</summary>
    internal bool BoxFound => Cargo is { Kind: MusicCargo.MusicBox };

    /// <summary>The song the singing road plays for the task under way, or null when the task wants none.</summary>
    internal MusicSong? RoadSong =>
        Task is { Kind: MusicTaskKind.Listen or MusicTaskKind.Slow or MusicTaskKind.Fast or MusicTaskKind.Steady } t
            ? t.Song
            : null;

    /// <summary>Whether the taps of the talk key count now: the rhythm on the stump, or a tone of a tune on a bar.</summary>
    internal bool WantsTaps =>
        Task is { Kind: MusicTaskKind.Echo } && onStump
        || Task is { Kind: MusicTaskKind.Melody } && Speed < MusicPlans.StopSpeed && MusicPlans.BarAt(last) != null;

    internal MusicLesson(MusicLessonKind kind, MusicTask[] tasks)
    {
        Kind = kind;
        this.tasks = tasks;
        // In the lesson of the band every musician waits for his instrument; in the concert, those of its tasks.
        held = MusicPlans
            .Instruments.Select(instrument =>
                kind != MusicLessonKind.Band
                && !tasks.Any(t => t.Kind == MusicTaskKind.Fetch && t.Instrument == instrument)
            )
            .ToArray();
    }

    /// <summary>
    /// The game plays the sound of the task <paramref name="delay"/> seconds after it was asked for, once the words before
    /// it are said: the wait before it plays again counts from then, and the taps of an echo count only after the
    /// woodpecker has drummed.
    /// </summary>
    internal void SoundDelayed(float delay)
    {
        sinceSound = -delay;
        if (Task is { Kind: MusicTaskKind.Echo } echo)
            listenFrom = clock + delay + MusicTheory.Length(echo.Rhythm) + .2f;
    }

    /// <summary>The first task begins: what it asks, and where the car must be.</summary>
    internal IReadOnlyList<MusicEvent> Begin()
    {
        events.Clear();
        StartTask();
        return events;
    }

    /// <summary>The car was put somewhere by the game: it stands, and a stop must follow a drive again.</summary>
    internal void Teleported(Vector2 local)
    {
        last = local;
        fresh = true;
        Speed = 0;
        hold = 0;
        armed = false;
        acted = false;
        lastBar = MusicPlans.BarAt(local) ?? -1;
        roadS = -1;
    }

    /// <summary>A step: the car is at <paramref name="local"/> in the glade's frame. Returns what happened.</summary>
    internal IReadOnlyList<MusicEvent> Tick(Vector2 local, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        clock += dt;
        sinceSound += dt;
        if (!fresh && (local - last).Length() / dt > MusicPlans.Jump)
            Teleported(local);
        float raw = fresh ? 0 : (local - last).Length() / dt;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        fresh = false;
        last = local;
        if (!MusicPlans.InYard(local, MusicPlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Over = true;
                events.Add(new(MusicEventKind.Abandoned));
            }
            return events;
        }
        outside = 0;
        if (Task is not { } task)
            return events;
        onStump = MusicPlans.OnPad(MusicPlans.StumpPad, local);
        int? bar = MusicPlans.BarAt(local);
        if (task.Kind == MusicTaskKind.Scale)
            TickScale(bar);
        lastBar = bar ?? -1;
        if (RoadSong != null)
            TickRoad(task, local);
        if (Task != task || Over)
            return events;
        bool standing = Speed < MusicPlans.StopSpeed;
        if (task.Kind == MusicTaskKind.Way && task.Way == ToneWay.Same)
            TickStay(standing, bar, dt);
        if (task.Kind == MusicTaskKind.Echo)
            TickTaps();
        if (Task != task || Over)
            return events;
        // A sound the child may have missed plays again while the car stands and waits.
        bool waits = standing && sinceSound > MusicPlans.Again && HasSound(task);
        if (waits && (task.Kind != MusicTaskKind.Echo || onStump && taps.Count == 0))
            PlaySound();
        if (Speed > 1.5f)
            armed = true;
        var spot = MusicPlans.SpotAt(local);
        var here = (spot, bar ?? -1);
        if (!standing || spot.Kind == MusicSpotKind.None && bar == null || here != standingAt)
        {
            standingAt = standing ? here : (default, -1);
            hold = 0;
            acted = false;
            return events;
        }
        hold += dt;
        if (acted || hold < MusicPlans.StopHold || !armed)
            return events;
        acted = true;
        armed = false;
        Act(task, spot, bar);
        return events;
    }

    /// <summary>
    /// The talk key: a tap of the rhythm on the stump, or the bar the car stands on played again for a tone of a tune
    /// that comes twice. Returns whether it counted.
    /// </summary>
    internal IReadOnlyList<MusicEvent> Tap()
    {
        events.Clear();
        if (Over || !WantsTaps || Task is not { } task)
            return events;
        if (task.Kind == MusicTaskKind.Echo)
        {
            if (clock < listenFrom)
                return events;
            taps.Add(clock);
            events.Add(new(MusicEventKind.Tapped, taps.Count));
            return events;
        }
        if (MusicPlans.BarAt(last) is { } bar)
            Act(task, default, bar);
        return events;
    }

    // ---- The tasks ----

    private void StartTask()
    {
        missed = false;
        Progress = 0;
        stayed = 0;
        roadRun = 0;
        roadS = -1;
        notes = notesInBand = notesFast = 0;
        taps.Clear();
        listenFrom = float.MaxValue;
        if (Task is not { } task)
            return;
        events.Add(new(MusicEventKind.Asked, Index));
        grooves = RoadSong is { } song ? MusicPlans.Grooves(song) : Array.Empty<(float, int)>();
        switch (task.Kind)
        {
            case MusicTaskKind.HighOrLow:
            case MusicTaskKind.Way:
                Cargo = null;
                SetPose(MusicPlans.OnBar(MusicPlans.MiddleBar));
                break;
            case MusicTaskKind.SameTone:
            case MusicTaskKind.Melody:
            case MusicTaskKind.Scale:
                Cargo = null;
                SetPose((MusicPlans.LowPad, MusicPlans.StartDirection));
                break;
            case MusicTaskKind.Listen:
            case MusicTaskKind.Slow:
            case MusicTaskKind.Fast:
            case MusicTaskKind.Steady:
                Cargo = null;
                SetPose((MusicPlans.RoadAt(8), MusicPlans.RoadWay(8)));
                break;
            case MusicTaskKind.FastOrSlow:
                Cargo = null;
                SetPose((new Vector2(3, 10.8f), new Vector2(1, 0)));
                break;
            case MusicTaskKind.Echo:
            case MusicTaskKind.Card:
                Cargo = null;
                SetPose((MusicPlans.StumpPad, MusicPlans.StartDirection));
                break;
            case MusicTaskKind.Lowest:
            case MusicTaskKind.Highest:
                Cargo = null;
                SetPose((new Vector2(8.5f, 27), MusicPlans.StartDirection));
                break;
            case MusicTaskKind.FindLow:
            case MusicTaskKind.LoudOrQuiet:
            case MusicTaskKind.MusicBox:
            case MusicTaskKind.Fetch:
            case MusicTaskKind.Animal:
                if (Cargo is { Kind: not MusicCargo.Instrument })
                    Cargo = null;
                break;
        }
        if (task.Kind == MusicTaskKind.Echo)
            listenFrom = clock + 1 + MusicTheory.Length(task.Rhythm);
        if (HasSound(task) && task.Kind != MusicTaskKind.Animal)
            PlaySound();
    }

    /// <summary>Whether a task has a sound to play at its start and again while the car waits.</summary>
    private static bool HasSound(MusicTask task) =>
        task.Kind
            is MusicTaskKind.HighOrLow
                or MusicTaskKind.Animal
                or MusicTaskKind.Way
                or MusicTaskKind.SameTone
                or MusicTaskKind.LoudOrQuiet
                or MusicTaskKind.MusicBox
                or MusicTaskKind.FastOrSlow
                or MusicTaskKind.Echo
                or MusicTaskKind.Card
                or MusicTaskKind.Fetch
                or MusicTaskKind.Lowest
                or MusicTaskKind.Highest
                or MusicTaskKind.Melody;

    private void PlaySound()
    {
        sinceSound = 0;
        events.Add(new(MusicEventKind.Sound));
        if (Task is { Kind: MusicTaskKind.Echo } echo)
        {
            taps.Clear();
            listenFrom = clock + MusicTheory.Length(echo.Rhythm) + .2f;
        }
    }

    private void SetPose((Vector2 Point, Vector2 Direction) pose)
    {
        Pose = pose;
        events.Add(new(MusicEventKind.Reset));
    }

    private void Mistake()
    {
        Mistakes++;
        missed = true;
    }

    private void TaskDone()
    {
        events.Add(new(MusicEventKind.TaskDone, Index, FirstTry: !missed));
        Done++;
        Index++;
        if (Index >= tasks.Length)
        {
            Over = true;
            events.Add(new(MusicEventKind.Finished));
            return;
        }
        StartTask();
    }

    /// <summary>A stop on a pad or a bar: what it does for the task under way. A stop with nothing to do is passed by.</summary>
    private void Act(MusicTask task, MusicSpot spot, int? bar)
    {
        if (bar is { } stood && task.Kind is not (MusicTaskKind.Animal or MusicTaskKind.HighOrLow))
            events.Add(new(MusicEventKind.Bar, stood));
        switch (task.Kind)
        {
            case MusicTaskKind.FindLow:
            case MusicTaskKind.FindHigh:
                if (bar is not { } found)
                    return;
                int end = task.Kind == MusicTaskKind.FindLow ? 0 : MusicPlans.Bars - 1;
                if (found == end)
                {
                    events.Add(new(MusicEventKind.ToneRight, found));
                    TaskDone();
                }
                else
                    events.Add(new(MusicEventKind.ToneWrong, found, end));
                return;
            case MusicTaskKind.HighOrLow:
            case MusicTaskKind.Animal:
                ActEnds(task, spot, bar);
                return;
            case MusicTaskKind.Way:
                if (task.Way == ToneWay.Same)
                    return;
                var went =
                    spot.Kind == MusicSpotKind.High || bar >= MusicPlans.MiddleBar + 2 ? ToneWay.Up
                    : spot.Kind == MusicSpotKind.Low || bar <= MusicPlans.MiddleBar - 2 ? ToneWay.Down
                    : ToneWay.Same;
                if (went == ToneWay.Same)
                    return;
                if (went != task.Way)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.WayWrong, Way: went));
                    SetPose(MusicPlans.OnBar(MusicPlans.MiddleBar));
                    PlaySound();
                    return;
                }
                events.Add(new(MusicEventKind.WayRight, Way: went));
                TaskDone();
                return;
            case MusicTaskKind.SameTone:
                if (bar is not { } tone)
                    return;
                if (tone != task.Tone)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.ToneWrong, tone, task.Tone));
                    return;
                }
                events.Add(new(MusicEventKind.ToneRight, tone));
                TaskDone();
                return;
            case MusicTaskKind.LoudOrQuiet:
                if (spot.Kind is not (MusicSpotKind.Drum or MusicSpotKind.Nest))
                    return;
                if (spot.Kind == MusicSpotKind.Drum != task.Loud)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.LoudWrong, Flag: spot.Kind == MusicSpotKind.Drum));
                    PlaySound();
                    return;
                }
                events.Add(new(MusicEventKind.LoudRight, Flag: task.Loud));
                TaskDone();
                return;
            case MusicTaskKind.MusicBox:
                ActBox(task, spot);
                return;
            case MusicTaskKind.FastOrSlow:
                if (spot.Kind is not (MusicSpotKind.Hare or MusicSpotKind.Tortoise))
                    return;
                if (spot.Kind == MusicSpotKind.Hare != task.Quick)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.QuickWrong, Flag: spot.Kind == MusicSpotKind.Hare));
                    PlaySound();
                    return;
                }
                events.Add(new(MusicEventKind.QuickRight, Flag: task.Quick));
                TaskDone();
                return;
            case MusicTaskKind.Card:
                if (spot.Kind != MusicSpotKind.Card)
                    return;
                if (spot.Index != task.Card)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.CardWrong, spot.Index));
                    PlaySound();
                    return;
                }
                events.Add(new(MusicEventKind.CardRight, spot.Index));
                TaskDone();
                return;
            case MusicTaskKind.Fetch:
                ActFetch(task, spot);
                return;
            case MusicTaskKind.Lowest:
            case MusicTaskKind.Highest:
                if (spot.Kind != MusicSpotKind.Stage)
                    return;
                var wanted = task.Kind == MusicTaskKind.Lowest ? MusicPlans.Deepest : MusicPlans.Highest;
                if (spot.Index != (int)wanted)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.MusicianWrong, spot.Index));
                    PlaySound();
                    return;
                }
                events.Add(new(MusicEventKind.MusicianRight, spot.Index));
                TaskDone();
                return;
            case MusicTaskKind.Melody:
                if (bar is not { } note)
                    return;
                int next = task.Tones[Progress];
                if (note != next)
                {
                    Mistake();
                    events.Add(new(MusicEventKind.NoteWrong, note, next));
                    return;
                }
                Progress++;
                events.Add(new(MusicEventKind.NoteRight, Progress));
                if (Progress >= task.Tones.Length)
                    TaskDone();
                return;
        }
    }

    /// <summary>Up to the bird or down to the bear: the top platform or bars, or the foot platform or bars.</summary>
    private void ActEnds(MusicTask task, MusicSpot spot, int? bar)
    {
        if (task.Kind == MusicTaskKind.Animal && spot.Kind == MusicSpotKind.Animals)
        {
            if (Cargo != null)
                return;
            Cargo = new MusicLoad(MusicCargo.Animal, Animal: task.Animal);
            events.Add(new(MusicEventKind.Loaded, Load: Cargo.Value));
            PlaySound();
            return;
        }
        bool? high =
            spot.Kind == MusicSpotKind.High || bar >= MusicPlans.Bars - 2 ? true
            : spot.Kind == MusicSpotKind.Low || bar <= 1 ? false
            : null;
        if (high is not { } up)
            return;
        if (task.Kind == MusicTaskKind.Animal && Cargo is not { Kind: MusicCargo.Animal })
        {
            events.Add(new(MusicEventKind.NoCargo));
            return;
        }
        bool wantedHigh =
            task.Kind == MusicTaskKind.Animal ? MusicPlans.IsHigh(task.Animal) : MusicPlans.HighTone(task.Tone) == true;
        if (up != wantedHigh)
        {
            Mistake();
            events.Add(new(MusicEventKind.EndWrong, Flag: up, Load: Cargo ?? default));
            PlaySound();
            return;
        }
        events.Add(new(MusicEventKind.EndRight, Flag: up, Load: Cargo ?? default));
        Cargo = null;
        TaskDone();
    }

    /// <summary>The music box: found in its bush and loaded, then brought home to the nest.</summary>
    private void ActBox(MusicTask task, MusicSpot spot)
    {
        if (spot.Kind == MusicSpotKind.Bush)
        {
            if (Cargo != null)
                return;
            if (spot.Index != task.Bush)
            {
                events.Add(new(MusicEventKind.BushEmpty, spot.Index));
                missed = true;
                return;
            }
            Cargo = new MusicLoad(MusicCargo.MusicBox);
            events.Add(new(MusicEventKind.Loaded, Load: Cargo.Value));
            return;
        }
        if (spot.Kind != MusicSpotKind.Nest)
            return;
        if (Cargo is not { Kind: MusicCargo.MusicBox })
        {
            events.Add(new(MusicEventKind.NoCargo));
            return;
        }
        Cargo = null;
        events.Add(new(MusicEventKind.BoxHome));
        TaskDone();
    }

    /// <summary>An instrument loaded at the shed (another one goes back) and brought to the stage.</summary>
    private void ActFetch(MusicTask task, MusicSpot spot)
    {
        if (spot.Kind == MusicSpotKind.Shed)
        {
            var instrument = (Instrument)spot.Index;
            if (held[spot.Index] || Cargo is { Kind: MusicCargo.Instrument } same && same.Instrument == instrument)
                return;
            if (Cargo is { Kind: MusicCargo.Instrument } old)
                events.Add(new(MusicEventKind.Swapped, Load: old));
            Cargo = new MusicLoad(MusicCargo.Instrument, Instrument: instrument);
            events.Add(new(MusicEventKind.Loaded, Load: Cargo.Value));
            return;
        }
        if (spot.Kind != MusicSpotKind.Stage)
            return;
        if (Cargo is not { Kind: MusicCargo.Instrument } load)
        {
            events.Add(new(MusicEventKind.NoCargo));
            PlaySound();
            return;
        }
        if (load.Instrument != task.Instrument)
        {
            Mistake();
            events.Add(new(MusicEventKind.InstrumentWrong, Load: load));
            return;
        }
        Cargo = null;
        held[(int)load.Instrument] = true;
        events.Add(new(MusicEventKind.InstrumentRight, Load: load));
        TaskDone();
    }

    /// <summary>The way of the same tones: the car stays where it was put until the tune has sounded and a while more.</summary>
    private void TickStay(bool standing, int? bar, float dt)
    {
        if (standing && bar == MusicPlans.MiddleBar)
        {
            stayed += dt;
            if (stayed < MusicPlans.StayHold + MusicTheory.TuneLength(3))
                return;
            events.Add(new(MusicEventKind.WayRight, Way: ToneWay.Same));
            TaskDone();
            return;
        }
        stayed = 0;
        if (!standing || !armed || bar is not { } moved || Math.Abs(moved - MusicPlans.MiddleBar) < 2)
            return;
        Mistake();
        events.Add(new(MusicEventKind.WayWrong, Way: moved > MusicPlans.MiddleBar ? ToneWay.Up : ToneWay.Down));
        SetPose(MusicPlans.OnBar(MusicPlans.MiddleBar));
        PlaySound();
    }

    /// <summary>The scale: each bar from the deepest up in turn; the deepest bar starts it again.</summary>
    private void TickScale(int? bar)
    {
        if (bar is not { } b || b == lastBar)
            return;
        if (b == Progress)
        {
            Progress++;
            events.Add(new(MusicEventKind.ScaleStep, b));
            if (Progress >= MusicPlans.Bars)
                TaskDone();
        }
        else if (b == 0)
            Progress = 1;
    }

    /// <summary>A lap of the singing road: how far it went, and the speed of each note it played.</summary>
    private void TickRoad(MusicTask task, Vector2 local)
    {
        var (s, off) = MusicPlans.NearestOnRoad(local);
        if (off > MusicPlans.RoadHalf + 1.5f)
        {
            roadS = -1;
            return;
        }
        if (roadS < 0)
        {
            roadS = s;
            return;
        }
        float length = MusicPlans.RoadLength;
        float step = Mathf.PosMod(s - roadS + length / 2, length) - length / 2;
        if (Mathf.Abs(step) > 6)
        {
            roadS = s;
            return;
        }
        foreach (var (at, _) in grooves)
            if (Crossed(roadS, s, at, length))
            {
                notes++;
                var band = MusicPlans.BandOf(Speed);
                if (band == Wanted(task))
                    notesInBand++;
                if (band == TempoBand.Fast || Speed > MusicPlans.MiddleTo)
                    notesFast++;
            }
        roadS = s;
        roadRun += Mathf.Abs(step);
        float run = task.Kind == MusicTaskKind.Listen ? MusicPlans.ListenRun : MusicPlans.TempoRun;
        if (roadRun < run)
            return;
        if (task.Kind == MusicTaskKind.Listen || notes > 0 && notesInBand >= notes * MusicPlans.TempoShare)
        {
            events.Add(new(MusicEventKind.TempoRight));
            TaskDone();
            return;
        }
        Mistake();
        bool tooFast = task.Kind != MusicTaskKind.Fast && notesFast * 2 > notes;
        events.Add(new(MusicEventKind.TempoWrong, Flag: tooFast));
        roadRun = 0;
        notes = notesInBand = notesFast = 0;
    }

    private static TempoBand Wanted(MusicTask task) =>
        task.Kind switch
        {
            MusicTaskKind.Slow => TempoBand.Slow,
            MusicTaskKind.Fast => TempoBand.Fast,
            _ => TempoBand.Middle,
        };

    /// <summary>Whether the way from <paramref name="from"/> to <paramref name="to"/> round the road went over a groove.</summary>
    internal static bool Crossed(float from, float to, float at, float length)
    {
        float step = Mathf.PosMod(to - from + length / 2, length) - length / 2;
        if (step == 0)
            return false;
        float a = step > 0 ? from : to,
            b = a + Mathf.Abs(step);
        float x = Mathf.PosMod(at - a, length);
        return x > 0 && x <= b - a;
    }

    /// <summary>The taps of the rhythm are judged once there are as many as its beats, or once the child stopped.</summary>
    private void TickTaps()
    {
        if (Task is not { Kind: MusicTaskKind.Echo } task || taps.Count == 0)
            return;
        bool all = taps.Count >= task.Rhythm.Length && clock - taps[^1] > .35f;
        bool stopped = clock - taps[^1] > MusicPlans.TapWait;
        if (!all && !stopped)
            return;
        if (MusicTheory.Matches(task.Rhythm, taps))
        {
            events.Add(new(MusicEventKind.RhythmRight));
            TaskDone();
            return;
        }
        Mistake();
        events.Add(new(MusicEventKind.RhythmWrong, taps.Count));
        PlaySound();
    }
}
