using System.Collections.Generic;
using System.Linq;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Tasks;

namespace MathRacer.App;

/// <summary>
/// The centipede's dance meadow, its second part: what a step of a lesson did becomes her words, the sounds of the yard,
/// the waving flags and the coins of the game; the strip of cards of the pup, filled card by card from her panel; and the
/// end of a lesson with its stamp.
/// </summary>
public partial class Game
{
    /// <summary>What a step of the lesson did: the dancer's words, the yard, the flags, the car put back and the coins.</summary>
    private void HandleDanceEvents(DanceLesson lesson, DanceEvent[] events, List<string> words)
    {
        var yard = world.DanceYard!;
        var dancer = world.Dancer;
        bool stamped = lesson.Kind != DanceLessonKind.Free && danceStamps[(int)lesson.Kind];
        bool free = lesson.Kind == DanceLessonKind.Free;
        // The task the events speak of: the one under way before a task was done.
        var taskDone = events.FirstOrDefault(e => e.Kind == DanceEventKind.TaskDone);
        var task = taskDone is { Kind: DanceEventKind.TaskDone } done ? lesson.Tasks[done.Number] : lesson.Task;
        bool openStrip = false;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case DanceEventKind.Asked:
                    if (lesson.Tasks[happened.Number] is { } asked)
                    {
                        words.Add(DanceAsk(lesson, asked));
                        if (asked.Gold && asked.Side != DanceSide.None)
                            Flags.Wave(asked.Side);
                    }
                    break;
                case DanceEventKind.Reset:
                    PutDanceCar(lesson.Pose.Point, lesson.Pose.Direction);
                    break;
                case DanceEventKind.BalloonRight:
                    dancer?.Celebrate();
                    words.Add(DanceTexts.BalloonRight(happened.Side));
                    break;
                case DanceEventKind.BalloonWrong:
                    yard.Bob(happened.Index);
                    words.Add(DanceTexts.BalloonWrong(happened.Side));
                    if (task != null)
                        Flags.Wave(task.Side);
                    break;
                case DanceEventKind.Loaded:
                    SayDanceSound(DanceSound.Whoosh);
                    words.Add(DanceTexts.Loaded(happened.Thing, task?.Gold == true));
                    if (task?.Gold == true)
                        Flags.Wave(DancePlans.SideOf(happened.Thing));
                    break;
                case DanceEventKind.Full:
                    words.Add(DanceTexts.Full);
                    break;
                case DanceEventKind.NoCargo:
                    yard.Blink(new DanceSpot(DanceSpotKind.Counter));
                    words.Add(DanceTexts.NoCargo);
                    break;
                case DanceEventKind.RackRight:
                    dancer?.Celebrate();
                    words.Add(DanceTexts.RackRight(happened.Thing));
                    break;
                case DanceEventKind.RackWrong:
                    yard.Knock();
                    words.Add(DanceTexts.RackWrong(happened.Thing));
                    break;
                case DanceEventKind.StoryRead:
                    SayDanceSound(DanceSound.Tap);
                    words.Add(DanceTexts.StoryRead(happened.Index));
                    break;
                case DanceEventKind.StoryWrong:
                    yard.Knock();
                    words.Add(DanceTexts.StoryWrong);
                    break;
                case DanceEventKind.Placed:
                    dancer?.Celebrate();
                    words.Add(DanceTexts.Placed(happened.Number));
                    break;
                case DanceEventKind.PlaceWrong:
                    yard.Knock();
                    words.Add(DanceTexts.PlaceWrong);
                    break;
                case DanceEventKind.Ribbon:
                    dancer?.Celebrate();
                    words.Add(DanceTexts.Ribbon);
                    break;
                case DanceEventKind.SeatWrong:
                    yard.Knock();
                    words.Add(DanceTexts.SeatWrong(task?.FromLeft != false));
                    break;
                case DanceEventKind.TurnToFace:
                    words.Add(DanceTexts.TurnToFace);
                    break;
                case DanceEventKind.MirrorPassed:
                    SayDanceSound(DanceSound.Whoosh);
                    words.Add(DanceTexts.MirrorPassed(happened.Thing));
                    break;
                case DanceEventKind.Delivered:
                    dancer?.Celebrate();
                    words.Add(happened.Thing == DanceThing.Wing ? DanceTexts.Wing : DanceTexts.Pair);
                    break;
                case DanceEventKind.NotMirrored:
                    yard.Knock();
                    words.Add(
                        happened.Thing switch
                        {
                            DanceThing.Number => DanceTexts.NotMirroredNumber,
                            DanceThing.Wing => DanceTexts.NotMirroredWing,
                            _ => DanceTexts.NotMirroredShoe,
                        }
                    );
                    break;
                case DanceEventKind.StepRight:
                    SayDanceSound(DanceSound.Tap);
                    break;
                case DanceEventKind.StepWrong:
                    yard.Knock();
                    yard.BlinkTile(lesson.StepTile, true);
                    words.Add(DanceTexts.StepWrong);
                    if (task?.Kind == DanceTaskKind.Steps && lesson.StepsDone < task.Cards.Length)
                        Flags.Wave(SideOfCard(task.Cards[lesson.StepsDone]));
                    break;
                case DanceEventKind.HandRight:
                    dancer?.Celebrate();
                    words.Add(
                        task?.Kind == DanceTaskKind.Step
                            ? DanceTexts.StepRight(happened.Side)
                            : DanceTexts.HandRight(happened.Side)
                    );
                    break;
                case DanceEventKind.HandWrong:
                    yard.Knock();
                    if (task != null)
                        yard.BlinkTile(lesson.FaceTiles(task).Right, false);
                    words.Add(task?.Kind == DanceTaskKind.Step ? DanceTexts.StepSide : DanceTexts.HandWrong);
                    break;
                case DanceEventKind.TurnedBack:
                    words.Clear();
                    words.Add(DanceTexts.TurnedBack);
                    break;
                case DanceEventKind.ProgramOpen:
                    openStrip = true;
                    break;
                case DanceEventKind.WalkStart:
                    SayDanceSound(DanceSound.Tap);
                    words.Add(DanceTexts.WalkStart);
                    break;
                case DanceEventKind.Walked:
                    dancer?.Celebrate();
                    SayDanceSound(DanceSound.Clap);
                    words.Add(DanceTexts.Walked);
                    break;
                case DanceEventKind.Bumped:
                    yard.Knock();
                    words.Add(
                        happened.Walk switch
                        {
                            DanceWalkEnd.Pot => DanceTexts.BumpedPot,
                            DanceWalkEnd.Edge => DanceTexts.BumpedEdge,
                            _ => DanceTexts.Missed,
                        }
                    );
                    break;
                case DanceEventKind.Danced:
                    dancer?.Celebrate();
                    SayDanceSound(DanceSound.Clap);
                    words.Add(DanceTexts.Danced);
                    danceProgram = lesson.Strip.ToArray();
                    SaveProgress();
                    break;
                case DanceEventKind.TaskDone:
                    DanceTaskDone(lesson, task, happened.FirstTry, stamped, words);
                    break;
                case DanceEventKind.Finished:
                    FinishDanceLesson(lesson, words);
                    return;
                case DanceEventKind.Abandoned:
                    if (free)
                    {
                        EndDanceLesson(null);
                        Speak(DanceTexts.FreeEnd, dancer);
                    }
                    else
                        EndDanceLesson(DanceTexts.Abandoned);
                    return;
            }
        if (openStrip && dancer != null)
        {
            if (State != GameState.DanceStatus)
                EnterInteraction(GameState.DanceStatus, dancer);
            ShowDance();
            if (words.Count == 0)
                words.Add(DanceTexts.ProgramOpen);
        }
        words.RemoveAll(word => word == "");
        if (words.Count > 0)
            Speak(string.Join(" ", words), dancer);
    }

    private static DanceSide SideOfCard(DanceCard card) =>
        card switch
        {
            DanceCard.Heart => DanceSide.Heart,
            DanceCard.Pencil => DanceSide.Pencil,
            _ => DanceSide.None,
        };

    /// <summary>A task is done: its coins, the rule learnt at the end of a part, and the next task asked.</summary>
    private void DanceTaskDone(DanceLesson lesson, DanceTask? done, bool firstTry, bool stamped, List<string> words)
    {
        int coins =
            !firstTry ? 0
            : stamped ? DancePlans.ReplayCoins
            : DancePlans.TaskCoins;
        if (coins > 0)
            AddCoins(coins);
        words.RemoveAll(word => word == "");
        if (done?.Kind == DanceTaskKind.Steps)
            words.Add(DanceTexts.StepsDone);
        FlashDance(DanceTexts.Coins(words.Count > 0 ? words[^1] : DanceTexts.StepsDone, coins));
        var next = lesson.Task;
        if (done?.Kind == DanceTaskKind.Balloon && next == null)
            words.Add(DanceTexts.SidesRule);
        if (done?.Kind == DanceTaskKind.Story && next?.Kind != DanceTaskKind.Story)
            words.Add(DanceTexts.RowRule);
        if (done?.Kind is DanceTaskKind.MirrorShoe or DanceTaskKind.MirrorWing && lesson.Kind == DanceLessonKind.Mirror)
            if (next?.Kind == DanceTaskKind.MirrorNumber && done.Kind == DanceTaskKind.MirrorWing)
                words.Add(DanceTexts.MirrorRule);
        if (done?.Kind == DanceTaskKind.Hand && next?.Kind == DanceTaskKind.Step)
            words.Add(DanceTexts.FaceRule);
        // The next task is asked by its own event.
    }

    /// <summary>
    /// The lesson's tasks are done: its stamp (the ball only with at most two mistakes), the coins, the flag of a full card
    /// and the pup, who comes with the eighth stamp. A lesson danced again earns no stamp coins.
    /// </summary>
    private void FinishDanceLesson(DanceLesson lesson, List<string> words)
    {
        var yard = world.DanceYard!;
        var kind = lesson.Kind;
        int index = (int)kind;
        EndDanceLesson(null);
        if (kind == DanceLessonKind.Free)
            return;
        if (!lesson.Earned)
        {
            FlashDance(DanceTexts.BallAgain);
            words.Clear();
            words.Add(DanceTexts.BallAgain);
            Speak(string.Join(" ", words), world.Dancer);
            return;
        }
        bool first = !danceStamps[index];
        danceStamps[index] = true;
        int coins = first ? DancePlans.CoinsOfStamp(kind) : 0;
        bool card = first && DanceCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshDanceWorld();
        string message =
            card ? DanceTexts.Card(coins)
            : first ? DanceTexts.Stamp(index, coins)
            : DanceTexts.Repeated;
        CelebrateAt(yard.Site.Middle + Godot.Vector3.Up * 9, WithPets(message, EarnPets()));
        words.RemoveAll(word => word == "");
        words.Add(
            card ? DanceTexts.CardSpoken
            : first ? DanceTexts.StampSpoken(index)
            : DanceTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Dancer);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The lesson ends: done, or with a note. What the trailer carried goes, the flags come off, the pads stop glowing and
    /// the dancer goes back by the gate. A strip that was open is shut.
    /// </summary>
    private void EndDanceLesson(string? note)
    {
        bool trailerUsed = DanceUsesTrailer;
        danceLesson = null;
        danceCargoKey = "";
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        danceFlags?.Show(false);
        if (State == GameState.DanceStatus)
            ShowDance();
        RefreshDanceWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashDance(note);
        Speak(note, world.Dancer);
    }

    /// <summary>The dancer's panel shut, as its red X does; a strip that waits is put away.</summary>
    internal void CloseDancePanel()
    {
        if (State == GameState.DanceStatus)
            CloseInteraction();
    }

    // ---- The strip of the pup ----

    /// <summary>A card tapped into the strip.</summary>
    internal void AddDanceCard(int card)
    {
        if (
            State != GameState.DanceStatus
            || danceLesson is not { StripOpen: true } lesson
            || card is < (int)DanceCard.Forward or > (int)DanceCard.Pencil
        )
            return;
        var events = lesson.AddCard((DanceCard)card).ToArray();
        if (events.Length == 0)
        {
            Speak(DanceTexts.StripFull, world.Dancer);
            return;
        }
        ShowDance();
        Speak(DanceTexts.CardName((DanceCard)card), world.Dancer);
    }

    /// <summary>The last card of the strip taken back.</summary>
    internal void RemoveDanceCard()
    {
        if (State != GameState.DanceStatus || danceLesson is not { StripOpen: true } lesson)
            return;
        if (lesson.RemoveCard().Count > 0)
            ShowDance();
    }

    /// <summary>The green "go": the panel shuts and the pup walks the strip on the floor before the car.</summary>
    internal void GoDance()
    {
        if (State != GameState.DanceStatus || danceLesson is not { StripOpen: true } lesson)
            return;
        var events = lesson.Go().ToArray();
        if (events.Length == 0)
            return;
        // The lesson walks now, so shutting the panel does not put the strip away.
        CloseInteraction();
        PutDanceCar(DancePlans.Watch, DancePlans.StartDirection);
        HandleDanceEvents(lesson, events, new List<string>());
    }

    /// <summary>
    /// The panel was shut while the strip waited: the free dances end there, and a lesson's strip waits for the next talk
    /// with the dancer.
    /// </summary>
    private void PutDanceStripAway()
    {
        if (danceLesson is not { } lesson)
            return;
        if (lesson.Kind == DanceLessonKind.Free)
        {
            danceProgram = lesson.Strip.ToArray();
            EndDanceLesson(null);
            Speak(DanceTexts.FreeEnd, world.Dancer);
            SaveProgress();
            return;
        }
        lesson.PutStripAway();
        Speak(DanceTexts.Cancelled, world.Dancer);
    }
}
