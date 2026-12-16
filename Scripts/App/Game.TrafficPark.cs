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
/// The stork warden's traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>), the one task of the valley that has no question:
/// Čáp strážník Kamil's panel (state <see cref="GameState.TrafficParkStatus"/>) shows the six stamps of the driving
/// licence, and a green check mark under each lesson that is open puts the car at the gate of the park and begins it.
/// The lesson itself (<see cref="TrafficLesson"/>) watches the light, the zebra, the STOP sign, the nursery and the
/// crossroads; here its events become the warden's words, his whistle, the coins and the car put back before the place
/// of a broken rule. A lesson done brings its stamp, all six bring the snail Pomalík. Only the stamps are saved
/// (<c>SaveData.TrafficPark</c>); a lesson under way is not, and a load ends it.
/// </summary>
public partial class Game
{
    /// <summary>The licence: a stamp per lesson (in the order of <see cref="TrafficRule"/>) and those ever earned.</summary>
    private readonly StampCard trafficCard = new(TrafficParkPlans.Lessons);

    /// <summary>The lesson under way, or null.</summary>
    private TrafficLesson? trafficLesson;

    /// <summary>How many lessons were begun since the game started, which makes each one's words different.</summary>
    private int trafficLessonsBegun;

    /// <summary>A short note in the corner panel, such as the reason for the whistle, and how long it stays.</summary>
    private string trafficFlash = "";

    private double trafficFlashTime;

    /// <summary>After a wrong turn: the crossroads and the way to go there, shown as a hand with an arrow.</summary>
    private (int Node, TrafficMove Move)? trafficHint;

    private bool TrafficParkWanted => world.TrafficPark != null && world.TrafficWarden != null;

    private int TrafficStampCount => trafficCard.Count;

    /// <summary>A lesson is open once every lesson before it has its stamp.</summary>
    private bool TrafficLessonOpen(int lesson) => trafficCard.Open(lesson);

    /// <summary>The car cannot drive the streets of the park with a trailer.</summary>
    private bool TrafficParkFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && !ClockUsesTrailer
        && !RescueUsesTrailer
        && !ShapesUseTrailer
        && !MarketUsesTrailer
        && !DanceUsesTrailer
        && !SeasonsUseTrailer
        && !MusicUseTrailer
        && !IceCreamUsesTrailer;

    /// <summary>The warden shows his mark while the licence is not full and no lesson is under way.</summary>
    private bool TrafficWardenAwaits =>
        TrafficParkWanted && trafficLesson == null && TrafficParkFree && TrafficStampCount < TrafficParkPlans.Lessons;

    /// <summary>The stamps, for the checks.</summary>
    internal bool[] TrafficStamps => trafficCard.Stamps;

    /// <summary>The lesson under way, for the checks.</summary>
    internal TrafficLesson? TrafficLessonNow => trafficLesson;

    /// <summary>The warden's panel: the licence with its stamps and the lessons to begin.</summary>
    internal void OpenTrafficWarden(Character warden)
    {
        if (warden.Role is not TrafficWardenRole || !TrafficParkWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.TrafficParkStatus, warden);
        ShowTrafficPark();
        Speak(
            !TrafficParkFree ? OutlandTexts.TrafficTrailer
                : TrafficStampCount == 0 ? warden.Greeting + "\n" + OutlandTexts.TrafficWanted
                : TrafficStampCount == TrafficParkPlans.Lessons ? OutlandTexts.TrafficAllStamps
                : OutlandTexts.TrafficAgain,
            warden
        );
    }

    private void ShowTrafficPark()
    {
        if (nearby is not { Role: TrafficWardenRole } warden)
            return;
        ui.TrafficParkPanel(
            warden,
            TrafficStamps,
            Enumerable.Range(0, TrafficParkPlans.Lessons).Select(TrafficLessonOpen).ToArray(),
            TrafficParkFree,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Snail),
            CardResettable(LessonCard.TrafficPark)
        );
    }

    /// <summary>A green check mark of the licence: the car goes to the gate of the park and the lesson begins.</summary>
    internal void BeginTrafficLesson(int lesson)
    {
        if (
            State != GameState.TrafficParkStatus
            || nearby is not { Role: TrafficWardenRole } warden
            || world.TrafficPark is not { } park
            || lesson < 0
            || lesson >= TrafficParkPlans.Lessons
            || !TrafficLessonOpen(lesson)
            || !TrafficParkFree
        )
            return;
        var rule = (TrafficRule)lesson;
        var begun = new TrafficLesson(rule, 7919 * ++trafficLessonsBegun + lesson);
        trafficLesson = begun;
        trafficHint = null;
        trafficFlashTime = 0;
        park.ShowArrows(begun.UsesTurns ? null : rule);
        warden.Celebrate();
        CloseInteraction();
        PutTrafficCar(park, TrafficParkPlans.Start, TrafficParkPlans.StartDirection);
        string words = OutlandTexts.TrafficIntro(lesson);
        if (begun.InstructionNode >= 0)
            words += " " + OutlandTexts.TrafficInstruction((int)begun.Instruction);
        UpdatePostGuides();
        Speak(words, warden);
    }

    /// <summary>Puts the car at a point of the park facing a way of it, and tells the lesson.</summary>
    private void PutTrafficCar(TrafficPark park, Vector2 point, Vector2 direction)
    {
        vehicle.SetPose(park.WorldAt(point, .15f), park.Site.Heading(direction));
        trafficLesson?.Teleported(point);
    }

    /// <summary>
    /// The park moves on: the light, the ducks and the children; while the car is driven, the lesson under way is told
    /// where it is and what it did is said, paid or whistled; and the corner panel of the lesson.
    /// </summary>
    private void TickTrafficPark(double delta)
    {
        if (State is GameState.Title || world.TrafficPark is not { } park)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        if (exploring && trafficFlashTime > 0)
            trafficFlashTime -= delta;
        if (exploring && trafficLesson is { } lesson && dt > 0)
        {
            var site = park.Site;
            var events = lesson.Tick(
                site.ToLocal(vehicle.Position),
                site.ToLocalDirection(-vehicle.GlobalTransform.Basis.Z),
                dt
            );
            if (events.Count > 0)
                HandleTrafficEvents(park, lesson, events.ToArray());
        }
        park.Tick(dt, trafficLesson);
        string flash = trafficFlashTime > 0 ? trafficFlash : "";
        if (trafficLesson is not { } shown)
        {
            ui.TrafficParkHud(exploring && flash != "", null, 0, 0, 0, false, null, flash);
            return;
        }
        if (trafficHint is { } hint && hint.Node != shown.InstructionNode)
            trafficHint = null;
        string note =
            flash != "" ? flash
            : shown.UsesTurns ? OutlandTexts.TrafficListen
            : "";
        ui.TrafficParkHud(
            exploring,
            shown.Rule,
            shown.Kept,
            shown.Goal,
            shown.Speed,
            shown.InSlowStreet,
            trafficHint?.Move,
            note
        );
    }

    /// <summary>What a step of the lesson did: the warden's words, the coins, the whistle and the car put back.</summary>
    private void HandleTrafficEvents(TrafficPark park, TrafficLesson lesson, TrafficEvent[] events)
    {
        var words = new List<string>();
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case TrafficEventKind.Kept:
                    AddCoins(TrafficParkPlans.CoinsPerSpot);
                    words.Add(OutlandTexts.TrafficKept((int)happened.Rule));
                    break;
                case TrafficEventKind.Instruction:
                    words.Add(OutlandTexts.TrafficInstruction((int)happened.Wanted));
                    break;
                case TrafficEventKind.Reminder:
                    words.Add(OutlandTexts.TrafficReminder((int)happened.Wanted));
                    break;
                case TrafficEventKind.Broken:
                    park.Whistle();
                    string why =
                        happened.Mistake == TrafficMistake.WrongTurn
                            ? OutlandTexts.TrafficWrongTurn((int)happened.Wanted, (int)happened.Made)
                            : OutlandTexts.TrafficMistake((int)happened.Mistake);
                    if (happened.Mistake == TrafficMistake.WrongTurn)
                        trafficHint = (lesson.InstructionNode, lesson.Instruction);
                    PutTrafficCar(park, lesson.ResetPoint, lesson.ResetDirection);
                    FlashTraffic(why);
                    words.Clear();
                    words.Add(why);
                    if (lesson.InstructionNode >= 0)
                        words.Add(OutlandTexts.TrafficInstruction((int)lesson.Instruction));
                    break;
                case TrafficEventKind.Finished:
                    FinishTrafficLesson(park, lesson);
                    return;
                case TrafficEventKind.Abandoned:
                    EndTrafficLesson(OutlandTexts.TrafficAbandoned);
                    return;
            }
        if (words.Count > 0)
            Speak(string.Join(" ", words), world.TrafficWarden);
    }

    /// <summary>Shows a short note in the corner panel of the lesson for a few seconds.</summary>
    private void FlashTraffic(string note)
    {
        trafficFlash = note;
        trafficFlashTime = 5;
    }

    /// <summary>
    /// The lesson's goal is reached: its stamp (the final drive only with at most one whistle), the coins, the flag of a
    /// full licence and the snail, who comes with the sixth stamp. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishTrafficLesson(TrafficPark park, TrafficLesson lesson)
    {
        int index = (int)lesson.Rule;
        EndTrafficLesson(null);
        if (!lesson.Earned)
        {
            FlashTraffic(OutlandTexts.TrafficFinalAgain);
            Speak(OutlandTexts.TrafficFinalAgain, world.TrafficWarden);
            return;
        }
        var (first, paid) = trafficCard.Stamp(index);
        // A lesson driven again, or stamped again on a licence begun again, pays only its places, so that it is
        // practised but not mined for coins.
        int coins = paid ? TrafficParkPlans.StampCoins(lesson.Rule) : 0;
        bool licence = first && trafficCard.Full;
        park.Stamps = trafficCard.EarnedCount;
        park.SetComplete(TrafficStampCount == TrafficParkPlans.Lessons);
        if (coins > 0)
            AddCoins(coins);
        string message =
            licence ? OutlandTexts.TrafficLicence(coins)
            : first ? OutlandTexts.TrafficStamp(index, coins)
            : OutlandTexts.TrafficRepeated;
        string? pets = EarnPets();
        CelebrateAt(park.Site.Middle + Vector3.Up * 4, WithPets(message, pets));
        Speak(
            licence ? OutlandTexts.TrafficLicenceSpoken
                : first ? OutlandTexts.TrafficStampSpoken(index)
                : OutlandTexts.TrafficRepeatedSpoken,
            world.TrafficWarden
        );
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The lesson ends: done, or with a note when the car left the park.</summary>
    private void EndTrafficLesson(string? note)
    {
        trafficLesson = null;
        trafficHint = null;
        world.TrafficPark?.ShowArrows(null);
        UpdatePostGuides();
        if (note == null)
            return;
        FlashTraffic(note);
        Speak(note, world.TrafficWarden);
    }

    /// <summary>Puts the stamps back from a save, before the pets are, so that the snail knows whether he is owned.</summary>
    private void RestoreTrafficPark(TrafficParkSave save)
    {
        trafficCard.Restore(save.Stamps, save.Earned);
        trafficLesson = null;
        trafficHint = null;
        trafficFlashTime = 0;
        RefreshTrafficPark();
        world.TrafficPark?.ShowArrows(null);
        UpdatePostGuides();
    }

    /// <summary>The park shows the licence: the stamps ever earned for the snail, and the flag of a full one.</summary>
    private void RefreshTrafficPark()
    {
        if (world.TrafficPark is not { } park)
            return;
        park.Stamps = trafficCard.EarnedCount;
        park.SetComplete(trafficCard.Full);
    }

    /// <summary>
    /// The licence is begun again from the warden's panel (<see cref="ResetCard"/>): the snail stays.
    /// </summary>
    private void ResetTrafficCard()
    {
        trafficCard.Clear();
        RefreshTrafficPark();
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note, for the checks.</summary>
    internal bool TrafficHudShown => ui.TrafficHudShown;

    internal string TrafficHudNote => ui.TrafficHudNote;
}
