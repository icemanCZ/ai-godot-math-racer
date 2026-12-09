using MathRacer.Quizzes;

namespace MathRacer.App;

/// <summary>
/// What a new game or a continued one is started with. Starting a game reloads the scene, so these outlive one
/// <see cref="Game"/>; the seed is <see cref="Foundation.Settings.Seed"/>.
/// </summary>
internal static class GameSession
{
    /// <summary>Quiz settings carried from the previous game into the world created by "New game".</summary>
    internal static (QuizType Types, bool ThreeTerms)? PendingNewGameQuizzes { get; set; }

    /// <summary>Whether the world being built is that of a saved game chosen on the title screen, to be continued.</summary>
    internal static bool PendingContinue { get; set; }
}
