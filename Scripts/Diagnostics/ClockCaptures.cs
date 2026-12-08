using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the clock plaza (<c>docs/CLOCK_TOWER_PLAN.md</c>), staged through a save like a loaded game:
/// "clock" the plaza from high over the road with an empty card, "clock-full" the same with a full card (the flag, the
/// clocks on the workshop's wall, the cuckoo), "clock-night" the full plaza at night, "clock-close" the cat by the way in,
/// "clock-panel" his card with four stamps, and lessons under way: "clock-round" the car half round the ring with the
/// stones lit, "clock-hand" the car on the ring with the golden hand and the gold pad of the hour asked for,
/// "clock-day" the tower close with the sky of a scene of the day, "clock-stopped" the car by a stopped clock.
/// </summary>
internal static class ClockCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.ClockTower is not { } tower || world.Clockmaker is not { } cat)
            return;
        var site = tower.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "clock-full" or "clock-night" => ClockPlans.Lessons,
            "clock-panel" => 4,
            "clock-hand" => 1,
            "clock-day" => 4,
            "clock-stopped" => 5,
            _ => 0,
        };
        data.ClockTower.Stamps = Enumerable.Range(0, ClockPlans.Lessons).Select(i => i < stamps).ToArray();
        data.ClockTower.Fixed = Enumerable.Repeat(stamps > (int)ClockLessonKind.Stopped, ClockPlans.Clocks).ToArray();
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(tower.WorldAt(p, .15f), site.Heading(direction));
        void Begin(ClockLessonKind lesson)
        {
            var by = site.Talk + site.Across * 3;
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
            Frames(1);
            game.OpenClockmaker(cat);
            game.BeginClockLesson((int)lesson);
        }
        // Drives clockwise round the ring from the six by an angle.
        void Round(float by)
        {
            Pose(ClockPlans.Start, new(0, 1));
            Frames(2);
            for (float a = Mathf.Pi; a < Mathf.Pi + by; a += .08f)
            {
                Pose(ClockPlans.OnCircle(ClockPlans.RingRadius, a), ClockPlans.Clockwise(a));
                game._Process(.25);
            }
        }
        Pose(ClockPlans.Start, new(0, 1));
        switch (view)
        {
            case "clock-night":
                game.Weather.SetClock(ClockPlans.ValleyClock(22), true);
                break;
            case "clock-full":
                game.Weather.SetClock(ClockPlans.ValleyClock(10), true);
                break;
            case "clock-panel":
                var by = site.Talk + site.Across * 3;
                car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
                Frames(1);
                game.OpenClockmaker(cat);
                break;
            case "clock-round":
                Begin(ClockLessonKind.Round);
                Round(Mathf.Pi * 1.1f);
                break;
            case "clock-hand":
                Begin(ClockLessonKind.Hand);
                Round(1.2f);
                break;
            case "clock-day":
                Begin(ClockLessonKind.Day);
                Round(.6f);
                break;
            case "clock-stopped":
                Begin(ClockLessonKind.Stopped);
                var p = site.Clocks[0] + site.Faces[0] * 4;
                car.SetPose(world.Ground.At(p.X, p.Z, .15f), Mathf.Atan2(-site.Faces[0].Z, site.Faces[0].X));
                Frames(4);
                break;
        }
        Frames(30);
    }

    /// <summary>Frames a view of the clock plaza, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("clock") || world.ClockTower is not { } tower)
            return false;
        if (view is "clock-panel")
            return true;
        camera.SetProcess(false);
        var site = tower.Site;
        switch (view)
        {
            case "clock-close" when world.Clockmaker is { } cat:
                // Beside the way in: the cat with his glasses, the cuckoo by his feet, the arch of the six behind.
                camera.GlobalPosition = tower.WorldAt(ClockPlans.CatSpot + new Vector2(5, -5), 2.2f);
                camera.LookAt(cat.GlobalPosition + Vector3.Up * 1.1f);
                break;
            case "clock-day":
                // Before the tower: its dial, the sky window over it and the cuckoo's door.
                camera.GlobalPosition = tower.WorldAt(ClockPlans.OnCircle(9, Mathf.Pi), 5.5f);
                camera.LookAt(tower.WorldAt(ClockPlans.Middle, 7.6f));
                break;
            case "clock-stopped":
                // Along the road: the car and the stopped clock on its post.
                var clock = site.Clocks[0];
                var eye = clock + site.Faces[0] * 9 + new Vector3(site.Faces[0].Z, 0, -site.Faces[0].X) * 6;
                camera.GlobalPosition = world.Ground.At(eye.X, eye.Z) + Vector3.Up * 3.5f;
                camera.LookAt(clock + Vector3.Up * 2);
                break;
            case "clock-hand" or "clock-round":
                // High over the six: the ring, the stones, the golden hand and the car on the ring.
                camera.GlobalPosition = tower.WorldAt(new Vector2(0, ClockPlans.Center - 40), 30);
                camera.LookAt(tower.WorldAt(ClockPlans.Middle));
                break;
            default:
                // From high over the road before the way in: the whole dial with the tower and the workshop.
                camera.GlobalPosition = tower.WorldAt(new Vector2(14, -16), 36);
                camera.LookAt(tower.WorldAt(ClockPlans.Middle + new Vector2(0, -4)));
                break;
        }
        return true;
    }
}
