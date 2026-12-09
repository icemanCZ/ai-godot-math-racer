using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>), staged through the game's own entry
/// points: "football" the pitch from high over the road in the game for one, with no marker; the others divide the
/// screen: "football-close" the rooster referee with his red marker before the scoreboard, "football-panel" his panel,
/// "football-play" a match at 2:1 with the first car driving at the ball and the score at the top, and "football-goal"
/// the question of a goal of the second car, answered with its controls.
/// </summary>
internal static class FootballCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.FootballPitch is not { } pitch || world.Referee is not { } referee)
            return;
        var site = pitch.Site;
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.05);
        }
        void Pose(Vehicle driven, Vector2 p, Vector2 direction) =>
            driven.SetPose(pitch.WorldAt(p, .15f), site.Heading(direction));
        Pose(car, FootballPlans.RefereeSpot + new Vector2(0, -6), new Vector2(0, 1));
        Frames(2);
        if (view == "football")
        {
            Frames(10);
            return;
        }
        game.ToggleSplitScreen();
        var second = game.SecondCar!;
        Pose(second, FootballPlans.RefereeSpot + new Vector2(-4, -6), new Vector2(0, 1));
        game.SecondCamera?.Snap();
        Frames(4);
        if (view == "football-close")
            return;
        game.OpenReferee(referee);
        if (view == "football-panel")
            return;
        game.BeginFootballMatch();
        var match = game.FootballMatchNow;
        // Drives a car in a line, a frame at a time, until the game leaves the driving.
        void Drive(Vehicle driven, Vector2 from, Vector2 to, float speed = 12)
        {
            var d = to - from;
            float length = d.Length();
            var direction = d / length;
            for (float t = 0; t < length && game.State == GameState.Exploring; )
            {
                t = Mathf.Min(length, t + speed * .05f);
                Pose(driven, from + direction * t, direction);
                game._Process(.05);
            }
        }
        // A goal of a car into the goal at the end given, answered right.
        void Score(Vehicle driven, Vehicle other, int end, bool answer)
        {
            Frames((int)(FootballPlans.KickoffHold / .05f) + 6);
            Pose(other, new Vector2(-end * 12, FootballPlans.Far - 3), new Vector2(0, -1));
            var ball = match.Ball.Position;
            var behind = ball - new Vector2(end, 0) * (FootballPlans.CarHalfLength + FootballPlans.BallRadius + 1);
            Drive(driven, behind, new Vector2(end * (FootballPlans.HalfLength - 5), ball.Y));
            for (int i = 0; i < 80 && !game.FootballGoalAsked; i++)
                game._Process(.05);
            if (answer)
                ChallengeChecks.Solve(game);
            Frames(1);
        }
        Score(car, second, -1, true);
        Score(second, car, 1, true);
        Score(car, second, -1, true);
        if (view == "football-goal")
        {
            Score(second, car, 1, false);
            return;
        }
        // The kick-off over, the first car drives at the ball; the second waits in its half.
        Frames((int)(FootballPlans.KickoffHold / .05f) + 6);
        var at = match.Ball.Position;
        Pose(second, FootballPlans.SecondStart + new Vector2(2, 4), new Vector2(1, 0));
        Drive(car, FootballPlans.FirstStart, at + new Vector2(FootballPlans.CarHalfLength + 2.2f, -.6f), 6);
        game.SecondCamera?.Snap();
        Frames(4);
    }

    /// <summary>Frames a view of the football pitch, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("football") || world.FootballPitch is not { } pitch)
            return false;
        switch (view)
        {
            case "football-panel":
            case "football-play":
            case "football-goal":
                // The follow cameras behind the two cars.
                return true;
            case "football-close" when world.Referee is { } referee:
                // Before the touchline: the referee with his red marker and the scoreboard behind him.
                camera.SetProcess(false);
                camera.GlobalPosition = pitch.WorldAt(FootballPlans.RefereeSpot + new Vector2(-5, -9), 4);
                camera.LookAt(referee.GlobalPosition + Vector3.Up * 2.5f);
                return true;
            default:
                // From high over the road: the whole pitch, its goals and the scoreboard.
                camera.SetProcess(false);
                camera.GlobalPosition = pitch.WorldAt(new Vector2(18, -14), 38);
                camera.LookAt(pitch.WorldAt(FootballPlans.Centre));
                return true;
        }
    }
}
