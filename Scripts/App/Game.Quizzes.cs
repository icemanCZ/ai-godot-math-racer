using System;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Quizzes;

namespace MathRacer.App;

public partial class Game
{
    internal static int QuizRotationLength => QuizSession.RotationLength;

    /// <summary>
    /// The trip that starts once the quiz now on screen is solved. SaveData persists these numbers, so a value is
    /// never renumbered or reused.
    /// </summary>
    internal enum Departure
    {
        None,
        Golem,
        Fruit,
        Build,
        Plot,
        House,
        Missing,
        Playground,
        Railway,
        Zoo,

        /// <summary>Glasses from the glassworks for the lamp maker on the square.</summary>
        Glassmaker,

        /// <summary>Goods from the works for the hunter's hut.</summary>
        Hunter,

        /// <summary>Stone from the coast quarry and goods from the works for the lighthouse.</summary>
        Lighthouse,

        /// <summary>Sand, stone and logs from the mountain slope for the dragon's nest.</summary>
        Dragon,

        /// <summary>Not a trip: the shepherd's question before the sheep that follow the car go into his fold.</summary>
        Sheep,

        /// <summary>Not a trip: the owl's question before the wonders seen go into her map.</summary>
        Explorer,

        /// <summary>The heron's question before a trailer trip for her landing and punt.</summary>
        Ferry,

        /// <summary>Not a trip: the heron's question before the crossing to the bird island.</summary>
        FerrySail,

        /// <summary>The princess's question before a trailer trip for the castle, a beacon or a guest of the feast.</summary>
        Castle,

        /// <summary>The engine driver's question before a trailer trip for the great line or for stone for its forge.</summary>
        MainLine,

        /// <summary>The engine driver's question before a ride on the train of the great line.</summary>
        MainLineRide,

        /// <summary>The captain's question before a trailer trip for the ship or for stone for the anchor's forge.</summary>
        Ship,

        /// <summary>Not a trip: the captain's question before the voyage to the turtle island.</summary>
        ShipSail,

        /// <summary>Not a trip: a turtle's question on the turtle island before it leaves its treasure.</summary>
        ShipTurtle,

        /// <summary>
        /// Not a trip: the referee's question of a goal on the football pitch for two, which counts only once it is
        /// solved at the first try. It is never saved, because the match is not.
        /// </summary>
        FootballGoal,

        /// <summary>
        /// Not a trip: a customer's question of the ice-cream cart, which gives it a scoop once it is solved. It is never
        /// saved, because the shift is not.
        /// </summary>
        IceCream,
    }

    /// <summary>Asks the quiz that must be solved before a trip starts; the trip continues in StartDeparture.</summary>
    private void AskBeforeDeparture(Departure trip)
    {
        quiz.DepartureState = State;
        quiz.Departure = trip;
        BeginQuiz();
    }

    /// <summary>
    /// The kinds of questions and the level of the sums of the game being played, for the checks: a player chooses
    /// them only for a saved game on the parents' panel (<see cref="ShowSlotQuizzes"/>), never during the game.
    /// </summary>
    internal void UseQuizzes(QuizType types, bool threeTermMath)
    {
        if (types == QuizType.None || (types & ~QuizType.All) != 0)
            return;
        quiz.Enabled = types;
        quiz.ThreeTermMath = threeTermMath;
    }

    /// <summary>
    /// Opens the next enabled quiz type. With <paramref name="load"/>, an arithmetic turn becomes the
    /// trailer loading question for that material.
    /// </summary>
    private void BeginQuiz(bool handover = false, HaulLoad? load = null)
    {
        CurrentChallenge = quiz.Next(load);
        quiz.Handover = handover;
        quiz.Selection = default;
        quiz.Rejected.Clear();
        State = GameState.Challenge;
        ShowChallenge();
        if (nearby != null && !InBanditQuiz)
            Speak(QuizInstruction(nearby, CurrentChallenge), nearby);
        // The bandits say nothing of their questions, but a word to clap or a side to find must be heard.
        else if (CurrentChallenge is ClapChallenge clap)
            Speak(Texts.VytleskejSlovo(clap.Word), null, interrupt: false);
        else if (CurrentChallenge is SideChallenge side)
            Speak(SideTexts.Question(side), null, interrupt: false);
    }
}
