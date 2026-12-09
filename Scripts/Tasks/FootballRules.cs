using MathRacer.Buildings;

namespace MathRacer.Tasks;

/// <summary>
/// The rules of a football match for two (<c>docs/FOOTBALL_PLAN.md</c>), without the scene, so that the unit checks can
/// try them: who scores a goal at an end of the pitch, how wide each goal is, and who has won.
/// </summary>
internal static class FootballRules
{
    /// <summary>
    /// Whether a goal at the end of the pitch on the side of <paramref name="end"/> (+1: +X, the first car's goal; -1:
    /// -X, the second car's) is the first car's: the point goes to the car that plays towards that goal, whoever touched
    /// the ball last, so an own goal counts for the other car.
    /// </summary>
    public static bool FirstScores(int end) => end < 0;

    /// <summary>
    /// Half the width of the goal at <paramref name="end"/>: the goal of a car that leads by
    /// <see cref="FootballPlans.WideLead"/> goals or more is wider, so that the other car scores more easily.
    /// </summary>
    public static float GoalHalf(int end, int first, int second)
    {
        int lead = end > 0 ? first - second : second - first;
        return lead >= FootballPlans.WideLead ? FootballPlans.WideHalf : FootballPlans.GoalHalf;
    }

    /// <summary>Whether a match with this score has ended, and with it who won (true: the first car).</summary>
    public static bool? Winner(int first, int second) =>
        first >= FootballPlans.WinGoals ? true
        : second >= FootballPlans.WinGoals ? false
        : null;

    /// <summary>Whether a score can be the last result of a match played to its end.</summary>
    public static bool ValidResult(int first, int second) =>
        first is >= 0 and <= FootballPlans.WinGoals
        && second is >= 0 and <= FootballPlans.WinGoals
        && (first == FootballPlans.WinGoals) != (second == FootballPlans.WinGoals);
}
