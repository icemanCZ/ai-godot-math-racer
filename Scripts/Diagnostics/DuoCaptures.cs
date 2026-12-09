using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the ants' meadow for two (<c>docs/DUO_PLAN.md</c>), staged through a save like a loaded game:
/// "duo" the meadow from high over the road in the game for one, with no marker; the others divide the screen: "duo-close"
/// the ants with their red marker before the anthill, "duo-panel" their card with two stamps, "duo-sum" a round of the
/// sum to five with both cars on their leaves and the board, "duo-log" the log across the two cars on the way to the store
/// and "duo-pets" a full card with the little ants after the two cars.
/// </summary>
internal static class DuoCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.DuoMeadow is not { } meadow || world.Ants is not { } ants)
            return;
        var site = meadow.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "duo" or "duo-close" => 0,
            "duo-panel" => 2,
            "duo-pets" => DuoPlans.Lessons,
            _ => DuoPlans.Lessons - 1,
        };
        data.Duo.Stamps = Enumerable.Range(0, DuoPlans.Lessons).Select(i => i < stamps).ToArray();
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        car.SetPose(meadow.WorldAt(DuoPlans.TikStart + new Vector2(0, -6), .15f), site.Heading(new Vector2(0, 1)));
        Frames(1);
        if (view == "duo")
        {
            Frames(10);
            return;
        }
        game.ToggleSplitScreen();
        var second = game.SecondCar!;
        second.SetPose(meadow.WorldAt(DuoPlans.TakStart + new Vector2(0, -6), .15f), site.Heading(new Vector2(0, 1)));
        game.SecondCamera?.Snap();
        Frames(2);
        // Drives a car in a line to a point of the meadow and lets it stand there.
        void Go(Vehicle driven, Vector2 to)
        {
            var from = site.ToLocal(driven.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + .5f);
                driven.SetPose(meadow.WorldAt(from + direction * t, .15f), site.Heading(direction));
                game._Process(.1);
            }
            Frames(8);
        }
        DuoLesson? Begin(DuoLessonKind lesson)
        {
            var by = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), site.Heading(new Vector2(0, 1)));
            Frames(1);
            game.OpenAnts(ants);
            game.BeginDuoLesson((int)lesson);
            Frames(2);
            return game.DuoLessonNow;
        }
        switch (view)
        {
            case "duo-panel":
            {
                var by = site.Talk - site.Inward * 4;
                car.SetPose(world.Ground.At(by.X, by.Z, .15f), site.Heading(new Vector2(0, 1)));
                Frames(1);
                game.OpenAnts(ants);
                break;
            }
            case "duo-sum" when Begin(DuoLessonKind.Five) is { Task: { } task }:
                Go(car, DuoPlans.Leaf(true, 2) + new Vector2(0, -4));
                Go(car, DuoPlans.Leaf(true, 2));
                Go(second, DuoPlans.Leaf(false, task.Target - 2) + new Vector2(0, -4));
                Go(second, DuoPlans.Leaf(false, task.Target - 2));
                break;
            case "duo-log" when Begin(DuoLessonKind.Log) is { } lesson:
            {
                var pile = DuoPlans.LogPile;
                Go(car, pile + new Vector2(3.2f, 0));
                Go(second, pile + new Vector2(-3.2f, 0));
                Frames(10);
                // On the way to the gate, side by side.
                Go(car, new Vector2(3.2f, 9));
                Go(second, new Vector2(-3.2f, 9));
                break;
            }
            case "duo-pets":
                Go(car, new Vector2(4, 22));
                Go(second, new Vector2(-4, 22));
                Frames(20);
                break;
        }
        Frames(10);
    }

    /// <summary>Frames a view of the ants' meadow, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("duo") || world.DuoMeadow is not { } meadow)
            return false;
        switch (view)
        {
            case "duo-panel":
            case "duo-sum":
            case "duo-log":
            case "duo-pets":
                // The follow cameras behind the two cars.
                return true;
            case "duo-close" when world.Ants is { } ants:
                // Before the board: the ants with their red marker and the anthill behind them.
                camera.SetProcess(false);
                camera.GlobalPosition = meadow.WorldAt(DuoPlans.AntsSpot + new Vector2(-6, -12), 6);
                camera.LookAt(ants.GlobalPosition + Vector3.Up * 4);
                return true;
            default:
                // From high over the road before the gate: the two grids, the board and the anthill.
                camera.SetProcess(false);
                camera.GlobalPosition = meadow.WorldAt(new Vector2(14, -20), 32);
                camera.LookAt(meadow.WorldAt(new Vector2(0, 26)));
                return true;
        }
    }
}
