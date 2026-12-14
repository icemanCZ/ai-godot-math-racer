using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>What happened in a step of a lesson of the wheel of the year.</summary>
internal enum SeasonsEventKind
{
    /// <summary>A task begins (<see cref="SeasonsEvent.Number"/> is its index).</summary>
    Asked,

    /// <summary>The car must be put where the task starts (<see cref="SeasonsLesson.Pose"/>).</summary>
    Reset,

    /// <summary>The sky must change for the task (<see cref="SeasonsEvent.Sky"/>).</summary>
    SkyWanted,

    /// <summary>The car stopped in the quarter wanted (<see cref="SeasonsEvent.Season"/>).</summary>
    Visited,

    /// <summary>The car stopped in another quarter than the one wanted (<see cref="SeasonsEvent.Season"/>).</summary>
    WrongSeason,

    /// <summary>Something was loaded (<see cref="SeasonsEvent.Load"/>).</summary>
    Loaded,

    /// <summary>The trailer has something already.</summary>
    Full,

    /// <summary>The car stopped where it must bring something first.</summary>
    NoCargo,

    /// <summary>A thing of the basket came to its season.</summary>
    ThingRight,

    /// <summary>A thing of the basket came to another season (<see cref="SeasonsEvent.Season"/>), and shows it.</summary>
    ThingWrong,

    /// <summary>The car went through a gate of the year with the arrows (<see cref="SeasonsEvent.Number"/> gates so far).</summary>
    Gate,

    /// <summary>The car went through a gate against the arrows.</summary>
    WrongWay,

    /// <summary>A leaf heap was raked onto the trailer (<see cref="SeasonsEvent.Number"/> so far).</summary>
    Heap,

    /// <summary>The tree's job of a season is done (<see cref="SeasonsEvent.Season"/>).</summary>
    TreeDone,

    /// <summary>What is carried belongs under the tree in another season (<see cref="SeasonsEvent.Season"/>).</summary>
    TreeWrong,

    /// <summary>Leaves were brought before all the heaps were raked.</summary>
    MoreLeaves,

    /// <summary>The panel opens: the looks of the tree to put in order, or the wardrobe.</summary>
    PanelOpen,

    /// <summary>A look of the tree was tapped in its place.</summary>
    LookRight,

    /// <summary>A look of the tree was tapped out of the year's order (<see cref="SeasonsEvent.Season"/>).</summary>
    LookWrong,

    /// <summary>An animal came to its winter place.</summary>
    AnimalRight,

    /// <summary>An animal was brought to another place (<see cref="SeasonsEvent.Place"/>).</summary>
    AnimalWrong,

    /// <summary>The spring came: the animals wake and the birds come back.</summary>
    SpringBack,

    /// <summary>The weather was written on the board.</summary>
    SkyRight,

    /// <summary>Another weather was written (<see cref="SeasonsEvent.Sky"/>).</summary>
    SkyWrong,

    /// <summary>The kite flies: the car drives through the autumn quarter in the wind.</summary>
    KiteUp,

    /// <summary>Clothes went on Hajánek (<see cref="SeasonsEvent.Clothes"/>).</summary>
    DressOn,

    /// <summary>Clothes that are not right for the weather came back to the trailer (<see cref="SeasonsEvent.Clothes"/>).</summary>
    DressWrong,

    /// <summary>The house wanted (<see cref="SeasonsEvent.Number"/> is its day).</summary>
    DayRight,

    /// <summary>Another house (<see cref="SeasonsEvent.Number"/> is its day).</summary>
    DayWrong,

    /// <summary>A house passed on the way of a count (<see cref="SeasonsEvent.Number"/> days so far).</summary>
    Counted,

    /// <summary>The schoolbag went to a school day (<see cref="SeasonsEvent.Number"/>).</summary>
    Schoolbag,

    /// <summary>The schoolbag was taken to the weekend (<see cref="SeasonsEvent.Number"/>).</summary>
    SchoolWrong,

    TaskDone,

    Finished,

    Abandoned,
}

/// <summary>One thing that happened in a step of a lesson.</summary>
internal readonly record struct SeasonsEvent(
    SeasonsEventKind Kind,
    int Number = 0,
    Season Season = Season.Spring,
    SeasonsLoad Load = default,
    WinterPlace Place = WinterPlace.Leaves,
    SkyWeather Sky = SkyWeather.Sun,
    Clothes[]? Clothes = null,
    bool FirstTry = false
);

/// <summary>Whether the car drives, or a panel of the lesson is open.</summary>
internal enum SeasonsPhase
{
    Drive,

    /// <summary>The looks of the tree are tapped in order.</summary>
    Order,

    /// <summary>The wardrobe: clothes are chosen for the trailer.</summary>
    Wardrobe,
}

/// <summary>
/// One lesson of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>) without scene nodes: it is told where the car is in
/// the yard's frame and leads the lesson's tasks (<see cref="SeasonsRules.Tasks"/>): the quarters and pads stopped at,
/// what is loaded and brought, the gates of the year driven through, the leaf heaps raked, the looks of the tree and the
/// clothes chosen in a panel (<see cref="TapLook"/>, <see cref="ToggleClothes"/>), Hajánek dressed and the houses of the
/// week. A lesson under way is not saved.
/// </summary>
internal sealed class SeasonsLesson
{
    private readonly List<SeasonsEvent> events = new();
    private readonly SeasonsTask[] tasks;
    private readonly List<Season> tapped = new();
    private readonly List<Clothes> chosen = new();
    private readonly List<Clothes> worn = new();
    private readonly bool[] heaps = new bool[SeasonsPlans.Heaps];
    private readonly bool[] bags = new bool[SeasonsPlans.Days];
    private readonly List<WinterAnimal> placed = new();

    private Vector2 last;
    private bool fresh = true;
    private float outside,
        hold;
    private bool armed = true;
    private bool acted;
    private (SeasonsSpot Spot, Season? Quarter) standingAt;
    private bool missed;
    private int gates;
    private float kiteRun;
    private int padIn = -1;

    internal SeasonsLessonKind Kind { get; }

    internal IReadOnlyList<SeasonsTask> Tasks => tasks;

    internal int Index { get; private set; }

    internal SeasonsTask? Task => Index < tasks.Length ? tasks[Index] : null;

    internal int Done { get; private set; }

    internal int Goal => tasks.Length;

    internal int Mistakes { get; private set; }

    internal bool Over { get; private set; }

    /// <summary>The great year gives its stamp only with at most <see cref="SeasonsPlans.YearMistakes"/> mistakes.</summary>
    internal bool Earned => Kind != SeasonsLessonKind.Year || Mistakes <= SeasonsPlans.YearMistakes;

    internal SeasonsPhase Phase { get; private set; }

    /// <summary>What the trailer carries, or null.</summary>
    internal SeasonsLoad? Cargo { get; private set; }

    /// <summary>Where the car must be put, and facing which way, when a task resets it.</summary>
    internal (Vector2 Point, Vector2 Direction) Pose { get; private set; } =
        (SeasonsPlans.Start, SeasonsPlans.StartDirection);

    /// <summary>How fast the car goes, worked out from where it was (m/s).</summary>
    internal float Speed { get; private set; }

    /// <summary>The gates of the year driven through on a round so far.</summary>
    internal int Gates => gates;

    /// <summary>The looks of the tree tapped in order so far.</summary>
    internal IReadOnlyList<Season> Tapped => tapped;

    /// <summary>The clothes chosen in the wardrobe's panel so far.</summary>
    internal IReadOnlyList<Clothes> Chosen => chosen;

    /// <summary>What Hajánek wears in the task under way.</summary>
    internal IReadOnlyList<Clothes> Worn => worn;

    /// <summary>The leaf heaps raked already.</summary>
    internal bool Raked(int heap) => heap >= 0 && heap < heaps.Length && heaps[heap];

    /// <summary>Whether the schoolbag came to a day already.</summary>
    internal bool HasBag(int day) => day >= 0 && day < bags.Length && bags[day];

    /// <summary>The animals that are at their winter places.</summary>
    internal IReadOnlyList<WinterAnimal> Placed => placed;

    /// <summary>Whether the spring came back in the lesson of the animals.</summary>
    internal bool SpringCame { get; private set; }

    /// <summary>How far the kite flew through the autumn quarter (m).</summary>
    internal float KiteFlown => kiteRun;

    internal SeasonsLesson(SeasonsLessonKind kind, SeasonsTask[] tasks)
    {
        Kind = kind;
        this.tasks = tasks;
    }

    /// <summary>The first task begins: what it asks, and where the car must be.</summary>
    internal IReadOnlyList<SeasonsEvent> Begin()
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
        padIn = DayPadAt(local);
    }

    /// <summary>A step: the car is at <paramref name="local"/> in the yard's frame. Returns what happened.</summary>
    internal IReadOnlyList<SeasonsEvent> Tick(Vector2 local, float dt)
    {
        events.Clear();
        if (Over || dt <= 0)
            return events;
        var before = last;
        if (!fresh && (local - last).Length() / dt > SeasonsPlans.Jump)
            Teleported(local);
        float raw = fresh ? 0 : (local - last).Length() / dt;
        Speed += (raw - Speed) * (1 - Mathf.Exp(-dt / .2f));
        bool moved = !fresh;
        fresh = false;
        last = local;
        if (!SeasonsPlans.InYard(local, SeasonsPlans.LeaveMargin))
        {
            outside += dt;
            if (outside > 1)
            {
                Over = true;
                events.Add(new(SeasonsEventKind.Abandoned));
            }
            return events;
        }
        outside = 0;
        if (Phase != SeasonsPhase.Drive || Task is not { } task)
            return events;
        if (moved)
        {
            if (task.Kind == SeasonsTaskKind.Round)
                TickRound(before, local);
            else if (task.Kind == SeasonsTaskKind.TreeJob && task.Season == Season.Autumn)
                TickHeaps(local);
            else if (task.Kind == SeasonsTaskKind.Kite)
                TickKite(before, local);
            if (Over || Task != task)
                return events;
            if (task.Kind == SeasonsTaskKind.Day)
                TickCount(task, local);
        }
        if (Speed > 1.5f)
            armed = true;
        bool standing = Speed < SeasonsPlans.StopSpeed;
        var spot = SpotAt(local);
        var quarter = SeasonsPlans.QuarterOf(local);
        var here = (spot, quarter);
        if (!standing || (spot.Kind == SeasonsSpotKind.None && quarter == null) || here != standingAt)
        {
            standingAt = standing ? here : default;
            hold = 0;
            acted = false;
            return events;
        }
        hold += dt;
        if (acted || hold < SeasonsPlans.StopHold || !armed)
            return events;
        acted = true;
        armed = false;
        Act(task, spot, quarter);
        return events;
    }

    /// <summary>Where the car stands, if on a pad of the yard.</summary>
    internal static SeasonsSpot SpotAt(Vector2 local)
    {
        foreach (var spot in SeasonsPlans.AllSpots())
            if (SeasonsPlans.OnPad(SeasonsPlans.PadOf(spot), local))
                return spot;
        return default;
    }

    private static int DayPadAt(Vector2 local)
    {
        for (int day = 0; day < SeasonsPlans.Days; day++)
            if (SeasonsPlans.OnPad(SeasonsPlans.DayPad(day), local))
                return day;
        return -1;
    }

    // ---- The tasks ----

    private void StartTask()
    {
        missed = false;
        gates = 0;
        kiteRun = 0;
        if (Task is not { } task)
            return;
        events.Add(new(SeasonsEventKind.Asked, Index));
        switch (task.Kind)
        {
            case SeasonsTaskKind.Next:
            case SeasonsTaskKind.Before:
                Cargo = null;
                SetPose(SeasonsPlans.OnRing(task.From, task.Kind == SeasonsTaskKind.Next));
                break;
            case SeasonsTaskKind.Round:
                Cargo = null;
                SetPose(SeasonsPlans.OnRing(task.From));
                break;
            case SeasonsTaskKind.TreeJob when task.Season == Season.Autumn:
                Array.Clear(heaps);
                Cargo = null;
                break;
            case SeasonsTaskKind.Order:
                Cargo = null;
                tapped.Clear();
                Phase = SeasonsPhase.Order;
                events.Add(new(SeasonsEventKind.PanelOpen));
                break;
            case SeasonsTaskKind.Sky:
                Cargo = null;
                events.Add(new(SeasonsEventKind.SkyWanted, Sky: task.Sky));
                if (task.Sky == SkyWeather.Snow)
                    SetPose(SeasonsPlans.OnRing(Season.Winter));
                break;
            case SeasonsTaskKind.Thermometer:
                Cargo = new SeasonsLoad(SeasonsCargo.Thermometer);
                SetPose((SeasonsPlans.Start, SeasonsPlans.StartDirection));
                break;
            case SeasonsTaskKind.Kite:
                Cargo = new SeasonsLoad(SeasonsCargo.Kite);
                events.Add(new(SeasonsEventKind.SkyWanted, Sky: SkyWeather.Wind));
                SetPose(SeasonsPlans.OnRing(Season.Summer));
                break;
            case SeasonsTaskKind.Dress:
                Cargo = null;
                worn.Clear();
                chosen.Clear();
                break;
            case SeasonsTaskKind.Day:
                Cargo = null;
                if (task.Ask == DayAsk.Walk && task.FromDay < 0)
                    SetPose((SeasonsPlans.DayPad(0) + new Vector2(0, -6), SeasonsPlans.StartDirection));
                else if (task.Ask != DayAsk.Walk)
                    SetPose((SeasonsPlans.DayPad(task.FromDay), SeasonsPlans.StartDirection));
                break;
            case SeasonsTaskKind.School:
                Array.Clear(bags);
                Cargo = new SeasonsLoad(SeasonsCargo.Schoolbag);
                break;
            case SeasonsTaskKind.Spring:
                Cargo = null;
                break;
        }
    }

    private void SetPose((Vector2 Point, Vector2 Direction) pose)
    {
        Pose = pose;
        events.Add(new(SeasonsEventKind.Reset));
    }

    private void Mistake()
    {
        Mistakes++;
        missed = true;
    }

    private void TaskDone()
    {
        events.Add(new(SeasonsEventKind.TaskDone, Index, FirstTry: !missed));
        Done++;
        Index++;
        if (Index >= tasks.Length)
        {
            Over = true;
            Phase = SeasonsPhase.Drive;
            events.Add(new(SeasonsEventKind.Finished));
            return;
        }
        StartTask();
    }

    /// <summary>Loads at the basket what the task wants from it.</summary>
    private bool LoadAtBasket(SeasonsLoad load)
    {
        if (Cargo != null)
        {
            events.Add(new(SeasonsEventKind.Full));
            return false;
        }
        Cargo = load;
        events.Add(new(SeasonsEventKind.Loaded, Load: load));
        return true;
    }

    /// <summary>A stop: what it does for the task under way. A stop that has nothing to do with it is passed by.</summary>
    private void Act(SeasonsTask task, SeasonsSpot spot, Season? quarter)
    {
        switch (task.Kind)
        {
            case SeasonsTaskKind.Visit:
                if (quarter == task.Season)
                {
                    events.Add(new(SeasonsEventKind.Visited, Season: task.Season));
                    TaskDone();
                }
                return;
            case SeasonsTaskKind.Basket:
                if (spot.Kind == SeasonsSpotKind.Basket)
                {
                    LoadAtBasket(new SeasonsLoad(SeasonsCargo.Thing, Thing: task.Thing));
                    return;
                }
                if (quarter is not { } stood)
                    return;
                if (Cargo is not { Kind: SeasonsCargo.Thing } thing)
                {
                    events.Add(new(SeasonsEventKind.NoCargo));
                    return;
                }
                if (stood != SeasonsPlans.SeasonOf(thing.Thing))
                {
                    Mistake();
                    events.Add(new(SeasonsEventKind.ThingWrong, Season: stood, Load: thing));
                    return;
                }
                Cargo = null;
                events.Add(new(SeasonsEventKind.ThingRight, Season: stood, Load: thing));
                TaskDone();
                return;
            case SeasonsTaskKind.Next:
            case SeasonsTaskKind.Before:
            case SeasonsTaskKind.Missing:
            case SeasonsTaskKind.Thermometer:
            case SeasonsTaskKind.Spring:
                ActQuarter(task, quarter);
                return;
            case SeasonsTaskKind.TreeJob:
                ActTree(task, spot);
                return;
            case SeasonsTaskKind.Animal:
                if (spot.Kind == SeasonsSpotKind.Basket)
                {
                    LoadAtBasket(new SeasonsLoad(SeasonsCargo.Animal, Animal: task.Animal));
                    return;
                }
                if (SeasonsPlans.PlaceAt(spot) is not { } place)
                    return;
                if (Cargo is not { Kind: SeasonsCargo.Animal } animal)
                {
                    events.Add(new(SeasonsEventKind.NoCargo));
                    return;
                }
                if (place != SeasonsPlans.PlaceOf(animal.Animal))
                {
                    Mistake();
                    events.Add(new(SeasonsEventKind.AnimalWrong, Place: place, Load: animal));
                    return;
                }
                Cargo = null;
                placed.Add(animal.Animal);
                events.Add(new(SeasonsEventKind.AnimalRight, Place: place, Load: animal));
                TaskDone();
                return;
            case SeasonsTaskKind.Sky:
                if (spot.Kind != SeasonsSpotKind.Board)
                    return;
                if (spot.Index != (int)task.Sky)
                {
                    Mistake();
                    events.Add(new(SeasonsEventKind.SkyWrong, Sky: (SkyWeather)spot.Index));
                    return;
                }
                events.Add(new(SeasonsEventKind.SkyRight, Sky: task.Sky));
                TaskDone();
                return;
            case SeasonsTaskKind.Dress:
                ActDress(task, spot);
                return;
            case SeasonsTaskKind.Day:
                if (spot.Kind != SeasonsSpotKind.Day || spot.Index == task.FromDay && task.Ask != DayAsk.Walk)
                    return;
                if (spot.Index != task.Day)
                {
                    if (task.Ask == DayAsk.Walk && spot.Index < task.Day)
                        return;
                    Mistake();
                    events.Add(new(SeasonsEventKind.DayWrong, spot.Index));
                    return;
                }
                events.Add(new(SeasonsEventKind.DayRight, spot.Index));
                TaskDone();
                return;
            case SeasonsTaskKind.School:
                if (spot.Kind != SeasonsSpotKind.Day || bags[spot.Index])
                    return;
                if (!SeasonsPlans.SchoolDay(spot.Index))
                {
                    Mistake();
                    events.Add(new(SeasonsEventKind.SchoolWrong, spot.Index));
                    return;
                }
                bags[spot.Index] = true;
                events.Add(new(SeasonsEventKind.Schoolbag, spot.Index));
                if (Enumerable.Range(0, 5).All(day => bags[day]))
                {
                    Cargo = null;
                    TaskDone();
                }
                return;
        }
    }

    /// <summary>A stop in a quarter for a task that wants a season: the one wanted, the one it started in, or another.</summary>
    private void ActQuarter(SeasonsTask task, Season? quarter)
    {
        if (quarter is not { } stood)
            return;
        if (stood == task.Wanted)
        {
            if (task.Kind == SeasonsTaskKind.Spring)
            {
                SpringCame = true;
                events.Add(new(SeasonsEventKind.SpringBack));
            }
            Cargo = null;
            events.Add(new(SeasonsEventKind.Visited, Season: stood));
            TaskDone();
            return;
        }
        if (task.Kind is SeasonsTaskKind.Next or SeasonsTaskKind.Before && stood == task.From)
            return;
        if (task.Kind == SeasonsTaskKind.Spring)
            return;
        Mistake();
        events.Add(new(SeasonsEventKind.WrongSeason, Season: stood));
    }

    /// <summary>The tree's job: what is loaded at the basket or shaken from the tree, and where under the tree it goes.</summary>
    private void ActTree(SeasonsTask task, SeasonsSpot spot)
    {
        var wantedCargo = task.Season switch
        {
            Season.Spring => SeasonsCargo.BirdBox,
            Season.Summer => SeasonsCargo.Apples,
            Season.Autumn => SeasonsCargo.Leaves,
            _ => SeasonsCargo.Seeds,
        };
        if (spot.Kind == SeasonsSpotKind.Basket)
        {
            if (task.Season is Season.Spring or Season.Winter)
            {
                LoadAtBasket(new SeasonsLoad(wantedCargo));
                return;
            }
            if (task.Season == Season.Summer && Cargo is { Kind: SeasonsCargo.Apples })
            {
                Cargo = null;
                events.Add(new(SeasonsEventKind.TreeDone, Season: task.Season));
                TaskDone();
            }
            return;
        }
        if (spot.Kind != SeasonsSpotKind.Tree)
            return;
        var under = (Season)spot.Index;
        if (task.Season == Season.Summer && under == Season.Summer && Cargo == null)
        {
            Cargo = new SeasonsLoad(SeasonsCargo.Apples);
            events.Add(new(SeasonsEventKind.Loaded, Load: Cargo.Value));
            return;
        }
        if (Cargo is not { } load || task.Season == Season.Summer)
        {
            if (task.Season != Season.Summer)
                events.Add(new(SeasonsEventKind.NoCargo));
            return;
        }
        if (under != task.Season)
        {
            Mistake();
            events.Add(new(SeasonsEventKind.TreeWrong, Season: task.Season, Load: load));
            return;
        }
        if (task.Season == Season.Autumn && load.Count < SeasonsPlans.Heaps)
        {
            events.Add(new(SeasonsEventKind.MoreLeaves, load.Count));
            return;
        }
        Cargo = null;
        events.Add(new(SeasonsEventKind.TreeDone, Season: task.Season));
        TaskDone();
    }

    /// <summary>Dressing: the wardrobe opens its panel; by Hajánek what is right goes on and the rest comes back.</summary>
    private void ActDress(SeasonsTask task, SeasonsSpot spot)
    {
        if (spot.Kind == SeasonsSpotKind.Wardrobe)
        {
            Cargo = null;
            chosen.Clear();
            Phase = SeasonsPhase.Wardrobe;
            events.Add(new(SeasonsEventKind.PanelOpen));
            return;
        }
        if (spot.Kind != SeasonsSpotKind.Kit || spot.Index != (int)task.Season)
            return;
        if (Cargo is not { Kind: SeasonsCargo.Clothes } load || load.Worn.Length == 0)
        {
            events.Add(new(SeasonsEventKind.NoCargo));
            return;
        }
        var slots = SeasonsPlans.SlotsFor(task.Dress);
        var on = new List<Clothes>();
        var back = new List<Clothes>();
        foreach (var piece in load.Worn)
        {
            var slot = SeasonsPlans.SlotOf(piece);
            bool free = !worn.Concat(on).Any(w => SeasonsPlans.SlotOf(w) == slot);
            if (SeasonsPlans.Fits(piece, task.Dress) && slots.Contains(slot) && free)
                on.Add(piece);
            else
                back.Add(piece);
        }
        worn.AddRange(on);
        if (on.Count > 0)
            events.Add(new(SeasonsEventKind.DressOn, Clothes: on.ToArray()));
        Cargo = back.Count > 0 ? new SeasonsLoad(SeasonsCargo.Clothes, Clothes: back.ToArray()) : null;
        if (back.Count > 0)
        {
            Mistake();
            events.Add(new(SeasonsEventKind.DressWrong, Clothes: back.ToArray()));
        }
        if (slots.All(slot => worn.Any(w => SeasonsPlans.SlotOf(w) == slot)))
        {
            Cargo = null;
            TaskDone();
        }
    }

    /// <summary>The round: the gates of the year driven through with the arrows; against them, the count starts again.</summary>
    private void TickRound(Vector2 before, Vector2 local)
    {
        int way = Calendar.Crossed(before, local, out var season);
        if (way == 0)
            return;
        if (way < 0)
        {
            if (gates > 0)
                events.Add(new(SeasonsEventKind.WrongWay));
            gates = 0;
            return;
        }
        gates++;
        events.Add(new(SeasonsEventKind.Gate, gates, SeasonsPlans.After(season)));
        if (gates >= 4)
            TaskDone();
    }

    /// <summary>The leaf heaps of autumn: driven over, each goes onto the trailer.</summary>
    private void TickHeaps(Vector2 local)
    {
        for (int i = 0; i < heaps.Length; i++)
        {
            if (heaps[i] || local.DistanceTo(SeasonsPlans.HeapAt(i)) > SeasonsPlans.HeapReach)
                continue;
            heaps[i] = true;
            int count = heaps.Count(raked => raked);
            Cargo = new SeasonsLoad(SeasonsCargo.Leaves, Count: count);
            events.Add(new(SeasonsEventKind.Heap, count));
        }
    }

    /// <summary>The kite: driven through the autumn quarter while the wind blows, until it has flown its way.</summary>
    private void TickKite(Vector2 before, Vector2 local)
    {
        if (SeasonsPlans.QuarterOf(local) != Season.Autumn || Speed < 1.5f)
            return;
        if (kiteRun == 0)
            events.Add(new(SeasonsEventKind.KiteUp));
        kiteRun += before.DistanceTo(local);
        if (kiteRun >= SeasonsPlans.KiteRun)
        {
            Cargo = null;
            TaskDone();
        }
    }

    /// <summary>A count of days: each house the car comes to on the way says how many days it is.</summary>
    private void TickCount(SeasonsTask task, Vector2 local)
    {
        int day = DayPadAt(local);
        if (day == padIn)
            return;
        padIn = day;
        if (task.Ask != DayAsk.Count || day < 0 || day == task.FromDay)
            return;
        int days = Calendar.DaysUntil(task.FromDay, day);
        if (days <= Calendar.DaysUntil(task.FromDay, task.Day))
            events.Add(new(SeasonsEventKind.Counted, days));
    }

    // ---- The panels ----

    /// <summary>A look of the tree tapped in the panel of the order.</summary>
    internal IReadOnlyList<SeasonsEvent> TapLook(Season look)
    {
        events.Clear();
        if (Phase != SeasonsPhase.Order || Task is not { Kind: SeasonsTaskKind.Order } || tapped.Contains(look))
            return events;
        if (look != (Season)tapped.Count)
        {
            Mistake();
            events.Add(new(SeasonsEventKind.LookWrong, Season: look));
            return events;
        }
        tapped.Add(look);
        events.Add(new(SeasonsEventKind.LookRight, tapped.Count, look));
        if (tapped.Count == 4)
        {
            Phase = SeasonsPhase.Drive;
            events.Add(new(SeasonsEventKind.TreeDone, Season: Season.Winter));
            TaskDone();
        }
        return events;
    }

    /// <summary>A piece of clothing tapped in the wardrobe's panel: chosen, or put back.</summary>
    internal IReadOnlyList<SeasonsEvent> ToggleClothes(Clothes piece)
    {
        events.Clear();
        if (Phase != SeasonsPhase.Wardrobe || worn.Contains(piece))
            return events;
        if (chosen.Contains(piece))
            chosen.Remove(piece);
        else if (chosen.Count < SeasonsPlans.ClothesLoad)
            chosen.Add(piece);
        else
            return events;
        events.Add(new(SeasonsEventKind.Loaded, chosen.Count));
        return events;
    }

    /// <summary>The green check mark of the wardrobe: what was chosen goes onto the trailer, and the car drives.</summary>
    internal IReadOnlyList<SeasonsEvent> LoadClothes()
    {
        events.Clear();
        if (Phase != SeasonsPhase.Wardrobe || chosen.Count == 0)
            return events;
        Phase = SeasonsPhase.Drive;
        Cargo = new SeasonsLoad(SeasonsCargo.Clothes, Clothes: chosen.ToArray());
        chosen.Clear();
        events.Add(new(SeasonsEventKind.Loaded, Load: Cargo.Value));
        return events;
    }

    /// <summary>The panel was shut while it waited: the car may drive, and the dormouse opens it again.</summary>
    internal void PutPanelAway()
    {
        if (Phase != SeasonsPhase.Drive)
            Phase = SeasonsPhase.Drive;
    }

    /// <summary>The panel of the order opens again (the dormouse was talked to).</summary>
    internal bool OpenPanel()
    {
        if (Phase != SeasonsPhase.Drive || Task is not { Kind: SeasonsTaskKind.Order })
            return false;
        Phase = SeasonsPhase.Order;
        return true;
    }

    /// <summary>Whether the order of the looks waits for the panel.</summary>
    internal bool PanelWaits => !Over && Task is { Kind: SeasonsTaskKind.Order };

    /// <summary>A panel of the lesson is open now.</summary>
    internal bool PanelOpen => Phase != SeasonsPhase.Drive;
}
