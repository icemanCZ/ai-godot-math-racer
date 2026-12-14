using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The capture views of the year of the valley (<see cref="Year"/>): "year-spring", "year-autumn" and "year-winter" the
/// road at the start as the child sees it from behind the car, in blossom, in the autumn rain with mud and puddles, and
/// under snow while it snows; "year-village-winter" the village from above under snow, its roofs white and banks of
/// snow beside its roads; and "year-mud" the car from its side, covered in the mud of the autumn.
/// </summary>
internal static class YearCaptures
{
    internal static void Stage(Game game, World world, Vehicle car, string view)
    {
        var season = view switch
        {
            "year-spring" => ValleySeason.Spring,
            "year-autumn" or "year-mud" => ValleySeason.Autumn,
            _ => ValleySeason.Winter,
        };
        var weather = game.Weather;
        weather.SetSeason(season, instant: true);
        weather.Begin(view is "year-winter" or "year-autumn" ? WeatherKind.Rain : WeatherKind.Clear, instant: true);
        if (season == ValleySeason.Autumn)
            weather.SetGround(0, 1, 1);
        if (view == "year-village-winter")
            car.SetPose(world.Village.Residents[0].Position + world.Village.Houses[0].Basis.Z * 3, 0);
        // The colours of the season at once, and the weather's drops, the mud and the banks of snow made.
        for (int i = 0; i < 40; i++)
        {
            game._Process(.1);
            game.ValleyLook?.Tick(.5f, car.Position, 0, 0);
            weather.Tick(.1f);
        }
        if (season == ValleySeason.Autumn)
            weather.SetGround(0, 1, 1);
        if (view == "year-mud")
            car.Mud.Set(.85f, car);
    }

    /// <summary>Frames a view of the year, or says it is not one.</summary>
    internal static bool Frame(FollowCamera camera, World world, Vehicle car, string view)
    {
        if (!view.StartsWith("year-"))
            return false;
        switch (view)
        {
            case "year-village-winter":
                camera.SetProcess(false);
                var focus = world.Village.Center + Vector3.Up * 2;
                camera.GlobalPosition = focus + new Vector3(30, 27, 39);
                camera.LookAt(focus);
                return true;
            case "year-mud":
                camera.SetProcess(false);
                camera.GlobalPosition = car.ToGlobal(new Vector3(3.6f, 1.4f, 1.2f));
                camera.LookAt(car.ToGlobal(new Vector3(0, .6f, 0)));
                return true;
        }
        // The road from behind the car, as the child sees it.
        return true;
    }
}
