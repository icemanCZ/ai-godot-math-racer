using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The cat clockmaker's clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>), a task without a question: Kocour hodinář Tobiáš's
/// panel (state <see cref="GameState.ClockStatus"/>) shows the clockmaker's card, a stamp for each of seven lessons. A
/// green check mark puts the car at the way in and begins a lesson (<see cref="ClockLesson"/>); here its events become
/// the cat's words, the cuckoo's calls, the knock of a shut door, the lamps of the stones, the golden pad, the hands of the
/// tower and of the lawn, the sky of the tower and, in the big day, of the whole valley, the stopped clocks on the trailer
/// and on the workshop's wall, the stamps, the coins and the cuckoo Kukulka. With a full card the tower shows the
/// valley's time and the child sets it. Only the card and the clocks set going are saved (<c>SaveData.ClockTower</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard clockCard = new(ClockPlans.Lessons);
    private bool[] clocksFixed = new bool[ClockPlans.Clocks];
    private ClockLesson? clockLesson;
    private RecyclingTrip? clockTrip;

    /// <summary>How many lessons were begun since the game started, which draws each one's hours.</summary>
    private int clockLessonsBegun;

    /// <summary>The cuckoo calls this hour once the call under way is over and a short pause has passed (0: none).</summary>
    private int clockCallNext;
    private float clockCallPause;

    private string clockFlash = "";
    private double clockFlashTime;

    private bool ClockWanted =>
        world.ClockTower != null && world.Clockmaker != null && world.StoppedClocks != null && world.ClockPlace != null;

    private int ClockStampCount => clockCard.Count;

    private bool ClockCardFull => clockCard.Full;

    /// <summary>The lesson of the stopped clocks hitches the trailer: no other task may use it meanwhile.</summary>
    private bool ClockUsesTrailer => clockLesson?.Kind == ClockLessonKind.Stopped;

    /// <summary>The cat's lessons are free: no trailer trip, delivery, run of the raccoon or lesson of the stork is on.</summary>
    private bool ClockFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && !RescueUsesTrailer
        && !ShapesUseTrailer
        && !MarketUsesTrailer
        && !DanceUsesTrailer
        && !SeasonsUseTrailer
        && !MusicUseTrailer
        && !IceCreamUsesTrailer;

    /// <summary>The cat shows his mark while the card is not full and no lesson is under way.</summary>
    private bool ClockmakerAwaits => ClockWanted && clockLesson == null && ClockFree && !ClockCardFull;

    /// <summary>
    /// A lesson is open once the one before it has its stamp; the stopped clocks are not driven again once all of them
    /// go, as none is left by the roads.
    /// </summary>
    private bool ClockLessonOpen(int lesson) =>
        clockCard.Open(lesson) && !(lesson == (int)ClockLessonKind.Stopped && clocksFixed.All(going => going));

    /// <summary>The card, the clocks set going and the lesson under way, for the checks.</summary>
    internal bool[] ClockStamps => clockCard.Stamps;

    internal bool[] ClocksFixed => (bool[])clocksFixed.Clone();

    internal ClockLesson? ClockLessonNow => clockLesson;

    /// <summary>Where the arrows of the stopped clocks lead, for the checks.</summary>
    internal Vector3? ClockArrowsTo => clockTrip?.Target;

    /// <summary>The cat's panel: the card, and the lessons or the setting of the time to begin.</summary>
    internal void OpenClockmaker(Character cat)
    {
        if (cat.Role is not ClockmakerRole || !ClockWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.ClockStatus, cat);
        ShowClock();
        Speak(
            !ClockFree ? OutlandTexts.ClockBusy
                : clockLesson != null ? OutlandTexts.ClockUnderWay
                : ClockStampCount == 0 ? cat.Greeting + "\n" + OutlandTexts.ClockWanted
                : ClockCardFull ? OutlandTexts.ClockAllStamps
                : OutlandTexts.ClockAgain,
            cat
        );
    }

    private void ShowClock()
    {
        if (nearby is not { Role: ClockmakerRole } cat)
            return;
        ui.ClockPanel(
            cat,
            clockCard.Stamps,
            Enumerable.Range(0, ClockPlans.Lessons).Select(ClockLessonOpen).ToArray(),
            ClockFree,
            clockCard.EverFull,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Cuckoo),
            CardResettable(LessonCard.Clock)
        );
    }

    /// <summary>A green check mark of the card: the lesson begins at the way in, or by the roads for the stopped clocks.</summary>
    internal void BeginClockLesson(int lesson)
    {
        if (
            State != GameState.ClockStatus
            || nearby is not { Role: ClockmakerRole } cat
            || world.ClockPlace is not { } site
            || !ClockWanted
            || lesson < 0
            || lesson >= ClockPlans.Lessons
            || !ClockLessonOpen(lesson)
            || !ClockFree
        )
            return;
        EndClockLesson(null);
        var kind = (ClockLessonKind)lesson;
        var begun = new ClockLesson(
            kind,
            Settings.Seed * 7919 + 131 * ++clockLessonsBegun + lesson,
            fixedClocks: clocksFixed,
            clockPoints: site.Clocks.Select(site.ToLocal).ToArray(),
            clockHours: site.Hours
        );
        clockLesson = begun;
        clockFlashTime = 0;
        cat.Celebrate();
        CloseInteraction();
        string words = OutlandTexts.ClockIntro(lesson);
        if (kind == ClockLessonKind.Stopped)
        {
            if (!trailer.Attached)
                trailer.Attach(true);
            trailer.SetLoad(null);
            trailer.SetCargo(null);
            clockTrip = new RecyclingTrip(world, vehicle, ClockTarget()) { Name = "ClockTrip" };
            world.AddChild(clockTrip);
        }
        else
        {
            PutClockCar(ClockPlans.Start, ClockPlans.StartDirection);
            if (kind == ClockLessonKind.BigDay)
                Weather.SetClock(ClockPlans.ValleyClock(6));
            words += " " + ClockPrompt(begun);
        }
        UpdatePostGuides();
        Speak(words, cat);
    }

    /// <summary>The sun or the moon of a full card: the car goes to the way in and sets the valley's hour.</summary>
    internal void BeginClockSetTime(bool night)
    {
        if (
            State != GameState.ClockStatus
            || nearby is not { Role: ClockmakerRole } cat
            || !ClockWanted
            || !clockCard.EverFull
            || !ClockFree
        )
            return;
        EndClockLesson(null);
        clockLesson = new ClockLesson(null, 0, night);
        clockFlashTime = 0;
        CloseInteraction();
        PutClockCar(ClockPlans.Start, ClockPlans.StartDirection);
        UpdatePostGuides();
        Speak(
            (night ? OutlandTexts.ClockSetNightSpoken : OutlandTexts.ClockSetDaySpoken)
                + " "
                + OutlandTexts.ClockSetTimeIntro,
            cat
        );
    }

    /// <summary>What the cat asks for when a lesson begins or an hour was set: the next hour, scene or call.</summary>
    private string ClockPrompt(ClockLesson lesson)
    {
        if (lesson.Target == 0 && lesson.Kind != ClockLessonKind.Round)
            return "";
        switch (lesson.Kind)
        {
            case ClockLessonKind.Hand:
                return OutlandTexts.ClockAsk(lesson.Target);
            case ClockLessonKind.Read:
                return OutlandTexts.ClockAskRead;
            case ClockLessonKind.Listen:
                CallClockLater(lesson.Target, 2.5f);
                return OutlandTexts.ClockAskListen;
            case ClockLessonKind.Day:
            case ClockLessonKind.BigDay:
                return lesson.Scene is { } scene ? OutlandTexts.ClockScene((int)scene.Activity) : "";
            default:
                return "";
        }
    }

    /// <summary>The cuckoo calls <paramref name="hour"/> once the call under way is over and after a pause.</summary>
    private void CallClockLater(int hour, float pause)
    {
        clockCallNext = hour;
        clockCallPause = pause;
    }

    /// <summary>Puts the car at a point of the plaza facing a way of it, and tells the lesson.</summary>
    private void PutClockCar(Vector2 point, Vector2 direction)
    {
        if (world.ClockTower is not { } tower)
            return;
        vehicle.SetPose(tower.WorldAt(point, .15f), tower.Site.Heading(direction));
        clockLesson?.Teleported(point);
    }

    /// <summary>Where the arrows of the stopped clocks lead: the nearest clock left by the roads, else the way in.</summary>
    private Vector3 ClockTarget()
    {
        var site = world.ClockPlace!;
        if (clockLesson is { Carrying: < 0 })
        {
            int best = -1;
            float distance = float.MaxValue;
            for (int i = 0; i < site.Clocks.Length; i++)
            {
                float d = site.Clocks[i].DistanceTo(vehicle.Position);
                if (!clocksFixed[i] && d < distance)
                {
                    distance = d;
                    best = i;
                }
            }
            if (best >= 0)
                return site.Clocks[best];
        }
        return site.Local(ClockPlans.Start);
    }

    /// <summary>
    /// The plaza moves on: the hands, the sky, the cuckoo and the stopped clocks; while the car is driven, the lesson
    /// under way is told where it is and what it did is said, called and paid; and the corner panel of the lesson.
    /// </summary>
    private void TickClockTower(double delta)
    {
        if (State is GameState.Title || world.ClockTower is not { } tower || world.ClockPlace is not { } site)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        tower.Tick(dt);
        world.StoppedClocks?.Tick(dt);
        if (exploring && clockFlashTime > 0)
            clockFlashTime -= delta;
        if (clockLesson != null && !ClockFree)
            EndClockLesson(clockLesson.Kind == ClockLessonKind.Stopped ? OutlandTexts.ClockStopped : null);
        var local = site.ToLocal(vehicle.Position);
        if (exploring && dt > 0 && clockLesson is { } lesson)
        {
            var events = lesson.Tick(local, site.ToLocalDirection(-vehicle.GlobalTransform.Basis.Z), dt);
            if (events.Count > 0)
                HandleClockEvents(lesson, events.ToArray());
        }
        if (dt > 0 && clockCallNext > 0 && !tower.Calling)
        {
            clockCallPause -= dt;
            if (clockCallPause <= 0)
            {
                tower.Call(clockCallNext);
                clockCallNext = 0;
            }
        }
        ShowClockPlaza(tower, local);
        ShowClockHud(exploring, delta);
    }

    /// <summary>The hands on the lawn and on the tower, the sky over the dials, the gold pad and the lamps.</summary>
    private void ShowClockPlaza(ClockTower tower, Vector2 car)
    {
        bool inPlaza = ClockPlans.InPlaza(car);
        float carAngle = ClockPlans.AngleOf(car);
        tower.ShowCarHand(inPlaza ? carAngle : null);
        float valley = ClockPlans.HourOfValley(Weather.Clock);
        var lesson = clockLesson;
        if (lesson is { Kind: ClockLessonKind.Read } && lesson.Target > 0)
            tower.SetDials(lesson.Target, 0);
        else if (inPlaza && (lesson != null || !ClockCardFull))
            tower.SetDials(ClockPlans.HourOf(carAngle), 0);
        else if (ClockCardFull)
            tower.SetDials(valley, (valley - Mathf.Floor(valley)) * 60);
        else
            tower.SetDials(0, 0);
        if (lesson?.Scene is { } scene && lesson.Kind == ClockLessonKind.Day)
            tower.SetSky(scene.Hour24);
        else if (lesson is { SettingTime: true } setting && inPlaza)
            tower.SetSky(ClockPlans.Hour24(ClockPlans.HourAt(carAngle), setting.Night));
        else
            tower.SetSky(valley);
        tower.GoldPad(lesson is { GoldPad: true } ? lesson.Target : null);
        tower.LightStones(lesson?.Kind == ClockLessonKind.Round ? lesson.Lit : 0);
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, its rings and a note.</summary>
    private void ShowClockHud(bool exploring, double delta)
    {
        string flash = clockFlashTime > 0 ? clockFlash : "";
        if (clockLesson is not { } lesson)
        {
            ui.ClockHud(exploring && flash != "", null, null, 0, default, 0, 0, flash);
            return;
        }
        ClockPictureKind? picture =
            lesson.Kind is { } kind ? ClockPicture.OfLesson((int)kind)
            : lesson.Night ? ClockPictureKind.Moon
            : ClockPictureKind.Sun;
        ClockPictureKind? wanted = null;
        int hour = lesson.Target;
        var activity = lesson.Scene?.Activity ?? DayActivity.Wake;
        string note = "";
        switch (lesson.Kind)
        {
            case ClockLessonKind.Round:
                note = OutlandTexts.ClockNoteRound;
                break;
            case ClockLessonKind.Hand:
                wanted = ClockPictureKind.Number;
                break;
            case ClockLessonKind.Read:
                wanted = ClockPictureKind.Dial;
                note = OutlandTexts.ClockNoteRead;
                break;
            case ClockLessonKind.Listen:
                wanted = ClockPictureKind.Cuckoo;
                note = OutlandTexts.ClockNoteListen;
                break;
            case ClockLessonKind.Day:
            case ClockLessonKind.BigDay:
                wanted = ClockPictureKind.Scene;
                break;
            case ClockLessonKind.Stopped:
                if (lesson.Carrying >= 0)
                    wanted = ClockPictureKind.Dial;
                else
                    note = OutlandTexts.ClockNoteFetch;
                break;
        }
        bool fetching = lesson.Kind == ClockLessonKind.Stopped;
        if (fetching && clockTrip != null)
        {
            clockTrip.Lead(ClockTarget());
            bool home = lesson.Carrying >= 0 && world.InClockZone(vehicle.Position);
            clockTrip.Tick(delta, exploring && !home);
        }
        ui.ClockHud(
            exploring,
            picture,
            wanted,
            hour,
            activity,
            lesson.Done,
            lesson.SettingTime ? 0 : lesson.Goal,
            flash != "" ? flash : note
        );
    }

    /// <summary>What a step of the lesson did: the cat's words, the cuckoo, the knock, the coins and the clocks.</summary>
    private void HandleClockEvents(ClockLesson lesson, ClockEvent[] events)
    {
        var tower = world.ClockTower!;
        bool stamped = lesson.Kind is { } kind && clockCard.WasEarned((int)kind);
        var words = new List<string>();
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case ClockEventKind.Counted:
                    words.Clear();
                    words.Add(OutlandTexts.ClockCount(happened.Hour));
                    // At the twelve the cuckoo looks out once.
                    if (happened.Hour == 12)
                        tower.Call(1);
                    break;
                case ClockEventKind.Right:
                {
                    tower.Call(happened.Hour);
                    clockCallNext = 0;
                    int coins =
                        !stamped ? ClockPlans.HourCoins
                        : happened.FirstTry ? ClockPlans.ReplayCoins
                        : 0;
                    if (coins > 0)
                        AddCoins(coins);
                    if (lesson.Kind == ClockLessonKind.BigDay && lesson.Index > 0)
                        Weather.SetClock(ClockPlans.ValleyClock(ClockPlans.Day[lesson.Index - 1].Hour24));
                    words.Add(OutlandTexts.ClockRight(happened.Hour));
                    if (!lesson.Over)
                    {
                        // The next hour is asked for after the cuckoo has called this one.
                        string next = ClockPrompt(lesson);
                        if (next != "")
                            words.Add(next);
                    }
                    break;
                }
                case ClockEventKind.Wrong:
                    tower.Knock();
                    FlashClock(OutlandTexts.ClockWrong((int)lesson.Kind!, happened.Hour, happened.Wanted));
                    words.Add(OutlandTexts.ClockWrong((int)lesson.Kind!, happened.Hour, happened.Wanted));
                    if (lesson.Kind == ClockLessonKind.Listen)
                        CallClockLater(happened.Wanted, 3);
                    break;
                case ClockEventKind.WrongWay:
                    FlashClock(OutlandTexts.ClockWrongWay);
                    words.Add(OutlandTexts.ClockWrongWay);
                    break;
                case ClockEventKind.CallAgain:
                    CallClockLater(happened.Wanted, .3f);
                    words.Add(OutlandTexts.ClockAgainListen);
                    break;
                case ClockEventKind.Loaded:
                    trailer.SetCargo(ClockCargo(happened.Hour));
                    RefreshClockWorld();
                    words.Add(OutlandTexts.ClockLoaded + " " + OutlandTexts.ClockCarry);
                    break;
                case ClockEventKind.Fixed:
                    FixClock(lesson, happened, words);
                    break;
                case ClockEventKind.TimeSet:
                {
                    int hour24 = ClockPlans.Hour24(happened.Hour, lesson.Night);
                    Weather.SetClock(ClockPlans.ValleyClock(hour24));
                    tower.Call(happened.Hour);
                    EndClockLesson(null);
                    FlashClock(OutlandTexts.ClockTimeSet(hour24));
                    Speak(OutlandTexts.ClockTimeSet(hour24), world.Clockmaker);
                    SaveProgress();
                    return;
                }
                case ClockEventKind.Finished:
                    FinishClockLesson(lesson, words);
                    return;
                case ClockEventKind.Abandoned:
                    EndClockLesson(OutlandTexts.ClockAbandoned);
                    return;
            }
        if (words.Count > 0)
            Speak(string.Join(" ", words), world.Clockmaker);
    }

    /// <summary>A stopped clock is set to its hour: it hangs on the workshop's wall and ticks, and pays its coins.</summary>
    private void FixClock(ClockLesson lesson, ClockEvent happened, List<string> words)
    {
        var tower = world.ClockTower!;
        clocksFixed[happened.Clock] = true;
        tower.Call(happened.Hour);
        tower.ShowFixed(clocksFixed, true);
        trailer.SetCargo(null);
        int coins = happened.FirstTry ? ClockPlans.ClockCoins : ClockPlans.ClockCoins / 2;
        AddCoins(coins);
        int left = clocksFixed.Count(going => !going);
        RefreshClockWorld();
        FlashClock(OutlandTexts.ClockFixedFlash(coins));
        words.Add(OutlandTexts.ClockRight(happened.Hour) + " " + OutlandTexts.ClockFixed(left));
        if (left > 0)
            clockTrip?.Lead(ClockTarget());
        SaveProgress();
    }

    /// <summary>
    /// The lesson's goal is reached: its stamp (the big day only with at most two mistakes), the coins, the flag of a
    /// full card and the cuckoo, who comes with the seventh stamp. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishClockLesson(ClockLesson lesson, List<string> words)
    {
        var tower = world.ClockTower!;
        var kind = lesson.Kind!.Value;
        int index = (int)kind;
        EndClockLesson(null);
        if (kind == ClockLessonKind.BigDay)
            Weather.SetClock(ClockPlans.ValleyClock(7));
        if (!lesson.Earned)
        {
            FlashClock(OutlandTexts.ClockBigDayAgain);
            words.Add(OutlandTexts.ClockBigDayAgain + " " + OutlandTexts.ClockMorningAgain);
            Speak(string.Join(" ", words), world.Clockmaker);
            return;
        }
        var (first, paid) = clockCard.Stamp(index);
        int coins = paid ? ClockPlans.CoinsOfStamp(kind) : 0;
        bool card = first && ClockCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshClockWorld();
        string message =
            card ? OutlandTexts.ClockCard(coins)
            : first ? OutlandTexts.ClockStamp(index, coins)
            : OutlandTexts.ClockRepeated;
        CelebrateAt(tower.Site.Middle + Vector3.Up * 9, WithPets(message, EarnPets()));
        if (kind == ClockLessonKind.Round)
            words.Add(OutlandTexts.ClockRoundDone);
        words.Add(
            card ? OutlandTexts.ClockCardSpoken
            : first ? OutlandTexts.ClockStampSpoken(index)
            : OutlandTexts.ClockRepeatedSpoken
        );
        if (kind == ClockLessonKind.BigDay)
            words.Add(OutlandTexts.ClockMorningAgain);
        // What the last step said comes first: the last number counted or the hour called.
        Speak(string.Join(" ", words), world.Clockmaker);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The lesson ends: done, or with a note; a clock still on the trailer goes back to its post.</summary>
    private void EndClockLesson(string? note)
    {
        bool fetching = clockLesson?.Kind == ClockLessonKind.Stopped;
        clockLesson = null;
        clockCallNext = 0;
        if (clockTrip != null)
        {
            clockTrip.GetParent()?.RemoveChild(clockTrip);
            clockTrip.QueueFree();
            clockTrip = null;
        }
        if (fetching && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        RefreshClockWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashClock(note);
        Speak(note, world.Clockmaker);
    }

    /// <summary>A stopped clock standing up on the trailer, its dial backwards, towards the camera behind the car.</summary>
    private static Node3D ClockCargo(int hour)
    {
        var holder = new Node3D { Name = "StoppedClockCargo" };
        var clock = ClockModels.WallClock(hour);
        clock.Position = new Vector3(0, .75f, 0);
        clock.RotationDegrees = new Vector3(0, 180, 0);
        holder.AddChild(clock);
        return holder;
    }

    private void FlashClock(string note)
    {
        clockFlash = note;
        clockFlashTime = 5;
    }

    /// <summary>The plaza and the roads show the card: the stamps, the flag and where each stopped clock is.</summary>
    private void RefreshClockWorld()
    {
        if (world.ClockTower is { } tower)
        {
            tower.Stamps = clockCard.EarnedCount;
            tower.SetComplete(ClockCardFull);
            tower.ShowFixed(clocksFixed, false);
        }
        if (world.StoppedClocks is { } clocks)
        {
            var gone = (bool[])clocksFixed.Clone();
            if (clockLesson is { Carrying: >= 0 } carrying)
                gone[carrying.Carrying] = true;
            clocks.Show(gone);
        }
    }

    /// <summary>Puts the card back from a save, before the pets are, so that the cuckoo knows whether she is owned.</summary>
    private void RestoreClockTower(ClockTowerSave save)
    {
        clockCard.Restore(save.Stamps, save.Earned);
        clocksFixed = new bool[ClockPlans.Clocks];
        for (int i = 0; i < clocksFixed.Length && i < save.Fixed.Length; i++)
            clocksFixed[i] = save.Fixed[i];
        clockFlashTime = 0;
        EndClockLesson(null);
    }

    /// <summary>
    /// The card is begun again from the cat's panel (<see cref="ResetCard"/>): the cuckoo and the setting of the time
    /// stay, and the clocks set going stop by the roads again, for they are the stamp of the stopped clocks.
    /// </summary>
    private void ResetClockCard()
    {
        clockCard.Clear();
        clocksFixed = new bool[ClockPlans.Clocks];
        RefreshClockWorld();
    }

    private ClockTowerSave CaptureClockTower() =>
        new()
        {
            Stamps = clockCard.Stamps,
            Earned = clockCard.Earned,
            Fixed = (bool[])clocksFixed.Clone(),
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool ClockHudShown => ui.ClockHudShown;

    internal string ClockHudNote => ui.ClockHudNote;

    internal ClockPictureKind? ClockHudWanted => ui.ClockHudWanted;
}
