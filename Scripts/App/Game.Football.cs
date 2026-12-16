using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>), the second task only for the game for two: the referee's
/// marker is red and shows only while the screen is divided; in the game for one he asks for a second car, and the ball
/// only rolls where the car pushes it. His panel (state <see cref="GameState.FootballStatus"/>) shows the matches played
/// and a green check mark that sets both cars for the kick-off and begins a match to five goals
/// (<see cref="FootballMatch"/>). A goal waits for its scorer's question (<see cref="Departure.FootballGoal"/>), asked by
/// the referee and answered with the scorer's controls: right at the first try, it counts; wrong, it does not. Here the
/// match's events become the referee's words, the scoreboard, the wider goal, the panel at the top, the coins and the
/// chick Míček after the first match played to its end. Only the matches played and the last result are saved
/// (<c>SaveData.Football</c>); a match ends when the screen is made whole, and a save never holds its question.
/// </summary>
public partial class Game
{
    private readonly FootballMatch footballMatch = new();
    private int footballMatches;
    private int footballLastFirst;
    private int footballLastSecond;
    private string footballFlash = "";
    private double footballFlashTime;
    private double footballCheerTime;

    private bool FootballWanted => world.FootballPitch != null && world.Referee != null && world.FootballPlace != null;

    private bool FootballOn => footballMatch.Playing;

    /// <summary>A match is free to begin: no trailer trip, delivery, run or lesson is on.</summary>
    private bool FootballFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && rallyRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && shapeLesson == null
        && marketLesson == null
        && danceLesson == null
        && seasonsLesson == null
        && musicLesson == null
        && iceShift == null
        && duoLesson == null
        && mazeRun == null;

    /// <summary>The referee shows his red mark in the game for two while no match is on.</summary>
    private bool RefereeAwaits => FootballWanted && SplitActive && !FootballOn && FootballFree;

    /// <summary>The match under way, the matches played and the last result, for the checks.</summary>
    internal FootballMatch FootballMatchNow => footballMatch;

    internal (int Matches, int First, int Second) FootballRecord =>
        (footballMatches, footballLastFirst, footballLastSecond);

    /// <summary>Whether the open question is a goal's, for the checks.</summary>
    internal bool FootballGoalAsked => State == GameState.Challenge && quiz.Departure == Departure.FootballGoal;

    /// <summary>The referee's role learns whether two play, and his red marker shows while he waits for two.</summary>
    private void ShowRefereeMarker()
    {
        if (world.Referee is not { Role: FootballRole role } referee)
            return;
        role.TwoPlaying = SplitActive;
        referee.Guide(RefereeAwaits);
    }

    /// <summary>The referee's panel: the matches played and the whistle; in the game for one, a word that two are wanted.</summary>
    internal void OpenReferee(Character referee)
    {
        if (referee.Role is not FootballRole || !FootballWanted)
            return;
        if (!SplitActive)
        {
            Speak(FootballTexts.ComeInTwo, referee);
            ui.BlinkSplitButton();
            return;
        }
        ClearChallenge();
        EnterInteraction(GameState.FootballStatus, referee);
        ShowFootball();
        Speak(
            !FootballFree ? FootballTexts.Busy
                : FootballOn ? FootballTexts.UnderWay
                : footballMatches == 0 ? referee.Greeting + "\n" + FootballTexts.Wanted
                : FootballTexts.Again,
            referee
        );
    }

    private void ShowFootball()
    {
        if (nearby is not { Role: FootballRole } referee)
            return;
        ui.FootballPanel(
            referee,
            FootballTexts.Played(footballMatches, footballLastFirst, footballLastSecond),
            SplitActive && FootballFree && !FootballOn,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.Chick)
        );
    }

    /// <summary>The green check mark of the panel: both cars are set for the kick-off, and the match begins.</summary>
    internal void BeginFootballMatch()
    {
        if (
            State != GameState.FootballStatus
            || nearby is not { Role: FootballRole } referee
            || world.FootballPitch is null
            || secondCar == null
            || !FootballFree
            || FootballOn
        )
            return;
        footballMatch.Begin();
        footballFlashTime = 0;
        footballCheerTime = 0;
        world.FootballPitch.Cheer(false);
        referee.Celebrate();
        CloseInteraction();
        SetFootballKickoff();
        UpdatePostGuides();
        Speak(FootballTexts.StartSpoken + " " + FootballTexts.Kickoff, referee);
    }

    /// <summary>Both cars go to their halves facing the ball, the first on the side of its blue goal.</summary>
    private void SetFootballKickoff()
    {
        if (world.FootballPitch is not { } pitch || secondCar == null)
            return;
        var site = pitch.Site;
        firstCar.SetPose(pitch.WorldAt(FootballPlans.FirstStart, .15f), site.Heading(FootballPlans.FirstFacing));
        secondCar.SetPose(pitch.WorldAt(FootballPlans.SecondStart, .15f), site.Heading(FootballPlans.SecondFacing));
        footballMatch.Teleported();
    }

    /// <summary>
    /// The ball rolls; while the cars are driven near the pitch it meets them and the boards, and while a match is on its
    /// goals ask their questions. The scoreboard, the goals, the ball and the panel at the top follow.
    /// </summary>
    private void TickFootball(double delta)
    {
        if (State is GameState.Title || world.FootballPitch is not { } pitch)
            return;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        pitch.Tick(dt);
        if (footballCheerTime > 0)
        {
            footballCheerTime -= dt;
            if (footballCheerTime <= 0)
                pitch.Cheer(false);
        }
        if (exploring && footballFlashTime > 0)
            footballFlashTime -= delta;
        if (FootballOn && (!FootballFree || secondCar == null))
            EndFootballMatch(secondCar == null ? FootballTexts.Parted : FootballTexts.Stopped);
        var rolled = Vector2.Zero;
        if (exploring && dt > 0)
        {
            var site = pitch.Site;
            bool near =
                FootballOn
                || FlatDistance(firstCar.Position, site.Middle) < 90
                || secondCar != null && FlatDistance(secondCar.Position, site.Middle) < 90;
            if (near)
            {
                var events = footballMatch.Tick(
                    site.ToLocal(firstCar.Position),
                    FootballForward(site, firstCar),
                    secondCar != null ? site.ToLocal(secondCar.Position) : null,
                    secondCar != null ? FootballForward(site, secondCar) : Vector2.Zero,
                    dt
                );
                rolled = footballMatch.Ball.Rolled;
                foreach (var happened in events)
                    HandleFootballEvent(happened);
                if (FootballOn && State == GameState.Exploring && FootballLeft(site))
                    EndFootballMatch(FootballTexts.Abandoned);
            }
            else
                footballMatch.Teleported();
        }
        ShowFootballPitch(pitch, rolled);
        ShowFootballHud(exploring);
    }

    private static Vector2 FootballForward(FootballSite site, Vehicle car) =>
        site.DirectionToLocal(-car.GlobalBasis.Z with { Y = 0 });

    /// <summary>Both cars drove out of the pitch and away from it.</summary>
    private bool FootballLeft(FootballSite site) =>
        !FootballPlans.OnPitch(site.ToLocal(firstCar.Position), 8)
        && (secondCar == null || !FootballPlans.OnPitch(site.ToLocal(secondCar.Position), 8));

    private void HandleFootballEvent(FootballEvent happened)
    {
        switch (happened.Kind)
        {
            case FootballEventKind.Whistle when FootballOn:
                Speak(FootballTexts.Whistle, world.Referee, interrupt: false);
                break;
            case FootballEventKind.ThrownIn when FootballOn:
                FlashFootball(FootballTexts.ThrownIn);
                Speak(FootballTexts.ThrownIn, world.Referee);
                break;
            case FootballEventKind.Goal when FootballOn && world.Referee is { } referee:
                AskFootballGoal(happened.End, referee);
                break;
        }
    }

    /// <summary>
    /// A goal: the scorer takes the lead, so that the question is answered with its controls, and the referee asks it.
    /// The point waits for the answer.
    /// </summary>
    private void AskFootballGoal(int end, Character referee)
    {
        bool first = FootballRules.FirstScores(end);
        HandLeadTo(first ? firstCar : secondCar!);
        nearby = referee;
        vehicle.Active = false;
        referee.Celebrate();
        AskBeforeDeparture(Departure.FootballGoal);
        Speak(FootballTexts.Goal(first) + " " + QuizInstruction(referee, CurrentChallenge!), referee);
    }

    /// <summary>The goal's question was solved: the goal counts, and the match goes on or is won.</summary>
    private void CountFootballGoal(bool _)
    {
        if (!FootballOn || footballMatch.Waiting == 0)
        {
            CloseInteraction();
            return;
        }
        bool first = FootballRules.FirstScores(footballMatch.Waiting);
        bool won = footballMatch.Count(true);
        AddCoins(FootballPlans.GoalCoins);
        world.Referee?.Celebrate();
        FlashFootball(FootballTexts.GoalFlash(first, FootballPlans.GoalCoins));
        CloseInteraction();
        if (won)
        {
            FinishFootballMatch();
            return;
        }
        SetFootballKickoff();
        string words = FootballTexts.Counted(first, footballMatch.First, footballMatch.Second);
        if (FootballRules.GoalHalf(1, footballMatch.First, footballMatch.Second) > FootballPlans.GoalHalf)
            words += " " + FootballTexts.Wide(true);
        else if (FootballRules.GoalHalf(-1, footballMatch.First, footballMatch.Second) > FootballPlans.GoalHalf)
            words += " " + FootballTexts.Wide(false);
        Speak(words + " " + FootballTexts.Kickoff, world.Referee);
        SaveProgress();
    }

    /// <summary>
    /// A wrong answer to a goal's question: the goal does not count. The referee says the right answer where it can be
    /// said, and the match goes on with a kick-off. Returns whether the open question was a goal's.
    /// </summary>
    private bool MissFootballGoal()
    {
        if (quiz.Departure != Departure.FootballGoal)
            return false;
        string? right = SpokenRightAnswer(CurrentChallenge);
        quiz.Departure = Departure.None;
        ui.Miss();
        footballMatch.Count(false);
        CloseInteraction();
        if (FootballOn)
            SetFootballKickoff();
        FlashFootball(FootballTexts.Miss);
        Speak(
            FootballTexts.Missed(right)
                + " "
                + FootballTexts.Score(footballMatch.First, footballMatch.Second)
                + " "
                + FootballTexts.Kickoff,
            world.Referee
        );
        return true;
    }

    /// <summary>The right answer of a question as the voice can say it, or null for a picture or a word.</summary>
    private static string? SpokenRightAnswer(IChallenge? question) =>
        question switch
        {
            MathChallenge math => math.Answer.ToString(),
            ISignChallenge sign when sign.Choices.Any(sign.Accepts) => sign.Spoken(sign.Choices.First(sign.Accepts)),
            _ => null,
        };

    /// <summary>The match is won: the result, the coins, the blinking scoreboard and, after the first, the chick.</summary>
    private void FinishFootballMatch()
    {
        var site = world.FootballPlace!;
        int first = footballMatch.First,
            second = footballMatch.Second;
        bool firstWon = first > second;
        footballMatches++;
        footballLastFirst = first;
        footballLastSecond = second;
        footballMatch.Stop();
        AddCoins(FootballPlans.MatchCoins);
        if (world.FootballPitch is { } pitch)
        {
            pitch.Matches = footballMatches;
            pitch.Cheer(true);
            footballCheerTime = 6;
        }
        string? pets = EarnPets();
        CelebrateAt(
            site.Middle + Vector3.Up * 6,
            WithPets(FootballTexts.WonFlash(firstWon, FootballPlans.MatchCoins), pets)
        );
        Speak(
            FootballTexts.Won(firstWon, first, second) + (pets != null ? " " + FootballTexts.Chick : ""),
            world.Referee
        );
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>The match ends without a winner: the ball goes back onto the centre spot, and a note is said.</summary>
    private void EndFootballMatch(string? note)
    {
        footballMatch.Stop();
        // A goal's question open when the match ends is put away with it.
        if (State == GameState.Challenge && quiz.Departure == Departure.FootballGoal)
        {
            quiz.Departure = Departure.None;
            CloseInteraction();
        }
        UpdatePostGuides();
        if (note == null)
            return;
        FlashFootball(note);
        Speak(note, world.Referee);
    }

    private void FlashFootball(string note)
    {
        footballFlash = note;
        footballFlashTime = 5;
    }

    /// <summary>The ball, the scoreboard (the match under way, or the last result) and the wider goals.</summary>
    private void ShowFootballPitch(FootballPitch pitch, Vector2 rolled)
    {
        var ball = footballMatch.Ball;
        pitch.PlaceBall(ball.Position, ball.Height, rolled);
        if (FootballOn)
            pitch.ShowScore(footballMatch.First, footballMatch.Second);
        else
            pitch.ShowScore(footballLastFirst, footballLastSecond);
        pitch.ShowGoals(
            FootballOn && FootballRules.GoalHalf(1, footballMatch.First, footballMatch.Second) > FootballPlans.GoalHalf,
            FootballOn && FootballRules.GoalHalf(-1, footballMatch.First, footballMatch.Second) > FootballPlans.GoalHalf
        );
    }

    /// <summary>The panel at the top over both halves: the score in the cars' colours and a note.</summary>
    private void ShowFootballHud(bool exploring)
    {
        string flash = footballFlashTime > 0 ? footballFlash : "";
        if (!FootballOn)
        {
            ui.FootballHud(exploring && flash != "", null, flash);
            return;
        }
        string note =
            flash != "" ? flash
            : footballMatch.Hold > 0 ? FootballTexts.NoteKickoff
            : FootballTexts.NotePlay + " " + FootballTexts.NoteGoal;
        ui.FootballHud(exploring, (footballMatch.First, footballMatch.Second), note);
    }

    /// <summary>Puts the matches played back from a save, before the pets are, so that the chick knows whether he is owned.</summary>
    private void RestoreFootball(FootballSave save)
    {
        footballMatches = save.Matches;
        footballLastFirst = save.LastFirst;
        footballLastSecond = save.LastSecond;
        footballFlashTime = 0;
        footballCheerTime = 0;
        footballMatch.Stop();
        if (world.FootballPitch is { } pitch)
        {
            pitch.Matches = footballMatches;
            pitch.Cheer(false);
        }
    }

    private FootballSave CaptureFootball() =>
        new()
        {
            Matches = footballMatches,
            LastFirst = footballLastFirst,
            LastSecond = footballLastSecond,
        };

    /// <summary>
    /// A save never holds a goal's question, because the match is not saved: the game is saved as driving by the pitch.
    /// </summary>
    private static SaveData WithoutFootballGoal(SaveData data)
    {
        if ((Departure)data.Quiz.Departure != Departure.FootballGoal)
            return data;
        if (data.State == GameState.Challenge)
            data.State = GameState.Exploring;
        data.Quiz.Departure = 0;
        data.Quiz.DepartureState = GameState.Title;
        data.Quiz.Challenge = null;
        data.Quiz.Rejected = System.Array.Empty<int>();
        data.Quiz.Selection = default;
        data.Quiz.Handover = false;
        return data;
    }

    /// <summary>Whether the score panel of a match shows, and its note, for the checks.</summary>
    internal bool FootballHudShown => ui.FootballHudShown;

    internal string FootballHudNote => ui.FootballHudNote;
}
