using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the wheel of the year (<c>docs/SEASONS_PLAN.md</c>), staged through a save like a loaded game:
/// "seasons" the yard from high over the road with an empty calendar, "seasons-full" the same with a full calendar (the
/// flag and the snowman), "seasons-close" the dormouse by her hollow tree and her basket, "seasons-panel" her calendar
/// with three stamps, and lessons under way: "seasons-tree" the tree in autumn with the leaf heaps, "seasons-basket" a
/// thing of the basket on the trailer, "seasons-animals" animals at their winter places, "seasons-weather" the sky of
/// the lesson over the weather boards, "seasons-dress" the wardrobe's panel, "seasons-week" the street of the week,
/// "seasons-snow" the snow of the winter quarter under a clear sky, and "seasons-valley-winter" and
/// "seasons-valley-autumn" the whole valley in its season.
/// </summary>
internal static class SeasonsCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        if (world.SeasonsYard is not { } yard || world.Dormouse is not { } dormouse)
            return;
        var site = yard.Site;
        var data = game.CaptureProgress();
        int stamps = view switch
        {
            "seasons" => 0,
            "seasons-panel" => 3,
            "seasons-full" or "seasons-close" or "seasons-valley-winter" or "seasons-valley-autumn" =>
                SeasonsPlans.Lessons,
            _ => SeasonsPlans.Lessons - 1,
        };
        data.Seasons.Stamps = Enumerable.Range(0, SeasonsPlans.Lessons).Select(i => i < stamps).ToArray();
        data.Seasons.Valley = view switch
        {
            "seasons-valley-winter" => (int)ValleySeason.Winter,
            "seasons-valley-autumn" => (int)ValleySeason.Autumn,
            _ => 0,
        };
        data.Day.Season = data.Seasons.Valley;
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
        void Visit(SeasonsSpot spot, int stand = 12)
        {
            var pad = SeasonsPlans.PadOf(spot);
            Pose(pad - SeasonsPlans.StartDirection * 7, SeasonsPlans.StartDirection);
            Frames(1);
            Go(pad, stand);
        }
        void Near()
        {
            Pose(SeasonsPlans.TalkPad, SeasonsPlans.StartDirection);
            Frames(1);
        }
        SeasonsLesson? Begin(SeasonsLessonKind lesson)
        {
            Near();
            game.OpenDormouse(dormouse);
            game.BeginSeasonsLesson((int)lesson);
            Frames(2);
            return game.SeasonsLessonNow;
        }
        Pose(SeasonsPlans.Start, SeasonsPlans.StartDirection);
        switch (view)
        {
            case "seasons-panel":
                Near();
                game.OpenDormouse(dormouse);
                break;
            case "seasons-tree" when Begin(SeasonsLessonKind.Tree) is { } lesson:
                for (int i = 0; i < 2 && lesson.Task is { Kind: SeasonsTaskKind.TreeJob } job; i++)
                {
                    if (job.Season == Season.Summer)
                        Visit(new SeasonsSpot(SeasonsSpotKind.Tree, 1));
                    else
                        Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                    Visit(
                        new SeasonsSpot(
                            job.Season == Season.Summer ? SeasonsSpotKind.Basket : SeasonsSpotKind.Tree,
                            (int)job.Season
                        )
                    );
                }
                Pose(
                    SeasonsPlans.OnCircle(SeasonsPlans.RingRadius, SeasonsPlans.AngleOf(Season.Summer) + .5f),
                    SeasonsPlans.Clockwise(SeasonsPlans.AngleOf(Season.Summer) + .5f)
                );
                Frames(6);
                break;
            case "seasons-basket" when Begin(SeasonsLessonKind.Gardens) is { } lesson:
                while (lesson.Task is { Kind: SeasonsTaskKind.Visit } visit)
                {
                    Pose(
                        SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(visit.Season) + .35f)
                            - SeasonsPlans.StartDirection * 7,
                        SeasonsPlans.StartDirection
                    );
                    Frames(1);
                    Go(SeasonsPlans.OnCircle(8, SeasonsPlans.AngleOf(visit.Season) + .35f), 18);
                }
                Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                Go(SeasonsPlans.BasketPad + new Vector2(5, 9), 4);
                break;
            case "seasons-animals" when Begin(SeasonsLessonKind.Animals) is { } lesson:
                for (int i = 0; i < 4 && lesson.Task is { Kind: SeasonsTaskKind.Animal } animal; i++)
                {
                    Visit(new SeasonsSpot(SeasonsSpotKind.Basket));
                    Visit(SeasonsPlans.SpotOf(SeasonsPlans.PlaceOf(animal.Animal)));
                }
                Frames(10);
                break;
            case "seasons-weather" when Begin(SeasonsLessonKind.Weather) is { }:
                Pose(SeasonsPlans.BoardPad(1) + new Vector2(-8, -3), new Vector2(1, .3f));
                Frames(10);
                break;
            case "seasons-dress" when Begin(SeasonsLessonKind.Dress) is { } lesson:
                Visit(new SeasonsSpot(SeasonsSpotKind.Wardrobe));
                if (lesson.Task is { } dress)
                    foreach (var piece in SeasonsPlans.AllClothes.Where(c => SeasonsPlans.Fits(c, dress.Dress)).Take(2))
                        game.ToggleSeasonsClothes((int)piece);
                return;
            case "seasons-week" when Begin(SeasonsLessonKind.Week) is { } lesson:
                for (int i = 0; i < 3 && lesson.Task is { Kind: SeasonsTaskKind.Day } day; i++)
                    Visit(new SeasonsSpot(SeasonsSpotKind.Day, day.Day));
                Pose(SeasonsPlans.DayPad(3) + new Vector2(0, -12), SeasonsPlans.StartDirection);
                Frames(6);
                break;
            case "seasons-snow" when Begin(SeasonsLessonKind.Weather) is { }:
                game.Weather.Begin(WeatherKind.Clear, true);
                yard.Snow(1);
                Pose(SeasonsPlans.OnRing(Season.Winter).Point, SeasonsPlans.OnRing(Season.Winter).Direction);
                Frames(10);
                break;
            case "seasons-valley-winter" or "seasons-valley-autumn":
                // Out on the road before the gate, where the whole valley is seen in its season.
                Pose(new Vector2(0, -6), new Vector2(0, -1));
                Frames(40);
                return;
        }
        Frames(20);
    }

    /// <summary>Frames a view of the wheel of the year, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, string view)
    {
        if (!view.StartsWith("seasons") || world.SeasonsYard is not { } yard)
            return false;
        switch (view)
        {
            case "seasons-panel" or "seasons-dress" or "seasons-valley-winter" or "seasons-valley-autumn":
                // The panels, and the valley seen from behind the car as the child sees it.
                return true;
            case "seasons-close" when world.Dormouse is { } dormouse:
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(SeasonsPlans.DormouseSpot + new Vector2(3, -7), 2.8f);
                camera.LookAt(dormouse.GlobalPosition + Vector3.Up * 1.3f);
                return true;
            case "seasons-tree" or "seasons-animals" or "seasons-snow":
                // Over the winter and autumn side of the wheel, toward the tree.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(
                    SeasonsPlans.OnCircle(24, SeasonsPlans.AngleOf(Season.Winter) - .6f),
                    13
                );
                camera.LookAt(yard.WorldAt(SeasonsPlans.Middle, 3));
                return true;
            case "seasons-weather":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(18, 15), 9);
                camera.LookAt(yard.WorldAt(SeasonsPlans.BoardSign(2), 2));
                return true;
            case "seasons-week":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(0, 44), 10);
                camera.LookAt(yard.WorldAt(SeasonsPlans.HouseAt(3), 1.5f));
                return true;
            case "seasons-basket":
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(4, 10), 6);
                camera.LookAt(yard.WorldAt(SeasonsPlans.BasketAt, 1));
                return true;
            default:
                // From high over the road before the gate: the wheel and its four quarters, the street of the week behind.
                camera.SetProcess(false);
                camera.GlobalPosition = yard.WorldAt(new Vector2(0, -26), 48);
                camera.LookAt(yard.WorldAt(new Vector2(0, 38)));
                return true;
        }
    }
}
