using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the garden maze for two (<c>docs/MAZE_PLAN.md</c>), staged through the game's own entry points:
/// "maze" the garden from high over the road in the game for one, with no marker; the others divide the screen:
/// "maze-close" the goat gardener with his red marker before the hedges, "maze-panel" his panel, "maze-gate" the garden
/// Stejné číslo under way from above, the first car waiting at its gate and the second car on a plate, and "maze-chest" both
/// cars in the courtyard by the open chest.
/// </summary>
internal static class MazeCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.MazeGarden is not { } garden || world.MazeGardener is not { } gardener)
            return;
        var site = garden.Site;
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.05);
        }
        void Pose(Vehicle driven, Vector2 p, Vector2 direction) =>
            driven.SetPose(garden.WorldAt(p, .15f), site.Heading(direction));
        var talk = site.Talk - site.Inward * 3;
        car.SetPose(world.Ground.At(talk.X, talk.Z, .15f), site.Heading(new Vector2(0, 1)));
        Frames(2);
        if (view == "maze")
        {
            Frames(10);
            return;
        }
        game.ToggleSplitScreen();
        var second = game.SecondCar!;
        var beside = site.Talk - site.Inward * 3 + site.Local(-4, 0) - site.Local(0, 0);
        second.SetPose(world.Ground.At(beside.X, beside.Z, .15f), site.Heading(new Vector2(0, 1)));
        game.SecondCamera?.Snap();
        Frames(4);
        if (view == "maze-close")
            return;
        game.OpenMazeGardener(gardener);
        if (view == "maze-panel")
            return;
        game.BeginMazeGarden((int)MazeGardenKind.Same);
        var run = game.MazeRunNow!;
        var gates = MazePlans.Gates;
        // The first car waits at its gate, the second stands on a plate that is not the right one yet.
        Pose(car, gates[0].Middle - new Vector2(0, 2.6f), new Vector2(0, 1));
        Pose(second, gates[0].Plates[(run.Tasks[0].Right + 1) % 3], new Vector2(0, 1));
        Frames(4);
        if (view == "maze-gate")
        {
            game.SecondCamera?.Snap();
            return;
        }
        for (int gate = 0; gate < run.Count; gate++)
        {
            var plan = gates[gate];
            Pose(plan.First ? car : second, plan.Middle - new Vector2(0, 2.6f), new Vector2(0, 1));
            Pose(plan.First ? second : car, plan.Plates[run.Tasks[gate].Right], new Vector2(0, 1));
            Frames(20);
        }
        Pose(car, new Vector2(5, MazePlans.Courtyard + 3), new Vector2(-.3f, 1));
        Pose(second, new Vector2(-5, MazePlans.Courtyard + 3), new Vector2(.3f, 1));
        Frames(30);
        game.SecondCamera?.Snap();
    }

    /// <summary>Frames a view of the garden maze, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("maze") || world.MazeGarden is not { } garden)
            return false;
        switch (view)
        {
            case "maze-panel":
                // The follow cameras behind the two cars.
                return true;
            case "maze-close" when world.MazeGardener is { } gardener:
                // Before the front hedge: the gardener with his red marker and the garden behind him.
                camera.SetProcess(false);
                camera.GlobalPosition = garden.WorldAt(MazePlans.GardenerSpot + new Vector2(5, -9), 4);
                camera.LookAt(gardener.GlobalPosition + Vector3.Up * 2);
                return true;
            case "maze-gate":
                // From over the front of the garden: the first gate with its board and the plates on the other path.
                camera.SetProcess(false);
                camera.GlobalPosition = garden.WorldAt(new Vector2(0, 4), 18);
                camera.LookAt(garden.WorldAt(new Vector2(0, 16)));
                return true;
            case "maze-chest":
                // From over the courtyard: the open chest and both cars.
                camera.SetProcess(false);
                camera.GlobalPosition = garden.WorldAt(MazePlans.Chest + new Vector2(3, -11), 6);
                camera.LookAt(garden.WorldAt(MazePlans.Chest));
                return true;
            default:
                // From high over the road: the whole garden, its paths and the courtyard.
                camera.SetProcess(false);
                camera.GlobalPosition = garden.WorldAt(new Vector2(0, -16), 42);
                camera.LookAt(garden.WorldAt(new Vector2(0, MazePlans.Mid)));
                return true;
        }
    }
}
