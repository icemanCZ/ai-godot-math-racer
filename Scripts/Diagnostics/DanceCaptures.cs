using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the dance meadow (<c>docs/DANCE_PLAN.md</c>), staged through a save like a loaded game: "dance"
/// the yard from high over the road with an empty card, "dance-full" the same with a full card (the flag, the mirror and
/// the butterfly with both wings), "dance-close" the dancer and her pup by the gate, "dance-panel" her card with three
/// stamps, and lessons under way: "dance-balloons" the car with its two flags before a balloon, "dance-shoes" a shoe on
/// the trailer before the racks, "dance-row" the story on the boards, "dance-mirror" a shoe going through the mirror,
/// "dance-steps" a strip of dance steps with its gold tile, "dance-face" the dancer facing the car on the floor,
/// "dance-strip" the panel of the pup's strip and "dance-walk" the pup walking to its flower.
/// </summary>
internal static class DanceCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.DanceYard is not { } yard || world.Dancer is not { } dancer)
            return;
        var site = yard.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "dance" => 0,
            "dance-full" or "dance-close" => DancePlans.Lessons,
            "dance-panel" => 3,
            _ => DancePlans.Lessons - 1,
        };
        data.Dance.Stamps = Enumerable.Range(0, DancePlans.Lessons).Select(i => i < stamps).ToArray();
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(yard.WorldAt(p, .15f), site.Heading(direction));
        void Go(Vector2 to, int stand = 12)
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
            Frames(stand);
        }
        void Visit(DanceSpot spot, int stand = 12)
        {
            var pad = DancePlans.PadOf(spot);
            Pose(pad - DancePlans.StartDirection * 7, DancePlans.StartDirection);
            Frames(1);
            Go(pad, stand);
        }
        void Near()
        {
            Pose(DancePlans.TalkPad, DancePlans.StartDirection);
            Frames(1);
        }
        DanceLesson? Begin(DanceLessonKind lesson)
        {
            Near();
            game.OpenDancer(dancer);
            game.BeginDanceLesson((int)lesson);
            Frames(2);
            return game.DanceLessonNow;
        }
        Pose(DancePlans.Start, DancePlans.StartDirection);
        switch (view)
        {
            case "dance-panel":
                Near();
                game.OpenDancer(dancer);
                break;
            case "dance-balloons" when Begin(DanceLessonKind.Sides) is { Task: { } task }:
            {
                var cone = DancePlans.ConeAt(task.Cone);
                Pose(
                    new Vector2(cone.X + (task.Side == DanceSide.Heart ? -3 : 3), cone.Y - 9),
                    DancePlans.StartDirection
                );
                Frames(6);
                break;
            }
            case "dance-shoes" when Begin(DanceLessonKind.Shoes) is { } lesson:
                Visit(new DanceSpot(DanceSpotKind.Counter));
                Go(DancePlans.RackPad(1) + new Vector2(-6, -5), 4);
                break;
            case "dance-row" when Begin(DanceLessonKind.Row) is { } lesson:
                for (int i = 0; i < 2 && lesson.Task is { Kind: DanceTaskKind.Story } story; i++)
                    Visit(new DanceSpot(DanceSpotKind.Board, story.Board));
                Go(new Vector2(18, 38), 4);
                break;
            case "dance-mirror" when Begin(DanceLessonKind.Mirror) is { }:
                Pose(new Vector2(DancePlans.MirrorMiddle, DancePlans.MirrorAlong - 9), DancePlans.StartDirection);
                Frames(4);
                break;
            case "dance-steps" when Begin(DanceLessonKind.Steps) is { }:
                Frames(6);
                break;
            case "dance-face" when Begin(DanceLessonKind.Face) is { } lesson:
                // The first two hands, then she turns to face the car.
                for (int i = 0; i < 2 && lesson.Task is { } hand; i++)
                    Go(DancePlans.TileAt(lesson.FaceTiles(hand).Right), 12);
                Frames(6);
                break;
            case "dance-strip" when Begin(DanceLessonKind.Program) is { Task: { } task }:
                foreach (var card in task.Cards.Take(task.Cards.Length - 1))
                    game.AddDanceCard((int)card);
                break;
            case "dance-walk" when Begin(DanceLessonKind.Program) is { Task: { } task }:
                foreach (var card in task.Cards)
                    game.AddDanceCard((int)card);
                game.GoDance();
                Frames((int)(DancePlans.PupStep * 10 * 1.5f));
                return;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the dance meadow, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("dance") || world.DanceYard is not { } yard)
            return false;
        switch (view)
        {
            case "dance-panel" or "dance-strip" or "dance-balloons" or "dance-steps":
                // The panels, and the car seen from behind as the child sees it, its flags on both sides.
                return true;
            case "dance-close" when world.Dancer is { } dancer:
                // Before the dancer: her heart on her left, the pencil in her right hand, the pup by her.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(DancePlans.DancerSpot + new Vector2(2, -6), 2.6f);
                camera.LookAt(dancer.GlobalPosition + Vector3.Up * 1.3f);
                return true;
            case "dance-shoes":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(12, 16), 6);
                camera.LookAt(yard.WorldAt(DancePlans.RackAt(1), 1));
                return true;
            case "dance-row":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(18, 36), 5);
                camera.LookAt(yard.WorldAt(DancePlans.BoardAt(2), 2));
                return true;
            case "dance-mirror":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(
                    new Vector2(DancePlans.MirrorMiddle - 6, DancePlans.MirrorAlong - 14),
                    5
                );
                camera.LookAt(yard.WorldAt(new Vector2(DancePlans.MirrorMiddle, DancePlans.MirrorAlong), 1.5f));
                return true;
            case "dance-face" or "dance-walk":
                // From behind the car over the floor.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(0, 8), 12);
                camera.LookAt(yard.WorldAt(new Vector2(0, 30)));
                return true;
            default:
                // From high over the road before the gate: the shop on the left, the balloons on the right.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(0, -24), 42);
                camera.LookAt(yard.WorldAt(new Vector2(0, 34)));
                return true;
        }
    }
}
