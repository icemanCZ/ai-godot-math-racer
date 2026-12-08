using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the shape yard (<c>docs/SHAPES_PLAN.md</c>), staged through a save like a loaded game: "shapes"
/// the yard from high over the road with an empty card, "shapes-full" the same with a full card (the flag, the
/// hedgehogs' house and a free building on the board), "shapes-close" the giraffe and her calf behind the board,
/// "shapes-panel" her card with three stamps, and lessons under way: "shapes-store" the car at a shelf with the corner
/// panel, "shapes-ramp" a ball rolling down the ramp at the skittles, "shapes-places" a cube put on the solid in the
/// middle, "shapes-posts" a row on the posts, "shapes-towers" a plan half built and "shapes-house" the house half built.
/// </summary>
internal static class ShapesCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.ShapeYard is not { } yard || world.Crane is not { } giraffe)
            return;
        var site = yard.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "shapes" => 0,
            "shapes-full" or "shapes-close" => ShapePlans.Lessons,
            "shapes-panel" => 3,
            _ => ShapePlans.Lessons - 1,
        };
        data.Shapes.Stamps = Enumerable.Range(0, ShapePlans.Lessons).Select(i => i < stamps).ToArray();
        if (stamps == ShapePlans.Lessons)
        {
            // A free building: a tower of cubes, a castle of a block with a cone and a ball on a cylinder.
            var board = ShapesSave.EmptyBoard();
            board[ShapePlans.CellAt(1, 0)] = new[] { 0, 1, 2, 3 };
            board[ShapePlans.CellAt(1, 1)] = new[] { 9, 36 };
            board[ShapePlans.CellAt(2, 2)] = new[] { 27, 18 };
            board[ShapePlans.CellAt(0, 2)] = new[] { 45 };
            data.Shapes.Board = board;
        }
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        // Drives in a line to a point of the yard and stands there long enough for the giraffe.
        void Go(Vector2 to)
        {
            var from = site.ToLocal(car.Position);
            var d = to - from;
            float length = d.Length();
            if (length < .01f)
                return;
            var direction = d / length;
            for (float t = 0; t < length; )
            {
                t = Mathf.Min(length, t + .5f);
                Pose(from + direction * t, direction);
                game._Process(.1);
            }
            Frames(12);
        }
        void Load(ShapeSolid solid)
        {
            var pad = ShapePlans.ShelfPad(ShapePlans.ShelfOf(solid));
            Go(pad + new Vector2(-8, 0));
            Go(pad);
        }
        ShapeLesson? Begin(ShapeLessonKind lesson)
        {
            var by = site.Talk - site.Inward * 4;
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
            Frames(1);
            game.OpenCrane(giraffe);
            game.BeginShapeLesson((int)lesson);
            Frames(2);
            return game.ShapeLessonNow;
        }
        Pose(ShapePlans.Start, ShapePlans.StartDirection);
        switch (view)
        {
            case "shapes-panel":
            {
                var by = site.Talk - site.Inward * 4;
                car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
                Frames(1);
                game.OpenCrane(giraffe);
                break;
            }
            case "shapes-store":
                Begin(ShapeLessonKind.Store);
                Go(ShapePlans.ShelfPad(0) + new Vector2(-6, -2));
                break;
            case "shapes-ramp":
                Begin(ShapeLessonKind.Rolling);
                Load(ShapeSolid.Ball);
                Go(ShapePlans.RampPad);
                Frames(6);
                break;
            case "shapes-places":
                Begin(ShapeLessonKind.Places);
                if (game.ShapeLessonNow?.Task is { } task)
                {
                    Load(task.Solid);
                    Go(ShapePlans.CellPad(ShapePlans.Middle));
                    Go(ShapePlans.CellPad(ShapePlans.Middle) + new Vector2(0, -9));
                }
                break;
            case "shapes-posts":
                Begin(ShapeLessonKind.Patterns);
                Go(ShapePlans.PostPad(4) + new Vector2(7, -6));
                break;
            case "shapes-towers" when Begin(ShapeLessonKind.Towers) is { Task: { } plan }:
            {
                int cell = Enumerable.Range(0, ShapePlans.Cells).First(i => plan.Heights[i] > 0);
                var bin = ShapePlans.ShelfPad(ShapePlans.FirstBin);
                Go(bin + new Vector2(-8, 0));
                Go(bin);
                Frames(25);
                Go(bin + new Vector2(-8, 0));
                Go(ShapePlans.CellPad(cell));
                Go(ShapePlans.CellPad(cell) + new Vector2(0, -9));
                break;
            }
            case "shapes-house":
                Begin(ShapeLessonKind.House);
                var target = ShapePlans.HouseTarget();
                foreach (int cell in new[] { ShapePlans.CellAt(1, 0), ShapePlans.CellAt(1, 1) })
                foreach (var piece in target[cell])
                {
                    Load(piece.Solid);
                    Go(ShapePlans.CellPad(cell));
                }
                Go(ShapePlans.CellPad(ShapePlans.Middle) + new Vector2(0, -10));
                break;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the shape yard, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("shapes") || world.ShapeYard is not { } yard)
            return false;
        if (view == "shapes-panel")
            return true;
        switch (view)
        {
            case "shapes-close" when world.Crane is { } giraffe:
                // Before the board: the giraffe in her vest and helmet, the calf by her, the free building in front.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(ShapePlans.CraneSpot + new Vector2(-9, -7), 6.5f);
                camera.LookAt(giraffe.GlobalPosition + Vector3.Up * 3);
                return true;
            case "shapes-ramp":
                // Beside the ramp: the ball rolling down at the skittles.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(-12, 20), 7);
                camera.LookAt(yard.WorldAt(new Vector2(ShapePlans.RampAcross, 22), 1));
                return true;
            case "shapes-places" or "shapes-towers" or "shapes-house":
                // From the gate's side over the board.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(ShapePlans.Board + new Vector2(3, -14), 9);
                camera.LookAt(yard.WorldAt(ShapePlans.Board, 1));
                return true;
            case "shapes-posts":
                // Before the posts: the row and the post that waits.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(10, 44), 7);
                camera.LookAt(yard.WorldAt(new Vector2(0, ShapePlans.PostAt(4).Y), 1.5f));
                return true;
            case "shapes-store":
                // The follow camera behind the car before the shelves.
                return true;
            default:
                // From high over the road before the gate: the store, the board, the ramp, the wall and the posts.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(18, -24), 38);
                camera.LookAt(yard.WorldAt(new Vector2(0, 32)));
                return true;
        }
    }
}
