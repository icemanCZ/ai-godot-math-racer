using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the rescue station (<c>docs/RESCUE_PLAN.md</c>), staged through a save like a loaded game:
/// "rescue" the station from high over the road with an empty card, "rescue-full" the same with a full card (the flag,
/// the puppy and the car with its blue beacon), "rescue-close" the St. Bernard and the puppy by the gate, "rescue-panel"
/// his card with three stamps, "rescue-phone" the phone of a call with 15 dialled and its keys lit, and lessons under
/// way: "rescue-garage" the fire engine out of its garage with the door up, "rescue-fire" the car spraying a burning
/// haystack by a road, "rescue-ambulance" the car by the hurt little animal, "rescue-police" the lost young one by a road.
/// </summary>
internal static class RescueCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.RescueStation is not { } station || world.Rescuer is not { } dog)
            return;
        var site = station.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "rescue-full" or "rescue-close" => RescuePlans.Lessons,
            "rescue-panel" => 3,
            _ => 6,
        };
        data.Rescue.Stamps = Enumerable.Range(0, RescuePlans.Lessons).Select(i => i < stamps).ToArray();
        data.Rescue.Beacon = stamps == RescuePlans.Lessons;
        game.RestoreProgress(data);
        void Frames(int count)
        {
            for (int i = 0; i < count; i++)
                game._Process(.1);
        }
        void Pose(Vector2 p, Vector2 direction) => car.SetPose(station.WorldAt(p, .15f), site.Heading(direction));
        // Drives in a line to a point of the yard.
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
        void Jump(Vector2 flat, Vector2 towards)
        {
            var d = towards - flat;
            car.SetPose(world.Ground.At(flat.X, flat.Y, .15f), Mathf.Atan2(-d.X, -d.Y));
            Frames(12);
        }
        RescueLesson? Begin(RescueLessonKind lesson)
        {
            var by = site.Talk + site.Across * 3;
            car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
            Frames(1);
            game.OpenRescuer(dog);
            game.BeginRescueLesson((int)lesson);
            return game.RescueLessonNow;
        }
        // Answers the call, drives out of the garage of its service and lets the scene appear.
        RescueLesson? Out(RescueLessonKind kind)
        {
            var lesson = Begin(kind);
            if (lesson?.Call is not { } call)
                return null;
            foreach (char digit in RescuePlans.NumberOf(call.Service))
                game.RescueKey(digit - '0');
            game.RescueDial();
            Go(RescuePlans.GaragePad(call.Service));
            return lesson;
        }
        Pose(RescuePlans.Start, RescuePlans.StartDirection);
        switch (view)
        {
            case "rescue-panel":
            {
                var by = site.Talk + site.Across * 3;
                car.SetPose(world.Ground.At(by.X, by.Z, .15f), 0);
                Frames(1);
                game.OpenRescuer(dog);
                break;
            }
            case "rescue-phone":
                Begin(RescueLessonKind.Phone);
                game.RescueKey(1);
                game.RescueKey(5);
                break;
            case "rescue-garage":
                Out(RescueLessonKind.Fire);
                Go(RescuePlans.GaragePad(RescueService.Fire) + new Vector2(0, -9));
                break;
            case "rescue-fire" when Out(RescueLessonKind.Fire) is { Points: { } at }:
                Go(RescuePlans.HydrantPad);
                Frames(30);
                // Just out of the hose's reach, so that the stack still burns when the picture is taken.
                Jump(at.Scene + (at.Hydrant!.Value - at.Scene).Normalized() * (RescuePlans.Reach + 3), at.Scene);
                break;
            case "rescue-ambulance" when Out(RescueLessonKind.Ambulance) is { Points: { } at }:
                Jump(at.Scene + new Vector2(14, 0), at.Scene);
                break;
            case "rescue-police" when Out(RescueLessonKind.Police) is { Points: { } at }:
                Jump(at.Scene + new Vector2(14, 0), at.Scene);
                break;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the rescue station, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("rescue") || world.RescueStation is not { } station)
            return false;
        if (view is "rescue-panel" or "rescue-phone")
            return true;
        var site = station.Site;
        switch (view)
        {
            case "rescue-close" when world.Rescuer is { } dog:
                // Beside the gate: the St. Bernard in his jacket, the puppy by his feet, the phone post behind.
                camera.SetProcess(false);
                camera.GlobalPosition = station.WorldAt(RescuePlans.RescuerSpot + new Vector2(5, 6), 2.2f);
                camera.LookAt(dog.GlobalPosition + Vector3.Up * 1.3f);
                return true;
            case "rescue-garage":
                // Before the garages: the door of the fire brigade up and the car with its light bar.
                camera.SetProcess(false);
                camera.GlobalPosition = station.WorldAt(new Vector2(-4, 14), 6);
                camera.LookAt(station.WorldAt(RescuePlans.GaragePad(RescueService.Fire) + new Vector2(0, 2), 2));
                return true;
            case "rescue-fire" or "rescue-ambulance" or "rescue-police":
                // The follow camera behind the car, which faces the scene.
                return true;
            default:
                // From high over the road before the gate: the yard, the garages, the tower and the infirmary.
                camera.SetProcess(false);
                camera.GlobalPosition = station.WorldAt(new Vector2(16, -22), 34);
                camera.LookAt(station.WorldAt(new Vector2(0, 28)));
                return true;
        }
    }
}
