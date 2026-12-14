using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Tasks;
using MathRacer.Valley;

namespace MathRacer.App;

/// <summary>
/// The wheel of the year, its second part: what a step of a lesson did becomes the dormouse's words, the sounds of the
/// yard, the weather of the sky and the coins of the game; the row of the tree's looks and the wardrobe, filled from her
/// panel; and the end of a lesson with its stamp.
/// </summary>
public partial class Game
{
    /// <summary>What a step of the lesson did: the dormouse's words, the yard, the sky, the car put back and the coins.</summary>
    private void HandleSeasonsEvents(SeasonsLesson lesson, SeasonsEvent[] events, List<string> words)
    {
        var yard = world.SeasonsYard!;
        var dormouse = world.Dormouse;
        bool stamped = seasonsStamps[(int)lesson.Kind];
        var taskDone = events.FirstOrDefault(e => e.Kind == SeasonsEventKind.TaskDone);
        var task = taskDone is { Kind: SeasonsEventKind.TaskDone } done ? lesson.Tasks[done.Number] : lesson.Task;
        bool openPanel = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case SeasonsEventKind.Asked:
                    words.Add(SeasonsAsk(lesson, lesson.Tasks[happened.Number]));
                    break;
                case SeasonsEventKind.Reset:
                    PutSeasonsCar(lesson.Pose.Point, lesson.Pose.Direction);
                    break;
                case SeasonsEventKind.SkyWanted:
                    SetSeasonsSky(happened.Sky);
                    break;
                case SeasonsEventKind.Visited:
                    dormouse?.Celebrate();
                    if (task?.Kind != SeasonsTaskKind.Spring)
                        words.Add(SeasonsTexts.Visited(happened.Season));
                    break;
                case SeasonsEventKind.WrongSeason:
                    yard.Knock();
                    words.Add(SeasonsTexts.WrongSeason(happened.Season));
                    break;
                case SeasonsEventKind.Loaded:
                    SaySeasonsSound(SeasonsSound.Whoosh);
                    if (happened.Load.Kind == SeasonsCargo.Clothes)
                        break;
                    words.Add(SeasonsTexts.Loaded(LoadName(happened.Load)));
                    break;
                case SeasonsEventKind.Full:
                    words.Add(SeasonsTexts.Full);
                    break;
                case SeasonsEventKind.NoCargo:
                    if (task?.Kind == SeasonsTaskKind.Dress)
                    {
                        yard.Blink(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
                        words.Add(SeasonsTexts.NoClothes);
                        break;
                    }
                    yard.Blink(new SeasonsSpot(SeasonsSpotKind.Basket));
                    words.Add(SeasonsTexts.NoCargo);
                    break;
                case SeasonsEventKind.ThingRight:
                    dormouse?.Celebrate();
                    words.Add(SeasonsTexts.ThingRight(happened.Load.Thing, happened.Season));
                    break;
                case SeasonsEventKind.ThingWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.ThingWrong(happened.Load.Thing, happened.Season));
                    break;
                case SeasonsEventKind.Gate:
                    SaySeasonsSound(SeasonsSound.Bell);
                    words.Add(SeasonsTexts.Gate(happened.Number, happened.Season));
                    break;
                case SeasonsEventKind.WrongWay:
                    yard.Knock();
                    words.Add(SeasonsTexts.WrongWay);
                    break;
                case SeasonsEventKind.Heap:
                    SaySeasonsSound(SeasonsSound.Whoosh);
                    words.Add(SeasonsTexts.Heap(happened.Number));
                    break;
                case SeasonsEventKind.TreeDone:
                    dormouse?.Celebrate();
                    yard.Tree.Shake();
                    if (happened.Season == Season.Spring || happened.Season == Season.Winter)
                        SaySeasonsSound(SeasonsSound.Chirp);
                    if (task?.Kind != SeasonsTaskKind.Order)
                        words.Add(SeasonsTexts.TreeDone(happened.Season));
                    break;
                case SeasonsEventKind.TreeWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.TreeWrong(happened.Season));
                    break;
                case SeasonsEventKind.MoreLeaves:
                    words.Add(SeasonsTexts.MoreLeaves);
                    break;
                case SeasonsEventKind.PanelOpen:
                    openPanel = true;
                    break;
                case SeasonsEventKind.AnimalRight:
                    dormouse?.Celebrate();
                    if (happened.Load.Animal is WinterAnimal.Hedgehog or WinterAnimal.Frog)
                        SaySeasonsSound(SeasonsSound.Snore);
                    words.Add(SeasonsTexts.AnimalRight(happened.Load.Animal));
                    break;
                case SeasonsEventKind.AnimalWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.AnimalWrong(happened.Load.Animal, happened.Place));
                    break;
                case SeasonsEventKind.SpringBack:
                    SaySeasonsSound(SeasonsSound.Chirp);
                    words.Add(SeasonsTexts.SpringBack);
                    break;
                case SeasonsEventKind.SkyRight:
                    dormouse?.Celebrate();
                    words.Add(SeasonsTexts.SkyRight(happened.Sky));
                    break;
                case SeasonsEventKind.SkyWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.SkyWrong(happened.Sky));
                    break;
                case SeasonsEventKind.KiteUp:
                    SaySeasonsSound(SeasonsSound.Whoosh);
                    words.Add(SeasonsTexts.Kite);
                    break;
                case SeasonsEventKind.DressOn:
                    words.Add(SeasonsTexts.DressOn(happened.Clothes ?? []));
                    break;
                case SeasonsEventKind.DressWrong:
                    SaySeasonsSound(
                        task?.Dress is DressWeather.Frost or DressWeather.Rain or DressWeather.Wind
                            ? SeasonsSound.Shiver
                            : SeasonsSound.Knock
                    );
                    words.Add(SeasonsTexts.DressWrong(happened.Clothes ?? []));
                    break;
                case SeasonsEventKind.DayRight:
                    dormouse?.Celebrate();
                    SaySeasonsSound(SeasonsSound.Bell);
                    words.Add(SeasonsTexts.DayRight(happened.Number));
                    break;
                case SeasonsEventKind.DayWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.DayWrong(happened.Number));
                    break;
                case SeasonsEventKind.Counted:
                    SaySeasonsSound(SeasonsSound.Bell);
                    words.Add(SeasonsTexts.Counted(happened.Number));
                    break;
                case SeasonsEventKind.Schoolbag:
                    SaySeasonsSound(SeasonsSound.Bell);
                    words.Add(SeasonsTexts.Schoolbag(happened.Number));
                    break;
                case SeasonsEventKind.SchoolWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.SchoolWrong(happened.Number));
                    break;
                case SeasonsEventKind.LookRight:
                    SaySeasonsSound(SeasonsSound.Bell);
                    words.Add(SeasonsTexts.LookRight(happened.Number, happened.Season));
                    break;
                case SeasonsEventKind.LookWrong:
                    yard.Knock();
                    words.Add(SeasonsTexts.LookWrong(happened.Season));
                    break;
                case SeasonsEventKind.TaskDone:
                    SeasonsTaskDone(lesson, task, happened.FirstTry, stamped, words);
                    break;
                case SeasonsEventKind.Finished:
                    FinishSeasonsLesson(lesson, words);
                    return;
                case SeasonsEventKind.Abandoned:
                    EndSeasonsLesson(SeasonsTexts.Abandoned);
                    return;
            }
        if (openPanel && dormouse != null)
        {
            if (State != GameState.SeasonsStatus)
                EnterInteraction(GameState.SeasonsStatus, dormouse);
            ShowSeasons();
            words.Add(lesson.Phase == SeasonsPhase.Order ? SeasonsTexts.OrderOpen : SeasonsTexts.WardrobeOpen);
        }
        else if (
            State == GameState.SeasonsStatus
            && lesson.Phase == SeasonsPhase.Drive
            && lesson.Task?.Kind != SeasonsTaskKind.Order
        )
            // The row of the looks was put in order, or the clothes loaded: the panel shuts and the car drives on.
            CloseInteraction();
        words.RemoveAll(word => word == "");
        if (words.Count > 0)
            Speak(string.Join(" ", words), dormouse);
    }

    /// <summary>What the dormouse asks for a task.</summary>
    private static string SeasonsAsk(SeasonsLesson lesson, SeasonsTask task) =>
        task.Kind switch
        {
            SeasonsTaskKind.Visit => SeasonsTexts.AskVisit(task.Season),
            SeasonsTaskKind.Basket => SeasonsTexts.AskBasket(task.Thing, task.Gold || lesson.Index == 0),
            SeasonsTaskKind.Next => SeasonsTexts.AskNext(task.From),
            SeasonsTaskKind.Before => SeasonsTexts.AskBefore(task.From),
            SeasonsTaskKind.Round => SeasonsTexts.AskRound,
            SeasonsTaskKind.Missing => SeasonsTexts.AskMissing(task.First, task.Gap),
            SeasonsTaskKind.TreeJob => SeasonsTexts.AskTree(task.Season),
            SeasonsTaskKind.Order => SeasonsTexts.AskOrder,
            SeasonsTaskKind.Animal => SeasonsTexts.AskAnimal(
                task.Animal,
                task.Gold || lesson.Kind == SeasonsLessonKind.Year
            ),
            SeasonsTaskKind.Spring => SeasonsTexts.AskSpring,
            SeasonsTaskKind.Sky => SeasonsTexts.AskSky(task.Sky, task.Gold),
            SeasonsTaskKind.Thermometer => SeasonsTexts.AskThermometer(task.Warm),
            SeasonsTaskKind.Kite => SeasonsTexts.AskKite,
            SeasonsTaskKind.Dress => SeasonsTexts.AskDress(
                task.Dress,
                task.Gold || lesson.Kind == SeasonsLessonKind.Year
            ),
            SeasonsTaskKind.Day => SeasonsTexts.AskDay(task),
            _ => SeasonsTexts.AskSchool,
        };

    /// <summary>What a load is called when it goes onto the trailer.</summary>
    private static string LoadName(SeasonsLoad load) =>
        load.Kind switch
        {
            SeasonsCargo.Thing => SeasonsTexts.Thing(load.Thing),
            SeasonsCargo.BirdBox => "budku",
            SeasonsCargo.Apples => "jablka",
            SeasonsCargo.Leaves => "listí",
            SeasonsCargo.Seeds => "zrní",
            SeasonsCargo.Animal => SeasonsTexts.Animal(load.Animal),
            SeasonsCargo.Thermometer => "teploměr",
            SeasonsCargo.Kite => "draka",
            SeasonsCargo.Schoolbag => "aktovku",
            _ => "oblečení",
        };

    /// <summary>
    /// The sky the task wants: the weather of the valley, or the snow of the winter quarter. Its rain is rain even in a
    /// winter of the valley, as the task shows it.
    /// </summary>
    private void SetSeasonsSky(SkyWeather sky)
    {
        seasonsSky = true;
        Weather.Begin(
            sky switch
            {
                SkyWeather.Rain => WeatherKind.Rain,
                SkyWeather.Wind => WeatherKind.Wind,
                SkyWeather.Storm => WeatherKind.Storm,
                _ => WeatherKind.Clear,
            },
            true,
            rain: true
        );
    }

    /// <summary>A task is done: its coins, the rule learnt at the end of a part, and the next task asked.</summary>
    private void SeasonsTaskDone(
        SeasonsLesson lesson,
        SeasonsTask? done,
        bool firstTry,
        bool stamped,
        List<string> words
    )
    {
        int coins =
            !firstTry ? 0
            : stamped ? SeasonsPlans.ReplayCoins
            : SeasonsPlans.TaskCoins;
        if (coins > 0)
            AddCoins(coins);
        words.RemoveAll(word => word == "");
        if (done?.Kind == SeasonsTaskKind.Dress)
            words.Add(SeasonsTexts.Dressed);
        if (done?.Kind == SeasonsTaskKind.Kite)
            words.Add(SeasonsTexts.KiteDone);
        if (done?.Kind == SeasonsTaskKind.School)
            words.Add(SeasonsTexts.SchoolDone);
        FlashSeasons(
            SeasonsTexts.Coins(words.Count > 0 ? words[^1] : SeasonsTexts.Visited(done?.Wanted ?? Season.Spring), coins)
        );
        var next = lesson.Task;
        if (lesson.Kind == SeasonsLessonKind.Wheel && done?.Kind == SeasonsTaskKind.Round)
            words.Add(SeasonsTexts.WheelRule);
        if (lesson.Kind == SeasonsLessonKind.Tree && done?.Kind == SeasonsTaskKind.Order)
            words.Add(SeasonsTexts.TreeRule);
        if (lesson.Kind == SeasonsLessonKind.Animals && next?.Kind == SeasonsTaskKind.Spring)
            words.Add(SeasonsTexts.AnimalsRule);
        if (lesson.Kind == SeasonsLessonKind.Week && next?.Kind == SeasonsTaskKind.School)
            words.Add(SeasonsTexts.WeekRule);
        // A weather that a task made clears again when the next task wants none.
        if (seasonsSky && next?.Kind is not (SeasonsTaskKind.Sky or SeasonsTaskKind.Kite))
            ClearSeasonsSky();
        // The next task is asked by its own event.
    }

    private void ClearSeasonsSky()
    {
        if (!seasonsSky)
            return;
        seasonsSky = false;
        Weather.Begin(WeatherKind.Clear, true);
    }

    /// <summary>
    /// The lesson's tasks are done: its stamp (the great year only with at most two mistakes), the coins, the flag of a
    /// full calendar and the kit, who comes with the eighth stamp. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishSeasonsLesson(SeasonsLesson lesson, List<string> words)
    {
        var yard = world.SeasonsYard!;
        int index = (int)lesson.Kind;
        EndSeasonsLesson(null);
        if (!lesson.Earned)
        {
            FlashSeasons(SeasonsTexts.YearAgain);
            words.Clear();
            words.Add(SeasonsTexts.YearAgain);
            Speak(string.Join(" ", words), world.Dormouse);
            return;
        }
        bool first = !seasonsStamps[index];
        seasonsStamps[index] = true;
        int coins = first ? SeasonsPlans.CoinsOfStamp(lesson.Kind) : 0;
        bool calendar = first && SeasonsCalendarFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshSeasonsWorld();
        string message =
            calendar ? SeasonsTexts.Calendar(coins)
            : first ? SeasonsTexts.Stamp(index, coins)
            : SeasonsTexts.Repeated;
        CelebrateAt(yard.Site.Middle + Godot.Vector3.Up * 9, WithPets(message, EarnPets()));
        words.RemoveAll(word => word == "");
        words.Add(
            calendar ? SeasonsTexts.CalendarSpoken
            : first ? SeasonsTexts.StampSpoken(index)
            : SeasonsTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Dormouse);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The lesson ends: done, or with a note. What the trailer carried goes, the pads stop glowing, the sky clears and an
    /// open panel of the lesson is shut.
    /// </summary>
    private void EndSeasonsLesson(string? note)
    {
        bool trailerUsed = SeasonsUseTrailer;
        seasonsLesson = null;
        seasonsCargoKey = "";
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        ClearSeasonsSky();
        if (State == GameState.SeasonsStatus)
            ShowSeasons();
        RefreshSeasonsWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashSeasons(note);
        Speak(note, world.Dormouse);
    }

    // ---- The panels of a lesson ----

    /// <summary>A look of the tree tapped in the row of the year.</summary>
    internal void TapSeasonsLook(int season)
    {
        if (
            State != GameState.SeasonsStatus
            || seasonsLesson is not { Phase: SeasonsPhase.Order } lesson
            || season is < (int)Season.Spring or > (int)Season.Winter
        )
            return;
        var events = lesson.TapLook((Season)season).ToArray();
        if (events.Length == 0)
            return;
        if (lesson.Phase == SeasonsPhase.Order)
            ShowSeasons();
        HandleSeasonsEvents(lesson, events, new List<string>());
    }

    /// <summary>A piece of clothing of the wardrobe tapped: chosen, or put back.</summary>
    internal void ToggleSeasonsClothes(int clothes)
    {
        if (
            State != GameState.SeasonsStatus
            || seasonsLesson is not { Phase: SeasonsPhase.Wardrobe } lesson
            || clothes is < 0 or >= 16
        )
            return;
        var piece = (Clothes)clothes;
        if (lesson.ToggleClothes(piece).Count == 0)
        {
            Speak(SeasonsTexts.WardrobeFull, world.Dormouse);
            return;
        }
        ShowSeasons();
        Speak(SeasonsTexts.Clothes(piece), world.Dormouse);
    }

    /// <summary>The green check mark of the wardrobe: the clothes go onto the trailer and the car drives to Hajánek.</summary>
    internal void LoadSeasonsClothes()
    {
        if (State != GameState.SeasonsStatus || seasonsLesson is not { Phase: SeasonsPhase.Wardrobe } lesson)
            return;
        var events = lesson.LoadClothes().ToArray();
        if (events.Length == 0)
            return;
        CloseInteraction();
        HandleSeasonsEvents(lesson, events, new List<string>());
    }

    /// <summary>The dormouse's panel shut, as its red X does; a row or a wardrobe that waits is put away.</summary>
    internal void CloseSeasonsPanel()
    {
        if (State == GameState.SeasonsStatus)
            CloseInteraction();
    }

    /// <summary>The panel was shut while it waited: the row or the wardrobe waits for the next stop or talk.</summary>
    private void PutSeasonsPanelAway()
    {
        if (seasonsLesson is not { } lesson)
            return;
        lesson.PutPanelAway();
        Speak(SeasonsTexts.Cancelled, world.Dormouse);
    }
}
