using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Ui;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The year of the valley in a game (<see cref="Year"/>): a new game is in the summer; the witch's panel offers the four
/// seasons; her winter snows, the snow lies down, the banks of snow rise beside the roads, a blizzard has no lightning
/// and the wheels cut ruts instead of a stamp trail; her autumn rains, the ground stays damp with puddles, the mud
/// darkens the tracks and dirties the car, and the rain washes a car that stands; the spring melts the snow and
/// blossoms; a morning brings the next season with its own weather; and the season is saved, while a save from before
/// the year turned loads in the summer.
/// </summary>
public partial class YearChecks(Game game, World world, Vehicle car) : Node
{
    private Weather weather = null!;

    public override async void _Ready()
    {
        try
        {
            await Frame();
            weather = game.Weather;
            var rain = weather.GetChildren().OfType<MultiMeshInstance3D>().Single();
            var puddles = weather.GetChildren().OfType<Puddles>().Single();
            var bolt = weather.GetChildren().OfType<MeshInstance3D>().Single();
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Snow == 0 && weather.Mud == 0,
                "a new game is in the summer, with no snow and no mud"
            );

            // ---- The witch's winter ----
            Choose(ValleySeason.Winter);
            Check(
                weather.Year.Season == ValleySeason.Winter
                    && game.State == GameState.Exploring
                    && weather.Current == WeatherKind.Rain,
                "the witch's winter begins with snowfall and lets the car drive on"
            );
            Pass(1);
            Check(
                weather.Snowing && rain.Visible && (float)ShaderOf(rain).GetShaderParameter("snow") == 1,
                "what falls in the winter is snowflakes"
            );
            Pass(20);
            Check(weather.Snow > .95f, $"the snow lies down within twenty seconds ({weather.Snow:0.00})");
            Check(!puddles.Visible && weather.Mud < .05f, "the winter ground is frozen: no puddles and no mud");
            await Frame();
            Check(
                game.Drifts is { Visible: true, Count: > 50 } drifts
                    && drifts.Places.All(p =>
                        world.Routes.EdgeDistance(p) > .5f && world.OutlandRoutes.EdgeDistance(p) > .5f
                    ),
                $"banks of snow lie beside the roads ({game.Drifts?.Count ?? 0}), never on them"
            );
            Check(world.Plants.Blooms.Covered, "the flowers are under the snow");
            weather.Begin(WeatherKind.Storm);
            bool lightning = false;
            for (int i = 0; i < 300; i++)
            {
                weather.Tick(.1f);
                lightning |= bolt.Visible;
            }
            Check(!lightning && rain.Visible, "a winter storm is a blizzard, with no lightning");
            weather.Begin(WeatherKind.Clear, true);

            car.Appearance.ApplyTrail("hearts");
            await Drive(3);
            Check(car.Tracks.Ruts, "the wheels know they are in deep snow");
            Check(
                car.Tracks.SegmentCount > 10 && car.Tracks.Stamps?.Count == 0,
                $"in the snow the wheels cut ruts ({car.Tracks.SegmentCount}) instead of a trail of hearts"
            );
            car.Appearance.ApplyTrail("tyres");

            // ---- The season is saved ----
            string folder = DiagnosticArtifacts.PathFor($"year-checks/{Settings.Seed}");
            string path = $"{folder}/winter.json";
            Check(SaveStore.Write(game.CaptureProgress(), path), "a winter game can be saved");
            var saved = SaveStore.Read(path);
            Check(saved?.Day.Season == (int)ValleySeason.Winter, "the save keeps the season of the year");

            // ---- The witch's autumn ----
            Choose(ValleySeason.Autumn);
            Check(weather.Current == WeatherKind.Rain && !weather.Snowing, "the witch's autumn begins with rain");
            Pass(60);
            Check(weather.Snow < .05f, $"the snow melts away in the rain ({weather.Snow:0.00})");
            Check(weather.Wetness > .9f && weather.Mud > .6f, $"the rain makes mud ({weather.Mud:0.00})");
            await Frame();
            Check(!world.Plants.Blooms.Covered, "the flowers come out of the melted snow");
            Check(car.Tracks.Mud > .6f && !car.Tracks.Ruts, "the wheels know the ground is muddy");
            car.Mud.Set(0, car);
            await Drive(8);
            float dirty = car.Mud.Level;
            Check(dirty > .1f && car.Mud.Drawn, $"driving through the mud dirties the car ({dirty:0.00})");
            weather.Begin(WeatherKind.Rain);
            Pass(5);
            car.SetPose(car.Position, car.Heading);
            for (int i = 0; i < 30; i++)
                car.Mud.Tick(1, car, weather.Mud, weather.Precipitation);
            Check(car.Mud.Level < dirty, "the rain washes a car that stands");
            car.Mud.Set(0, car);
            Check(!car.Mud.Drawn, "a clean car has no mud drawn on it");
            weather.Begin(WeatherKind.Clear);
            Pass(150);
            Check(
                weather.Wetness > .4f && puddles.Visible,
                $"the autumn stays damp between its rains, and the puddles stay ({weather.Wetness:0.00})"
            );

            // ---- The witch's spring ----
            Choose(ValleySeason.Spring);
            Check(weather.Current == WeatherKind.Clear, "the witch's spring begins with sunshine");
            for (int i = 0; i < 300; i++)
                game.ValleyLook?.Tick(.05f, car.Position, 0, 0);
            Check(game.ValleyLook is { Weights.X: > .99f }, "the spring tints the valley (and its trees blossom)");
            await Frame();
            var yearBar = game.FindChild("HudYear", true, false) as YearBar;
            var clockBadge = game.FindChild("HudClock", true, false) as ClockPicture;
            Check(
                yearBar is { Season: ValleySeason.Spring }
                    && Mathf.Abs(yearBar.Progress - weather.Clock / Weather.DayLength) < .01f
                    && clockBadge != null
                    && Mathf.Abs(clockBadge.Hours - ClockPlans.HourOfValley(weather.Clock)) < .1f
                    && !clockBadge.Night,
                $"the badge at the top shows the spring, how far it has gone and the hour of the valley ({clockBadge?.Hours:0.00})"
            );
            weather.SetTime(DayTime.Night, instant: true);
            await Frame();
            Check(clockBadge is { Night: true }, "at night the badge has the moon by its dial");

            // ---- A morning brings the next season ----
            weather.SetTime(DayTime.Dawn, instant: true);
            var before = weather.Year.Season;
            Pass(59);
            Check(weather.Year.Season == before, "the season stays until the morning");
            Pass(2);
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Current == WeatherKind.Clear,
                "the morning after the spring brings the summer with sunshine"
            );
            weather.SetTime(DayTime.Dawn, instant: true);
            Pass(61);
            Check(
                weather.Year.Season == ValleySeason.Autumn && weather.Current == WeatherKind.Rain,
                "the morning after the summer brings the autumn with rain"
            );

            // ---- Loading ----
            game.RestoreProgress(saved!);
            Check(
                weather.Year.Season == ValleySeason.Winter && weather.Snow == 1,
                "a winter game is loaded in the winter, under its snow"
            );
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old["Day"]!.AsObject().Remove("Season");
            string oldFile = $"{folder}/before-the-year.json";
            File.WriteAllText(oldFile, old.ToJsonString());
            var read = SaveStore.Read(oldFile);
            Check(read is { Day.Season: -1 }, "a save from before the year turned loads");
            game.RestoreProgress(read!);
            Check(
                weather.Year.Season == ValleySeason.Summer && weather.Snow == 0,
                "and the valley of such a save is in the summer"
            );
            saved!.Day.Season = 7;
            Check(!Valid(saved), "a season that does not exist is refused");

            GD.Print("YEAR_CHECKS_OK");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            Input.ActionRelease("accelerate");
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    /// <summary>The witch's panel is opened and a season of it chosen.</summary>
    private void Choose(ValleySeason season)
    {
        game.OfferWeatherChoice();
        Check(
            game.State == GameState.WeatherChoice
                && game.FindChildren($"WitchSeason{season}", "", true, false).Any(node => !node.IsQueuedForDeletion()),
            $"the witch's panel offers the {season}"
        );
        game.SelectSeason((int)season);
    }

    /// <summary>The weather goes on for <paramref name="seconds"/>, a tenth of a second at a time.</summary>
    private void Pass(float seconds)
    {
        for (float t = 0; t < seconds - .001f; t += .1f)
            weather.Tick(.1f);
    }

    /// <summary>The car drives along a road for <paramref name="seconds"/> of frames.</summary>
    private async Task Drive(float seconds)
    {
        var (start, forward) = world.Routes.NavigationAnchors[world.Routes.NavigationAnchors.Count / 3];
        start.Y = world.Routes.SurfaceHeight(start, world.Ground.Height(start.X, start.Z));
        car.SetPose(start + Vector3.Up * .15f, Mathf.Atan2(-forward.X, -forward.Z));
        await Frame();
        Input.ActionPress("accelerate");
        for (int frame = 0; frame < seconds * 60; frame++)
            await Frame();
        Input.ActionRelease("accelerate");
    }

    private SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private static ShaderMaterial ShaderOf(GeometryInstance3D instance) => (ShaderMaterial)instance.MaterialOverride;

    private static bool Valid(SaveData data)
    {
        try
        {
            SaveRules.Validate(data);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }
}
