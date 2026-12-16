using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the traffic park (<c>docs/TRAFFIC_PARK_PLAN.md</c>), staged through a save like a loaded game:
/// "traffic" the park from high over its gate, "traffic-full" the same with a full licence (the flag, the snail),
/// "traffic-close" the warden by the gate, "traffic-panel" his licence with two stamps, "traffic-reset" its question
/// whether the licence is begun again, and the lessons seen from the game's own camera with their corner panel:
/// "traffic-light" the car waiting at the red light, "traffic-zebra" the ducks crossing before it (seen from the
/// pavement), "traffic-turns" after a wrong turn, "traffic-stop" at the STOP line and "traffic-nursery" in the slow
/// street; "traffic-signs" looks at the Czech signs of the zebra and the lights.
/// </summary>
internal static class TrafficCaptures
{
    /// <summary>The views that keep the game's camera: the panels and the lessons.</summary>
    private static readonly string[] GameCamera =
    {
        "traffic-panel",
        "traffic-reset",
        "traffic-light",
        "traffic-turns",
        "traffic-stop",
        "traffic-nursery",
    };

    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.TrafficPark is not { } park || world.TrafficWarden is not { } warden)
            return;
        var site = park.Site;
        var data = game.CaptureProgress();
        data.TrafficPark.Stamps = Enumerable
            .Range(0, TrafficParkPlans.Lessons)
            .Select(i => view == "traffic-full" || i < 2 || view is "traffic-nursery" or "traffic-stop")
            .ToArray();
        if (view == "traffic-nursery")
            data.TrafficPark.Stamps[5] = false;
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(park.WorldAt(p, .15f), site.Heading(direction));
        void Begin(int lesson)
        {
            Pose(TrafficParkPlans.WardenSpot + new Vector2(4, -2), new Vector2(-1, 0));
            Frames(1);
            game.OpenTrafficWarden(warden);
            game.BeginTrafficLesson(lesson);
        }
        // Drives in a line, as the checks do, so that the lesson sees the car move; stops where the warden whistles.
        void Go(Vector2 from, Vector2 to, float speed)
        {
            var d = to - from;
            float length = d.Length();
            int whistles = park.Whistles;
            for (float t = 0; t <= length && park.Whistles == whistles; t += speed * .1f)
            {
                Pose(from + d / length * Mathf.Min(t, length), d / length);
                Frames(1);
            }
        }
        Pose(TrafficParkPlans.Start - new Vector2(0, 14), new Vector2(0, 1));
        switch (view)
        {
            case "traffic-panel" or "traffic-reset":
                Pose(TrafficParkPlans.WardenSpot + new Vector2(4, -2), new Vector2(-1, 0));
                Frames(1);
                game.OpenTrafficWarden(warden);
                if (view == "traffic-reset")
                    game.FindChildren("CardReset", "", true, false)
                        .OfType<Button>()
                        .First(button => !button.IsQueuedForDeletion())
                        .EmitSignal(BaseButton.SignalName.Pressed);
                break;
            case "traffic-light":
                Begin(0);
                Go(new(0, 18), new(0, 30), 7);
                Frames(3);
                break;
            case "traffic-zebra":
                Begin(1);
                Go(new(-20, 17), new(-17, 17), 5);
                Frames(28);
                break;
            case "traffic-turns":
                Begin(2);
                var lesson = game.TrafficLessonNow!;
                var wrong = lesson.Instruction == TrafficMove.Right ? TrafficMove.Left : TrafficMove.Right;
                int exit = TrafficParkPlans.Turn(1, wrong);
                Go(TrafficParkPlans.Start, TrafficParkPlans.Node(1), 6);
                Go(TrafficParkPlans.Node(1), TrafficParkPlans.Node(1) + TrafficParkPlans.Direction(exit) * 9, 6);
                Frames(5);
                break;
            case "traffic-stop":
                Begin(3);
                Go(new(-22, 58), new(-22, 47), 6);
                Frames(5);
                break;
            case "traffic-nursery":
                Begin(4);
                Go(new(22, 36), new(22, 48), 4);
                break;
        }
        Frames(10);
    }

    /// <summary>Frames a view of the traffic park, or says it is not one; the lessons keep the game's camera.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("traffic") || world.TrafficPark is not { } park)
            return false;
        if (GameCamera.Contains(view))
            return true;
        camera.SetProcess(false);
        if (view == "traffic-close" && world.TrafficWarden is { } warden)
        {
            // Beside the gate: the warden in his cap, the snail by his feet, the arch and the streets behind.
            camera.GlobalPosition = park.WorldAt(TrafficParkPlans.WardenSpot + new Vector2(6, -5), 2.6f);
            camera.LookAt(warden.GlobalPosition + Vector3.Up * 1.4f);
        }
        else if (view == "traffic-signs")
        {
            // In front of the Czech sign of the zebra (IP 6), the triangle of the lights (A 10) further along.
            camera.GlobalPosition = park.WorldAt(new Vector2(-18.5f, 10), 3);
            camera.LookAt(park.WorldAt(new Vector2(-11, 15), 2.4f));
        }
        else if (view == "traffic-zebra")
        {
            // From the pavement before the zebra: the ducks on the stripes and the car waiting at its line.
            camera.GlobalPosition = park.WorldAt(new Vector2(-6, 11), 4.5f);
            camera.LookAt(park.WorldAt(new Vector2(-13, 17), .6f));
        }
        else
        {
            // From high over the road before the gate: the fence, the streets, the light, the houses and the signs.
            camera.GlobalPosition = park.WorldAt(new Vector2(34, -12), 34);
            camera.LookAt(park.WorldAt(new Vector2(0, 36)));
        }
        return true;
    }
}
