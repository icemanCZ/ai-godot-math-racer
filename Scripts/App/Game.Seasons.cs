using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;
using MathRacer.Valley;

namespace MathRacer.App;

/// <summary>
/// The wheel of the year of the dormouse Matylda (<c>docs/SEASONS_PLAN.md</c>), a task without a question that teaches
/// the seasons, the weather and the days of the week: Plšice Matylda's panel (state <see cref="GameState.SeasonsStatus"/>)
/// shows the calendar, a stamp for each of eight lessons, and with a full calendar the four seasons of the whole valley.
/// A green check mark puts the car at the gate with the trailer and begins a lesson (<see cref="SeasonsLesson"/>); here
/// its events become her words, the load of the trailer, the looks of the tree, the animals, the weather, Hajánek's
/// clothes, the pads and quarters that glow, the corner panel, the stamps, the coins and the kit Hajánek. While the looks
/// of the tree wait to be put in order or the wardrobe is open, her panel is that row or the wardrobe. Only the calendar
/// and the season of the valley are saved (<c>SaveData.Seasons</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard seasonsCard = new(SeasonsPlans.Lessons);
    private SeasonsLesson? seasonsLesson;
    private ValleySeasonLook? valleyLook;

    /// <summary>What the trailer shows of the lesson's load; null when it must be drawn again.</summary>
    private string? seasonsCargoKey = "";

    /// <summary>How many lessons were begun since the game started, which draws each one's tasks.</summary>
    private int seasonsLessonsBegun;

    /// <summary>The lesson changed the weather, which clears again when it ends.</summary>
    private bool seasonsSky;

    private string seasonsFlash = "";
    private double seasonsFlashTime;

    private bool SeasonsWanted => world.SeasonsYard != null && world.Dormouse != null && world.SeasonsPlace != null;

    private int SeasonsStampCount => seasonsCard.Count;

    private bool SeasonsCalendarFull => seasonsCard.Full;

    /// <summary>Every lesson hitches the trailer: no other task may use it meanwhile.</summary>
    private bool SeasonsUseTrailer => seasonsLesson != null;

    /// <summary>The dormouse's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool SeasonsFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && duoLesson == null
        && !footballMatch.Playing
        && mazeRun == null
        && marketLesson == null
        && danceLesson == null
        && musicLesson == null
        && iceShift == null;

    /// <summary>The dormouse shows her mark while the calendar is not full and no lesson is under way.</summary>
    private bool DormouseAwaits => SeasonsWanted && seasonsLesson == null && SeasonsFree && !SeasonsCalendarFull;

    /// <summary>A lesson is open once the one before it has its stamp.</summary>
    private bool SeasonsLessonOpen(int lesson) => seasonsCard.Open(lesson);

    /// <summary>The calendar, the season of the valley and the lesson under way, for the checks.</summary>
    internal bool[] SeasonsStamps => seasonsCard.Stamps;

    internal ValleySeason ValleySeasonNow => Weather.Year.Season;

    internal SeasonsLesson? SeasonsLessonNow => seasonsLesson;

    internal ValleySeasonLook? ValleyLook => valleyLook;

    /// <summary>The dormouse's panel: the calendar, the row of the tree's looks or the wardrobe while they wait.</summary>
    internal void OpenDormouse(Character dormouse)
    {
        if (dormouse.Role is not SeasonsRole || !SeasonsWanted)
            return;
        ClearChallenge();
        if (seasonsLesson is { PanelWaits: true, PanelOpen: false } waiting)
            waiting.OpenPanel();
        EnterInteraction(GameState.SeasonsStatus, dormouse);
        ShowSeasons();
        if (seasonsLesson is { PanelOpen: true } open)
        {
            Speak(open.Phase == SeasonsPhase.Order ? SeasonsTexts.OrderOpen : SeasonsTexts.WardrobeOpen, dormouse);
            return;
        }
        Speak(
            !SeasonsFree ? SeasonsTexts.Busy
                : seasonsLesson != null ? SeasonsTexts.UnderWay
                : SeasonsStampCount == 0 ? dormouse.Greeting + "\n" + SeasonsTexts.Wanted
                : SeasonsCalendarFull ? SeasonsTexts.AllStamps
                : SeasonsTexts.Again,
            dormouse
        );
    }

    private void ShowSeasons()
    {
        if (nearby is not { Role: SeasonsRole } dormouse)
            return;
        if (seasonsLesson is { Phase: SeasonsPhase.Order, Task: { } order } ordering)
        {
            ui.SeasonsOrder(dormouse, order.Shuffled, ordering.Tapped);
            return;
        }
        if (seasonsLesson is { Phase: SeasonsPhase.Wardrobe, Task: { } dress } dressing)
        {
            ui.SeasonsWardrobe(dormouse, dress.Dress, dressing.Chosen, dressing.Worn);
            return;
        }
        ui.SeasonsPanel(
            dormouse,
            seasonsCard.Stamps,
            Enumerable.Range(0, SeasonsPlans.Lessons).Select(SeasonsLessonOpen).ToArray(),
            SeasonsFree && seasonsLesson == null,
            seasonsCard.EverFull,
            Weather.Year.Season,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.DormouseKit),
            CardResettable(LessonCard.Seasons)
        );
    }

    /// <summary>A green check mark of the calendar: the car goes to the gate with the trailer, and the lesson begins.</summary>
    internal void BeginSeasonsLesson(int lesson)
    {
        if (
            State != GameState.SeasonsStatus
            || nearby is not { Role: SeasonsRole } dormouse
            || !SeasonsWanted
            || lesson < 0
            || lesson >= SeasonsPlans.Lessons
            || !SeasonsLessonOpen(lesson)
            || !SeasonsFree
            || seasonsLesson != null
        )
            return;
        var kind = (SeasonsLessonKind)lesson;
        int seed = Settings.Seed * 7937 + 167 * ++seasonsLessonsBegun + lesson;
        dormouse.Celebrate();
        CloseInteraction();
        seasonsLesson = new SeasonsLesson(kind, SeasonsRules.Tasks(kind, seed));
        seasonsFlashTime = 0;
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        trailer.SetCargo(null);
        seasonsCargoKey = "";
        PutSeasonsCar(SeasonsPlans.Start, SeasonsPlans.StartDirection);
        UpdatePostGuides();
        var words = new List<string> { SeasonsTexts.Intro(lesson) };
        HandleSeasonsEvents(seasonsLesson, seasonsLesson.Begin().ToArray(), words);
    }

    /// <summary>Puts the car at a point of the yard facing a way of it, and tells the lesson.</summary>
    private void PutSeasonsCar(Vector2 point, Vector2 direction)
    {
        if (world.SeasonsYard is not { } yard)
            return;
        vehicle.SetPose(yard.WorldAt(point, .15f), yard.Site.Heading(direction));
        seasonsLesson?.Teleported(yard.Site.ToLocal(vehicle.Position));
    }

    /// <summary>
    /// The yard moves on: while the car is driven, the lesson under way is told where it is and what it did is said and
    /// paid; the tree, the animals, Hajánek, the heaps, the bags, the glows, the trailer and the corner panel; and the
    /// season of the whole valley follows the car.
    /// </summary>
    private void TickSeasons(double delta)
    {
        if (State is GameState.Title)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        if (valleyLook == null)
        {
            valleyLook = new ValleySeasonLook();
            world.AddChild(valleyLook);
            valleyLook.Set(Weather.Year.Season, true);
        }
        if (valleyLook.Season != Weather.Year.Season)
            valleyLook.Set(Weather.Year.Season, false);
        valleyLook.Tick(
            dt,
            Weather.Clock / Weather.DayLength,
            Weather.Snow,
            vehicle.Position,
            Weather.WindStrength,
            Weather.Snowing ? Weather.Precipitation : 0
        );
        if (world.SeasonsYard is not { } yard)
            return;
        yard.Sounded ??= SaySeasonsSound;
        bool exploring = State == GameState.Exploring;
        var local = yard.Site.ToLocal(vehicle.Position);
        yard.Tick(dt, SeasonsPlans.InYard(local, 40));
        if (exploring && seasonsFlashTime > 0)
            seasonsFlashTime -= delta;
        if (seasonsLesson != null && !SeasonsFree)
            EndSeasonsLesson(SeasonsTexts.Stopped);
        if (exploring && dt > 0 && seasonsLesson is { } lesson)
        {
            var events = lesson.Tick(local, dt);
            if (events.Count > 0)
                HandleSeasonsEvents(lesson, events.ToArray(), new List<string>());
        }
        ShowSeasonsYard(yard, local);
        ShowSeasonsHud(exploring);
    }

    /// <summary>What the yard shows for the lesson under way, or as it stands between lessons.</summary>
    private void ShowSeasonsYard(SeasonsYard yard, Vector2 car)
    {
        var lesson = seasonsLesson;
        var task = lesson?.Task;
        // The tree looks as the quarter the car is in; in the lesson of the tree, as the job under way.
        var look =
            task is { Kind: SeasonsTaskKind.TreeJob } job ? job.Season
            : SeasonsPlans.QuarterOf(car) is { } quarter ? quarter
            : Season.Summer;
        yard.Tree.Look = look;
        yard.Tree.BirdBox =
            lesson is { Kind: SeasonsLessonKind.Tree, Done: > 0 } || seasonsCard.WasEarned((int)SeasonsLessonKind.Tree);
        yard.ShowHeaps(task is { Kind: SeasonsTaskKind.TreeJob, Season: Season.Autumn }, heap => lesson!.Raked(heap));
        yard.Tree.Pile = task is { Kind: SeasonsTaskKind.TreeJob, Season: Season.Autumn } ? 0 : 1;
        yard.ShowBags(day => lesson?.HasBag(day) == true);
        if (lesson?.Kind is SeasonsLessonKind.Animals or SeasonsLessonKind.Year)
        {
            var waiting = lesson
                .Tasks.Skip(lesson.Index)
                .Where(t => t.Kind == SeasonsTaskKind.Animal)
                .Select(t => t.Animal)
                .Where(animal => lesson.Cargo is not { Kind: SeasonsCargo.Animal } load || load.Animal != animal)
                .ToArray();
            yard.ShowWaiting(waiting);
            yard.ShowPlaced(lesson.Placed, lesson.SpringCame);
        }
        else
        {
            yard.ShowWaiting(System.Array.Empty<WinterAnimal>());
            yard.ShowPlaced(System.Array.Empty<WinterAnimal>(), false);
        }
        yard.ShowKit(task is { Kind: SeasonsTaskKind.Dress } dress ? dress.Season : null, lesson?.Worn ?? []);
        yard.Glow(lesson == null ? [] : SeasonsGlowOf(lesson));
        yard.GlowQuarter(task is { Gold: true } shown && SeasonsQuarterTask(shown) ? shown.Wanted : null);
        yard.Snow(task is { Kind: SeasonsTaskKind.Sky, Sky: SkyWeather.Snow } ? 1 : .5f);
        if (lesson == null)
            return;
        string key = lesson.Cargo is { } cargo
            ? $"{cargo.Kind}{cargo.Thing}{cargo.Animal}{cargo.Count}{string.Join(",", cargo.Worn)}"
            : "";
        if (key == seasonsCargoKey || trailer.Dumping)
            return;
        seasonsCargoKey = key;
        trailer.SetCargo(lesson.Cargo is { } load ? SeasonsCargoNode(load) : null);
    }

    /// <summary>Whether a task wants a quarter, which glows gold when the way is shown.</summary>
    private static bool SeasonsQuarterTask(SeasonsTask task) =>
        task.Kind
            is SeasonsTaskKind.Visit
                or SeasonsTaskKind.Next
                or SeasonsTaskKind.Before
                or SeasonsTaskKind.Missing
                or SeasonsTaskKind.Basket
                or SeasonsTaskKind.Thermometer
                or SeasonsTaskKind.Spring;

    /// <summary>The load of the trailer as it is drawn on it.</summary>
    private static Node3D SeasonsCargoNode(SeasonsLoad load)
    {
        var node = new Node3D { Name = "SeasonsCargo" };
        Node3D model = load.Kind switch
        {
            SeasonsCargo.Thing => SeasonsModels.Thing(load.Thing, 1.6f),
            SeasonsCargo.BirdBox => SeasonsModels.BirdBox(1.4f),
            SeasonsCargo.Apples => SeasonsModels.Apples(1.6f),
            SeasonsCargo.Leaves => SeasonsModels.Leaves(load.Count, 1.6f),
            SeasonsCargo.Seeds => SeasonsModels.Seeds(1.4f),
            SeasonsCargo.Animal => SeasonsModels.Animal(load.Animal, 1.3f),
            SeasonsCargo.Thermometer => SeasonsModels.Thermometer(.5f, 1.4f),
            SeasonsCargo.Kite => SeasonsModels.Thing(YearThing.Kite, 1.8f),
            SeasonsCargo.Schoolbag => SeasonsModels.Schoolbag(1.4f),
            _ => new Node3D(),
        };
        // The trailer is seen from behind: a thing looks along the car (−Z).
        model.Rotation = new Vector3(0, Mathf.Pi, 0);
        node.AddChild(model);
        if (load.Kind == SeasonsCargo.Clothes)
            for (int i = 0; i < load.Worn.Length; i++)
            {
                var piece = SeasonsModels.Piece(load.Worn[i], .8f);
                piece.Position = new Vector3((i % 3 - 1) * .55f, (i / 3) * .35f, 0);
                node.AddChild(piece);
            }
        Graphics.Art.Outline(node, .015f);
        return node;
    }

    /// <summary>The pads that glow gold for the task under way, where the way is shown.</summary>
    private static IEnumerable<SeasonsSpot> SeasonsGlowOf(SeasonsLesson lesson)
    {
        if (lesson.Task is not { } task)
            yield break;
        bool loaded = lesson.Cargo != null;
        switch (task.Kind)
        {
            case SeasonsTaskKind.Basket:
            case SeasonsTaskKind.Animal:
                if (!loaded)
                    yield return new SeasonsSpot(SeasonsSpotKind.Basket);
                else if (task.Gold && task.Kind == SeasonsTaskKind.Animal)
                    yield return SeasonsPlans.SpotOf(SeasonsPlans.PlaceOf(task.Animal));
                break;
            case SeasonsTaskKind.TreeJob:
                if (!loaded && task.Season is Season.Spring or Season.Winter)
                    yield return new SeasonsSpot(SeasonsSpotKind.Basket);
                else if (task.Season == Season.Summer && loaded)
                    yield return new SeasonsSpot(SeasonsSpotKind.Basket);
                else if (task.Gold && task.Season != Season.Autumn || loaded)
                    yield return new SeasonsSpot(SeasonsSpotKind.Tree, (int)task.Season);
                break;
            case SeasonsTaskKind.Order:
                yield return new SeasonsSpot(SeasonsSpotKind.Talk);
                break;
            case SeasonsTaskKind.Sky when task.Gold:
                yield return new SeasonsSpot(SeasonsSpotKind.Board, (int)task.Sky);
                break;
            case SeasonsTaskKind.Dress:
                if (!loaded)
                    yield return new SeasonsSpot(SeasonsSpotKind.Wardrobe);
                else
                    yield return new SeasonsSpot(SeasonsSpotKind.Kit, (int)task.Season);
                break;
            case SeasonsTaskKind.Day when task.Gold:
                yield return new SeasonsSpot(SeasonsSpotKind.Day, task.Day);
                break;
        }
    }

    /// <summary>A sound of the yard said by the game's voice.</summary>
    private void SaySeasonsSound(SeasonsSound sound)
    {
        var (pitch, rate) = sound switch
        {
            SeasonsSound.Knock => (.7f, 1f),
            SeasonsSound.Bell => (1.8f, 1.2f),
            SeasonsSound.Whoosh => (1.2f, .9f),
            SeasonsSound.Chirp => (1.9f, 1.3f),
            SeasonsSound.Shiver => (.9f, .8f),
            SeasonsSound.Snore => (.6f, .7f),
            _ => (1.4f, 1.1f),
        };
        SpeakSound(SeasonsTexts.Sound(sound), pitch, rate, 1, sound is SeasonsSound.Bell or SeasonsSound.Chirp);
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, a ring for each task and a note.</summary>
    private void ShowSeasonsHud(bool exploring)
    {
        string flash = seasonsFlashTime > 0 ? seasonsFlash : "";
        if (seasonsLesson is not { } lesson)
        {
            ui.SeasonsHud(exploring && flash != "", null, null, 0, 0, flash);
            return;
        }
        var (sketch, note) = SeasonsWish(lesson);
        ui.SeasonsHud(exploring, (int)lesson.Kind, sketch, lesson.Done, lesson.Goal, flash != "" ? flash : note);
    }

    /// <summary>What the corner panel shows the task under way wants, and its note for a parent who reads along.</summary>
    private static (SeasonsSketch Sketch, string Note) SeasonsWish(SeasonsLesson lesson)
    {
        if (lesson.Task is not { } task)
            return (new SeasonsSketch(SeasonsPictureKind.Calendar), "");
        string note = SeasonsTexts.Note(task);
        var sketch = task.Kind switch
        {
            SeasonsTaskKind.Visit or SeasonsTaskKind.Spring => new SeasonsSketch(SeasonsPictureKind.Season)
            {
                Season = task.Wanted,
            },
            SeasonsTaskKind.Basket => new SeasonsSketch(SeasonsPictureKind.Thing) { Thing = task.Thing },
            SeasonsTaskKind.Next or SeasonsTaskKind.Before => new SeasonsSketch(SeasonsPictureKind.Season)
            {
                Season = task.From,
            },
            SeasonsTaskKind.Round => new SeasonsSketch(SeasonsPictureKind.Round),
            SeasonsTaskKind.Missing => new SeasonsSketch(SeasonsPictureKind.Strip)
            {
                Season = task.First,
                Number = task.Gap,
            },
            SeasonsTaskKind.TreeJob => new SeasonsSketch(SeasonsPictureKind.Tree) { Season = task.Season },
            SeasonsTaskKind.Order => new SeasonsSketch(SeasonsPictureKind.Lesson) { Number = 2 },
            SeasonsTaskKind.Animal => new SeasonsSketch(SeasonsPictureKind.Animal) { Animal = task.Animal },
            SeasonsTaskKind.Sky => new SeasonsSketch(SeasonsPictureKind.Sky) { Sky = task.Sky },
            SeasonsTaskKind.Thermometer => new SeasonsSketch(SeasonsPictureKind.Thermometer)
            {
                Number = task.Warm ? 1 : 0,
            },
            SeasonsTaskKind.Kite => new SeasonsSketch(SeasonsPictureKind.Thing) { Thing = YearThing.Kite },
            SeasonsTaskKind.Dress => new SeasonsSketch(SeasonsPictureKind.Dress) { Dress = task.Dress },
            SeasonsTaskKind.Day => new SeasonsSketch(SeasonsPictureKind.Day)
            {
                Number =
                    task.Ask == DayAsk.Walk ? task.Day
                    : task.FromDay < 0 ? 6
                    : task.FromDay,
            },
            _ => new SeasonsSketch(SeasonsPictureKind.Schoolbag),
        };
        return (sketch, note);
    }

    private void FlashSeasons(string note)
    {
        seasonsFlash = note;
        seasonsFlashTime = 5;
    }

    /// <summary>The yard shows the calendar: the stamps for the kit, the flag and the snowman.</summary>
    private void RefreshSeasonsWorld()
    {
        if (world.SeasonsYard is not { } yard)
            return;
        yard.Stamps = seasonsCard.EarnedCount;
        yard.SetComplete(SeasonsCalendarFull);
    }

    /// <summary>
    /// The calendar is begun again (<see cref="ResetCard"/>): the kit and the season of the valley stay.
    /// </summary>
    private void ResetSeasonsCard()
    {
        seasonsCard.Clear();
        RefreshSeasonsWorld();
    }

    /// <summary>
    /// A picture of the valley in the dormouse's panel: the season of the whole valley, as the witch can call it too.
    /// Only a full calendar offers it here; the seasons go on turning from it, one each morning.
    /// </summary>
    internal void SetValleySeason(int season)
    {
        if (State != GameState.SeasonsStatus || !seasonsCard.EverFull || !Year.IsKnown(season))
            return;
        Weather.SetSeason((ValleySeason)season);
        valleyLook?.Call(Weather.Year.Season);
        ShowSeasons();
        Speak(SeasonsTexts.Valley(Weather.Year.Season), world.Dormouse);
        SaveProgress();
    }

    /// <summary>
    /// Puts the calendar and the season of the valley back from a save, before the pets are. The season is the one of
    /// the year (<c>Day.Season</c>); a save from before the year turned by itself has none, and keeps the season the
    /// dormouse chose with a full calendar, or the summer.
    /// </summary>
    private void RestoreSeasons(SeasonsSave save, int yearSeason)
    {
        EndSeasonsLesson(null);
        seasonsCard.Restore(save.Stamps, save.Earned);
        var season =
            Year.IsKnown(yearSeason) ? (ValleySeason)yearSeason
            : seasonsCard.EverFull && Year.IsKnown(save.Valley) ? (ValleySeason)save.Valley
            : ValleySeason.Summer;
        if (season != Weather.Year.Season)
            Weather.SetSeason(season, instant: true);
        valleyLook?.Set(season, true);
        seasonsFlashTime = 0;
        RefreshSeasonsWorld();
    }

    /// <summary>The calendar; its season of the valley is the season now, which a calendar that is not full never chose.</summary>
    private SeasonsSave CaptureSeasons() =>
        new()
        {
            Stamps = seasonsCard.Stamps,
            Earned = seasonsCard.Earned,
            Valley = seasonsCard.EverFull ? (int)Weather.Year.Season : (int)ValleySeason.Summer,
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool SeasonsHudShown => ui.SeasonsHudShown;

    internal string SeasonsHudNote => ui.SeasonsHudNote;

    internal SeasonsPictureKind? SeasonsHudWanted => ui.SeasonsHudWanted;
}
